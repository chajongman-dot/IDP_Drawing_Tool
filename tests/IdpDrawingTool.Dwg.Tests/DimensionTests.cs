using System.Diagnostics.CodeAnalysis;
using ACadSharp;
using IdpDrawingTool.Core.Editing;
using IdpDrawingTool.Core.Files;
using IdpDrawingTool.Core.Geometry;
using IdpDrawingTool.Core.Model;
using Cad = ACadSharp.Entities;

namespace IdpDrawingTool.Dwg.Tests;

/// <summary>치수 이동·복사 규칙(architecture 5.4, SP-1 5단계·SP-6 입력): 이동 뒤 UpdateBlock, 복사는 Clone → Block=null → 이동 → Add → UpdateBlock.</summary>
public class DimensionTests
{
    private static readonly AcadDrawingFileService Service = new();

    private static (double X, double Y) BlockMin(Cad.Dimension d)
    {
        var boxes = d.Block!.Entities.Select(e => e.GetBoundingBox()).ToList();
        return (boxes.Min(b => b.Min.X), boxes.Min(b => b.Min.Y));
    }

    [return: NotNull]
    private static List<Cad.Dimension> Dims(CadDocument d) => [.. d.Entities.OfType<Cad.Dimension>()];

    [Fact]
    [Trait("AC", "AC-90")]
    public async Task AC90_moving_a_dimension_moves_its_star_D_block_geometry_too()
    {
        using var dir = new TempDir();
        var path = dir.File("dim.dwg");
        Fixtures.Write(Fixtures.Basic(), path);
        var original = Dims(Fixtures.ReadBack(path));
        var open = await TestSupport.OpenOk(Service, path);
        var target = open.Document.Model.ModelSpace.OfType<DimensionEntity>().First();
        Assert.True(open.Document.Edit.Stack.Execute(new MoveCommand([target.Handle], new Vector2(10, 20))).IsSuccess);

        var save = await Service.SaveAsync(open.Document, TestSupport.Overwrite(path, DwgVersion.AC1032), CancellationToken.None);

        Assert.IsType<SaveResult.Success>(save);
        var after = Dims(Fixtures.ReadBack(path));
        Assert.Equal(original.Count, after.Count);
        var (ox, oy) = BlockMin(original[0]);
        var (nx, ny) = BlockMin(after[0]);
        Assert.Equal(ox + 10, nx, 9);
        Assert.Equal(oy + 20, ny, 9);
        Assert.Equal(original[0].DefinitionPoint.X + 10, after[0].DefinitionPoint.X, 9);
        // 다른 치수는 그대로
        for (var i = 1; i < original.Count; i++)
        {
            Assert.Equal(BlockMin(original[i]), BlockMin(after[i]));
        }
    }

    [Fact]
    [Trait("AC", "AC-91")]
    public async Task AC91_copying_a_dimension_creates_a_new_block_and_leaves_the_original_block_alone()
    {
        using var dir = new TempDir();
        var path = dir.File("dim.dwg");
        Fixtures.Write(Fixtures.Basic(), path);
        var original = Dims(Fixtures.ReadBack(path));
        var open = await TestSupport.OpenOk(Service, path);
        var target = open.Document.Model.ModelSpace.OfType<DimensionEntity>().Skip(1).First();
        var copy = new CopyCommand(open.Document.Edit, [target.Handle], new Vector2(5, 5));
        Assert.True(open.Document.Edit.Stack.Execute(copy).IsSuccess);

        var save = await Service.SaveAsync(open.Document, TestSupport.Overwrite(path, DwgVersion.AC1032), CancellationToken.None);

        Assert.IsType<SaveResult.Success>(save);
        var after = Dims(Fixtures.ReadBack(path));
        Assert.Equal(original.Count + 1, after.Count);
        var src = after.Single(d => d.Handle == target.Handle.Value);
        var clone = after.Single(d => d.Handle == copy.Copies[0].Handle.Value);
        Assert.NotEqual(src.Block!.Name, clone.Block!.Name);
        Assert.Equal(BlockMin(original[1]), BlockMin(src));
        var (cx, cy) = BlockMin(clone);
        Assert.Equal(BlockMin(original[1]).X + 5, cx, 9);
        Assert.Equal(BlockMin(original[1]).Y + 5, cy, 9);
        Assert.Equal(original[1].DefinitionPoint.X + 5, clone.DefinitionPoint.X, 9);
        Assert.Equal(original.Count + 1, after.Select(d => d.Block!.Name).Distinct().Count());
    }

    [Fact]
    [Trait("AC", "AC-91")]
    public async Task AC91_copying_the_same_dimension_twice_gives_independent_blocks()
    {
        using var dir = new TempDir();
        var path = dir.File("dim.dwg");
        Fixtures.Write(Fixtures.Basic(), path);
        var open = await TestSupport.OpenOk(Service, path);
        var target = open.Document.Model.ModelSpace.OfType<DimensionEntity>().First();
        Assert.True(open.Document.Edit.Stack.Execute(new CopyCommand(open.Document.Edit, [target.Handle], new Vector2(5, 5))).IsSuccess);
        Assert.IsType<SaveResult.Success>(await Service.SaveAsync(open.Document, TestSupport.Overwrite(path, DwgVersion.AC1032), CancellationToken.None));
        Assert.True(open.Document.Edit.Stack.Execute(new CopyCommand(open.Document.Edit, [target.Handle], new Vector2(-9, 2))).IsSuccess);

        Assert.IsType<SaveResult.Success>(await Service.SaveAsync(open.Document, TestSupport.Overwrite(path, DwgVersion.AC1032), CancellationToken.None));

        var dims = Dims(Fixtures.ReadBack(path));
        Assert.Equal(5, dims.Count);
        Assert.Equal(5, dims.Select(d => d.Block!.Name).Distinct().Count());
    }
}
