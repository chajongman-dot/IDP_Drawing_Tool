using IdpDrawingTool.Core.Model;

namespace IdpDrawingTool.Core.Editing;

public interface IEditCommand
{
    string Name { get; }

    /// <summary>손댄(또는 손댈) 핸들. 실행 뒤에는 실제로 바뀐 핸들이다. <c>PendingSaveHandles</c>에 더해진다.</summary>
    IReadOnlyCollection<Handle> TouchedHandles { get; }

    /// <summary>실행. 거절이면 모델을 바꾸지 않아야 한다. Redo 때도 같은 메서드를 다시 부른다.</summary>
    EditResult Execute(DrawingModel model);

    void Undo(DrawingModel model);

    /// <summary>명령이 쥔 핸들(임시 ID)을 실제 핸들로 교체한다(architecture 3.3).</summary>
    void RemapHandles(IReadOnlyDictionary<Handle, Handle> map);
}
