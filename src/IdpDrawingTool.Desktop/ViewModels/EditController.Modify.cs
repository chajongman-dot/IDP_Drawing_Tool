using IdpDrawingTool.Core.Editing;
using IdpDrawingTool.Core.Geometry;
using IdpDrawingTool.Core.Model;
using IdpDrawingTool.Desktop.Services;

namespace IdpDrawingTool.Desktop.ViewModels;

/// <summary>
/// 다듬기 도구(F-55~F-58, ui-guide S-4 "다듬기", architecture 5.19.5). 적용 한 번 = 명령 한 번이며 도구는 유지한다.
/// 미리보기는 적용과 같은 Core 기하 함수의 결과이고 모델을 바꾸지 않는다.
/// </summary>
public sealed partial class EditController
{
    private Point2? _mirrorB;
    private Handle? _offsetTarget;

    public bool IsModifyTool => Tool is EditTool.Mirror or EditTool.Offset or EditTool.Trim or EditTool.Extend;

    /// <summary>새 작업을 시작하기 전의 단계인가(작업 도면 저장 가능 조건).</summary>
    public bool IsModifyIdle => IsModifyTool && (Stage is EditStage.OffsetDistance or EditStage.OffsetPick or EditStage.TrimPick or EditStage.ExtendPick
        || (Stage == EditStage.SelectObjects && _d.Session.Selection.Count == 0));

    /// <summary>이 단계의 점에 객체 스냅·직교를 적용하는가. 객체를 고르거나 값을 답하는 단계는 받은 점 그대로다.</summary>
    public bool UsesSnap => Stage is not (EditStage.MirrorErase or EditStage.OffsetDistance or EditStage.OffsetPick or EditStage.OffsetSide or EditStage.TrimPick or EditStage.ExtendPick);

    /// <summary>"원본을 지울까요?" 확인 패널 표시 조건.</summary>
    public bool IsMirrorErase => Stage == EditStage.MirrorErase;

    public IReadOnlyList<Handle> MirrorTargets => Tool == EditTool.Mirror ? _targets : [];

    /// <summary>대칭선(미리보기). 둘째 점 단계는 커서까지, 확인 단계는 정한 두 점.</summary>
    public (Point2 A, Point2 B)? MirrorAxis
    {
        get
        {
            var b = Stage switch
            {
                EditStage.MirrorSecond => Cursor,
                EditStage.MirrorErase => _mirrorB,
                _ => null,
            };
            return b is { } end && _base is { } a && Distance(a, end) > DirectionTolerance ? (a, end) : null;
        }
    }

    private void PrepareMirror()
    {
        var targets = new List<Handle>();
        var locked = 0;
        var skipped = 0;
        foreach (var handle in _d.Session.Selection.Handles.OrderBy(h => h.Value))
        {
            if (_d.Model.Find(handle) is not { } e)
            {
                continue;
            }

            if (_d.Model.IsLayerLocked(e.Layer))
            {
                locked++;
            }
            else if (!MirrorGeometry.Supports(e))
            {
                skipped++;
            }
            else
            {
                targets.Add(handle);
            }
        }

        var notes = new List<string>();
        if (locked > 0)
        {
            notes.Add(Strings.Format("status.mirrorLocked", ("n", locked)));
        }

        if (skipped > 0)
        {
            notes.Add(Strings.Format("status.mirrorSkipped", ("n", skipped)));
        }

        WarningText = notes.Count > 0 ? string.Join(" ", notes) : null;
        if (targets.Count == 0)
        {
            _d.Session.Selection.Clear();
            Stage = EditStage.SelectObjects;
            ErrorText = Strings.Get("err.mirror.none");
        }
        else
        {
            _targets = targets;
            ErrorText = null;
            Stage = EditStage.MirrorFirst;
        }

        NotifyChanged();
    }

    public bool IsOffsetTool => Tool == EditTool.Offset;

    public bool IsOffsetByDistance
    {
        get => _d.DrawModes.Offset == OffsetMode.Distance;
        set => CheckOffsetMode(value, OffsetMode.Distance);
    }

    public bool IsOffsetThroughPoint
    {
        get => _d.DrawModes.Offset == OffsetMode.ThroughPoint;
        set => CheckOffsetMode(value, OffsetMode.ThroughPoint);
    }

    private void CheckOffsetMode(bool value, OffsetMode mode)
    {
        if (value && _d.DrawModes.Offset != mode)
        {
            SetOffsetMode(mode);
        }
    }

    /// <summary>방식을 기억하고, 진행 중이면 고른 객체·입력·오류를 버리고 첫 단계로 간다.</summary>
    public void SetOffsetMode(OffsetMode mode)
    {
        _d.DrawModes.Offset = mode;
        if (Tool != EditTool.Offset || BlockedWhileSaving())
        {
            return;
        }

        _offsetTarget = null;
        InputText = string.Empty;
        ErrorText = null;
        Stage = FirstOffsetStage(distanceKnown: false);
        NotifyChanged();
    }

    /// <summary>간격띄우기 중 F: 거리 ↔ 통과점.</summary>
    public void CycleOffsetMode() =>
        SetOffsetMode(_d.DrawModes.Offset == OffsetMode.Distance ? OffsetMode.ThroughPoint : OffsetMode.Distance);

    private EditStage FirstOffsetStage(bool distanceKnown) =>
        _d.DrawModes.Offset == OffsetMode.ThroughPoint || distanceKnown ? EditStage.OffsetPick : EditStage.OffsetDistance;

    /// <summary>간격띄우기에서 고른 대상(선택 강조로 보인다).</summary>
    public Handle? HighlightHandle => _offsetTarget;

    /// <summary>적용 미리보기: 적용과 같은 기하 함수의 결과(모델은 바꾸지 않는다). 없으면 null.</summary>
    public ModifyPreview? Preview
    {
        get
        {
            if (Cursor is not { } c)
            {
                return null;
            }

            if (Stage is EditStage.OffsetSide or EditStage.OffsetThrough && _offsetTarget is { } h && _d.Model.Find(h) is { } e)
            {
                var result = Offset(e, c);
                return result is null ? null : new ModifyPreview(PreviewKind.Offset, CurveParts.Of(result), null);
            }

            if (Stage is EditStage.TrimPick or EditStage.ExtendPick && _d.PickObject(c, out _) is { } picked && _d.Model.Find(picked) is { } target
                && PlanModify(target, c).Plan is { } plan)
            {
                return new ModifyPreview(IsTrimming ? PreviewKind.Removed : PreviewKind.Extended, plan.Preview, plan.Mark);
            }

            return null;
        }
    }

    /// <summary>지금 클릭이 자르기인가. Shift를 누른 동안은 자르기↔연장이 바뀐다(AC-482).</summary>
    public bool IsTrimming => (Tool == EditTool.Trim) != _d.ShiftHeld;

    /// <summary>Shift 상태가 바뀌면 안내 문구를 다시 읽게 한다.</summary>
    internal void ShiftChanged()
    {
        if (Stage is EditStage.TrimPick or EditStage.ExtendPick)
        {
            ErrorText = null;
            NotifyChanged();
        }
    }

    private ModifyOutcome PlanModify(Entity target, Point2 pick)
    {
        if (IsTrimming)
        {
            return TrimGeometry.SearchArea(target) is { } area
                ? TrimGeometry.Trim(target, pick, _d.Boundaries(area, target.Handle))
                : ModifyFailure.Unsupported;
        }

        // 지원하지 않는 대상은 범위가 없고, 이유는 연장 함수가 정한다.
        var drawing = _d.DrawingBounds ?? default;
        var search = ExtendGeometry.SearchArea(target, pick, drawing);
        return ExtendGeometry.Extend(target, pick, search is { } box ? _d.Boundaries(box, target.Handle) : [], drawing);
    }

    /// <summary>자르기·연장 클릭 한 번: 대상을 고르고 계획을 세워 명령 하나로 적용한다. 도구는 유지한다(AC-484).</summary>
    private bool ApplyPick(Point2 p)
    {
        ErrorText = null;
        if (_d.PickObject(p, out var locked) is not { } handle)
        {
            return locked ? Fail("err.modify.locked") : false;
        }

        var trimming = IsTrimming;
        var target = _d.Model.Find(handle)!;
        var outcome = PlanModify(target, p);
        if (outcome.Plan is not { } plan)
        {
            return Fail((trimming, outcome.Failure) switch
            {
                (true, ModifyFailure.NoBoundary) => "err.trim.noBoundary",
                (true, _) => "err.trim.unsupported",
                (false, ModifyFailure.NoBoundary) => "err.extend.noBoundary",
                (false, ModifyFailure.Closed) => "err.extend.closed",
                _ => "err.extend.unsupported",
            });
        }

        // 새 조각은 원본을 복제하고(Clone), 원을 대신하는 호는 새로 만들어 물려받는다(Inherit).
        var kind = plan.Removed is null ? DeriveKind.Clone : DeriveKind.Inherit;
        var command = new ModifyEntitiesCommand(
            _d.Session,
            trimming ? "Trim" : "Extend",
            replace: plan.Kept is { } kept ? [kept] : null,
            add: plan.Added.Select(a => new DerivedEntity(a, handle, kind)),
            remove: plan.Removed is { } removed ? [removed] : null);
        if (!_d.Session.Stack.Execute(command).IsSuccess)
        {
            return Fail("prompt.error.editFailed");
        }

        if (plan.Removed is { } gone)
        {
            _d.Session.Selection.Remove(gone);
        }

        RearmModify();
        _d.RequestStatus(LocalizedText.Of(trimming ? "status.trimDone" : "status.extendDone"));
        return true;
    }

    private Entity? Offset(Entity source, Point2 p) =>
        Stage == EditStage.OffsetThrough
            ? OffsetGeometry.ThroughPoint(source, p)
            : OffsetGeometry.ByDistance(source, _d.DrawModes.OffsetDistance!.Value, p);

    private bool PickOffsetTarget(Point2 p)
    {
        if (_d.PickObject(p, out var locked) is not { } handle)
        {
            if (locked)
            {
                _d.RequestStatus(LocalizedText.Of("status.lockedPick"));
            }

            return false;
        }

        if (!OffsetGeometry.Supports(_d.Model.Find(handle)!))
        {
            return Fail("err.offset.unsupported");
        }

        _offsetTarget = handle;
        Stage = _d.DrawModes.Offset == OffsetMode.ThroughPoint ? EditStage.OffsetThrough : EditStage.OffsetSide;
        NotifyChanged();
        return true;
    }

    private bool ApplyOffset(Point2 p)
    {
        if (_offsetTarget is not { } handle || _d.Model.Find(handle) is not { } source)
        {
            RearmModify();
            return false;
        }

        if (OffsetGeometry.DistanceToSource(source, p) <= DirectionTolerance)
        {
            return Fail("err.offset.onSource");
        }

        if (Offset(source, p) is not { } result)
        {
            return Fail("err.offset.impossible");
        }

        var command = new ModifyEntitiesCommand(_d.Session, "Offset", add: [new DerivedEntity(result, handle, DeriveKind.Inherit)]);
        if (!_d.Session.Stack.Execute(command).IsSuccess)
        {
            return Fail("prompt.error.editFailed");
        }

        _lastInput = p;
        RearmModify();
        _d.RequestStatus(LocalizedText.Of("status.offsetDone"));
        return true;
    }

    private bool SubmitModifyPoint(Point2 p)
    {
        switch (Stage)
        {
            case EditStage.TrimPick:
            case EditStage.ExtendPick:
                return ApplyPick(p);
            case EditStage.OffsetPick:
                return PickOffsetTarget(p);
            case EditStage.OffsetSide:
            case EditStage.OffsetThrough:
                return ApplyOffset(p);
            case EditStage.MirrorFirst:
                _base = p;
                _lastInput = p;
                Stage = EditStage.MirrorSecond;
                break;
            case EditStage.MirrorSecond:
                if (Distance(p, _base!.Value) <= DirectionTolerance)
                {
                    return Fail("err.mirror.samePoint");
                }

                _mirrorB = p;
                _lastInput = p;
                Stage = EditStage.MirrorErase;
                break;
            default:
                return false; // 확인 단계의 클릭은 무시한다.
        }

        NotifyChanged();
        return true;
    }

    /// <summary>좌표가 아닌 입력을 받는 단계의 확정. 좌표로 해석해야 하면 null.</summary>
    private bool? SubmitModifyText(string? text)
    {
        var word = (text ?? string.Empty).Trim();
        if (Stage == EditStage.OffsetDistance)
        {
            return SubmitOffsetDistance(word);
        }

        if (Stage == EditStage.OffsetPick && word.Length == 0)
        {
            Cancel();
            return true;
        }

        if (Stage != EditStage.MirrorErase)
        {
            return null;
        }

        InputText = string.Empty;
        if (word.Length == 0 || word.Equals("n", StringComparison.OrdinalIgnoreCase))
        {
            return AnswerMirror(erase: false);
        }

        return word.Equals("y", StringComparison.OrdinalIgnoreCase) ? AnswerMirror(erase: true) : Fail("err.mirror.answer");
    }

    private bool SubmitOffsetDistance(string word)
    {
        if (word.Length > 0)
        {
            if (TryParseNumber(word) is not { } value)
            {
                return Fail("err.offset.number");
            }

            if (value <= 0)
            {
                return Fail("err.offset.distance");
            }

            if (value > OffsetGeometry.MaxDistance)
            {
                return Fail("err.offset.tooLarge");
            }

            _d.DrawModes.OffsetDistance = value;
        }
        else if (_d.DrawModes.OffsetDistance is null)
        {
            Cancel();
            return true;
        }

        InputText = string.Empty;
        ErrorText = null;
        Stage = EditStage.OffsetPick;
        NotifyChanged();
        return true;
    }

    /// <summary>"원본을 지울까요?"의 답. 아니오 = 사본 추가, 예 = 원본 객체를 대칭 위치로 바꾼다(핸들 유지, AC-490).</summary>
    public bool AnswerMirror(bool erase)
    {
        if (Stage != EditStage.MirrorErase || BlockedWhileSaving())
        {
            return false;
        }

        var (a, b) = (_base!.Value, _mirrorB!.Value);
        var mirrored = new List<Entity>(_targets.Count);
        var added = new List<DerivedEntity>(_targets.Count);
        foreach (var handle in _targets)
        {
            if (_d.Model.Find(handle) is { } e && MirrorGeometry.Mirror(e, a, b, _d.TextMetrics) is { } m)
            {
                mirrored.Add(m);
                added.Add(new DerivedEntity(m, handle, DeriveKind.Clone));
            }
        }

        var command = erase
            ? new ModifyEntitiesCommand(_d.Session, "Mirror", replace: mirrored)
            : new ModifyEntitiesCommand(_d.Session, "Mirror", add: added);
        var result = _d.Session.Stack.Execute(command);
        if (!result.IsSuccess)
        {
            return Fail("prompt.error.editFailed");
        }

        _d.Session.Selection.Clear();
        Rearm();
        _d.RequestStatus(LocalizedText.Of(erase ? "status.mirroredErase" : "status.mirrored", ("n", mirrored.Count)));
        return true;
    }

    /// <summary>적용 뒤·실행 취소 뒤: 같은 도구의 첫 단계로 간다.</summary>
    private void RearmModify()
    {
        var tool = Tool;
        Reset();
        Tool = tool;
        Stage = tool switch
        {
            EditTool.Offset => FirstOffsetStage(distanceKnown: _d.DrawModes.OffsetDistance is not null),
            EditTool.Trim => EditStage.TrimPick,
            EditTool.Extend => EditStage.ExtendPick,
            _ => EditStage.SelectObjects,
        };
        NotifyChanged();
    }
}

/// <summary>다듬기 미리보기의 모양 구분(AC-483).</summary>
public enum PreviewKind
{
    Offset,
    Removed,
    Extended,
}

/// <summary>미리보기로 그릴 곡선. <paramref name="Mark"/>는 늘어난 새 끝 표시 위치.</summary>
public sealed record ModifyPreview(PreviewKind Kind, IReadOnlyList<Curve2> Curves, Point2? Mark);
