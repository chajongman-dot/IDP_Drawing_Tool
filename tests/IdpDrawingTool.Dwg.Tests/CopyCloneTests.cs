using IdpDrawingTool.Core.Editing;
using IdpDrawingTool.Core.Files;
using IdpDrawingTool.Core.Geometry;
using IdpDrawingTool.Core.Model;
using Cad = ACadSharp.Entities;

namespace IdpDrawingTool.Dwg.Tests;

/// <summary>복사는 원본 객체를 <c>Clone</c>해 Core 모델에 없는 속성을 유지하고, 치수 사본의 새 *D 블록 이름을 Core 에 알린다(단위 3 보완).</summary>
public class CopyCloneTests
{
    private static readonly AcadDrawingFileService Service = new();

    [Fact]
    [Trait("AC", "AC-91")]
    public async Task AC91_Copy_ClonesOriginal_KeepsLinetypeScaleLineWeightAndThickness()
    {
        using var dir = new TempDir();
        var path = dir.File("clone.dwg");
        var cad = Fixtures.Basic();
        var line = cad.Entities.OfType<Cad.Line>().First();
        line.LineTypeScale = 2.5;
        line.LineWeight = ACadSharp.LineWeightType.W50;
        line.Thickness = 3;
        var circle = cad.Entities.OfType<Cad.Circle>().First(c => c is not Cad.Arc);
        circle.Thickness = 4;
        var lineHandle = line.Handle;
        var circleHandle = circle.Handle;
        Fixtures.Write(cad, path);

        var open = await TestSupport.OpenOk(Service, path);
        var copy = new CopyCommand(open.Document.Edit, [new Handle(lineHandle), new Handle(circleHandle)], new Vector2(11, 13));
        Assert.True(open.Document.Edit.Stack.Execute(copy).IsSuccess);
        var save = await Service.SaveAsync(open.Document, TestSupport.Overwrite(path, DwgVersion.AC1032), CancellationToken.None);

        Assert.IsType<SaveResult.Success>(save);
        var back = Fixtures.ReadBack(path);
        var lineCopy = (Cad.Line)back.Entities.Single(e => e.Handle == copy.Copies[0].Handle.Value);
        var circleCopy = (Cad.Circle)back.Entities.Single(e => e.Handle == copy.Copies[1].Handle.Value);
        Assert.Equal(2.5, lineCopy.LineTypeScale, 9);
        Assert.Equal(ACadSharp.LineWeightType.W50, lineCopy.LineWeight);
        Assert.Equal(3, lineCopy.Thickness, 9);
        Assert.Equal(4, circleCopy.Thickness, 9);
        Assert.Equal(line.StartPoint.X + 11, lineCopy.StartPoint.X, 9);
        Assert.Equal(line.StartPoint.Y + 13, lineCopy.StartPoint.Y, 9);
    }

    [Fact]
    [Trait("AC", "AC-91")]
    public async Task AC91_CopyOfUnsavedCopy_FallsBackToCreate_AndBothAreSaved()
    {
        using var dir = new TempDir();
        var path = dir.File("chain.dwg");
        Fixtures.Write(Fixtures.Basic(), path);
        var open = await TestSupport.OpenOk(Service, path);
        var edit = open.Document.Edit;
        var line = open.Document.Model.ModelSpace.OfType<LineEntity>().First();
        var first = new CopyCommand(edit, [line.Handle], new Vector2(1, 0));
        Assert.True(edit.Stack.Execute(first).IsSuccess);
        var second = new CopyCommand(edit, [first.Copies[0].Handle], new Vector2(0, 1));
        Assert.True(edit.Stack.Execute(second).IsSuccess);

        Assert.IsType<SaveResult.Success>(await Service.SaveAsync(open.Document, TestSupport.Overwrite(path, DwgVersion.AC1032), CancellationToken.None));

        var back = Fixtures.ReadBack(path);
        var c2 = (Cad.Line)back.Entities.Single(e => e.Handle == second.Copies[0].Handle.Value);
        Assert.Equal(line.Start.X + 1, c2.StartPoint.X, 9);
        Assert.Equal(line.Start.Y + 1, c2.StartPoint.Y, 9);
        Assert.Empty(edit.CopySources);
    }

    [Fact]
    [Trait("AC", "AC-91")]
    public async Task AC91_DimensionCopy_AfterSave_CoreLearnsNewStarDBlockName_OffsetResets()
    {
        using var dir = new TempDir();
        var path = dir.File("dimblock.dwg");
        Fixtures.Write(Fixtures.Basic(), path);
        var open = await TestSupport.OpenOk(Service, path);
        var model = open.Document.Model;
        var target = model.ModelSpace.OfType<DimensionEntity>().First();
        var copy = new CopyCommand(open.Document.Edit, [target.Handle], new Vector2(5, 5));
        Assert.True(open.Document.Edit.Stack.Execute(copy).IsSuccess);
        var before = (DimensionEntity)copy.Copies[0];
        Assert.Equal(target.BlockName, before.BlockName); // 저장 전: 원본 블록 + 오프셋으로 표시
        Assert.Equal(new Vector2(5, 5), before.BlockOffset);

        Assert.IsType<SaveResult.Success>(await Service.SaveAsync(open.Document, TestSupport.Overwrite(path, DwgVersion.AC1032), CancellationToken.None));

        var saved = (DimensionEntity)model.Find(copy.Copies[0].Handle)!;
        var back = Fixtures.ReadBack(path);
        var fileDim = back.Entities.OfType<Cad.Dimension>().Single(d => d.Handle == saved.Handle.Value);
        Assert.NotEqual(target.BlockName, saved.BlockName);
        Assert.Equal(fileDim.Block!.Name, saved.BlockName);
        Assert.Equal(Vector2.Zero, saved.BlockOffset);
        Assert.True(model.Blocks.TryGetValue(saved.BlockName, out var def));
        Assert.Equal(fileDim.Block.Entities.Count, def!.Entities.Count);
        // 저장 전 도형 위치(원본 블록 + 오프셋)와 저장 뒤 블록 도형 위치가 같다
        var reopened = (await TestSupport.OpenOk(Service, path)).Document.Model;
        Assert.Equal(model.Blocks[saved.BlockName].Entities.Count, reopened.Blocks[saved.BlockName].Entities.Count);
        Assert.Equal(target.BlockName, ((DimensionEntity)model.Find(target.Handle)!).BlockName);
    }

    [Fact]
    [Trait("AC", "AC-91")]
    public async Task AC91_CopyOfSavedDimensionCopy_UsesItsOwnBlock_EvenAfterOriginalDeleted()
    {
        using var dir = new TempDir();
        var path = dir.File("dimchain.dwg");
        Fixtures.Write(Fixtures.Basic(), path);
        var open = await TestSupport.OpenOk(Service, path);
        var edit = open.Document.Edit;
        var target = open.Document.Model.ModelSpace.OfType<DimensionEntity>().First();
        var first = new CopyCommand(edit, [target.Handle], new Vector2(5, 5));
        Assert.True(edit.Stack.Execute(first).IsSuccess);
        Assert.IsType<SaveResult.Success>(await Service.SaveAsync(open.Document, TestSupport.Overwrite(path, DwgVersion.AC1032), CancellationToken.None));
        Assert.True(edit.Stack.Execute(new DeleteCommand([target.Handle])).IsSuccess);
        var second = new CopyCommand(edit, [first.Copies[0].Handle], new Vector2(0, 20));
        Assert.True(edit.Stack.Execute(second).IsSuccess);

        Assert.IsType<SaveResult.Success>(await Service.SaveAsync(open.Document, TestSupport.Overwrite(path, DwgVersion.AC1032), CancellationToken.None));

        var back = Fixtures.ReadBack(path);
        var dims = back.Entities.OfType<Cad.Dimension>().ToList();
        Assert.DoesNotContain(dims, d => d.Handle == target.Handle.Value);
        var c2 = dims.Single(d => d.Handle == second.Copies[0].Handle.Value);
        var c1 = dims.Single(d => d.Handle == first.Copies[0].Handle.Value);
        Assert.NotEqual(c1.Block!.Name, c2.Block!.Name);
        Assert.Equal(c1.DefinitionPoint.Y + 20, c2.DefinitionPoint.Y, 9);
    }
}
