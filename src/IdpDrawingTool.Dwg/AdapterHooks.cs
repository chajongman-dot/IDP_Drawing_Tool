using ACadSharp;
using IdpDrawingTool.Core.Files;
using Cad = ACadSharp.Entities;

namespace IdpDrawingTool.Dwg;

/// <summary>문서에 객체를 넣는 유일한 지점. 시험에서 <c>Add</c> 예외를 주입하기 위한 접점이다(architecture 3.3).</summary>
internal interface IEntityAdder
{
    void Add(CadDocument document, Cad.Entity entity);
}

/// <summary>문서를 파일로 쓰는 지점. 시험에서 쓰기 실패·손상 쓰기를 흉내 내기 위한 접점이다(AC-79).</summary>
internal interface IDocumentWriter
{
    void Write(CadDocument document, string path);
}

internal sealed class DefaultEntityAdder : IEntityAdder
{
    public void Add(CadDocument document, Cad.Entity entity) => document.Entities.Add(entity);
}

internal sealed class DefaultDocumentWriter : IDocumentWriter
{
    public void Write(CadDocument document, string path)
    {
        using var writer = new ACadSharp.IO.DwgWriter(path, document);
        writer.Write();
    }
}

/// <summary>어댑터 조정값. 제품은 기본값을 쓰고 시험만 바꾼다.</summary>
internal sealed class AdapterOptions
{
    /// <summary>이 크기를 넘으면 <see cref="OpenOptions.SizeWarningAccepted"/> 없이는 열지 않는다(AC-34, 200MB).</summary>
    public long SizeWarningBytes { get; init; } = 200L * 1024 * 1024;

    public IEntityAdder Adder { get; init; } = new DefaultEntityAdder();

    public IDocumentWriter Writer { get; init; } = new DefaultDocumentWriter();

    /// <summary>문서 안 최대 핸들 계산. 기본은 <see cref="Reading.HandleScanner"/>. 시험에서 예외를 주입한다.</summary>
    public Func<CadDocument, ulong> MaxHandle { get; init; } = Reading.HandleScanner.MaxHandle;

    /// <summary>
    /// 파일을 읽은 직후, 변환·HANDSEED 점검 전에 불리는 시험 접점. 읽기를 늦춰 시간 제한·취소를 시험하거나,
    /// 읽은 문서의 HANDSEED 를 낮춰 비정상 파일을 흉내 낸다(ACadSharp 는 낮은 HANDSEED 를 파일에 쓰지 않는다).
    /// </summary>
    public Action<CadDocument>? AfterRead { get; init; }
}
