// 샘플 DWG 생성기 (ACadSharp). 이 환경에서는 컴파일·실행을 확인하지 못했다. 맥에서 실행해 확인할 것.
// 사용법 (이 폴더에서):
//   dotnet new console --force
//   dotnet add package ACadSharp
//   (생성된 Program.cs 대신 이 파일을 사용)
//   dotnet run -- ../sample.dwg
using ACadSharp;
using ACadSharp.Entities;
using ACadSharp.IO;
using CSMath;

string output = args.Length > 0 ? args[0] : "../sample.dwg";
var doc = new CadDocument();

var rect = new LwPolyline { IsClosed = true };
rect.Vertices.Add(new LwPolyline.Vertex(new XY(0, 0)));
rect.Vertices.Add(new LwPolyline.Vertex(new XY(200, 0)));
rect.Vertices.Add(new LwPolyline.Vertex(new XY(200, 100)));
rect.Vertices.Add(new LwPolyline.Vertex(new XY(0, 100)));
doc.Entities.Add(rect);

doc.Entities.Add(new Circle { Center = new XYZ(100, 50, 0), Radius = 30 });
doc.Entities.Add(new Arc { Center = new XYZ(200, 100, 0), Radius = 25, StartAngle = Math.PI, EndAngle = Math.PI * 1.5 });
doc.Entities.Add(new Line { StartPoint = new XYZ(100, -10, 0), EndPoint = new XYZ(100, 110, 0) });
doc.Entities.Add(new Line { StartPoint = new XYZ(-10, 50, 0), EndPoint = new XYZ(210, 50, 0) });

using (var writer = new DwgWriter(output, doc))
{
    writer.Write();
}
Console.WriteLine($"written: {output}");
