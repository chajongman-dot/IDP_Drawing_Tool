using IdpDrawingTool.Core.Editing;
using IdpDrawingTool.Core.Files;
using IdpDrawingTool.Core.Model;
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
        var pending = new HashSet<ulong>(doc.Edit.PendingSaveHandles.Where(h => !h.IsTemporary).Select(h => h.Value));
        var newBlocks = PrepareBlocks(cad, doc, session);
        var ctx = new WriteContext(session.Originals, pending, newBlocks.ToDictionary(b => b.Record.Name, b => b.Record, StringComparer.OrdinalIgnoreCase));
        var prepared = creates.Select(c => EntityWriter.Create(cad, c, ctx, FindCopySource(session, doc, c), doc.Edit.NewTexts.Contains(c.Handle))).ToList();

        // 2) 기존 객체 맞추기. 새 블록 정의(심볼, F-43)는 새 INSERT가 가리키므로 객체를 더하기 전에 문서에 넣는다.
        var createdBlocks = new List<BlockDefinition>();
        foreach (var (record, contents) in newBlocks)
        {
            cad.BlockRecords.Add(record);
            foreach (var shape in contents)
            {
                record.Entities.Add(shape);
            }

            createdBlocks.Add(ModelMapper.MapBlock(record));
        }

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
    /// 파일에 이미 있으면 건너뛰므로(같은 이름 재사용·이전 저장에서 만든 정의) 여러 번 반영해도 같다. 안의 객체는 레이어 "0"·색·선종류 BYBLOCK이다.
    /// </summary>
    private static List<(Tbl.BlockRecord Record, List<Cad.Entity> Contents)> PrepareBlocks(ACadSharp.CadDocument cad, DrawingDocument doc, AcadSession session)
    {
        var result = new List<(Tbl.BlockRecord, List<Cad.Entity>)>();
        foreach (var name in doc.Edit.PendingBlocks.Order(StringComparer.Ordinal))
        {
            if (!doc.Model.Blocks.TryGetValue(name, out var block) || cad.BlockRecords.Contains(name))
            {
                continue;
            }

            ValidateLinetypes(cad, block.Entities);
            var blockCtx = new WriteContext(session.Originals, new HashSet<ulong>());
            var contents = block.Entities.Select(e => EntityWriter.Create(cad, e, blockCtx).Entity).ToList();
            result.Add((new Tbl.BlockRecord(name), contents));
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

    /// <summary>복사본의 원본 객체(<c>EditSession.CopySources</c>). 원본이 아직 저장 전이거나 모형 공간에 없으면 null.</summary>
    private static Cad.Entity? FindCopySource(AcadSession session, DrawingDocument doc, Entity core)
    {
        if (!doc.Edit.CopySources.TryGetValue(core.Handle, out var original))
        {
            return null;
        }

        var real = original.IsTemporary && session.StashedRemap.TryGetValue(original, out var stashed) ? stashed : original;
        return !real.IsTemporary && session.Document.TryGetCadObject<Cad.Entity>(real.Value, out var found)
            && ReferenceEquals(found.Owner, session.Document.ModelSpace)
            ? found
            : null;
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
