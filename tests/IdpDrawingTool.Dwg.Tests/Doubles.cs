using ACadSharp;
using IdpDrawingTool.Dwg;

namespace IdpDrawingTool.Dwg.Tests;

/// <summary>쓰기 실패·손상 쓰기를 흉내 내는 시험용 쓰기 장치.</summary>
internal sealed class FailingWriter : IDocumentWriter
{
    public int FailTimes { get; set; }

    /// <summary>true 면 예외 대신 쓰레기 파일을 남긴다(재읽기 검증이 잡아야 한다).</summary>
    public bool WriteGarbage { get; set; }

    public int Calls { get; private set; }

    public void Write(CadDocument document, string path)
    {
        Calls++;
        if (FailTimes > 0)
        {
            FailTimes--;
            if (WriteGarbage)
            {
                File.WriteAllBytes(path, [.. System.Text.Encoding.ASCII.GetBytes("AC1032"), .. new byte[100]]);
                return;
            }

            File.WriteAllText(path, "partial");
            throw new IOException("disk full (simulated)");
        }

        new DefaultDocumentWriter().Write(document, path);
    }
}

internal sealed class ThrowingAdder : IEntityAdder
{
    public int Calls { get; private set; }

    public void Add(CadDocument document, ACadSharp.Entities.Entity entity)
    {
        Calls++;
        throw new ArgumentException("An item with the same key has already been added (simulated)");
    }
}
