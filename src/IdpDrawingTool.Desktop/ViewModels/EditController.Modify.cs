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

    public bool IsModifyTool => Tool is EditTool.Mirror;

    /// <summary>새 작업을 시작하기 전의 단계인가(작업 도면 저장 가능 조건).</summary>
    public bool IsModifyIdle => IsModifyTool && Stage == EditStage.SelectObjects && _d.Session.Selection.Count == 0;

    /// <summary>이 단계의 점에 객체 스냅·직교를 적용하는가. 객체를 고르거나 값을 답하는 단계는 받은 점 그대로다.</summary>
    public bool UsesSnap => Stage is not EditStage.MirrorErase;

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

    private bool SubmitModifyPoint(Point2 p)
    {
        switch (Stage)
        {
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
        Stage = EditStage.SelectObjects;
        NotifyChanged();
    }
}
