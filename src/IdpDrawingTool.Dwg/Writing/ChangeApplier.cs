using IdpDrawingTool.Core.Editing;
using IdpDrawingTool.Core.Files;
using IdpDrawingTool.Core.Model;
using IdpDrawingTool.Core.Symbols;
using IdpDrawingTool.Dwg.Reading;
using Cad = ACadSharp.Entities;
using Tbl = ACadSharp.Tables;

namespace IdpDrawingTool.Dwg.Writing;

/// <summary>
/// <c>EditSession.PendingSaveHandles</c>의 변경분만 원본 <c>CadDocument</c>에 맞춘다(architecture 3.3).
/// 같은 상태로 맞추는 동작이라 여러 번 불러도 결과가 같다. <c>RestoreHandles()</c>·리플렉션 핸들 지정은 쓰지 않는다.
/// </summary>
internal static class ChangeApplier
{
    /// <summary>반영하고 임시 ID → 실제 핸들 대응 개수를 돌려준다. <c>Add</c> 예외면 <see cref="SessionCorruptedException"/>.</summary>
    public static int Apply(AcadSession session, DrawingDocument doc, IEntityAdder adder)
    {
        var cad = session.Document;
        var model = doc.Model;

        var updates = new List<(Cad.Entity Target, Entity Core)>();
        var creates = new List<Entity>();
        var deletes = new List<Cad.Entity>();
        foreach (var handle in doc.Edit.PendingSaveHandles.OrderBy(h => h.Value))
        {
            var core = model.Find(handle);
            var real = handle.IsTemporary && session.StashedRemap.TryGetValue(handle, out var stashed) ? stashed : handle;
            Cad.Entity? existing = null;
            if (!real.IsTemporary && cad.TryGetCadObject<Cad.Entity>(real.Value, out var found) && ReferenceEquals(found.Owner, cad.ModelSpace))
            {
                existing = found;
            }

            if (core is null)
            {
                if (existing is not null)
                {
                    deletes.Add(existing);
                }
            }
            else if (existing is not null)
            {
                updates.Add((existing, core));
            }
            else
            {
                creates.Add(core);
            }
        }

        // 1) 문서를 건드리지 않는 준비. 여기서 실패하면 문서는 그대로다.
        // 선종류는 도면에 정의된 것만 쓴다. 없으면 빈 정의를 조용히 등록하지 않고 거절한다(AC-153, architecture 5.3 (2)·5.4.1).
        ValidateLinetypes(cad, updates.Select(u => u.Core).Concat(creates));
        foreach (var (target, core) in updates)
        {
            if (core is PolylineEntity polyline)
            {
                EntityWriter.EnsurePolylineWritable(polyline, target);
            }
        }

        var pending = new HashSet<ulong>(doc.Edit.PendingSaveHandles.Where(h => !h.IsTemporary).Select(h => h.Value));
        var newBlocks = PrepareBlocks(cad, doc, session, out var reusedBlocks);
        var ctx = new WriteContext(session.Originals, pending, newBlocks.ToDictionary(b => b.Record.Name, b => b.Record, StringComparer.OrdinalIgnoreCase));
        // 원본 조회는 삭제(4단계)보다 먼저인 이 준비 단계에서 한다(원 자르기: 원을 지우고 호가 원의 Z를 물려받는다).
        var prepared = creates.Select(c =>
        {
            var (source, derived) = FindCopySource(session, doc, c);
            // 저장에서 지웠던 객체를 되살리는 경우: 지운 객체 자체를 복제한다.
            var restored = c.Handle.IsTemporary ? null : session.Removed.GetValueOrDefault(c.Handle.Value);
            // 원본 사슬이 새로 만든 객체(DerivedSources)를 거치면 파일 원본을 복제하지 않는다(폭·XData·종류가 따라오지 않게).
            var item = EntityWriter.Create(cad, c, ctx, restored ?? (derived ? null : source), doc.Edit.NewTexts.Contains(c.Handle));

            Cad.Entity? heir = null;
            if (doc.Edit.DerivedSources.TryGetValue(c.Handle, out var from))
            {
                heir = FindSource(session, doc, from, follow: true).Entity;
            }
            else if (restored is null && source is not null && IsShape(c) && (derived || ModelMapper.MapEntity(source)?.Kind != c.Kind))
            {
                heir = source;
            }

            if (heir is not null)
            {
                EntityWriter.Inherit(item.Entity, heir);
            }

            return item;
        }).ToList();

        // 2) 기존 객체 맞추기. 새 블록 정의(심볼, F-43)는 새 INSERT가 가리키므로 객체를 더하기 전에 문서에 넣는다.
        var createdBlocks = new List<BlockDefinition>();
        foreach (var (record, contents, existing) in newBlocks)
        {
            if (existing)
            {
                // 파일에 같은 이름의 정의가 이미 있는데 내용이 다르다: 모델에 없는 이름이라 어떤 INSERT도 쓰지 않는 이 앱이 만든 고아 정의이므로 새 내용으로 바꾼다.
                foreach (var old in record.Entities.ToList())
                {
                    record.Entities.Remove(old);
                }
            }
            else
            {
                cad.BlockRecords.Add(record);
            }

            foreach (var shape in contents)
            {
                record.Entities.Add(shape);
            }

            createdBlocks.Add(ModelMapper.MapBlock(record));
        }

        // 파일에 이미 있고 내용이 같은 정의: 만들지 않고 파일의 실제 핸들만 모델에 돌려준다(임시 핸들이 남지 않게).
        createdBlocks.AddRange(reusedBlocks);

        foreach (var (target, core) in updates)
        {
            EntityWriter.Update(cad, target, core, ctx);
        }

        // 3) 새 객체 Add. 직후 실제 핸들을 읽어 대응표를 만든다.
        var map = new Dictionary<Handle, Handle>(session.StashedRemap);
        var dimensionBlocks = new Dictionary<Handle, DimensionBlockInfo>();
        foreach (var item in prepared)
        {
            try
            {
                adder.Add(cad, item.Entity);
            }
            catch (Exception ex)
            {
                session.MarkCorrupted();
                throw new SessionCorruptedException(ex);
            }

            Record(session, map, item);
            if (item.NeedsBlockUpdate)
            {
                var dimension = (Cad.Dimension)item.Entity;
                dimension.UpdateBlock();
                EntityWriter.FinishDimensionBlock(cad, dimension, item);
                if (dimension.Block is { } block)
                {
                    dimensionBlocks[item.Core.Handle] = new DimensionBlockInfo(ModelMapper.MapBlock(block));
                }
            }
        }

        // 4) 삭제
        foreach (var entity in deletes)
        {
            if (entity is Cad.Line or Cad.Circle or Cad.LwPolyline or Cad.Polyline2D)
            {
                session.Removed[entity.Handle] = entity; // Remove 뒤에는 핸들이 지워지므로 먼저 보관한다.
            }

            cad.Entities.Remove(entity);
        }

        if (model.Header.CurrentLayer is { Length: > 0 } clayer
            && cad.Layers.TryGetValue(clayer, out var layer)
            && !string.Equals(cad.Header.CurrentLayerName, layer.Name, StringComparison.Ordinal))
        {
            cad.Header.CurrentLayerName = layer.Name;
        }

        var applied = map.Count;
        if (createdBlocks.Count > 0)
        {
            doc.Edit.ApplyBlockDefinitions(createdBlocks);
        }

        if (dimensionBlocks.Count > 0)
        {
            doc.Edit.ApplyDimensionBlocks(dimensionBlocks);
        }

        if (map.Count > 0)
        {
            doc.Edit.ApplyHandleRemap(map);
        }

        session.StashedRemap.Clear();
        return applied;
    }

    /// <summary>
    /// 문서를 건드리지 않고, 모델에 있고 <c>PendingBlocks</c>에 든 블록 정의 중 파일에 아직 없는 것을 BlockRecord와 안의 객체로 만들어 둔다(F-43).
    /// 파일에 이미 있고 내용이 같으면 만들지 않고 파일 정의를 <paramref name="reused"/>로 돌려주며(여러 번 반영해도 같다, 모델에 실제 핸들을 매핑),
    /// 내용이 다르면 Existing=true 로 표시해 새 내용으로 바꾼다. 안의 객체는 레이어 "0"·색·선종류 BYBLOCK이다.
    /// </summary>
    private static List<(Tbl.BlockRecord Record, List<Cad.Entity> Contents, bool Existing)> PrepareBlocks(
        ACadSharp.CadDocument cad, DrawingDocument doc, AcadSession session, out List<BlockDefinition> reused)
    {
        reused = [];
        var result = new List<(Tbl.BlockRecord, List<Cad.Entity>, bool)>();
        foreach (var name in doc.Edit.PendingBlocks.Order(StringComparer.Ordinal))
        {
            if (!doc.Model.Blocks.TryGetValue(name, out var block))
            {
                continue;
            }

            Tbl.BlockRecord? existing = null;
            if (cad.BlockRecords.TryGetValue(name, out var found))
            {
                var mapped = ModelMapper.MapBlock(found);
                if (SymbolBlockResolver.SameContent(mapped.Entities, block.Entities))
                {
                    reused.Add(mapped);
                    continue;
                }

                // 이 앱이 만든 정의(접두어 IDP_SYM_·IDP_USR_)만 교체한다. 그 밖의 이름은 사용자 블록일 수 있어 건드리지 않고 거절한다.
                if (!name.StartsWith(SymbolDefinition.BuiltinPrefix, StringComparison.Ordinal)
                    && !name.StartsWith(SymbolDefinition.UserPrefix, StringComparison.Ordinal))
                {
                    throw new ApplyException(ErrorCode.SaveFailed, "refusing to replace a block not created by this app");
                }

                existing = found;
            }

            ValidateLinetypes(cad, block.Entities);
            var blockCtx = new WriteContext(session.Originals, new HashSet<ulong>());
            var contents = block.Entities.Select(e => EntityWriter.Create(cad, e, blockCtx).Entity).ToList();
            result.Add((existing ?? new Tbl.BlockRecord(name), contents, existing is not null));
        }

        return result;
    }

    /// <summary>보류 엔티티의 선종류 이름이 도면 <c>LineTypes</c>에 모두 있는지 훑는다(문서를 건드리지 않음). 없으면 <see cref="ApplyException"/>.</summary>
    private static void ValidateLinetypes(ACadSharp.CadDocument cad, IEnumerable<Entity> entities)
    {
        foreach (var core in entities)
        {
            if (!cad.LineTypes.TryGetValue(core.Linetype, out _))
            {
                throw new ApplyException(ErrorCode.SaveFailed, "linetype not defined in drawing");
            }
        }
    }

    private static bool IsShape(Entity core) => core is LineEntity or CircleEntity or ArcEntity or PolylineEntity;

    /// <summary>
    /// 복사본의 원본 객체(<c>EditSession.CopySources</c>). 원본이 아직 저장 전이면 선·원·호·폴리선은 그 원본의 원본을 따라
    /// 파일에 있는(또는 저장에서 지운) 객체를 찾는다(architecture 5.19.2). 없으면 null.
    /// </summary>
    private static (Cad.Entity? Entity, bool Derived) FindCopySource(AcadSession session, DrawingDocument doc, Entity core) =>
        doc.Edit.CopySources.TryGetValue(core.Handle, out var original)
            ? FindSource(session, doc, original, follow: IsShape(core))
            : (null, false);

    /// <returns>찾은 객체와, 사슬이 <c>DerivedSources</c>를 거쳤는지.</returns>
    private static (Cad.Entity? Entity, bool Derived) FindSource(AcadSession session, DrawingDocument doc, Handle original, bool follow)
    {
        // 원본 사슬은 새 임시 ID가 앞선 ID를 가리키므로 끝이 있다.
        var derived = false;
        while (true)
        {
            var real = original.IsTemporary && session.StashedRemap.TryGetValue(original, out var stashed) ? stashed : original;
            if (!real.IsTemporary)
            {
                if (session.Document.TryGetCadObject<Cad.Entity>(real.Value, out var found)
                    && ReferenceEquals(found.Owner, session.Document.ModelSpace))
                {
                    return (found, derived);
                }

                if (session.Removed.TryGetValue(real.Value, out var removed))
                {
                    return (removed, derived);
                }
            }

            if (!follow)
            {
                return (null, derived);
            }

            if (!doc.Edit.CopySources.TryGetValue(original, out var next))
            {
                if (!doc.Edit.DerivedSources.TryGetValue(original, out next))
                {
                    return (null, derived);
                }

                derived = true;
            }

            original = next;
        }
    }

    private static void Record(AcadSession session, Dictionary<Handle, Handle> map, EntityWriter.Created item)
    {
        var real = new Handle(item.Entity.Handle);
        map[item.Core.Handle] = real;
        session.StashedRemap[item.Core.Handle] = real;
        if (item.InheritedOriginal is not null)
        {
            session.Originals[real.Value] = item.InheritedOriginal;
        }

        if (item.Core is InsertEntity ins && item.Entity is Cad.Insert insert)
        {
            var attrs = insert.Attributes.ToList();
            for (var i = 0; i < ins.Attributes.Count && i < attrs.Count; i++)
            {
                var h = new Handle(attrs[i].Handle);
                map[ins.Attributes[i].Shape.Handle] = h;
                session.StashedRemap[ins.Attributes[i].Shape.Handle] = h;
            }
        }
    }
}
