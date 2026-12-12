using IdpDrawingTool.Core.Files;

namespace IdpDrawingTool.Dwg.Writing;

/// <summary>변경을 문서에 반영할 수 없을 때(문서는 아직 오염되지 않음). <see cref="Code"/>로 그대로 돌려준다.</summary>
internal sealed class ApplyException : Exception
{
    public ApplyException(ErrorCode code, string message)
        : base(message)
    {
        Code = code;
    }

    public ErrorCode Code { get; }
}

/// <summary><c>Add</c>가 예외를 던져 문서가 오염됨(architecture 3.3).</summary>
internal sealed class SessionCorruptedException : Exception
{
    public SessionCorruptedException(Exception inner)
        : base("document corrupted by a failed Add", inner)
    {
    }
}
