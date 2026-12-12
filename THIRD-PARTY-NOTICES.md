# 제3자 소프트웨어 고지 (THIRD-PARTY-NOTICES)

이 앱(도면 도구, IdpDrawingTool)은 아래 오픈소스 구성요소를 사용한다. 각 구성요소의 저작권 표기와 라이선스는 해당 NuGet 패키지의 nuspec(`~/.nuget/packages/<패키지>/<버전>/`)에서 2026-12-13에 확인한 값이다. 패키지 버전의 원본은 `Directory.Packages.props`이고 실제로 복원된 버전은 각 프로젝트의 `packages.lock.json`이다. 의존성을 바꾸면 이 파일도 함께 고친다.

이 파일은 배포 zip의 앱 폴더에 함께 들어간다(`scripts/publish.*`가 복사). 앱의 도움말 > 정보 화면은 이 파일을 가리킨다.

`확인 필요`로 적은 칸은 패키지에서 값을 찾지 못한 것이다. 추측해서 채우지 않았다.

## 1. 앱이 배포물에 포함하는 구성요소 (직접 참조)
| 패키지 | 버전 | 라이선스 | 저작권 표기 (nuspec 기준) | 용도 |
|---|---|---|---|---|
| ACadSharp | 3.8.67 | MIT | Copyright (c) 2026 Albert Domenech | DWG 읽기·쓰기 (`IdpDrawingTool.Dwg`) |
| Avalonia | 11.3.23 | MIT | Copyright 2013-2026 (c) The AvaloniaUI Project | UI 프레임워크 |
| Avalonia.Desktop | 11.3.23 | MIT | Copyright 2013-2026 (c) The AvaloniaUI Project | 데스크톱 호스트 |
| Avalonia.Themes.Fluent | 11.3.23 | MIT | Copyright 2013-2026 (c) The AvaloniaUI Project | 기본 테마 |
| Avalonia.Skia | 11.3.23 | MIT | Copyright 2013-2026 (c) The AvaloniaUI Project | Skia 렌더링 |
| SkiaSharp | 2.88.9 | MIT | (c) Microsoft Corporation. All rights reserved. | 캔버스 그리기 (`ICustomDrawOperation`) |
| CommunityToolkit.Mvvm | 8.4.2 | MIT | (c) .NET Foundation and Contributors. All rights reserved. | MVVM |
| Microsoft.Extensions.DependencyInjection | 10.0.16 | MIT | (c) Microsoft Corporation. All rights reserved. | 의존성 주입 |
| Serilog | 4.4.2 | Apache-2.0 | Copyright (c) Serilog Contributors | 로깅 |
| Serilog.Sinks.File | 8.0.0 | Apache-2.0 | nuspec에 저작권 표기 없음 (작성자: Serilog Contributors). 확인 필요 | 로그 파일 출력 |
| Serilog.Formatting.Compact | 3.1.0 | Apache-2.0 | nuspec에 저작권 표기 없음 (작성자: Serilog Contributors). 확인 필요 | JSON 로그 형식 |

`Avalonia.Diagnostics` 11.3.23(MIT, Copyright 2013-2026 (c) The AvaloniaUI Project)은 Debug 빌드에서만 쓰는 개발 도구이고, Release 배포물에는 들어가지 않는다(`IdpDrawingTool.Desktop.csproj`의 `IncludeAssets`).

## 2. 전이 의존 구성요소 (win-x64 배포물에 들어갈 수 있는 것)
Windows 배포(`dotnet publish -r win-x64 --self-contained`)에는 아래의 Windows용 네이티브 라이브러리가 포함될 수 있다. Linux·macOS·WebAssembly용 네이티브 패키지는 같은 잠금 파일에 있으나 Windows 배포물에는 쓰이지 않는다.
| 패키지 | 버전 | 라이선스 | 저작권 표기 (nuspec 기준) |
|---|---|---|---|
| Avalonia.Win32 | 11.3.23 | MIT | Copyright 2013-2026 (c) The AvaloniaUI Project |
| Avalonia.Controls.ColorPicker | 11.3.23 | MIT | Copyright 2013-2026 (c) The AvaloniaUI Project |
| Avalonia.Remote.Protocol | 11.3.23 | MIT | Copyright 2013-2026 (c) The AvaloniaUI Project |
| Avalonia.Themes.Simple | 11.3.23 | MIT | Copyright 2013-2026 (c) The AvaloniaUI Project |
| Avalonia.BuildServices | 11.3.2 | MIT | Copyright 2023-2025 (c) The AvaloniaUI Project |
| Avalonia.Angle.Windows.Natives | 2.1.25547.20250602 | 패키지 안 `LICENSE` 파일 (BSD 3-Clause 형식 문구, 아래 3절) | Copyright 2013-2025 (c) The AvaloniaUI Project (nuspec). ANGLE 자체: Copyright 2018 The ANGLE Project Authors |
| MicroCom.Runtime | 0.11.0 | MIT | Copyright 2021 (c) Nikita Tsukanov |
| SkiaSharp.NativeAssets.Win32 | 2.88.9 | MIT | (c) Microsoft Corporation. All rights reserved. |
| HarfBuzzSharp | 8.3.1.1 | MIT | (c) Microsoft Corporation. All rights reserved. |
| HarfBuzzSharp.NativeAssets.Win32 | 8.3.1.1 | MIT | (c) Microsoft Corporation. All rights reserved. |
| Microsoft.Extensions.DependencyInjection.Abstractions | 10.0.16 | MIT | (c) Microsoft Corporation. All rights reserved. |

Mac·Linux 개발 환경에서만 복원되는 패키지(배포물 제외): Avalonia.Native, Avalonia.FreeDesktop, Avalonia.X11, Tmds.DBus.Protocol 0.21.3(MIT, Tom Deseyn), SkiaSharp.NativeAssets.Linux·macOS·WebAssembly, HarfBuzzSharp.NativeAssets.Linux·macOS·WebAssembly(모두 MIT).

### 2.1 SkiaSharp·HarfBuzzSharp 네이티브 라이브러리가 포함하는 제3자 소프트웨어
SkiaSharp 2.88.9 패키지의 `THIRD-PARTY-NOTICES.txt`는 SkiaSharp·HarfBuzzSharp이 다음 프로젝트의 소스를 포함한다고 밝힌다: ANGLE, HarfBuzz, skia, etc1, gif, libpng, DNG SDK, expat, freetype, ICU, imgui, jsoncpp, libjpeg-turbo, libwebp, libmicrohttpd, piex, sdl, sfntly. 각 프로젝트의 저작권 표기와 라이선스 전문은 그 파일에 있다. 배포 시 이 파일의 전문 포함 여부(배포물에 `libSkiaSharp.dll`이 들어가므로 포함이 안전함)는 사람이 결정한다: **확인 필요** (제안: `scripts/publish.*`가 NuGet 캐시의 해당 파일을 앱 폴더의 `licenses/`로 복사).

## 3. 라이선스 문구
### MIT License (위 표의 MIT 항목 공통)
각 구성요소의 저작권 표기는 위 표를 따른다.

```
Permission is hereby granted, free of charge, to any person obtaining a copy
of this software and associated documentation files (the "Software"), to deal
in the Software without restriction, including without limitation the rights
to use, copy, modify, merge, publish, distribute, sublicense, and/or sell
copies of the Software, and to permit persons to whom the Software is
furnished to do so, subject to the following conditions:

The above copyright notice and this permission notice shall be included in all
copies or substantial portions of the Software.

THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR
IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY,
FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT. IN NO EVENT SHALL THE
AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER
LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM,
OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN THE
SOFTWARE.
```

### Apache License 2.0 (Serilog 계열)
Licensed under the Apache License, Version 2.0. 라이선스 전문: https://www.apache.org/licenses/LICENSE-2.0 (패키지 nuspec이 가리키는 `https://licenses.nuget.org/Apache-2.0`). 배포물에 전문을 포함할지는 사람이 결정한다: **확인 필요**.

### ANGLE (Avalonia.Angle.Windows.Natives의 LICENSE)
패키지의 `LICENSE` 파일은 `Copyright 2018 The ANGLE Project Authors. All rights reserved.`로 시작하며 BSD 3-Clause 형식(소스·바이너리 배포 시 저작권 표기·조건·면책 문구 유지, 기여자 이름으로 홍보 금지)이다. 정확한 전문은 NuGet 캐시의 `avalonia.angle.windows.natives/2.1.25547.20250602/LICENSE`를 그대로 포함해야 한다. 이 파일에는 요약만 적었다: **전문 포함은 확인 필요**.

## 4. .NET 런타임
자체 포함(self-contained) 배포이므로 앱 폴더에 .NET 10 런타임(Microsoft, MIT)이 포함된다. 고지문은 .NET SDK·런타임 배포에 포함된 `THIRD-PARTY-NOTICES.TXT`를 따른다: **배포물 포함 여부 확인 필요**.

## 5. 시험 전용 (배포물에 포함되지 않음)
| 패키지 | 버전 | 라이선스 | 저작권 표기 (nuspec 기준) |
|---|---|---|---|
| xunit | 2.9.3 | Apache-2.0 | Copyright (C) .NET Foundation |
| xunit.runner.visualstudio | 3.1.5 | Apache-2.0 | Copyright (C) .NET Foundation |
| Microsoft.NET.Test.Sdk | 18.13.0 | MIT | (c) Microsoft Corporation. All rights reserved. |
| Avalonia.Headless.XUnit | 11.3.23 | MIT | Copyright 2013-2026 (c) The AvaloniaUI Project |

## 6. 이 목록에 없는 것
- 번들 한글 글꼴: 아직 포함하지 않았다(SP-4 후 결정, `docs/architecture.md` 16절). 포함하면 글꼴 라이선스(예: OFL)를 여기에 추가한다.
- 아이콘: 벡터 Path 리소스를 앱 안에 직접 만들어 외부 아이콘 자산이 없다(`docs/ui-guide.md` 전역 규칙). 외부 아이콘을 쓰게 되면 출처·라이선스를 추가한다.
- `spikes/`의 일회성 실험 코드와 `tests/fixtures/generators/`는 배포물에 포함되지 않는다.

## 7. 고지가 틀렸다고 판단될 때
라이선스·저작권 표기는 패키지 nuspec에서 읽은 값이다. 법적 검토를 거친 것이 아니다. 배포 전에 사내 라이선스 담당자 확인을 권장한다.
