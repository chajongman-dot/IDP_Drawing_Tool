// 가상 대용량 DWG 생성기(성능 시험용, 가상 데이터만). 사용: dotnet run -c Release -- <출력.dwg> <객체수> <폴리선당정점수>
// 예: 5만 객체 약 20MB = 50000 76 / 48만 객체 약 20MB는 단순 객체(선·원·호·문자)로 정점 수가 다름
using ACadSharp;
using ACadSharp.Entities;
using ACadSharp.IO;
using ACadSharp.Tables;
using CSMath;

var output = args[0]; var count = int.Parse(args[1]); var verts = int.Parse(args[2]);
var doc = new CadDocument();
string[] names = { "WALL", "DIM", "TEXT", "AXIS", "EQUIP", "PIPE", "NOTE", "FRAME" };
var layers = new List<Layer>();
for (var i = 0; i < names.Length; i++) { var l = new Layer(names[i]) { Color = new ACadSharp.Color((short)(i + 1)) }; doc.Layers.Add(l); layers.Add(l); }
var rnd = new Random(12345);
const int cols = 250;
for (var i = 0; i < count; i++)
{
    var x = (i % cols) * 120.0; var y = (i / cols) * 120.0;
    Entity e;
    switch (i % 5)
    {
        case 0: e = new Line { StartPoint = new XYZ(x, y, 0), EndPoint = new XYZ(x + 100 * rnd.NextDouble(), y + 100 * rnd.NextDouble(), 0) }; break;
        case 1: e = new Circle { Center = new XYZ(x + 30, y + 30, 0), Radius = 5 + 20 * rnd.NextDouble() }; break;
        case 2:
        case 3:
            var p = new LwPolyline();
            for (var k = 0; k < verts; k++) p.Vertices.Add(new LwPolyline.Vertex(new XY(x + k * (100.0 / verts) + rnd.NextDouble(), y + 100 * rnd.NextDouble())));
            e = p; break;
        default: e = new TextEntity { Value = $"부재 {i:D6} / Item {i:D6}", InsertPoint = new XYZ(x, y + 5, 0), Height = 2.5 }; break;
    }
    e.Layer = layers[i % layers.Count];
    doc.Entities.Add(e);
}
using (var w = new DwgWriter(output, doc)) { w.Write(); }
Console.WriteLine($"{count} entities, {verts} verts -> {new FileInfo(output).Length / 1024.0 / 1024.0:F1} MB");
