# 아키텍처

상태: 자동 진행(auto dev) (승인 ① 2026-12-12 사람 승인, 이후 변경분은 auto dev로 사람 미승인, 근거 docs/auto-dev-log.md)
승인 후 보완: 변경 이력 참고
승인 후 변경: 변경 이력 참고(재승인 대상)
구현 동기화: 2026-12-13 구현 1~5·코드 리뷰 수정 결과를 반영함(설계 변경 아님, 변경 이력 참고). 실제 코드와 다른 곳은 `[구현 반영]`으로 표시했다.

> 기본 모드로 작성했다. 입력: `docs/requirements.md`(검토 대기, 차단 질문 해결됨), 스킬 `cad-acadsharp`, `stack-avalonia`, `stack-wpf`(비교용).
> 2026-12-12 변경: 스파이크 SP-1·SP-2 결과(`docs/spikes/SP-1-result.md`, `SP-2-result.md`)와 요구 변경 2건(AC-78 수정, AC-107~AC-114)을 반영했다(변경 이력). `[사람 확인 대기]`는 ZWCAD 2024가 있어야 확인되는 항목으로 확정이라 쓰지 않는다.
> 2026-12-13 확장(auto dev): F-25 회전·F-27 원·F-28 호·F-33 색선종류·F-39 구역 줌의 설계를 5.4.1·5.7.1·4절·16절에 추가했다(변경 이력, 재승인 대상, 스파이크 SP-7~SP-10).
> 2026-12-13 확장 2(auto dev): F-40 화면 언어 선택(한국어/English)의 설계를 5.10·4절·5.8·9절·14절·16절에 추가했다(재승인 대상, 스파이크 SP-11·SP-12 신규, `docs/spikes/spike-plan.md`). 가정은 requirements Q-31.
> 2026-12-13 확장 3(auto dev): F-31 문자 추가(한 줄 TEXT)의 설계를 5.11·4절·5.4·5.1·13절·14절·16절에 추가했다(재승인 대상, 스파이크 SP-13 신규·통과, `docs/spikes/results-sp13.md`). 가정은 requirements Q-32.
> `[스파이크 확인]` 표시는 `docs/spikes/spike-plan.md`의 기술 검증 결과로 확정할 값이다. `[가정]`은 사람이 확인할 제안값이다(15절).
> 팀 공통 문서 `docs/05-tech-stack-guide.md`가 저장소에 없어 선정 기준은 스킬 파일과 요구사항 9절을 따랐다.

## 1. 개요와 구성도
- 구분: **신규 서비스** (기존 코드 없음).
- 서비스 유형: **데스크톱 독립 앱** (서버·DB·로그인 없음, 완전 오프라인). 그래서 5절은 API 목록 대신 **Core 계약**, `docs/api/openapi.yaml`은 만들지 않는다.
- 한 줄 구조: Avalonia UI(Desktop) → Core(도면 모델·편집·비교·선택·스냅·측정, 순수 .NET) ← 파일 어댑터(Dwg, ACadSharp를 쓰는 유일한 곳).

```mermaid
flowchart LR
  subgraph Desktop["IdpDrawingTool.Desktop (Avalonia 11.3, MVVM)"]
    V[Views / ViewModels] --> CV[DrawingCanvas<br/>Skia 렌더러]
    V --> SV[Services<br/>대화상자·설정·최근 파일·로그]
  end
  subgraph Core["IdpDrawingTool.Core (net10.0, UI·ACadSharp 참조 없음)"]
    M[Model<br/>DrawingModel·Entity·Layer·Block]
    E[Editing<br/>명령·Undo 스택·도구 상태 기계]
    C[Compare<br/>핸들→기하 보조→추가/삭제]
    S[Selection·Snapping·Measure<br/>공간 인덱스]
    D[Display<br/>표시 목록·ACI 색·글꼴 해석]
    F[Files 계약<br/>IDrawingFileService·SafeFileSaver]
  end
  subgraph Adapter["IdpDrawingTool.Dwg (파일 어댑터)"]
    A[AcadDrawingFileService<br/>읽기 매퍼·쓰기 반영기]
    L[(ACadSharp 3.8.67)]
    A --> L
  end
  V --> E & C & S & F
  CV --> D
  A -. implements .-> F
  A --> M
  FS[(로컬 파일<br/>DWG·.bak·설정 JSON·로그)] --- A
  SV --- FS
```

- 참조 방향: `Desktop → Core`, `Desktop → Dwg`(DI 구성에서만), `Dwg → Core`. **Core는 아무 프로젝트도 참조하지 않는다.** ACadSharp 타입(`CadDocument`, `Entity`, `Layer` 등)은 `IdpDrawingTool.Dwg` 프로젝트 밖으로 나가지 않는다(공개 API에 노출 금지, 3.2절).

## 2. 기술 스택 결정
| 영역 | 선택 | 후보 | 근거 | 되돌리기 비용 |
|---|---|---|---|---|
| 런타임 | **.NET 10 (LTS)**, C# 최신, nullable 활성화 | .NET 8 LTS | .NET 8은 2026-11 지원 종료 예정이라 현재 시점의 LTS인 10을 쓴다. ACadSharp 3.8.67·Avalonia 11.3 모두 net8 이상을 지원(NuGet에서 확인, 2026-12-12). | 낮음 |
| UI 프레임워크 | **Avalonia UI 11.3.23** (MVVM: CommunityToolkit.Mvvm) | (1) WPF, (2) Avalonia 12.2.1, (3) WinForms | Mac에서 개발·실행·스크린샷이 필요하다(전제). WPF는 Windows 전용이라 Mac에서 실행·화면 확인이 안 된다. Avalonia는 XAML·MVVM이 WPF와 비슷하고 Windows exe로 배포된다. 11.x는 팀 스킬(stack-avalonia) 기준이며 Headless 테스트 등 주변 패키지가 안정적이다. 12.x 채택 여부는 15절 사람 판단. | 중간 (Core는 UI 독립이라 화면만 다시 작성) |
| 캔버스 그리기 | **`ICustomDrawOperation` + SkiaSharp** 직접 그리기 | Avalonia `DrawingContext` 기본 그리기, 컨트롤 단위 도형 | 10만 객체·100ms 반응(AC-19)은 도형별 컨트롤이나 기본 경로로는 어렵다. Skia 직접 호출로 컬링·LOD·Picture 캐시를 쓸 수 있다. 세부 방식은 SP-3에서 확정. | 중간 (캔버스 컨트롤 한 곳) |
| DWG 읽기·쓰기 | **ACadSharp 3.8.67** (MIT) 버전 고정 | (1) ODA Drawings SDK(유료 회원제), (2) LibreDWG(GPL, 금지), (3) netDxf(MIT, DXF만) | 무료·MIT로 사내 배포 제약이 없고 DWG AC1014~AC1032 읽기·쓰기를 표방한다(아래 호환성 표). ODA는 호환성이 가장 넓지만 비용·계약이 필요해 SP-1 실패 시 대안으로 둔다. LibreDWG는 GPL이라 연결 금지. netDxf는 DXF만이라 요구(DWG)에 맞지 않는다. | 높음 → 어댑터 경계로 낮춤(어댑터만 교체) |
| 로깅 | **Serilog** + File 싱크 + Compact JSON 형식 (Apache-2.0) | Microsoft.Extensions.Logging + 자체 파일 기록기 | 팀 표준 JSON 구조화 로그, 파일 롤링·보관 기간을 설정만으로 제공. | 낮음 |
| DI | Microsoft.Extensions.DependencyInjection | - | 스킬 규칙. | 낮음 |
| 설정 저장 | System.Text.Json, 사용자 설정 폴더 JSON | - | 요구 8절(사용자별 설정 폴더). 외부 의존 없음. | 낮음 |
| 한글 기본 글꼴 | **OFL 라이선스 한글 글꼴 1종을 앱에 포함** `[가정]` (후보: Noto Sans KR 또는 나눔고딕) | Windows 기본 글꼴(맑은 고딕)만 사용 | Mac 개발 화면과 Windows 화면을 같게 하고, 한글 표시(AC-12, AC-44)를 PC 설치 상태와 무관하게 보장. 맑은 고딕은 재배포 불가라 포함할 수 없다. 설정에서 시스템 글꼴로 바꿀 수 있다. | 낮음 |
| 테스트 | xUnit, Avalonia.Headless.XUnit, (성능) 측정용 콘솔 | NUnit | 스킬 규칙. | 낮음 |
| 린트·포맷 | `dotnet format`, .editorconfig, 경고를 오류로(빌드) | - | 스킬 규칙. | 낮음 |
| 배포 | `dotnet publish -r win-x64 --self-contained`, **단일 파일 아님(폴더) + zip** | 단일 파일 exe | 포터블·관리자 권한 불필요(요구 9.6). 단일 파일은 네이티브 라이브러리(Skia)를 임시 폴더에 풀어 회사 보안 정책·백신과 부딪힐 수 있어 폴더 배포를 기본으로 한다. 트리밍은 끈다(XAML·리플렉션 안전). | 낮음 |

### 2.1 ACadSharp 호환성 표 (README에서 옮김)
- 확인 출처: GitHub `DomCR/ACadSharp` README, NuGet `ACadSharp` 페이지, **확인일 2026-12-12**. NuGet 최신 안정판 3.8.67(2026-12-03 게시), 대상 프레임워크 net8.0·net9.0·net10.0·netstandard2.0/2.1·net48, net8 이상에서 추가 의존성 없음.
- **SP-1 확인 결과(2026-12-12, ACadSharp 3.8.67, macOS)**: 아래 표의 AC1015~AC1032 6개 판 쓰기·읽기가 모두 예외 0·알림 0으로 성공해 README와 일치한다(`SP-1-result.md` 1·2단계). 단 입력은 ACadSharp가 직접 쓴 가상 도면이라 "자기 참조" 시험이다. **ZWCAD·AutoCAD가 만든 실제 DWG 읽기와 ZWCAD 2024에서 열림은 아직 확인하지 못했다 `[사람 확인 대기]`.**

| 형식 코드 | 대응 판 | DxfReader | DxfWriter | DwgReader | DwgWriter | 이 앱 열기 | 이 앱 저장 |
|---|---|---|---|---|---|---|---|
| AC1009 | R11/R12 | O | X | X | X | 미지원 | - |
| AC1012 | R13 | O | O | X | X | 미지원 | - |
| AC1014 | R14 | O | O | O | O | **미지원(요구 AC-31)** | - |
| AC1015 | 2000 | O | O | O | O | 지원 (읽기 확인) | **저장 대상 아님 — 열기 전용.** 한글 등 비ANSI 문자를 보존하지 못함(SP-1 2b단계, AC-78) |
| AC1018 | 2004 | O | O | O | O | 지원 (읽기 확인) | **저장 대상 아님 — 열기 전용.** 위와 같음 |
| AC1021 | 2007 | O | O | O | O | 지원 (읽기 확인) | 저장 가능 (재읽기 확인, 스플라인 매듭 파라미터화만 변함) |
| AC1024 | 2010 | O | O | O | O | 지원 (읽기 확인) | 저장 가능 (재읽기 확인, 위와 같은 스플라인 차이) |
| AC1027 | 2013 | O | O | O | O | 지원 (읽기 확인) | 저장 가능 (재읽기 확인, 차이 0). 기본 형식 대안 1순위 |
| AC1032 | 2018 | O | O | O | O | 지원 (읽기 확인) | **기본 저장 형식 `[가정]`** (재읽기 확인 차이 0, **ZWCAD 2024 열림 `[사람 확인 대기]`**) |

- 읽기 확인·재읽기 확인 = ACadSharp로 쓰고 ACadSharp로 다시 읽어 객체 수·종류·좌표·레이어·블록·문자·핸들을 비교한 결과(허용 오차 1e-9, 좌표 차 0).
- **AC1015·AC1018 한글 저장 불가 근거**(SP-1 step2b): AC1021 이전 형식은 문자열을 헤더 코드 페이지(기본 `ANSI_1252`)로 인코딩해 한글이 `?`로 바뀐다. `Header.CodePage`를 `ANSI_949`·`UTF8`로 바꿔도 바이트는 UTF-8로 쓰이고 파일 헤더 코드 페이지는 `ansi_1252`로 남아 다시 읽으면 깨진다. AC1021 이상(UTF-16)은 코드 페이지와 무관하게 일치. 그래서 **문자 검사 규칙 없이 AC1015·AC1018은 항상 저장 목록에서 뺀다**(요구 Q-29).
- 열기 범위는 요구사항(9.1, Q-5)대로 **AC1015~AC1032**. AC1014(R14)는 라이브러리가 읽을 수 있지만 요구 AC-31이 "R14 이하 미지원"으로 정했으므로 열지 않는다(넓히려면 요구 변경).
- 열기 전에 파일 앞 6바이트(`AC10xx`)로 형식을 먼저 판별해 범위 밖이면 전체 읽기 없이 알린다(AC-31).
- **저장 형식(AC-78, AC-107~AC-109)**: 저장 가능 목록 `WritableVersions = [AC1021, AC1024, AC1027, AC1032]`. 원본 형식이 이 목록에 있으면 원본 형식으로 저장한다(AC-78). 원본이 AC1015·AC1018이면 같은 형식으로 쓰지 않고 안내와 함께 저장 버전 선택 창을 띄운다(AC-107, 5.3 `SaveVersionPolicy`). 다른 이름으로 저장도 같은 목록만 보여 준다. 기본값은 **AC1032(DWG 2018 형식)** `[가정]`. 근거: ACadSharp 재읽기 시험은 전부 통과했고, ZWCAD 2024가 DWG 2018 형식을 읽는 것으로 알려져 있으나 공식 자료·실물로 확인하지 못했다 `[사람 확인 대기]`(SP-1 4단계, 사람 확인 절차서 `docs/spikes/human-check-sp1-sp2.md`).
  - **ZWCAD가 기본 형식을 열지 못하면** `DefaultSaveVersion`을 **AC1027 → AC1024** 순으로 낮춘다(ACadSharp 쓰기 결과가 AC1032와 같고 AC1024는 스플라인 매듭 파라미터화만 다름). 값은 `DefaultSaveVersion` 한 곳이라 코드 변경은 상수 하나다.
- DXF는 제품 범위 밖(Q-6). 스파이크에서 입력 변환에만 쓴다.

## 3. 컴포넌트와 책임

### 3.1 프로젝트별 책임
| 프로젝트 | 주요 컴포넌트 (코드 약어) | 책임 | 참조 |
|---|---|---|---|
| `IdpDrawingTool.Core` | MODEL, GEOM, FILES, EDIT, SEL, SNAP, MEAS, CMP, SETM | 도면 모델, 기하 계산, 파일 계약(인터페이스·결과 형식·저장 버전 정책·오류 코드), 편집 명령과 Undo, 선택·스냅·측정, 비교 엔진과 CSV 내보내기, 설정 모델, 문자 크기 계산 계약(`ITextMetrics`). `[구현 반영]` TOOLS·DISP·DIAG와 `SafeFileSaver`는 Core 밖에 구현됨(아래 약어 설명) | 없음 (BCL만) |
| `IdpDrawingTool.Dwg` | DWG | `IDrawingFileService` 구현. 형식 판별, ACadSharp 읽기 → Core 모델 변환, 원본 문서 보존 세션, 변경 반영 쓰기, 안전 저장(`SafeFileSaver`, `internal`), 미지원·손실 정보 집계, 코드 페이지 처리 | Core, ACadSharp |
| `IdpDrawingTool.Desktop` | SHELL(Views/ViewModels), CANVAS(`Controls/`: DrawingCanvas, CompareCanvas, Skia 그리기 작업), TOOLS(`ViewModels/EditController`), DISP(`Rendering/`), SVC(`Services/`: 파일 열기 흐름, 설정 저장소, 최근 파일, 메모리 예산, 로그 구성, 안전 로그 값, 전역 예외 처리) | 화면, 입력을 Core 호출로 바꾸기, 점 입력 상태 기계, 표시 목록·색·글꼴 해석, 그리기, 플랫폼 서비스 | Core, Dwg(DI 구성만), Avalonia, SkiaSharp, CommunityToolkit.Mvvm, Serilog |

컴포넌트 약어:
- **MODEL** `Core/Model`: `DrawingModel`, 엔티티 레코드, 레이어, 블록 정의, 배치(Layout), 핸들, 색, 도면 단위.
- **GEOM** `Core/Geometry`: 점·벡터·2D 변환 행렬·경계 상자, 곡선 근사(호·타원·스플라인·벌지), 교차·거리 계산.
- **FILES** `Core/Files`: `IDrawingFileService`, `OpenResult`·`LoadReport`·`SaveResult`, `DwgVersion`, `ErrorCode`, `ReadOnlyReason`, `HandleSeedCheck`(HANDSEED ≤ 최대 핸들 판정), `SavePreconditions`(저장 순서 (0) 공통 검사), `SaveVersionPolicy`(저장 가능 버전·원본 버전별 저장 흐름 판정). `[구현 반영]` `SafeFileSaver`(임시 파일→교체, `.bak`)와 파일 잠금 판별(`FileProbe`)은 Core가 아니라 `Dwg/Writing`·`Dwg/Reading`의 `internal`이다.
- **EDIT** `Core/Editing`: `IEditCommand`, `CommandStack`, `EditSession`(현재 레이어, 변경 표시, 임시 ID 발급, 핸들 대응표 적용, 읽기 전용 상태, 선택 집합 보유), 명령 6종(`Commands.cs`), `EditResult`.
- **TOOLS** `[구현 반영]` `Desktop/ViewModels/EditController`(와 `MeasureViewModel`): 이동·복사·선·거리·각도 등 점 입력 상태 기계(대기→점 입력→완료/취소). Core에는 두지 않았다(UI 입력 단계와 안내 문구에 묶여 있고 Core 명령은 상태 기계 없이 완결되므로).
- **SEL** `Core/Selection`: `SceneIndex`(공간 인덱스, 이름 정정), `HitTester`, `SelectionSet`, `ViewVisibility`, `VisibilityFilter`.
- **SNAP** `Core/Snapping`: 끝점·중점 후보 계산.
- **MEAS** `Core/Geometry/Measure`: 거리·각도·면적·둘레.
- **CMP** `Core/Compare`: `CompareEngine`, 레이어·블록 정의 비교, `DiffCsvWriter`.
- **DISP** `[구현 반영]` `Desktop/Rendering`(Core/Display 아님): `DisplayListBuilder`(엔티티 → 그리기 원시 도형, 블록 인스턴싱), `ColorResolver`(ACI 표, BYLAYER/BYBLOCK, 7번 반전), `FontResolver`(스타일 글꼴 → 대체 글꼴, 대체 현황), `Viewport`·`SyncedViewport`, `CanvasPalette`(차이 종류별 색, 별도 `DiffStyleMap` 형식 없음), `SkiaTextMetrics`. `ITextMetrics`(문자 크기 계산 계약)만 `Core/Geometry`에 있고 Desktop이 구현한다. 근거: 표시 목록은 Skia·글꼴과 함께 쓰이고 Core 시험에 필요한 계약은 `ITextMetrics`뿐이다.
- **LOC** `[F-40, 신규]` `Desktop/Services`: `LocalizationService`(현재 언어·전환·`LanguageChanged`), `StringTable`(불변 문구 조회 표), `LocalizedText`(키+인자, 표시 때 문구 생성). 설계 5.10.
- **SETM** `Core/Settings`: 설정 모델(글꼴 매핑, 배경, 비교 기본값, 스냅 종류별 기본값, 창·패널 배치, 로그 수준) + `schemaVersion`. 최근 파일은 별도 저장소(5.8).
- **DIAG** `[구현 반영]` 별도 `Core/Diagnostics` 폴더 없음. `ErrorCode`는 `Core/Files`, 로그에 넣을 값을 만드는 `SafeLog.FileName`(파일 이름만)은 `Desktop/Services`. `OperationId`(작업 상관 ID)는 구현하지 않았다(16절 보류).

### 3.2 ACadSharp 경계 규칙
- `IdpDrawingTool.Dwg`의 공개 형식은 `AcadDrawingFileService`(Core 인터페이스 구현)와 DI 등록 확장 메서드뿐이다. 나머지는 `internal`.
- 어댑터는 읽은 `CadDocument`를 `IFormatSession`(Core가 정의한 불투명 인터페이스) 구현 안에 감춰 보관한다. Core·Desktop은 `IFormatSession`을 저장 때 돌려줄 뿐 내용을 모른다.
- `IDrawingFileService.SaveAsync`의 스레드·상태 변경 계약은 5.2·5.3과 3.5(불변식)를 따른다. 호출한 동기화 문맥에서 이어지며 문서 상태 변경은 호출 스레드에서만 일어난다.
- 리뷰 점검: `Core`·`Desktop`의 `using ACadSharp` 0건, `Dwg`의 `public` 형식에 ACadSharp 형식 노출 0건. (code-reviewer 점검 항목, 가능하면 아키텍처 테스트로 자동화)

### 3.3 저장 방식: 원본 문서 보존 + 변경 반영
- 열 때 어댑터는 ACadSharp `CadDocument`를 보관하고, Core 모델은 그 내용을 변환한 사본이다.
- 저장할 때 Core는 `EditSession`이 기록한 **마지막 저장 이후 손댄 핸들 집합**(실행 취소한 것 포함)을 넘긴다. 어댑터는 그 핸들마다 Core 모델의 현재 상태를 `CadDocument`에 맞춘다(모델에 있고 문서에 없으면 추가, 둘 다 있으면 속성 갱신, 문서에만 있으면 삭제). 같은 상태로 맞추는 동작이라 여러 번 해도 결과가 같다.
- 근거: Core 모델로 새 문서를 처음부터 만들면 Core가 모르는 정보(사전 객체, XDATA, 스타일, 프록시 등)가 모두 사라진다. 보존 방식은 ACadSharp가 읽은 정보를 최대한 남겨 왕복 손실(AC-81, AC-83)을 줄인다.
- 손대지 않은 객체는 문서 쪽 원본을 그대로 쓰므로 좌표가 바뀌지 않는다(요구 9.1).
- **핸들 부여 방식(SP-2로 변경)**: `CadObject.Handle`의 setter가 `internal`이라 Core·어댑터가 핸들을 지정할 수 없고, 라이브러리가 문서에 `Add`하는 순간 `HandleSeed`로 부여한다(`new`·`Clone()` 직후는 `Handle=0`). 그래서 **새로 만든 객체(복사·선 그리기, Undo로 되살린 삭제 객체)는 Core 안에서 임시 ID를 쓰고, 어댑터가 `Add` 직후 읽은 실제 핸들로 바꾼다.**
  - 임시 ID: `Handle`의 최상위 비트가 1인 값(`Handle.IsTemporary`), `EditSession.NewTempId()`가 세션 안에서 증가 발급. 실제 DWG 핸들은 이 비트가 0이다 `[구현에서 테스트로 확인]`.
  - 대응표 갱신 시점: 어댑터 반영기가 객체를 `Add`한 **즉시** `entity.Handle`을 읽어 임시 ID → 실제 핸들 표를 만들고, 반영 단계(5.3 순서 2) 끝에 `EditSession.ApplyHandleRemap(map)`을 부른다. Core는 이 표로 모델의 엔티티, `CommandStack`의 명령들(`IEditCommand.RemapHandles`), `PendingSaveHandles`, `SelectionSet`의 ID를 모두 바꾼다. 쓰기는 핸들을 바꾸지 않으므로(SP-2 1단계 (a')) 이 값이 파일에 쓰이는 핸들이다.
  - 복합 객체(INSERT + 속성)는 하위 객체 핸들이 건너뛰므로(SP-2: INSERT 68, 속성 6A·6B, 6C부터 다음) Core가 예측하지 않는다. INSERT와 각 속성 모두 대응표에 넣는다.
  - 반영이 `Add` 이후 파일 쓰기 전에 실패해도 문서에는 이미 객체가 들어가 있다. 어댑터는 세션에 임시 ID → 실제 핸들 표를 보관해 **재시도 때 다시 `Add`하지 않는다**(같은 상태로 맞추는 동작 유지).
  - 알려진 한계: 이미 저장한 뒤 삭제한 **원본 객체를 Undo로 되살리면** 문서에서는 새 객체로 `Add`되어 **원래 핸들을 되찾지 못하고 새 핸들**이 된다(핸들 재사용 없음, SP-2). 비교(AC-56)는 이 도면을 수정본으로 보므로 영향이 없지만 ZWCAD 개정본 쪽 핸들 대응은 달라질 수 있다. 저장 전(아직 문서에서 지우지 않은) Undo는 해당 없음.
  - **금지**: `CadDocument.RestoreHandles()` 호출(문서 안 모든 핸들이 바뀜, SP-2), 리플렉션으로 핸들·`HandleSeed` setter 사용, `Header.HandleSeed` 직접 수정.
- **저장 중 `Add` 예외 안전장치**: `HandleSeed`가 정상이면 발생하지 않지만(열 때 점검, 3.4), 발생하면 문서가 오염된다(실패 객체가 컬렉션에 남음, SP-2). 어댑터는 그 세션을 "오염됨"으로 표시하고 그 저장과 이후 모든 저장을 **`Failure(ErrorCode.SessionCorrupted)`**로 거부하며(일반 `SaveFailed`와 구별, UI는 `error.SessionCorrupted` 화면), 원본 파일은 그대로 둔다. 화면 문구는 ui-guide가 정한다(사용자는 닫고 다시 열어야 함).

### 3.4 읽기 전용 상태 (HANDSEED 점검, AC-110~AC-114)
- **점검(열 때)**: `OpenAsync`가 `RetainForSave=true`로 읽고 매핑한 뒤, 어댑터가 문서 안 **최대 핸들**(블록 레코드와 그 안 엔티티, 테이블 항목, 사전·비그래픽 객체 포함 전체 `CadObject`)을 구해 `Header.HandleSeed`와 비교한다. `HandleSeed ≤ 최대 핸들`이면 비정상이다. 비교용 열기(`RetainForSave=false`)는 문서를 편집·저장하지 않으므로 점검하지 않는다. 비용은 객체 수에 선형으로 한 번이며 `[성능은 SP-3에서 함께 측정]`.
- **결과**: 비정상이면 열기는 실패하지 않고 성공하되 `DrawingDocument.Edit.IsReadOnly = true`, `ReadOnlyReason = HandleSeedInvalid`로 연다. 점검 자체가 예외로 끝나면 `ReadOnlyReason = HandleCheckFailed` `[가정]`(점검 못 한 파일을 편집하다 문서를 오염시키는 것보다 읽기 전용이 안전). 사유 코드는 `LoadReport.ReadOnlyReason`에도 담아 UI가 열린 직후 한 번 안내하고(AC-111) 상태 표시에서 다시 볼 수 있게 한다. 로그에는 사유 코드와 파일 이름만 남긴다.
- **허용·차단 범위**
  | 동작 | 읽기 전용 도면 | 차단 지점 |
  |---|---|---|
  | 열기·표시·확대·이동·레이어 보기·선택·속성 보기·측정 | 허용(AC-110) | 해당 없음 (모델을 바꾸지 않는 보기 상태) |
  | 비교 기준 A·대상 B | 허용(AC-114) | 해당 없음. `CompareAsync`는 모델만 읽음 |
  | 편집 명령 6종, `SetCurrentLayer` | 차단(AC-112) | ① UI 비활성(ui-guide) ② **`CommandStack.Execute`가 `EditSession.IsReadOnly`를 먼저 보고 `EditResult.Rejected(ErrorCode.DocumentReadOnly)`로 거절**(명령 실행·`PendingSaveHandles` 변경 없음). `Undo`/`Redo`는 스택이 비어 `CanUndo=false`지만 같은 검사를 한다 |
  | 저장·다른 이름으로 저장 | 차단(AC-113) | ① UI 비활성 ② **`IDrawingFileService.SaveAsync`가 맨 앞에서 `doc.Edit.IsReadOnly`면 `SaveResult.Failure(DocumentReadOnly)`** (임시 파일도 만들지 않음) ③ 어댑터 `FormatSession.ApplyChanges`가 읽기 전용 세션이면 예외로 거부 |
  | `IsDirty` | 항상 false | 편집이 막혀 변경이 생기지 않으므로 닫을 때 저장 확인이 나오지 않음(AC-113) |
- **`Add`가 이 문서에 호출되지 않는 보장**: 문서에 `Add`/`Remove`를 부르는 코드는 어댑터 반영기(`Writing/`) 한 곳뿐이고, 반영기는 `SaveAsync`에서만 호출되며, `SaveAsync`·`ApplyChanges` 모두 읽기 전용이면 앞에서 막힌다(위 표 ②③). 어댑터 테스트가 "읽기 전용 세션에 편집·저장을 시도해도 `CadDocument` 객체 수·핸들·`HandleSeed`가 열기 직후와 같고 원본 파일 해시·수정 일시가 같다"를 검증한다(AC-113).
- 원본 파일은 열기 때부터 쓰지 않으므로(AC-5) 해시·수정 일시 불변은 읽기 전용 여부와 무관하게 성립한다.
- 비교 모드에서 연 A·B는 저장하지 않으므로 `retainForSave=false`로 열어 문서를 보관하지 않는다(메모리 절약).

### 3.5 동시성
- 도면 모델 변경은 UI 스레드에서만(편집 명령). 열기·비교·표시 목록 생성은 백그라운드 `Task`에서 하고, 결과는 새 객체로 넘긴다(공유 가변 상태 없음).
- **불변식 `[구현 반영, 리뷰 r1 B1]`**: **Core 상태(모델·Undo/Redo 스택·선택·`PendingSaveHandles`·`MarkSaved`·핸들 대응표 적용·`Source` 갱신)는 UI 스레드에서만 바꾼다.** 저장에서 백그라운드로 도는 것은 파일 쓰기·재읽기·`.bak`·교체 구간뿐이다(5.3). 저장하는 동안 UI는 `IsSaving`으로 편집·Undo·Redo·선택 변경·열기·닫기·비교 시작·창 닫기를 막는다(ui-guide S-4·S-7). 근거: 백그라운드에서 모델·선택을 바꾸면 열거 중 예외·저장 중 편집 소실·`Selection.Changed` 핸들러의 UI 접근 위반이 생긴다.
- 비교 엔진은 입력 모델을 읽기만 한다.

## 4. 요구사항 추적표
- 대상: requirements의 `유효` 기능·인수 조건 전부. 폐기(F-29, F-31, F-34~F-37, AC-96, AC-98, AC-101~AC-104)는 제외. `[2026-12-13]` F-25·F-27·F-28·F-33은 `유효`로 되살아났고(옛 AC-92·94·95·100은 AC-121~AC-160으로 대체), F-39(구역 줌)와 F-38 막대의 새 단추가 추가됐다.
- "관련 API" 열은 데스크톱 독립 앱이라 **Core 계약**(5절 번호)을 적는다.

| 기능 ID | 인수 조건 ID | 담당 컴포넌트 | 관련 Core 계약 |
|---|---|---|---|
| F-1 | AC-1, AC-2 | SHELL(열기 명령·끌어다 놓기), FILES, DWG, DISP, CANVAS(전체 보기) | 5.2 `OpenAsync`, 5.7 `ZoomExtents` |
| F-1 | AC-3, AC-4 | SHELL(진행·취소), DWG(백그라운드 읽기) | 5.2 `OpenAsync`(IProgress, CancellationToken) |
| F-1 | AC-5 | DWG(읽기 전용 공유 모드 열기) | 5.2 열기 규칙 |
| F-1 | AC-6 | FILES(잠금 판별), DWG | 5.2 `ProbeAsync` → `FileLocked` |
| F-1 | AC-7 | SHELL(문서 교체, 저장 확인) | 5.4 `EditSession.IsDirty` |
| F-2 | AC-8, AC-9 | DWG(매퍼), MODEL, GEOM(근사·블록 변환), DISP, CANVAS | 5.1 엔티티, 5.7 `DisplayListBuilder` |
| F-2 | AC-10 | DISP `ColorResolver` | 5.7 |
| F-2 | AC-11 | DISP, SEL `VisibilityFilter` | 5.6, 5.7 |
| F-2 | AC-12 | DWG(코드 페이지), DISP `FontResolver`, CANVAS(번들 글꼴) | 5.7, SP-4 |
| F-2 | AC-13 | CANVAS(원점 이동, 깊은 확대 경로) | 5.9 렌더링 설계 |
| F-2 | AC-14 | DISP(실선 대체), 도움말(ui-guide) | 5.7 |
| F-3 | AC-15~AC-17 | CANVAS `ViewportController` | 5.7 `Viewport` |
| F-3 | AC-18 | CANVAS, SHELL(상태 표시줄), MODEL(단위·소수 자릿수) | 5.1 `DrawingUnits` |
| F-3 | AC-19 | CANVAS, SEL(공간 인덱스), DISP | SP-3 |
| F-4 | AC-20, AC-21 | SHELL(레이어 패널), MODEL, DISP | 5.1 `Layer`, 5.6 `ViewVisibility` |
| F-4 | AC-22 | SHELL(보기 상태만 변경), DWG(레이어 상태 저장 안 함) | 5.6 `ViewVisibility`(모델과 분리) |
| F-5 | AC-23~AC-27 | SEL, CANVAS(픽셀→도면 허용 거리 변환) | 5.6 `HitTester`, `SelectionSet` |
| F-6 | AC-28~AC-30 | SHELL(속성 패널), MODEL, GEOM | 5.1 엔티티 속성, 5.6 |
| F-7 | AC-31 | FILES/DWG `ProbeAsync` | 5.2 `UnsupportedVersion` |
| F-7 | AC-32 | DWG(모든 읽기 예외 포착), DIAG | 5.2 `CorruptFile`, SP-5 |
| F-7 | AC-33 | DWG(미지원 객체 집계: 5.2 "어댑터 읽기 주의"), SHELL(알림) | 5.2 `LoadReport.SkippedEntities`, SP-5 |
| F-7 | AC-34 | FILES `ProbeAsync`, SHELL(계속/취소) | 5.2 `FileTooLarge` 경고 |
| F-7 | AC-35 | DWG(시간 제한), SHELL | 5.2 `OpenTimeout`, SP-5 |
| F-7 | AC-36 | DIAG, SVC(로그), SHELL(일반 문구) | 8절 |
| F-7 | AC-37 | DWG(XREF 집계) | 5.2 `LoadReport.ExternalReferences` |
| F-7 | AC-110, AC-111 | DWG(HANDSEED 점검), EDIT `EditSession.IsReadOnly`, SHELL(읽기 전용 표시·사유 안내) | 3.4, 5.2 `LoadReport.ReadOnlyReason`, `ErrorCode.DocumentReadOnly` |
| F-8 | AC-38 | DWG(배치 매핑), MODEL `Layout`, SHELL(탭) | 5.1 `Layouts` |
| F-9 | AC-39~AC-41 | MEAS, TOOLS(점 입력), SHELL | 5.6 `Measure` |
| F-10 | AC-42, AC-43 | SVC(최근 파일), SETM | 5.8 `IRecentFilesStore` |
| F-11 | AC-44~AC-46 | DISP `FontResolver`, SETM, SVC(설정 저장), SHELL(설정·대체 현황) | 5.7 `FontResolver`, 5.8 |
| F-12 | AC-47 | DISP(7번 반전), SETM, CANVAS | 5.7 `ColorResolver`, 5.8 |
| F-13 | AC-48, AC-49, AC-52 | SHELL(비교 설정·진행, 파일 선택 즉시 사전 확인), DWG, CMP, SVC(메모리 예산 확인) | 5.2 `ProbeAsync`(S-5 흐름), 5.5 `CompareAsync`, 9.1 |
| F-13 | AC-50 | SHELL(경로 정규화 비교) | 5.5 사전 검사 `SameFile` |
| F-13 | AC-51 | SHELL, DWG | 5.2 실패 결과에 대상(A/B) 표시 |
| F-13 | AC-53 | DWG(읽기 전용) | 5.2 열기 규칙 |
| F-13 | AC-114 | CMP, SHELL(비교 설정에서 읽기 전용 도면 선택 허용) | 3.4(비교는 허용), 5.5 |
| F-13 | AC-54 | CMP(핸들 사전, 기하 버킷), DWG | 5.5, 9절 |
| F-14 | AC-55~AC-60, AC-62 | CMP | 5.5 판정 규칙 |
| F-14 | AC-61 | CMP(블록 정의 비교) | 5.5 블록 정의 규칙 |
| F-14 | AC-105 | CMP(레이어 비교), SHELL(레이어 차이 목록) | 5.5 `LayerDiffs` |
| F-15 | AC-63~AC-65, AC-68 | SHELL(비교 결과 화면), CANVAS(차이 스타일), DISP | 5.5 `CompareResult`, 5.7 `DiffStyleMap` |
| F-15 | AC-66 | SHELL, CMP(대응표), SEL | 5.5 `MatchMap` |
| F-15 | AC-67, AC-106 | CANVAS `SyncedViewport` | 5.7 `SyncedViewport` |
| F-16 | AC-69~AC-72 | SHELL(차이 목록·필터·이동), CMP(구조화된 변경 항목) | 5.5 `EntityDiff` |
| F-17 | AC-73~AC-75 | CMP `CompareOptions`, SETM(기본값) | 5.5 |
| F-18 | AC-76 | CMP `DiffCsvWriter`, SVC(저장 대화상자) | 5.5 `WriteCsv` |
| F-19 | AC-77 | EDIT `EditSession`, SHELL(제목 *, 확인 창) | 5.4 |
| F-19 | AC-78 (수정) | FILES `SaveVersionPolicy`, DWG(쓰기 형식), SHELL(저장 버전 선택: AC1021 이상만) | 2.1, 5.2 `WritableVersions`, 5.3 `UnsupportedSaveVersion` |
| F-19 | AC-107, AC-108 | FILES `SaveVersionPolicy`, SHELL(안내·버전 선택 창), DWG(`.bak` 후 상위 버전 저장, 현재 버전 갱신) | 5.3 저장 흐름 |
| F-19 | AC-109 | DWG(코드 페이지 디코딩 + AC1021 이상 쓰기), 왕복 테스트 | 2.1(SP-1 2b), 5.3, SP-4 |
| F-19 | AC-113 | FILES/DWG(`SaveAsync` 읽기 전용 차단), EDIT(`IsDirty=false`), SHELL(저장 비활성) | 3.4, 5.3 |
| F-19 | AC-79, AC-80 | DWG `SafeFileSaver`(`internal`) | 5.3 |
| F-19 | AC-81 | DWG(`LoadReport.UnreadInfoCount`), SHELL(경고) | 5.2, 5.3 "경고 대상 정보" |
| F-19 | AC-82 | SHELL, FILES | 5.3 다른 이름으로 저장 |
| F-19 | AC-83 | DWG(변경 반영 쓰기), 왕복 테스트 | 5.3, SP-1 |
| F-19 | AC-84 | DWG, 사람 수동 확인(회사 PC) | SP-1, SP-2, SP-6 |
| F-20 | AC-85, AC-86 | EDIT `CommandStack` | 5.4 |
| F-20 | AC-112 | EDIT `CommandStack`(읽기 전용 거절), SHELL(편집 명령 비활성) | 3.4, 5.4 |
| F-21 | AC-87, AC-88 | SNAP, TOOLS, CANVAS(스냅 표시), SETM(스냅 종류별 기본값) | 5.6 `SnapService`, 5.8 `SnapDefaults` |
| F-22 | AC-89 | EDIT `DeleteCommand`, DWG | 5.4 |
| F-23 | AC-90 | EDIT `MoveCommand`, TOOLS | 5.4, SP-6 |
| F-24 | AC-91 | EDIT `CopyCommand`(새 핸들), DWG | 5.4, SP-2, SP-6 |
| F-26 | AC-93 | EDIT `AddLineCommand`, TOOLS | 5.4 |
| F-30 | AC-97 | EDIT `EditTextCommand`, SHELL(문자 편집 창) | 5.4 |
| F-32 | AC-99 | EDIT `ChangeLayerCommand`, `EditSession.CurrentLayer` | 5.4 |
| F-25 | AC-121, AC-123, AC-124 | TOOLS(회전 상태 기계: 대상→기준점→각도/방향 점), SHELL(안내줄·단추) | 5.4.1 대화형 입력 |
| F-25 | AC-122, AC-125, AC-126, AC-131 | EDIT `RotateCommand`, MODEL `Entity.Rotate` | 5.4.1 표(종류별 회전), `NoChange`·`InvalidArgument` |
| F-25 | AC-127, AC-128 | EDIT(잠긴 레이어·종류 필터, `SkippedLocked`·`SkippedUnsupported`), SHELL(제외 안내) | 5.4.1 공통 검증 순서, `EmptyTarget`·`InvalidTarget` |
| F-25 | AC-129 | EDIT, DWG `EntityWriter.Update`(치수·해치·속성 블록), 사람 수동 확인(ZWCAD) | 5.4.1 표, SP-7 |
| F-25 | AC-130, AC-132 | EDIT `CommandStack`(읽기 전용 거절), TOOLS(Esc 취소), SHELL | 3.4, 5.4.1 |
| F-27 | AC-133, AC-134, AC-136, AC-137 | EDIT `AddCircleCommand`, TOOLS(원 상태 기계), SHELL | 5.4.1 `InvalidArgument`·`LayerLocked` |
| F-27 | AC-135, AC-138, AC-139 | DWG(임시→실제 핸들), EDIT, SHELL(비활성) | 3.3, 5.4.1 |
| F-28 | AC-140~AC-143 | EDIT `AddArcCommand`, GEOM `ArcGeometry.FromThreePoints` | 5.4.1 3점→호, `DegenerateGeometry`, SP-8 |
| F-28 | AC-144 | TOOLS(미리보기, 호 불가 표시) | 5.4.1 대화형 입력 |
| F-28 | AC-145~AC-147 | DWG(ARC 쓰기), EDIT, SHELL(비활성) | 3.3, 5.4.1, SP-8 |
| F-33 | AC-148, AC-151, AC-152 | SHELL(색·선종류 창, 안내문), MODEL `Linetypes`·`AvailableLinetypes` | 5.1, 5.4.1 선종류 표현 |
| F-33 | AC-149, AC-150, AC-154~AC-157, AC-159 | EDIT `ChangeColorLinetypeCommand`, MODEL `CadColor.FromIndex`, DISP `ColorResolver` | 5.4.1, 5.7 |
| F-33 | AC-153 | DWG `EntityWriter`(`ApplyStyle`·선종류 존재 검증), 사람 수동 확인(ZWCAD) | 5.3, 5.4.1, SP-9 |
| F-33 | AC-158 | EDIT `CommandStack`(읽기 전용 거절), SHELL(비활성) | 3.4 |
| F-33 | AC-160 | CMP(기존 색·선종류 판정, 변경 없음) | 5.5, 5.4.1 |
| F-39 | AC-161~AC-166 | CANVAS/TOOLS `ZoomWindowTool`(상태 기계), SHELL(안내·커서) | 5.7.1 |
| F-39 | AC-167 | CANVAS `Viewport.ZoomToWindow`(`MaxScale` 공통 한계) | 5.7.1 계산식 4, SP-10 |
| F-39 | AC-168, AC-169, AC-176 | CANVAS/SHELL(`IsEditAllowed` 비적용, 편집 도구와 상호 배제) | 5.7.1 편집과의 관계 |
| F-39 | AC-170 | CANVAS `SyncedViewport`(`Follow`) | 5.7.1 |
| F-39 | AC-171, AC-172 | CANVAS(`ZoomExtents` 기존), 성능 | 5.7.1, 9절 |
| F-38 | AC-115~AC-120 | SHELL(편집 도구 막대 구현됨) | ui-guide |
| F-38 | AC-173, AC-175 | SHELL(막대 새 단추 5개: 회전·원·호·색선종류·구역 줌), ui-designer(위치·순서·아이콘) | 5.4.1, 5.7.1 |
| F-27~F-33 | AC-174 | EDIT(O(대상 수) 명령 100ms), 로그 정책 | 9절, 8절 |
| F-40 | AC-177, AC-189, AC-197 | SHELL(`MainWindow` 오른쪽 위 언어 컨트롤 `Main.Language`, 모든 화면 공통), ui-designer(형태·식별자) | 5.10.4 |
| F-40 | AC-178, AC-180, AC-185, AC-186 | LOC(`LocalizationService`·`StringTable`·`LocalizedText`), SHELL(약한 구독·`OnLanguageChanged`) | 5.10.2, 9절, SP-11 |
| F-40 | AC-179, AC-183, AC-190 | SHELL(모든 대화상자·툴팁·`AutomationProperties.Name`은 DynamicResource, `AutomationId` 고정) | 5.10.2 |
| F-40 | AC-181, AC-182, AC-198 | SETM(`AppSettings.Language`, 즉시 저장), LOC(OS 언어 규칙), SHELL(S-8 항목 동기화) | 5.8, 5.10.1, 5.10.4 |
| F-40 | AC-184, AC-193, AC-194 | CMP(`IDiffTextFormatter` 주입), SHELL(`LocalizedDiffTextFormatter`), 서식 고정(Invariant) | 5.10.3 |
| F-40 | AC-187, AC-188 | 시험(사전 키·자리표시자·호출 키 검사) | 5.10.8 |
| F-40 | AC-191, AC-192 | SHELL(`FontUi` 토큰, 고정 폭 제거·말줄임), ui-designer(길이 예산) | 5.10.5, SP-12 |
| F-40 | AC-195, AC-196 | 로그 정책(언어 코드만), 네트워크·새 파일 없음 | 5.10.7, 8절 |
| F-31 | AC-199, AC-200, AC-223 | SHELL(메뉴·단축키 T·막대 16번째 단추, 비활성·이유 툴팁), TOOLS `AddTextTool`(시작·사전 검사), ui-designer(위치·아이콘·단축키 확정) | 5.11.5, 5.4 `IsReadOnly` 거절, 3.4 |
| F-31 | AC-201, AC-202 | TOOLS(위치 클릭·스냅·좌표 입력), SNAP | 5.11.2 `InvalidArgument`, 5.11.5 |
| F-31 | AC-203~AC-206 | CORE `TextInputRules.SanitizeContent`·`ValidateContent`, EDIT `AddTextCommand`, SHELL(입력 창·안내) | 5.11.2 `TextEmpty`·`TextTooLong`, SP-13 |
| F-31 | AC-207, AC-208 | `TextInputRules.ValidateHeight`, EDIT, TOOLS(직전 높이 세션 메모리) | 5.11.2 `InvalidHeight`, 5.11.5 |
| F-31 | AC-209~AC-211 | MODEL `TextStyleChoices`·`CurrentTextStyleName`·`TextStyleDefaults`·`TextStyleFontInfo`·`TextStyleAdvice`, DWG(`ModelMapper` 현재 스타일 읽기), DISP `FontResolver`, SHELL(스타일 목록·안내) | 5.11.3, 5.7 `FontResolver`, SP-13 |
| F-31 | AC-212, AC-213 | `CadColor.FromIndex`, EDIT `AddTextCommand`(색 0..256), SHELL(S-12 색 선택 방식 재사용) | 5.4.1 색 표현, 5.11.2 |
| F-31 | AC-214~AC-216 | `ParseAngleDegrees`·`NormalizeAngleRad`(회전 파서 재사용), SHELL(수평·수직·숫자) | 5.11.2, 5.11.5, SP-13 |
| F-31 | AC-217 | TOOLS(미리보기 오버레이), `TextEntityFactory.Build`, DISP | 5.11.5 |
| F-31 | AC-218~AC-220 | EDIT `AddTextCommand`(임시 핸들·Undo 한 단계·새 객체 선택·연속 배치 없음), 현재 레이어 | 5.11.2, 5.4 |
| F-31 | AC-221, AC-222 | DWG `EntityWriter.CreateText`·`ApplyStyle`(새 객체 경로), 왕복 시험, 사람 수동 확인(ZWCAD) | 5.11.4, SP-13, H5-1~H5-3 |
| F-31 | AC-224, AC-225 | TOOLS(Esc 취소, 도구 상호 배제, 모달 중 시작 불가) | 5.11.5 |
| F-31 | AC-226 | CMP(변경 없음, "추가" 판정) | 5.5, 5.11.2 |
| F-31 | AC-227 | EDIT(O(1) 추가), TOOLS(미리보기 한 객체) | 5.11.6, 9절 |
| F-31 | AC-228, AC-229 | LOC(문구 키 ko·en, `LocalizedText`), SHELL(언어 전환 중 상태 유지) | 5.11.5, 5.10.8 |
| F-31 | AC-230 | SHELL(`AutomationId`·키보드), ui-designer | 5.11.5 |
| F-31 | AC-231, AC-232 | EDIT(기존 명령 대상, F-30 불변), 범위 한정(TEXT 한 종류) | 5.11.1, 5.11.2 |
| F-43 | AC-283~AC-308 | CORE(`SymbolDefinition`·`BuiltinSymbols`·`AddSymbolCommand`·`EditInsertCommand`·`SymbolBlockResolver`), DWG(`ChangeApplier` 블록 정의 생성), TOOLS(`SymbolTool`·S-14), LOC | 5.14.1~5.14.3, 5.14.7, SP-14 |
| F-44 | AC-309~AC-324 | CORE(`SymbolNameRules`·`SymbolFromSelection`·`CreateSymbolReplaceCommand`), SVC(`JsonSymbolLibraryStore`·`SymbolCatalog`), TOOLS(만들기 창·`SymbolWorkWindow`), LOC | 5.14.4~5.14.6, 5.14.8 |
| F-48 | AC-390~AC-400 | CORE(`AddPolylineCommand`, `SnapService` pendingPath), TOOLS(`EditController` 폴리선 단계), CANVAS(미리보기·더블클릭) | 5.17.1~5.17.3 |
| F-49 | AC-401~AC-404 | CORE(`RectangleGeometry`, `AddPolylineCommand`), TOOLS, CANVAS | 5.17.1~5.17.3 |
| F-50 | AC-405~AC-412 | CORE(`CircleGeometry`, `AddCircleCommand`), TOOLS(`DrawModeMemory`), CANVAS | 5.17.1~5.17.3 |
| F-51 | AC-413~AC-419 | CORE(`ArcGeometry.FromCenterStartEnd`, `AddArcCommand`), TOOLS, CANVAS | 5.17.1~5.17.3 |
| F-48~F-51 | AC-420~AC-424 | DWG(기존 `EntityWriter`, 변경 없음), EDIT, SHELL(막대·메뉴·작업 창·LOC) | 5.17.2, 5.17.4, 5.17.5, SP-15 |

| F-52 | AC-435~AC-442 | CORE(`PointConstraint`), TOOLS(`ResolvePoint`·`LastPoint`·`OrthoBase`·끌기·측정), SHELL(F8·상태 표시줄) | 5.18.1, 5.18.2 |
| F-53 | AC-443~AC-452 | CORE(`SnapService`·`CurveMath`), TOOLS, CANVAS(종류별 표시), SVC(`DraftingSettings`) | 5.18.1, 5.18.2, SP-16 |
| F-54 | AC-453~AC-457 | TOOLS(`PointParser`·`EditController` 직접 거리), LOC | 5.18.3 |
| F-52, F-53 | AC-458~AC-460 | SHELL, SVC(`AppSettings`·`SnapDefaults`), CORE(성능) | 5.18.4, 5.18.5 |

- 빠진 요구: **없음**. `[2026-12-14]` F-43·F-44(AC-283~AC-324)도 위 두 줄로 연결됐다. 모든 유효 기능(F-1~F-24 중 유효, F-25~F-28, F-30, F-31, F-32, F-33, F-38, F-39, F-40)과 유효 인수 조건(AC-1~AC-91, AC-93, AC-97, AC-99, AC-105~AC-232)이 연결됐다. `[2026-12-13]` AC-115~AC-120은 이전 구현에서 연결됐으나 표에 빠져 있어 이번에 채웠다. (2026-12-12 변경: AC-78 수정, AC-107~AC-114 추가 연결)
- `[2026-12-24]` F-48~F-51(AC-390~AC-424)은 위 다섯 줄로 연결됐다. 빠진 요구 없음.
- `[2026-12-25]` F-52~F-54(AC-435~AC-460)는 위 네 줄로 연결됐다. 빠진 요구 없음. AC-460은 SP-16(Mac 참고) 통과, 기준 PC 판정 대기.
- 조건부 연결(스파이크 결과에 따라 범위가 줄 수 있음): AC-78·AC-83·AC-84·AC-109(SP-1, ZWCAD 열림 `[사람 확인 대기]`), AC-56·AC-91(SP-2, ZWCAD 개정본 핸들 `[사람 확인 대기]`), AC-19(SP-3), AC-12·AC-44(SP-4), AC-32·AC-35(SP-5), AC-90·AC-91의 DIMENSION·HATCH·속성 블록(SP-6), AC-129의 치수·해치·속성 블록 회전과 회전한 ELLIPSE·SPLINE(SP-7), AC-140~AC-145의 ARC 표현(SP-8), AC-149~AC-157의 색·선종류 쓰기(SP-9), AC-167·AC-172의 확대 한계·정밀도(SP-10), AC-178·AC-180·AC-190의 즉시 갱신 범위(SP-11), AC-192의 영어 레이아웃(SP-12).
- 요구사항에 없는 기능은 설계하지 않았다. 9.3의 복구 파일(Q-25, 다음 단계)은 설계에서 자리만 두지 않는다.

#### 다듬기 (F-55~F-58, 2026-12-25)
| AC | 담당 컴포넌트 | 설계 위치 |
|---|---|---|
| AC-461~462, AC-469~470 (F-55) | `EditController`, `OffsetGeometry` | 5.19.1, 5.19.5 |
| AC-463~468, AC-471~472 (F-55) | `OffsetGeometry`, `ModifyEntitiesCommand`, `ChangeApplier` | 5.19.1, 5.19.2, 5.19.4 |
| AC-473~478 (F-56) | 경계 수집, `TrimGeometry`, `EntityWriter` | 5.19.1~5.19.4 |
| AC-479~481 (F-57) | `ExtendGeometry` | 5.19.1 |
| AC-482~487 (F-56·F-57) | `EditController`, `HasWidth`, `ModifyEntitiesCommand` | 5.19.1~5.19.5 |
| AC-488~495 (F-58) | `MirrorGeometry`, `ModifyEntitiesCommand`, `EntityWriter` | 5.19.1, 5.19.2, 5.19.4 |
| AC-496~499 (F-55~F-58) | `EditController`, 편집 막대·메뉴, `Strings*` | 5.19.5 |
빠진 `유효` 요구 없음(AC-461~AC-499).

## 5. Core 계약 (API 목록 대신)
- 아래 시그니처는 **명세**다(구현 코드 아님). 이름은 구현 때 바뀔 수 있으나 입출력 의미와 규칙은 이 절을 따른다. 바꾸면 이 문서를 먼저 고친다.
- 공통 규칙
  - 좌표는 모두 **도면 단위 double**. 화면 좌표(float, 픽셀)는 Desktop의 캔버스 안에서만 쓴다.
  - 실패 가능한 작업은 예외 대신 결과 형식(`Success`/`Failure(ErrorCode)`)을 돌려준다. 예상하지 못한 예외만 전역 처리기로 간다.
  - 오래 걸리는 작업은 `IProgress<ProgressInfo>`와 `CancellationToken`을 받는다. `ProgressInfo { Stage, Fraction? }` — 단계(판별/읽기/변환/표시 준비/비교)와 알 수 있으면 비율.
  - 모든 작업에 `OperationId`(GUID 앞 8자리)를 붙여 로그 상관에 쓴다(서버 앱의 요청 ID에 해당).

### 5.1 도면 모델 (MODEL)
```
DrawingModel
  Header          : DrawingHeader { DwgVersion SourceVersion; DrawingUnits Units (선형 단위, 소수 자릿수, 각도 단위);
                                    string CurrentLayer; Handle HandleSeed(점검용 읽기 값, 새 핸들 발급에 쓰지 않음, 3.4); string CodePage }
  Layers          : IReadOnlyDictionary<string, Layer>   // 이름 대소문자 무시
  Blocks          : IReadOnlyDictionary<string, BlockDefinition>
  ModelSpace      : EntityCollection                      // 그리기 순서 유지
  Layouts         : IReadOnlyList<Layout> { Name, TabOrder, EntityCollection PaperSpace }
  TextStyles      : IReadOnlyDictionary<string, TextStyle { Name, FontFile, BigFontFile, TrueTypeFamily?, WidthFactor, Oblique }>
  CurrentTextStyleName : string?                          // [2026-12-13 추가, 5.11.3] 도면의 현재 문자 스타일 이름, 읽기 실패·없는 이름이면 null. TextStyleChoices()는 5.11.3
  Linetypes       : IReadOnlyList<string>                  // [2026-12-13 추가, 5.4.1] 도면에 정의된 선종류 이름(ByLayer·ByBlock 제외). AvailableLinetypes() = ByLayer·ByBlock·Continuous + Linetypes
  Extents(space)  : Extents2                               // 표시 대상만
  Find(Handle)    : Entity?

Layer        { Name, Color, Linetype, IsOn, IsFrozen, IsLocked, Handle }
BlockDefinition { Name, BasePoint, IsAnonymous, IsXref, XrefPath?, EntityCollection Entities, Handle }
Handle       : 64비트 값 형식, 16진 문자열 표시 (DWG 핸들 그대로). IsTemporary = 최상위 비트 1인 임시 ID(저장 전 새 객체, 3.3). 임시 ID는 파일에 쓰이지 않음
CadColor     : ByLayer | ByBlock | Aci(1..255) | TrueColor(r,g,b)

Entity (불변 레코드, 공통): Handle, Layer, Color, Linetype, EntityKind Kind
  LineEntity        Start, End
  CircleEntity      Center, Radius
  ArcEntity         Center, Radius, StartAngle, EndAngle (라디안, 반시계)
  PolylineEntity    Vertices[(Point, Bulge)], IsClosed, Source(Lw|Polyline2D), Elevation
  EllipseEntity     Center, MajorAxis, RatioMinor, StartParam, EndParam
  SplineEntity      Degree, ControlPoints, Knots, Weights?, FitPoints?, IsClosed
  TextEntity        Text, Insert, Height, Rotation, WidthFactor, Oblique, Style, HAlign, VAlign, AlignPoint?
  MTextEntity       RawText(서식 코드 포함), Insert, Height, RefWidth, Rotation, Attachment, Style
  InsertEntity      BlockName, Insert, Scale(x,y), Rotation, Attributes[(Tag, Value, TextEntity 형상)]
  HatchEntity       PatternName, IsSolid, BoundaryLoops[폴리선 근사 경로]
  PointEntity       Position                                      // F-46, 5.16
  SolidEntity       Vertices[3|4](DXF 저장 순서, Outline = 1-2-4-3)  // F-46, 5.16
  DimensionEntity   DimKind, DefinitionPoints, Measurement, TextOverride?, BlockName(익명 *D), BlockOffset, BlockRotation(누적 회전, 기본 0, 5.4.1)
  UnsupportedEntity SourceTypeName, Bounds?            // 표시·편집 안 함, 개수 집계·손실 경고용
```
- 엔티티는 **불변 레코드**다. 편집은 레코드를 새로 만들어 모델에서 바꿔 끼운다(Undo가 단순해지고 비교·표시 캐시와 공유가 안전).
- 3D 객체·래스터·OLE·프록시는 `UnsupportedEntity`로 들어오고 `LoadReport`에 종류별 개수가 남는다(AC-33).
- 블록 중첩 깊이 상한 32, 순환 참조는 끊고 경고(보안 7절).

### 5.2 열기·저장 서비스 (FILES / DWG)
```
interface IDrawingFileService
  Task<ProbeResult> ProbeAsync(string path, CancellationToken ct)
      → ProbeResult { DwgVersion? Version; long SizeBytes; bool IsReadable; ErrorCode? Error }
        // 앞 6바이트로 형식 판별, 크기, 읽기 공유 가능 여부. 전체를 읽지 않는다.
  Task<OpenResult> OpenAsync(string path, OpenOptions options, IProgress<ProgressInfo> progress, CancellationToken ct)
      OpenOptions { bool RetainForSave = true; TimeSpan Timeout = 120s; bool SizeWarningAccepted }
      → OpenResult.Success { DrawingDocument Document; LoadReport Report }
      | OpenResult.Failure { ErrorCode Code; string? FileName }
  IReadOnlyList<DwgVersion> WritableVersions { get; }       // [AC1021, AC1024, AC1027, AC1032] (SP-1 확정, AC1015·AC1018은 열기 전용)
  DwgVersion DefaultSaveVersion { get; }                    // 기본 AC1032 [가정, ZWCAD 2024 열림 사람 확인 대기]. 실패 시 AC1027 → AC1024
  Task<SaveResult> SaveAsync(DrawingDocument doc, SaveRequest request, CancellationToken ct)
      // [구현 반영] 호출한 동기화 문맥에서 이어진다(문서 상태 변경은 호출 스레드에서). 파일 쓰기·재읽기 구간만 백그라운드.
      // 동기화 문맥 없는 호출자는 풀 스레드에서 이어지므로 단일 스레드 사용을 호출자가 보장해야 한다(현재 호출자는 모두 Desktop ViewModel, UI 스레드). 5.3, 3.5

DrawingDocument { DrawingModel Model; SourceInfo Source { FullPath, Version, LastWriteUtc };
                  IFormatSession? FormatSession (어댑터 소유, 불투명); EditSession Edit }
                  // Edit.IsReadOnly / Edit.ReadOnlyReason: 열 때 HANDSEED 점검 결과 (3.4). Source.Version은 저장 성공 시 저장한 버전으로 갱신(AC-108)
LoadReport { DwgVersion Version;
             IReadOnlyDictionary<string,int> SkippedEntities;   // 종류 → 개수 (AC-33)
             IReadOnlyList<string> ExternalReferences;           // 파일 이름만 (AC-37)
             int UnreadInfoCount;                                // 저장 시 사라질 수 있는 정보 수 (AC-81)
             IReadOnlyList<string> FontsUsed;                    // 스타일 글꼴 이름 (AC-45)
             ReadOnlyReason? ReadOnlyReason;                     // null=편집 가능. HandleSeedInvalid | HandleCheckFailed (AC-110, 3.4) }
```
- 열기 규칙
  - 파일은 `FileShare.ReadWrite`(다른 프로그램이 쓰는 중이어도 읽기 허용)·읽기 전용으로 연다. 원본에 쓰지 않는다(AC-5, AC-53). 수정 일시도 바꾸지 않는다.
  - 다른 프로그램이 읽기를 막으면 `FileLocked`(AC-6).
  - 크기 > 200MB면 `ProbeResult`에서 경고를 띄우고, 사용자가 계속을 고르면 `SizeWarningAccepted=true`로 연다(AC-34).
  - 시간 제한 120초 초과 → `OpenTimeout`(AC-35). 취소 → `Cancelled`(AC-4). 둘 다 이전 문서 상태를 건드리지 않는다(새 문서는 성공 후에만 교체).
  - ACadSharp가 읽기 중 취소를 지원하지 않으면 백그라운드 작업 결과를 버리는 방식으로 처리한다. 버려진 작업이 남기는 부하가 크면 작업자 프로세스로 분리(SP-5).
  - 진행 표시: 읽기 단계의 비율을 라이브러리가 주지 않으면 그 단계는 "읽는 중"(비율 없음), 변환·표시 준비 단계는 비율로 보인다 [스파이크 확인].
- **비교 설정(S-5)의 선택 즉시 사전 확인** (승인 후 보완, ui-guide R-2). 새 계약은 없고 기존 `ProbeAsync`를 쓰는 흐름 합의다.
  1. A 또는 B 경로가 정해지면(찾아보기·끌어다 놓기·A·B 바꾸기·초기값 채우기) 그 쪽만 백그라운드로 `ProbeAsync`를 부른다. 경로가 다시 바뀌면 이전 호출을 취소하고 결과를 버린다(마지막 경로의 결과만 표시). 앞 6바이트·크기·공유 열기만 보므로 수십 ms 수준이며 진행 대화상자를 띄우지 않는다.
  2. 결과별 S-5 표시: `UnsupportedVersion`·`CorruptFile`(형식 판별 실패)·`FileNotFound`·`FileLocked` → 해당 입력란 아래 인라인 오류, `[비교]` 비활성. 200MB 초과 → 인라인 경고(`warn.FileTooLarge` 문구)만 띄우고 `[비교]`는 활성이며, 경고가 보이는 상태에서 `[비교]`를 누르면 계속을 고른 것으로 보고 `SizeWarningAccepted=true`로 연다 `[가정]`(AC-34의 "계속/취소" 선택을 인라인 경고 + 비교/취소 버튼으로 충족. ui-designer가 확인 대화상자를 원하면 그 방식으로 바꾼다).
  3. `[비교]` 활성 조건은 ui-guide S-5 조건 + 두 파일 모두 Probe 성공(또는 크기 경고만). Probe가 아직 끝나지 않았으면 `[비교]`는 비활성으로 두고 입력란에 "확인 중…"을 표시한다.
  4. Probe는 선택 시점의 사전 확인일 뿐이다. 비교를 시작할 때 `OpenAsync`가 같은 검사를 다시 하므로(파일이 그 사이 바뀌거나 잠길 수 있음), 그때 실패하면 기존 AC-51 흐름(A/B 표시 오류 → S-5)으로 처리한다.
  5. S-1·S-4의 일반 열기는 지금처럼 열기 직전에 `ProbeAsync` → 필요 시 `confirm.FileTooLarge` → `OpenAsync` 순서다.
- 오류 코드(`ErrorCode`): `UnsupportedVersion`, `CorruptFile`, `FileLocked`, `FileNotFound`, `FileTooLarge`(경고), `OpenTimeout`, `Cancelled`, `OutOfMemoryGuard`, `SaveFailed`, `SaveTargetReadOnly`, `UnsupportedSaveVersion`, `DocumentReadOnly`(신규: 읽기 전용 도면에 편집·저장 시도, 3.4), `DegenerateGeometry`·`LinetypeNotFound`(2026-12-13 신규, 5.4.1), `TextEmpty`·`TextTooLong`·`InvalidHeight`·`TextStyleNotFound`(2026-12-13 신규, 5.11.2), `SessionCorrupted`(신규: 저장 중 `Add` 예외로 문서가 오염되어 이 세션의 저장을 모두 거부, 3.3. 닫고 다시 열어야 함), `SameFile`(비교), `Unexpected`. 사용자 문구는 ui-guide 문구 사전이 코드별로 정한다.
  - **`[구현 반영]` 편집 명령 거절용 코드 6개**(`ErrorCode`에 추가, 5.4 공통 규칙을 코드로 표현. 모두 `EditResult.Rejected(code)`로만 돌아가며 모델·`PendingSaveHandles`·Undo 스택은 바뀌지 않는다):
    | 코드 | 의미 | 발생 조건 |
    |---|---|---|
    | `EmptyTarget` | 명령 대상이 없다 | 대상이 비었거나 전부 잠긴 레이어·없는 핸들이라 걸러짐(삭제·이동·복사·레이어 변경). 문자 수정 대상 핸들이 없음. `Undo`/`Redo`가 비어 있을 때도 이 코드 |
    | `LayerLocked` | 잠긴 레이어에는 객체를 추가할 수 없다 | `AddLineCommand`·`AddCircleCommand`·`AddArcCommand`의 현재 레이어가 잠김. (이동·복사·레이어 변경의 **대상** 레이어로 잠긴 레이어를 고르는 것은 허용 `[가정]`) |
    | `LayerNotFound` | 레이어가 모델에 없다 | `SetCurrentLayer`·`ChangeLayerCommand`·`AddLineCommand`가 없는 레이어 이름을 받음 |
    | `InvalidTarget` | 이 명령으로 편집할 수 없는 종류 | `EditTextCommand` 대상이 문자·여러 줄 문자가 아님 등. `[2026-12-13]` `RotateCommand` 대상이 전부 회전 불가 종류(미지원·SP-7로 제외된 종류) |
    | `InvalidArgument` | 입력값 오류 | 좌표·변위가 유한하지 않음(NaN·무한대), 길이 0인 선, 복사에서 유한하지 않은 변위. `[2026-12-13]` 원 반지름 ≤ 0 또는 > 1e9, 회전각·기준점 비유한, 색 번호 0~256 밖, 색·선종류 둘 다 null |
    | `NoChange` | 바뀌는 것이 없다 | `EditTextCommand`의 새 내용이 현재와 같음. `[2026-12-13]` `RotateCommand`의 각도가 2π의 정수배, `ChangeColorLinetypeCommand`의 값이 모든 대상에서 이미 같음 |
    | `DegenerateGeometry` | 기하가 성립하지 않는다 | `[2026-12-13 신규]` `AddArcCommand`의 세 점이 한 직선(0.001 이하)·점 겹침(0.001 이하)·외접 반지름 > 1e9 |
    | `LinetypeNotFound` | 선종류가 도면에 없다 | `[2026-12-13 신규]` `ChangeColorLinetypeCommand`의 이름이 `AvailableLinetypes`에 없음(**명령 단계 전용**. 저장 준비 단계의 같은 검증은 `ApplyException` → `SaveFailed`, 5.3·5.4.1) |
    UI는 이 코드로 상태 표시줄·명령 안내줄 문구를 고른다(사용자 문구는 ui-guide). 사용자에게 오류 대화상자로 보이는 코드가 아니다.
  - `UnsupportedSaveVersion`(변경): 사용처는 **`SaveAsync`가 `request.Version ∉ WritableVersions`일 때 돌려주는 방어용 실패 하나뿐**이다(예: 원본 AC1015로 `Ctrl+S`를 UI가 선택 창 없이 그대로 호출한 경우, 다른 이름으로 저장에 AC1018을 넘긴 경우). 정상 흐름에서는 UI가 `SaveVersionPolicy`로 먼저 걸러 이 오류가 사용자에게 보이지 않는다. 열기 쪽 `UnsupportedVersion`(AC1014 이하·AC1032 초과, AC-31)과 이름·용도가 다르므로 섞지 않는다.
  - `DocumentReadOnly`는 사용자 오류가 아니라 UI 비활성이 새어 나갔을 때의 최종 방어 코드다(문구 사전에는 일반 안내로 둠).
- **어댑터 읽기 주의 (SP-1 반영, 구현·SP-5 확인)**
  1. **`Arc`는 `Circle`의 하위 클래스**다. 매퍼는 `Arc`를 `Circle`보다 먼저 검사한다(순서를 바꾸면 호가 원으로 들어옴). 같은 이유로 상속 관계가 있는 형식은 구체 형식부터 매핑하고, 매핑 순서를 테스트로 고정한다.
  2. **블록 안 `*D…`(치수 익명 블록) 내부 객체**(LINE·POINT·SOLID·MTEXT)와 **종이 공간 `VIEWPORT`**, 블록 안 `ATTDEF`가 모형 공간 객체와 섞여 보인다. 매퍼는 모형 공간 직접 소유 객체만 최상위 엔티티로 만들고, `*D…`는 `BlockDefinition(IsAnonymous)`으로, 종이 공간은 `Layout`으로 분리한다. VIEWPORT는 그리지 않는다(경고 집계 대상 아님 `[가정]`, 화면 객체가 아니라 배치 도구).
  3. **미지원 객체 집계(AC-33, AC-81)**: `DwgReaderConfiguration`은 `KeepUnknownEntities=False`, `KeepUnknownNonGraphicalObjects=False`가 기본이라 **미지원 객체가 알림 없이 조용히 버려질 수 있다**(SP-1 1단계, 이번 시험 파일에는 그런 객체가 없어 미확인). 설계: 읽기 설정을 `KeepUnknownEntities=true`로 두고 `OnNotification`도 수집해, 들어온 `UnknownEntity`를 `UnsupportedEntity`(종류 이름)로 집계한다. 아래는 구현·SP-5에서 **실제 프록시·3D 솔리드·MLEADER가 든 파일로 확인** `[스파이크 확인]`: (a) `true`일 때 종류 이름을 얻을 수 있는가 (b) `false`일 때 알림으로 개수라도 얻을 수 있는가 (c) `true`로 읽은 객체를 쓸 때 DwgWriter가 안전하게 보존하는가(보존하면 AC-81의 `UnreadInfoCount`에서 뺄 수 있음, 못하면 손실로 셈). 어느 방법으로도 종류·개수를 얻지 못하면 요구 AC-33을 "미지원 객체가 있을 수 있음" 일반 경고로 조정하도록 팀장에게 올린다.

### 5.3 저장 (FILES `SafeFileSaver` + DWG 반영기)
```
SaveRequest { string TargetPath; DwgVersion Version; bool IsSaveAs; bool LossWarningAccepted }
SaveResult.Success { string SavedPath; DwgVersion SavedVersion; bool BackupCreated; int RemappedHandleCount }   // HandleRemap 맵은 반영 시점에 EditSession에 이미 적용됨(3.3). 개수는 로그·테스트용
SaveVersionPolicy.Resolve(DwgVersion sourceVersion, bool isSaveAs) → { DwgVersion InitialVersion; bool NeedsVersionChoice; bool ShowDowngradeNotice }
         // 원본 ∈ WritableVersions (AC1021 이상) → (원본, 선택 창 없음). isSaveAs여도 같다: 다른 이름으로 저장도 원본 형식 그대로가 제안값 [가정, ui-guide Q-19], AC-78
         // 원본 ∈ {AC1015, AC1018} → (DefaultSaveVersion, 선택 창 필요, 안내 "한글 등 문자를 보존하지 못해 더 높은 형식으로 저장" AC-107). isSaveAs 여부와 무관
         // 선택 창이 열리는 경우는 이 하나뿐이다. isSaveAs는 대상 경로·.bak 처리에만 영향을 준다
         | SaveResult.Failure { ErrorCode Code }      // 원본은 저장 전과 같음 보장
         | SaveResult.NeedsConfirmation { int UnreadInfoCount }   // AC-81: UI가 3지선다 후 다시 호출
```
- 순서 `[구현 반영: 스레드 구분 추가, 리뷰 r1 B1·R2 수정]`. 표시 **[UI]** 는 호출 스레드(UI)에서 실행하고 **[BG]** 만 백그라운드 `Task`다.
  - (0) **[UI]** `SavePreconditions`: `doc.Edit.IsReadOnly`면 `Failure(DocumentReadOnly)`, `request.Version ∉ WritableVersions`면 `Failure(UnsupportedSaveVersion)`(3.4, 5.2). 세션이 오염됐으면 `Failure(SessionCorrupted)`. 대상 파일이 읽기 전용 속성이면 `Failure(SaveTargetReadOnly)`.
  - (1) **[UI]** 덮어쓰기(`!IsSaveAs`)이고 `UnreadInfoCount > 0`이며 `LossWarningAccepted=false`면 `NeedsConfirmation`.
  - (2) **[UI]** 어댑터가 손댄 핸들을 문서에 반영(3.3). 새 객체는 `Add` 직후 실제 핸들을 읽어 `EditSession.ApplyHandleRemap`으로 Core 모델·Undo 스택·`PendingSaveHandles`·선택 ID를 바꾼다. 저장 버전이 원본과 다르면 `Header.Version`을 대상 버전으로 바꾼다(SP-1 2단계 방식). 쓰기 전 읽을 수 있는 모델 공간 객체 수(`UnknownEntity` 제외)를 센다. `[2026-12-13]` 이 단계의 **문서를 건드리지 않는 준비**에서 보류 엔티티의 선종류 이름이 도면 `LineTypes`(또는 ByLayer·ByBlock)에 있는지 검사한다(5.4.1). 없으면 `ApplyException` → `SaveFailed`이고 문서·원본은 그대로. 회전·색 변경으로 생기는 추가 `Update` 작업(호 각도·문자 회전·치수 `UpdateBlock()` 등)도 이 단계(UI 스레드)에서 하므로 보류 핸들이 많을 때 UI 점유 시간이 늘 수 있다(16절, 측정 M-5와 함께).
  - (3) **[BG]** 같은 폴더에 숨김 임시 파일(`~<이름>.<무작위>.tmp`)로 쓰고 디스크에 flush.
  - (4) **[BG]** 임시 파일을 다시 열어 **검증**: 형식 판별 + **객체 수 확인**. `[구현 반영]` "객체 수 확인"은 **모델 공간 엔티티 수 비교**이며, ACadSharp가 읽을 수는 있어도 해석하지 못하는 `UnknownEntity`는 쓰기 전·재읽기 후 **양쪽에서 제외**한다. 수가 다르면(예: 쓴 뒤 사라지는 객체) `SaveFailed`이고 원본은 그대로다. 근거: 쓰기 손실을 파일 교체 전에 잡는다(리뷰 R2). 알려진 한계: ACadSharp가 읽지만 쓰지 못하는 객체(OLE 등)가 든 도면은 모든 저장이 `SaveFailed`가 될 수 있다(리뷰 Q4, 실제 도면 표본 확인 필요 `[사람 확인 대기]`).
  - (5) **[BG]** 이번 세션에서 이 대상 경로의 `.bak`을 아직 만들지 않았고 원본이 있으면 대상 **전체 파일 이름 뒤에 `.bak`을 붙인 이름**(예: `a.dwg.bak`)으로 복사(AC-80, 기존 `.bak`은 덮어씀 `[가정]`). 세션 기록(`BackedUpPaths`)은 경로 단위라 다른 이름으로 저장한 새 경로도 그 뒤 덮어쓰기에서는 `.bak`을 만들지 않는다(리뷰 N1, 의도된 동작, AC-80).
  - (6) **[BG]** `File.Replace`(대상이 있을 때)/`File.Move`로 원본과 교체.
  - (7) **[BG]** 실패하면 임시 파일을 지우고 원본은 그대로(AC-79). 실패·취소 때 `Header.Version`과 `.bak` 기록은 되돌린다. (2)에서 문서에 이미 반영된 객체는 문서에 남지만 같은 상태로 맞추는 동작이므로 재저장 때 중복 `Add`가 없다(3.3, 리뷰 R3).
  - (8) **[UI]** 성공 후: `EditSession.MarkSaved()`(저장 기준점·`PendingSaveHandles` 정리), `Header.SourceVersion`·`Source`(경로·버전·수정 일시) 갱신. 취소는 `Failure(Cancelled)`, 그 밖의 예외는 `SaveFailed`.
  - 파일 쓰기·재읽기가 도는 동안 호출부(UI)가 입력을 막으므로(3.5) 백그라운드는 Core 상태를 읽지도 바꾸지도 않는다. (2)와 (8)은 UI 스레드를 점유하므로 대량 복사 뒤 저장에서 UI 멈춤 가능성이 있다(리뷰 N8, 기준 PC 측정 M-5, 16절).
- 다른 이름으로 저장(AC-82): 대상이 새 경로, 원본은 건드리지 않고 이후 `Source.FullPath`가 새 경로로 바뀐다.
- 저장 성공 후 `EditSession`의 저장 기준점이 현재 Undo 위치로 바뀐다(위 (8), UI 스레드). Undo 스택은 지우지 않는다(AC-86).
- **원본 AC1015·AC1018 저장(AC-107~AC-109)**: `Ctrl+S`는 `SaveVersionPolicy`가 `NeedsVersionChoice`를 돌려주므로 UI가 안내와 함께 저장 버전 선택 창(AC1021 이상, 기본 `DefaultSaveVersion`)을 연다. 덮어쓰기를 고르면 위 (5)에서 원본이 `.bak`으로 먼저 보관되고 같은 파일명으로 선택한 버전으로 저장된다(AC-108). 다른 이름으로 저장이면 원본은 바뀌지 않는다(AC-82). **저장 성공 후 `DrawingDocument.Source.Version`과 `Header.SourceVersion`을 저장한 버전으로 갱신**해 이후 `Ctrl+S`는 같은 버전으로 곧바로 저장되고 제목·상태 표시도 새 버전을 보인다(AC-108). 저장 중 `?` 치환이 없도록 AC1021 이상(UTF-16)으로만 쓰며, 열 때 한글이 정상 디코딩되는지는 SP-4가 확인한다(AC-109).
- **경고 대상 정보 정의(AC-81, SP-1 3단계 근거)**: `UnreadInfoCount`는 "저장하면 사라지거나 바뀔 수 있고 사용자가 알아야 하는 정보"의 개수이며, SP-1 왕복 시험으로 아래처럼 나눈다. (저장 대상이 AC1021 이상으로 제한되어 AC1015 저장 때만 생기던 손실은 대상에서 빠졌다.)
  | 구분 | 항목 | 근거 |
  |---|---|---|
  | **경고 대상 (개수에 셈)** | 읽을 때 건너뛴 미지원 객체(프록시·알 수 없는 객체·응용 프로그램 객체: 3D 솔리드, MLEADER 등) 중 쓰기에서 보존되지 않는 것 | SP-1 3단계: 실제 파일로 **검증하지 못함** `[스파이크 확인]`(5.2 어댑터 주의 3). 보존 여부가 확인되면 보존되는 것은 뺀다 |
  | **경고 대상 (목록 안내)** | 해치↔경계 연관 반응자: `IsAssociative`·경계 객체는 유지되나 경계 `Reactors`가 0이라 ACadSharp가 역참조를 관리하는지 불명. ZWCAD에서 경계 이동 시 해치가 따라오는지 `[사람 확인 대기]` | SP-1 3단계 |
  | 경고 제외 (모양·값 불변, 정보성) | 스플라인 `KnotParametrization` Chord→Custom (AC1021·AC1024 저장 때만, 제어점·매듭 좌표 그대로) | SP-1 2단계 |
  | 경고 제외 | 코드 페이지 문자열 소문자 표기, 선종류 목록 순서, 읽은 뷰포트 `ScaleFactor` 표기 | SP-1 2단계 |
  | 보존 확인됨 (경고 안 함) | 사용자 사전·XRECORD·XDATA·그룹·레이아웃·종이 공간 뷰포트·치수 스타일·치수 객체와 `*D` 블록·문자 스타일·레이어 상태·BYBLOCK/BYLAYER 색·블록 정의·엔티티 투명도(AC1018 이상) | SP-1 3단계(ACadSharp가 쓴 가상 도면 기준) |
  | 판단 불가 | 요약 정보(SummaryInfo): 시험 값이 비어 있었음 | SP-1 3단계 |
  - 위 정의는 **ACadSharp가 만든 가상 도면**으로 얻은 것이다. 실제 ZWCAD 도면에서의 손실은 FX 판(c)(사람이 ZWCAD에서 같은 내용으로 그린 도면)으로 다시 확인해야 확정된다 `[사람 확인 대기]`.
- 레이어의 화면 표시 상태(AC-22)는 모델이 아니라 `ViewVisibility`에 있으므로 저장되지 않는다.

### 5.4 편집 명령과 Undo (EDIT / TOOLS)
```
interface IEditCommand { string Name; EditResult Execute(DrawingModel m); void Undo(DrawingModel m);
                         IReadOnlyCollection<Handle> TouchedHandles;
                         void RemapHandles(IReadOnlyDictionary<Handle,Handle> map);                       // 명령이 쥔 임시 핸들 교체
                         void RemapDimensionBlocks(IReadOnlyDictionary<Handle,DimensionBlockInfo> blocks) } // 기본 구현은 아무 일 안 함
EditResult   { ErrorCode? Error; IReadOnlyCollection<Handle> Handles; bool IsSuccess; Ok(handles) | Rejected(code) }   // [구현 반영]
CommandStack { EditResult Execute(cmd); EditResult Undo(); EditResult Redo(); bool CanUndo/CanRedo; int UndoCount/RedoCount;
               int Capacity = 100 (DefaultCapacity, 설정 최소 MinimumCapacity=50); event Changed }   // [구현 반영] Undo/Redo도 EditResult를 돌려줌, 스택이 비면 Rejected(EmptyTarget)
EditSession  { DrawingModel Model; CommandStack Stack; SelectionSet Selection; bool IsDirty; string CurrentLayer;
               IReadOnlySet<Handle> PendingSaveHandles; IReadOnlyDictionary<Handle,Handle> CopySources;   // 복사본 임시 핸들 → 원본 핸들(어댑터가 Clone 원본으로 씀)
               bool IsReadOnly; ReadOnlyReason? ReadOnlyReason;          // 3.4. 읽기 전용이면 Stack.Execute가 DocumentReadOnly로 거절
               EditResult SetCurrentLayer(string layer);                 // [구현 반영] Undo·IsDirty 대상 아님. 읽기 전용이면 DocumentReadOnly, 없는 레이어면 LayerNotFound
               void MarkSaved();
               Handle NewTempId();                                       // 임시 ID 발급. 파일 핸들은 어댑터가 Add 때 정함(3.3)
               void ApplyHandleRemap(IReadOnlyDictionary<Handle,Handle> map);   // 어댑터가 Add 직후 호출. 모델·Undo 스택·PendingSaveHandles·선택의 ID 교체
               void ApplyDimensionBlocks(IReadOnlyDictionary<Handle,DimensionBlockInfo> blocks) }  // [구현 반영] 저장 뒤 복사한 치수의 새 *D 블록 반영(변경 표시·Undo 단계 영향 없음)

명령 (1차 범위 + 2026-12-13 확장 4종 + 문자 추가 1종)
  DeleteCommand(handles)                       F-22 / AC-89
  MoveCommand(handles, Vector2 delta)                      F-23 / AC-90   — 다른 속성 그대로
  CopyCommand(EditSession session, handles, Vector2 delta) F-24 / AC-91   — 새 객체는 임시 ID(session.NewTempId, 저장 때 실제 핸들로 교체), 속성 같음, 블록 속성(ATTRIB)도 임시 ID. 복사본→원본 핸들을 session에 기록(CopySources)
  AddLineCommand(EditSession session, Point2 a, Point2 b) F-26 / AC-93   — 생성 시점의 현재 레이어(session.CurrentLayer)에 임시 ID로 추가
  EditTextCommand(handle, string newText)                  F-30 / AC-97   — 내용만 바뀜(TEXT·MTEXT만)
  ChangeLayerCommand(handles, string layer)                F-32 / AC-99
  RotateCommand(handles, Point2 pivot, double angleRad)                              F-25 / AC-121~AC-132 — 5.4.1
  AddCircleCommand(EditSession session, Point2 center, double radius)                F-27 / AC-133~AC-139 — 5.4.1
  AddArcCommand(EditSession session, Point2 start, Point2 mid, Point2 end)           F-28 / AC-140~AC-147 — 5.4.1
  ChangeColorLinetypeCommand(handles, int? colorIndex, string? linetype)             F-33 / AC-148~AC-160 — 5.4.1
  AddTextCommand(EditSession session, Point2 insert, string text, double height, double rotationRad, string styleName, int colorIndex)   F-31 / AC-199~AC-232 — 5.11
  EditSession.SetCurrentLayer(layer)                       AC-99           — 명령이 아님: Undo 대상 아님, 헤더 CLAYER로 저장 [가정]
  // 6종 명령의 Name: Delete, Move, Copy, AddLine, EditText, ChangeLayer. 확장 4종: Rotate, AddCircle, AddArc, ChangeColorLinetype(5.4.1).   [구현 반영] CopyCommand·AddLineCommand는 임시 ID 발급 때문에 생성자가 EditSession을 받는다.
```
- 읽기 전용(3.4): `CommandStack.Execute`·`Undo`·`Redo`와 `SetCurrentLayer`는 `EditSession.IsReadOnly`면 아무것도 바꾸지 않고 `EditResult.Rejected(DocumentReadOnly)`를 돌려준다.
- 공통 규칙: 잠긴 레이어의 객체는 명령 대상에서 뺀다(AC-27, 요구 6.4 공통). 대상이 비면 `Rejected(EmptyTarget)`(5.2의 거절 코드 표). 모든 명령은 `TouchedHandles`를 `PendingSaveHandles`에 더한다(Undo·Redo 때도). `[구현 반영]` 잠긴 레이어 규칙: 잠긴 레이어의 **객체**는 이동·복사·삭제·문자 수정·레이어 변경에서 제외하지만, 이동한 객체를 잠긴 레이어로 **옮기는** 것(레이어 변경의 대상 레이어)은 허용한다 `[가정]`. 잠긴 레이어에 선 그리기는 `LayerLocked`.
- **`EditSession.ApplyHandleRemap`과 선택 `[구현 반영, 리뷰 N2]`**: 선택에 걸린 핸들이 대응표에 **실제로 있어 바뀐 경우에만** `Selection.Changed`를 발생시킨다(선택이 비었거나 대응 대상이 아니면 이벤트 없음). 근거: 불필요한 `Changed`가 속성 패널·캔버스 갱신을 일으키고 저장 경로에서 UI 핸들러를 부르기 때문. 이 호출은 UI 스레드에서만 한다(3.5).
- **저장 대기 핸들 `[구현 반영]`**: `PendingSaveHandles`는 읽기 전용 집합으로 노출되고 변경은 Core 안에서만(명령 실행·Undo·Redo·`ApplyHandleRemap`·`MarkSaved`).
- 대화형 입력(TOOLS): 각 도구는 `PointRequested(prompt) → Point 입력(클릭/스냅/좌표 입력 상자) → … → Completed(cmd) | Cancelled`의 상태 기계다. Esc는 어느 단계에서든 취소. UI는 포인터 좌표를 도면 좌표로 바꿔 넘기기만 한다.
- MTEXT 내용 수정: 서식 코드가 없는 MTEXT는 일반 문자로 편집, 서식 코드가 있으면 서식 코드를 그대로 보여 주는 원문 편집으로 연다 `[가정]`(15절 6번).
- **치수·해치 반영 규칙 (SP-1 5단계 선행 사실, SP-6 입력)**: 어댑터 반영기에서 지킬 규칙이며 SP-6이 ZWCAD 표시까지 확인한다 `[스파이크 확인]`.
  - 치수 **이동**: `ApplyTransform`만으로는 정의점만 움직이고 `*D` 블록 도형은 제자리에 남는다. 이동 뒤 **`UpdateBlock()`을 호출해야** 블록 도형이 따라 움직인다(쓰고 읽어도 유지). **`[SP-7로 정정]` 그러나 반지름·각도 치수에서는 `UpdateBlock()`이 틀린 `*D`를 만들거나 아무것도 만들지 않으므로 이동도 `*D` 내부 도형 직접 변환으로 바꾼다(5.4.1 "함께 고칠 기존 결함").**
  - 치수 **복사**: `Clone()`한 치수는 원본과 **같은 `*D` 블록 객체를 공유**한다. 그대로 `UpdateBlock()`하면 원본 치수도 같이 움직인다. 순서는 **`Clone()` → `Block = null` → 이동 → `Add` → `UpdateBlock()`**이다(원본 `*D141` 유지, 새 `*D169` 생성 확인). 복사본의 익명 블록 이름은 `Add` 때 정해지므로 대응표에 블록 이름도 포함한다.
  - Core 표시: 이동·복사한 `DimensionEntity`가 그려질 도형이 Core 안에서도 따라가야 한다. 후보 (a) `DimensionEntity`에 블록 도형용 오프셋 필드, (b) 이동·복사 때 Core가 새 익명 블록 정의 사본을 만듦(어댑터 결과와 같은 구조). SP-6에서 정한다 `[스파이크 확인]`.
  - 해치: `ApplyTransform`으로 경계 좌표 이동은 확인됨. 연관 해치의 경계↔해치 따라옴은 불명(5.3 경고 대상 정보)이고 SP-6·사람 확인 몫이다.
- 이동·복사 대상 종류: AC-8의 12종 전부. 단 DIMENSION·HATCH·속성 블록은 SP-6 결과에 따라 제외될 수 있다. SP-6이 실패하면 DIMENSION·HATCH를 이동·복사 대상에서 빼는 것을 승인 ①(2026-12-12)에서 허용했다(속성 블록은 SP-6 결과를 보고 다시 판단).

#### 5.4.1 확장 편집 명령: 회전·원·호·색선종류 (2026-12-13 추가, auto dev, 재승인 대상)
기존 패턴을 그대로 쓴다: Core 명령 + `CommandStack` 한 단계 + 불변 레코드 교체(Undo는 원본 레코드 복원) + 임시 핸들(새 객체)·`ApplyHandleRemap`. 새 구조는 없다. 새 명령은 모두 `IsReadOnly`면 `CommandStack`이 `DocumentReadOnly`로 거절한다(3.4). 네트워크 통신이 없고 로그에 도면 내용(좌표·문자)을 남기지 않는다(AC-174, 8절 원칙 그대로).

**공통 검증 순서**(모든 새 명령): ① 인자가 유한한지(`InvalidArgument`) → ② 대상 필터(모형 공간 + 잠기지 않은 레이어, `CommandHelpers.EditableTargets`; 비면 `EmptyTarget`) → ③ 종류 필터(회전만, 아래 표; 지원 종류가 하나도 없으면 `InvalidTarget`) → ④ 변경 없음(`NoChange`) → ⑤ 적용. 필터로 빠진 객체 수는 UI 안내용으로 `EditResult` 형식을 바꾸지 않고 **명령의 읽기 속성**(`SkippedLocked`, `SkippedUnsupported`(종류별 개수))으로 돌려준다 `[가정]`(근거: AC-127·128의 "제외 개수·종류 안내"를 충족하면서 `EditResult`·`CommandStack` 계약을 건드리지 않는다. `Execute` 성공 직후 UI가 읽는다).

**명령별 시그니처·검증**
| 명령 | 입력 | 거절 코드 | 동작 |
|---|---|---|---|
| `RotateCommand(handles, pivot, angleRad)` | 각도는 **라디안**(UI가 도→라디안 변환, 반시계 +, 음수는 시계). 450°는 90°와 같은 삼각함수 결과 | 비유한 → `InvalidArgument`. 잠긴 레이어만 → `EmptyTarget`. 지원 종류가 없음 → `InvalidTarget`. 각도가 2π의 정수배(`abs(IEEERemainder(angle, 2π)) ≤ 1e-9` `[가정]`) → `NoChange`(Undo 단계·`*` 없음, AC-126) | 대상마다 `Entity.Rotate(pivot, cos, sin)`로 새 레코드를 만들어 교체하고(`-0.0`은 `+0.0`으로 정규화한다, SP-8) 원본 레코드를 보관해 Undo는 그대로 복원(누적 오차 없음). **핸들은 바뀌지 않으므로** `RemapHandles`는 `MoveCommand`와 같다. `TouchedHandles`는 INSERT 속성 핸들 포함(`AllHandles`). 각도가 90°의 배수면 cos·sin을 정확한 0·±1로 둔다(예: (10,0)→(0,10) 정확히, AC-122). **`[SP-7 확정]` Core는 어댑터에 점 쌍(회전 전·후 대응점)이 아니라 `RotateCommand`가 가진 기준점 `pivot`과 회전각 `angleRad`를 직접 넘긴다**(`IRotationTarget` 성격의 어댑터 입력은 `(handles, pivot, angleRad)`). 근거: 점 쌍에서 변환을 복원하면 좌표 1e9에서 평행이동 오차가 0.44에 이른다(SP-7). 이동은 지금처럼 이동량 `d`를 넘긴다 |
| `AddCircleCommand(session, center, radius)` | 중심, 반지름(도면 단위) | 비유한·`radius ≤ 0`·`radius > 1e9`(`[가정]`, AC-136) → `InvalidArgument`. 현재 레이어 없음 `LayerNotFound`, 잠김 `LayerLocked`(AC-137) | `session.CurrentLayer`, 색·선종류 `ByLayer`, 임시 ID(`session.NewTempId`)로 `CircleEntity` 추가. Undo는 제거, Redo는 같은 ID·좌표로 복원(`AddLineCommand`와 같은 구현). 현재 레이어가 꺼짐·동결이어도 만든다(AC-137, 안내는 UI가 `Layers`를 보고 냄) |
| `AddArcCommand(session, start, mid, end)` | 3점 | 비유한 → `InvalidArgument`. **한 직선·점 겹침·반지름 초과 → 새 코드 `DegenerateGeometry`**(문구 "호를 만들 수 없습니다", AC-143). 레이어 규칙은 원과 같음 | `ArcGeometry.FromThreePoints`(아래)로 중심·반지름·시작각·끝각을 구해 `ArcEntity` 추가. 입력이 시계 방향이면 시작·끝을 바꿔 항상 반시계로 저장(AC-141) |
| `ChangeColorLinetypeCommand(handles, colorIndex?, linetype?)` | `colorIndex`는 ACI 0..256(0=BYBLOCK, 256=BYLAYER, 1..255=ACI), `linetype`은 이름. null인 쪽은 그대로 | 색 범위 밖(-1, 257)·둘 다 null → `InvalidArgument`. **선종류가 `AvailableLinetypes`에 없음 → 새 코드 `LinetypeNotFound`**(`LayerNotFound`와 같은 성격). 대상 없음 `EmptyTarget`. 모든 대상 값이 이미 같음 → `NoChange`(AC-156) | **값이 다른 객체만** 새 레코드로 교체(같은 객체는 `TouchedHandles`·Undo 보관에서 제외, 일부만 같으면 AC-156). `Entity.WithStyle(color, linetype)`가 `Color`·`Linetype`만 바꾼다. 트루컬러 객체에 ACI를 적용하면 ACI로 바뀐다(AC-157). INSERT는 **참조 자신의 속성만** 바뀌고 블록 정의·ATTRIB 형상은 그대로. 핸들 불변 → `RemapHandles`는 `MoveCommand`와 같다 |
- **새 `ErrorCode` 2개**: `DegenerateGeometry`(기하가 성립하지 않음: 호 3점), `LinetypeNotFound`. 나머지는 기존 `EmptyTarget`·`LayerLocked`·`LayerNotFound`·`InvalidTarget`·`InvalidArgument`·`NoChange`·`DocumentReadOnly`를 재사용한다. 근거: 사용자 문구가 달라 UI가 코드로 문구를 고르는데(5.2 표) 호 불가·선종류 없음을 기존 코드에 넣으면 문구를 가를 수 없다. 회전의 "방향을 정할 수 없습니다"(AC-124)는 명령 이전의 UI 입력 단계(방향 점이 기준점과 거리 ≤ 0.001)에서 걸러 명령을 만들지 않으므로 코드가 필요 없다. 원의 "반지름이 올바르지 않습니다"는 `InvalidArgument`로 충분하다(UI가 어느 단계인지 안다).
- **색 표현**: `CadColor`는 기존 `ByLayer|ByBlock|Aci(1..255)|TrueColor` 그대로다. 새 정적 도우미 `CadColor.FromIndex(int 0..256)`가 0→`ByBlock`, 256→`ByLayer`, 1..255→`Aci`로 바꾸고, 역변환 `ToIndex`는 트루컬러면 null을 돌려준다(색창이 "트루컬러"로 표시). 트루컬러 편집은 이번 범위 밖(16절).
- **선종류 표현**: 엔티티의 `Linetype`은 기존대로 문자열(`"ByLayer"`, `"ByBlock"`, 도면 정의 이름)이다. 도면에 정의된 이름 목록이 모델에 없으므로 **`DrawingModel.Linetypes : IReadOnlyList<string>`을 추가**한다(어댑터가 열 때 `CadDocument.LineTypes`의 이름을 채움, **기본 세 가지(`ByLayer`·`ByBlock`·`Continuous`)는 제외**: 새 문서는 물론 정의가 Continuous뿐인 도면에도 세 이름이 항상 들어 있어 `AvailableLinetypes()`의 "세 가지 항상 포함"과 중복 없이 일치한다, SP-9). `DrawingModel.AvailableLinetypes()`는 `ByLayer`, `ByBlock`, `Continuous`와 `Linetypes`를 대소문자 무시로 중복 없이 합친 목록이며, 색·선종류 창의 선택지이자 명령 검증 기준이다(AC-151: 정의가 Continuous뿐이어도 세 가지가 항상 있음). 저장되는 이름은 목록의 표기. 새 선종류는 만들지 않는다(AC-153).
- **저장 반영기의 선종류 검증(AC-153)**: 현재 `EntityWriter`는 **새 엔티티**(`entity.Document is null`)에만 색·선종류를 쓴다. 기존(Update) 객체에도 쓰도록 **`ApplyStyle(doc, entity, core)`를 `Update`에도 호출**한다 `[구현 변경]`. 선종류는 `CadDocument.LineTypes`에서 이름으로 찾아 참조를 연결한다(`ByLayer`·`ByBlock`은 ACadSharp 기본 객체, SP-9). 이름이 도면에 없으면 도면에 정의를 만들지 않고 실패한다. **`[SP-9 확정]` 새 `LineType` 객체(`new LineType(name)`)를 만들어 대입하지 않는다. 항상 `doc.LineTypes.TryGetValue(name, out var lt)`가 돌려준 문서 소유 객체만 대입한다**(ACadSharp는 이름만 가진 새 `LineType`을 대입하거나 `Entities.Add`하는 것만으로 빈 정의를 도면에 말없이 등록한다. 저장·재열기에서도 남는다. AC-153 위반). 이름 조회는 대소문자를 무시하므로 저장되는 이름은 도면 정의 표기다. 없으면 저장 준비 단계에서 거절한다(빈 정의 조용한 등록 방지). **코드는 두 단계에서 다르다**: 명령 단계(Core `ChangeColorLinetypeCommand`)는 `LinetypeNotFound`, 저장 준비 단계(DWG `ApplyException`)는 `SaveFailed`다. 정상 흐름에서는 명령이 먼저 걸러 저장 단계에 닿지 않고, 닿으면 저장 흐름이 일반 "저장 실패"(`error.SaveFailed`)로 보인다. 색·선종류 창(S-12)은 Core 명령 결과만 받으므로 `LinetypeNotFound`만 "선종류가 없다"로 보인다(리뷰 r1 R2·R4). **검증 위치는 5.3 저장 순서 (2)의 "문서를 건드리지 않는 준비" 단계**(`Update`·`Add` 이전)다: 보류 핸들의 Core 엔티티 선종류 이름을 한 번 훑어 `CadDocument.LineTypes`·`ByLayer`·`ByBlock`에 없는 것이 있으면 `ApplyException` → `Failure(SaveFailed)`, 문서와 원본은 그대로(AC-79와 같은 보장). 비용은 보류 핸들 수에 비례하는 사전 조회라 무시할 수준이다. 정상 흐름에서는 명령이 같은 목록으로 이미 검증하므로 이 검증은 방어용이지만, **문서 소유 객체 대입과 함께 AC-153을 지키는 유일한 방어선이므로 반드시 구현한다**(시험: 저장 뒤 `LineTypes` 개수 불변).
- **색 범위 방어 `[SP-9 확정]`**: ACadSharp는 `new Color(257)`을 예외 없이 만들어 ByLayer도 ByBlock도 아닌 값이 저장된다(−1은 예외). 어댑터는 0..256만 받는다고 가정하므로 **`ChangeColorLinetypeCommand`의 0..256 검사가 유일한 방어선**이다(시험: −1·257 거부). 색 값 0·1·255·256은 AC1015~AC1032 전 버전에서 ByBlock·Aci(1)·Aci(255)·ByLayer로 왕복한다. 트루컬러에 ACI를 적용할 때는 `Color`에 ACI를 대입하고 방어적으로 `BookColor = null`을 둔다(RGB 잔여 없음, 통과).
- **치수의 색·선종류 `[SP-9 확정, AC-157의 가정 확정]`**: 치수 `*D` 블록 내부 도형 10개 중 7개(화살촉·문자·점)는 BYLAYER라 치수 객체의 색·선종류를 따르지 않는다. 그래서 `ApplyStyle`은 치수일 때 **`dim.Block.Entities`를 순회해 내부 도형의 색·선종류를 모두 `ByBlock`으로 맞춘다**(저장·재열기 10/10 ByBlock 유지, 통과). 치수 변경은 허용한다. **ZWCAD에서 실제로 전체가 따라오는지·ZWCAD가 치수를 다시 만들 때 BYLAYER로 되돌리지 않는지는 사람 확인 대기(H4-6)**이며, 결과가 기대와 다르면 치수를 색·선종류 변경 대상에서 제외하고 안내한다(ui-designer 문구). 해치는 객체 하나라 선·무늬가 같은 색·선종류이고 연관 경계 폴리선은 별도 객체라 그대로다(AC-157 문구, H4-4). INSERT는 참조 자신만, ATTRIB 자체 색은 불변이다(통과).
- **비교 엔진과 일관(AC-160)**: 비교는 기존 규칙(5.5 속성 비교, `GeometryOnly`면 색·선종류를 비교하지 않음)대로 `PropertyKey.Color`·`Linetype`을 판정하므로, 이 앱이 색·선종류만 바꿔 저장한 도면은 "변경", 기하만 비교에서는 "동일"이 된다. 비교 엔진 변경은 없다.

**종류별 처리 표 (이동·복사·회전·색선종류) `[SP-7 확정, 2026-12-13]`**: 이동·복사 열은 구현된 동작(`Translate`·`Copy`, SP-6 입력 규칙 포함)이고, 회전·색선종류 열이 새 설계다. Core는 `Entity.Rotate(Point2 pivot, double cos, double sin)`(`Translate`와 짝인 새 추상 메서드)와 `Entity.WithStyle(CadColor, string)`을 종류마다 구현한다.
**SP-7이 확인한 사실(필수 정정)**: ACadSharp 3.8.67의 `ApplyTransform`/`ApplyRotation`은 각도를 가진 속성(ARC 시작·끝각, ELLIPSE 장축, TEXT·MTEXT·INSERT 회전, SPLINE 접선, HATCH 무늬 각도)에 회전각을 **반대 부호로 더한다**(점 좌표는 맞다). 따라서 **회전에는 `ApplyTransform`·`ApplyRotation`·`UpdateBlock()`을 쓰지 않고, 아래 표의 종류별 직접 쓰기만 쓴다**(이전 설계의 HATCH·DIMENSION `ApplyTransform` 방침은 폐기). 이 방식으로 모든 종류가 +90°·+30°·−45°·450°에서 재열기 오차 ≤ 1.4e-13(연속 회전·이동 조합 ≤ 2.3e-13)으로 저장된다(AC1032·AC1021). **회전에서 제외하는 종류는 없다**(`RotateCommand.IsRotatable`은 UNSUPPORTED만 거른다). 단 HATCH·DIMENSION·SPLINE(맞춤점)은 아래 조건을 지키는 어댑터 구현이 필요하다. 각도 가산 뒤 정규화는 `[0,2π)`이고 `-0.0`은 `+0.0`으로 만든다.
| 종류 | 이동·복사 | 회전 (Core 모델) | 회전 저장 반영 (어댑터 `EntityWriter.Update`, 직접 쓰기) | 색·선종류 |
|---|---|---|---|---|
| LINE | 두 끝점 | 두 끝점 회전 | 끝점 쓰기 | 가능 |
| CIRCLE | 중심 | 중심만 회전, 반지름 불변(AC-125) | 중심 쓰기 | 가능 |
| ARC | 중심 | 중심 회전 + 시작각·끝각에 회전각을 더해 [0,2π) 정규화, 호 길이 불변 | **중심 + `StartAngle`·`EndAngle`(라디안, 가산·정규화한 값)** 쓰기(`Update` 확장). 끝각 < 시작각도 ACadSharp가 그대로 저장·재읽음(SP-8) | 가능 |
| LWPOLYLINE·POLYLINE(2D) | 정점 | 정점 회전, 벌지·닫힘·고도 불변 | 정점 쓰기(bulge 불변) | 가능 |
| ELLIPSE | 중심 | 중심 회전, `MajorAxis` 벡터 회전, 비율·`StartParam`·`EndParam` 불변 | **중심 + `MajorAxisEndPoint`(장축 끝점 벡터)** 쓰기. 전체·호 타원 모두 가능 | 가능 |
| SPLINE | 제어점·맞춤점 | 제어점·맞춤점 회전, 매듭·가중치·차수 불변 | 제어점형: 제어점 쓰기. **맞춤점형: 맞춤점 + 시작·끝 접선(`StartTangent`·`EndTangent`)도 회전**. 접선은 Core에 없으므로 어댑터가 원본 문서의 접선을 읽어 회전한다(Core 필드 추가 없음, 모델은 맞춤점이 형상) | 가능 |
| TEXT | 삽입점·정렬점 | 삽입점·`AlignPoint` 회전, `Rotation += angle`(높이·내용·기울기 불변) | **`InsertPoint`·`AlignmentPoint` 회전 + `Rotation += θ`** | 가능 |
| MTEXT | 삽입점 | 삽입점 회전, `Rotation += angle` | **`InsertPoint` 회전 + 방향 벡터(`AlignmentPoint`) 회전**(`Rotation`은 ACadSharp에서 읽기 전용) | 가능 |
| INSERT | 삽입점 + 속성 형상 | 삽입점 회전, `Rotation += angle`, 속성 형상(TEXT)도 회전, 축척·블록 이름 불변 | **삽입점 회전 + `Rotation += θ` + 속성(ATTRIB)의 `InsertPoint`·`AlignmentPoint`·`Rotation`도 회전**. 배율(X 반전 포함)·블록 정의는 불변 | 참조 자신만(블록 정의·속성 형상 불변) |
| HATCH | 경계 루프 | 경계 루프 회전. 무늬 각도는 Core가 표시하지 않으므로 모델에 필드를 두지 않는다 | **직접 쓰기**: 경계(폴리선 꼭짓점·bulge 불변, 선 에지 끝점, 호 에지 중심·각도), 무늬 선(`Angle`·`BasePoint`·`Offset`), `PatternAngle`, `SeedPoints`. **`PatternAngle` 세터가 무늬 선도 함께 돌리므로 세터를 먼저 호출한 뒤 무늬 선 값을 덮어쓴다.** 연관 해치(`IsAssociative`)만 돌릴 때(경계 객체가 선택에 없음)는 **`IsAssociative=false`로 끊고 `Paths[].Entities`를 비운다** `[가정]`(근거: 아니면 안 돌아간 경계 폴리선을 가리켜 불일치. AC-130처럼 경계도 같이 회전되면 끊지 않음. ZWCAD 표시는 H4-5 사람 확인) | 가능(표시는 SOLID만) |
| DIMENSION | 정의점 + `BlockOffset` | 정의점 회전. 도형(*D 블록)은 **모델에 `BlockRotation`(누적 회전, 기본 0)** 을 두고 `BlockOffset`의 의미를 "블록 점 p → R(BlockRotation)·p + BlockOffset"으로 확장한다. `Rotate`는 `BlockRotation += angle`, `BlockOffset = R(angle)·(BlockOffset − pivot) + pivot`(이동만 하면 기존과 같음). 이 합성 규칙은 4단계 누적 후 강체 변환과 일치(차이 ≈ 1e-14, SP-7) | **직접 쓰기**: 정의점·문자점·`FirstPoint`/`SecondPoint`/`AngleVertex`/`DimensionArc` 회전, 선형 치수 `Rotation += θ`, 그리고 **`*D` 블록 내부 도형(LINE·SOLID·MTEXT·POINT·ARC·TEXT)을 강체 변환**(`UpdateBlock()` 사용 금지: 문자 방향·위치 오차 약 60). 치수 측정값 변화 ≤ 1e-13. `TextRotation`·`HorizontalDirection`은 ACadSharp가 0으로 두므로 문자 방향이 ZWCAD에서 선과 함께 도는지는 사람 확인(H4-2) | 치수 엔티티 자체 + `*D` 내부 도형을 ByBlock으로 맞춤(아래 "색·선종류 쓰기") |
| UNSUPPORTED(3D·프록시 등) | 대상 아님 | 대상 아님(종류 필터가 걸러 종류·개수 안내, AC-128) | - | 대상 아님 |
- 이전 문서에 있던 "SP-7 결과로 일부 종류를 회전 대상에서 뺀다"는 조건은 **해소됐다(제외 종류 없음)**. `RotateCommand.IsRotatable(Entity)`는 UNSUPPORTED만 거절한다(AC-128). 위 직접 쓰기 방법은 SP-7 스파이크 코드(`Sp7.cs`의 `Manual`·`DimBlockRigid`·`ManualHatch`)가 참고 구현이다.
- **구현 단위에서 함께 고칠 기존 결함 `[SP-7 발견, 14절 위험 표·16절 보류가 아님]`**: 현재 `EntityWriter.UpdateDimension`은 **이동**에도 `ApplyTranslation` + `UpdateBlock()`을 쓰는데, SP-7이 반지름 치수에서 `*D`를 엉뚱한 위치에 다시 만들고(문자 x≈1050, 지시선 x≈1049), 각도 치수(`DimensionAngular2Line`)는 `UpdateBlock()`이 도형을 만들지 않아 `*D`가 따라오지 않음을 확인했다. **수정 방식: 치수 이동도 회전과 같은 직접 쓰기(정의점 평행이동 + `*D` 내부 도형 강체 변환 방법 E)로 통일하고 `UpdateBlock()`을 이동에서도 쓰지 않는다.** 이동·복사 AC(AC-83 왕복, AC-90·AC-91, 복사 순서 `Clone()`→`Block=null`→이동→`Add`는 유지하되 마지막 `UpdateBlock()`은 `*D` 도형 직접 변환으로 대체)는 이 수정으로 오히려 충족되며 요구 변경은 없다. 5.4 "치수 이동은 `UpdateBlock()` 필수" 문구는 이 항목이 우선한다. 회전 구현 단위(5.4.1)와 같은 단위에서 고치고 qa-tester가 반지름·각도 치수 이동·복사 시험을 추가한다.
- **`ApplyHandleRemap`·Undo 영향**: 회전·색선종류는 핸들을 만들지 않으므로 대응표에 영향이 없다. 저장 전 새 객체(임시 핸들)를 회전·색 변경해도 같은 임시 핸들의 레코드만 바뀐다(`PendingSaveHandles`에 이미 있음). 원·호는 `AddLineCommand`와 같아 `RemapHandles`가 자기 핸들만 바꾼다. 이미 저장한 객체를 회전한 뒤 Undo하면 원래 레코드로 돌아가고 `PendingSaveHandles`에 남아 다음 저장 때 원래 값으로 다시 맞춘다(기존 이동과 같음). 실행 취소 한 단계 = 명령 하나(AC-131, AC-139, AC-147, AC-159).
- **대화형 입력(TOOLS, Desktop)**: 회전은 `대상 선택(선택이 있으면 건너뜀) → 기준점 → (숫자 입력으로 즉시 확정 | 시작 방향 점 → 끝 방향 점)`이고 각도 = 끝 방향각 − 시작 방향각(atan2, 라디안)이다. 방향 점이 기준점과 거리 ≤ 0.001이면 그 단계를 다시 요청한다(AC-124). 미리보기는 선택 객체에 `Entity.Rotate`를 임시 적용해 그린다(모델은 바꾸지 않음). 원은 `중심 → 반지름 점(또는 숫자)`, 호는 `시작 → 경유 → 끝`이며 경유점 뒤에는 임시 직선, 끝점 후보마다 `ArcGeometry`를 미리 호출해 불가하면 미리보기를 숨기고 "호를 만들 수 없습니다"를 표시한다(AC-144). 색·선종류는 대화형 도구가 아니라 창이고, 확정하면 `ChangeColorLinetypeCommand` 하나를 실행한다. 한 번 그린 뒤에도 도구를 유지해 첫 점 단계로 돌아간다(AC-427, 2026-12-25 개정).

**3점 → 중심·반지름·시작각·끝각 (`Core/Geometry/ArcGeometry.FromThreePoints(a, b, c, collinearTol = 0.001, maxRadius = 1e9)`, 순수 함수, 실패하면 null)**
1. 수치 안정성: **A를 원점으로 옮겨** 계산한다(`b = B−A`, `c = C−A`). 좌표가 1e6~1e9여도 가까운 큰 수끼리 빼서 작은 수를 얻으므로 정밀도가 유지된다.
2. 퇴화 판정(하나라도 참이면 null → `DegenerateGeometry`): 어느 두 점의 거리 ≤ 0.001, `abs(cross(b, c)) / |b|`(C와 직선 AB의 거리) ≤ 0.001, 외접 반지름 > 1e9 (AC-143).
3. 외심(A 기준): `d = 2·(b.x·c.y − b.y·c.x)`, `ux = (c.y·|b|² − b.y·|c|²)/d`, `uy = (b.x·|c|² − c.x·|b|²)/d`, `r = hypot(ux, uy)`, 중심 = `A + (ux, uy)`. 2의 직선 거리 조건이 `d≈0` 나눗셈을 막는다.
4. 각도: 중심 기준 `aA = atan2(−uy, −ux)`, `aC = atan2(c.y−uy, c.x−ux)`를 [0, 2π)로 정규화. A→B→C 방향은 `cross(b, c)` 부호(양수=반시계)로 판정하고 **반시계면 (시작, 끝) = (aA, aC), 시계면 (aC, aA)**(AC-141). 호는 시작에서 반시계로 끝까지이고 경유점 B는 항상 그 안에 있다.
5. **큰 호**(AC-142): 각도를 `atan2`로 직접 구하므로 중심각 크기에 의존하지 않아 270°·350°도 안정적이다(내각·`acos` 미사용). 예: (10,0),(0,−10),(0,10)은 `cross<0`(시계)이라 (시작, 끝) = (aC=90°, aA=0°), 호 길이 = r·3π/2. 끝각 < 시작각이면 2π를 더해 반시계로 해석하는 기존 `ArcEntity` 규칙을 그대로 쓴다(어댑터는 `StartAngle`·`EndAngle` 라디안을 전달, SP-8이 왕복 확인).
6. 시험 기준(qa-tester): 세 점이 중심에서 거리 r(±1e-9·r), B가 호 안, 시계·반시계 입력이 같은 호, 좌표를 1e6·1e9 평행 이동해도 같은 결과(상대 오차 ≤ 1e-6). **좌표가 크면 "중심에서 거리 r±1e-9·r"을 문자 그대로 요구할 수 없으므로(좌표 1e9의 double 간격 1.19e-7) 허용 오차는 `max(1e-9·r, 4·ulp(좌표))`로 읽는다**(`[SP-8 확정]`, 좌표 상한 1e9 안에서 실제 오차는 0). `Norm`은 각도에 `+ 0.0`을 더해 `-0.0`을 `+0.0`으로 만든다(권장, 비교·표시에는 영향 없음).

### 5.5 비교 엔진 (CMP)
```
class CompareEngine(ITextMetrics? metrics = null)        // [구현 반영] 정적 함수가 아니라 클래스. 문자 크기 계산용 ITextMetrics를 받음(없으면 근사 구현)
  Task<CompareResult> CompareAsync(DrawingModel a, DrawingModel b, CompareOptions o,
                                   IProgress<ProgressInfo>? p, CancellationToken ct)   // 백그라운드 실행. 취소 → OperationCanceledException. 허용 오차가 (0,1000] 밖이면 ArgumentOutOfRangeException
  CompareResult Compare(a, b, o, p, ct)                  // 동기판(시험·성능 측정용), 규칙 동일
CompareOptions { double Tolerance = 0.001; IReadOnlySet<string> ExcludedLayers; bool GeometryOnly = false }
CompareResult  { IReadOnlyList<EntityDiff> Diffs;            // 번호 순(아래 정렬 규칙)
                 IReadOnlyList<LayerDiff> LayerDiffs;        // AC-105
                 DiffCounts Counts { Added, Deleted, Changed, Unchanged };
                 MatchMap Matches;                            // A 핸들 ↔ B 핸들 (AC-66). [구현 반영] AToB·BToA 사전, 제외 레이어로 빠진 쌍은 없음
                 IReadOnlyDictionary<Handle,DiffKind> StatusA, StatusB;   // 화면 색 표시용
                 bool PaperSpaceIgnored = true }              // AC-60
EntityDiff { int No; DiffKind Kind (Added|Deleted|Changed; 상태 맵에는 Unchanged도); EntityKind Type; Handle? HandleA; Handle? HandleB;
             string Layer; Point2 Location; Extents2? BoundsA, BoundsB;
             IReadOnlyList<PropertyChange> Changes }          // Changed일 때만
PropertyChange { PropertyKey Key (Geometry, Radius, Layer, Color, Linetype, TextContent, TextHeight, BlockName,
                 InsertPoint, Scale, Rotation, AttributeValue, BlockDefinition, LayerOn, LayerFrozen, LayerLocked); string? Before; string? After;
                 Vector2? Delta }                              // [구현 반영] 위치만 옮겨진 경우 이동량(B − A)
LayerDiff { string Name; DiffKind Kind; IReadOnlyList<PropertyChange> Changes (Color, Linetype, On, Frozen, Locked) }
static class DiffCsvWriter { static void Write(CompareResult r, Stream output, IDiffTextFormatter? f = null) }   // AC-76, UTF-8 BOM, CRLF. [구현 반영] 전체 차이 목록(필터 무관), 스트림은 닫지 않음
```
- 판정 순서(AC-56): ① 핸들 사전으로 A·B 대응(핸들 같고 종류 같을 때만). 대응 쌍은 속성 비교로 동일/변경. ② 남은 A·B 객체만 (종류, 레이어, 양자화한 경계 상자) 버킷으로 후보를 찾고 기하가 허용 오차 안에서 모두 같은 쌍을 1:1로 "동일" 대응(핸들 오름차순으로 결정적). ②는 "변경"을 만들지 않는다. ③ 나머지는 A만=삭제, B만=추가.
- 속성 비교(AC-57): 좌표·길이 값은 `|차| ≤ Tolerance`면 같음(AC-58). 각도는 각도가 만드는 점(호의 시작·끝점 등)으로 바꿔 같은 허용 오차로 비교 `[가정]`. `GeometryOnly`면 색·선종류를 비교하지 않는다(AC-75). 레이어는 `GeometryOnly`여도 비교한다 `[가정]`(요구는 색·선종류만 언급).
- 그리기 순서·저장 순서는 비교하지 않는다(AC-59).
- 블록 정의(AC-61): A·B에 같은 이름으로 있는 블록 정의의 내부 엔티티를 같은 ①~③ 규칙으로 비교하고, 차이가 있거나 중첩 블록이 바뀐 블록을 "바뀐 블록" 집합으로 만든다. 그 블록을 참조하는 INSERT 대응 쌍은 자체 속성이 같아도 "변경"이며 `PropertyKey.BlockDefinition`을 기록한다. 익명 치수 블록(`*D…`)은 DIMENSION 자체 속성(정의점·측정값·문자)으로 비교하고 블록 전파에서 뺀다.
- 제외 레이어(AC-74): A쪽 또는 B쪽 레이어가 제외 목록에 있으면 결과·건수에서 뺀다 `[가정]`.
- 목록 정렬: 차이 종류(삭제→추가→변경) 다음 위치(Y 내림차순, X 오름차순) `[가정]`. ui-designer가 다르게 정하면 따른다.
- `Location`: 대표점(선=중점, 원·호=중심, 문자·블록=삽입점, 그 밖=경계 상자 중심). CSV 위치 열(AC-76)에 쓴다.
- CSV 수식 주입 방지: `=`, `+`, `-`, `@`로 시작하는 문자 값 앞에 `'`를 붙인다(7절). `[구현 반영]` 탭·CR로 시작하는 값도 포함하고, 쉼표·따옴표·줄바꿈 값은 따옴표로 감싼다. 숫자 열은 건드리지 않는다.
- `[구현 반영]` 구현 단계에서 정한 세부 규칙 `[가정]`: 기하 보조 대응(②)은 `GeometryOnly`가 꺼져 있으면 색·선종류도 같아야 짝이 된다(색만 바뀐 객체가 "동일"로 가려지는 것을 막기 위함, 요구는 종류·레이어·기하만 명시). LINE은 시작·끝이 뒤집혀도 같은 선. 허용 오차 비교는 `|차| ≤ 허용오차 + 1e-12·max(1,|값|)`. 제외 레이어는 쌍의 한쪽만 목록에 있어도 쌍을 뺀다. 각도는 점이 겹쳐 방향이 없으면 null. 자기 교차 폴리선 면적은 순면적 + `SelfIntersecting` 표시.
- 성능: 핸들 사전 O(n), 기하 보조는 버킷으로 평균 O(n). 5만+5만 비교 30초(AC-54) 대비 여유가 크다고 보지만 측정은 test-plan에서.

### 5.6 선택·스냅·측정 (SEL / SNAP / MEAS)
```
ViewVisibility { space (Model | Layout 이름); 레이어별 화면 숨김 (파일 상태와 분리); 비교 모드의 차이 종류별 표시 }
  SetLayersHidden(hide, show?) → 바뀐 수   // F-47(AC-373): 여러 레이어 일괄 변경, 바뀐 것이 있으면 Changed 정확히 1회(1,000개도 다시 그리기 1회). 화면용: 모델·파일·실행 취소 목록 불변
VisibilityFilter = 레이어 켜짐 && !동결 && !화면 숨김 && 현재 공간  (+ 선택 시 !잠금)   // [구현 반영] VisibilityFilter.ForDisplay(model, view) / ForSelection(model, view). 스냅은 잠긴 레이어도 대상(숨김·꺼짐·동결만 제외), 동률은 끝점 우선
HitTester
  Handle? Pick(Point2 p, double tolWorld, VisibilityFilter f)        // 5px → tolWorld는 캔버스가 환산 (AC-23)
       — 후보가 여럿이면 그리기 순서상 나중(위) 객체
  IReadOnlyList<Handle> Window(Extents2 r, bool crossing, VisibilityFilter f)   // AC-24, AC-25
  — 블록 참조는 최상위 INSERT 단위로 선택, 판정은 블록 내부 기하를 변환해 계산
SelectionSet { Set, Add, Remove(Shift+클릭), Clear(Esc), Handles, Count, event Changed }   // AC-26. [구현 반영] 선택은 모형 공간만. EditSession.Selection으로 노출
SnapService
  SnapResult? Find(Point2 cursor, double tolWorld, SnapModes modes, VisibilityFilter f, …)   // [2026-12-25] 7종·직전 점은 5.18.1
  → SnapResult { Point2 Point; SnapKind Kind; Handle Source }      // 10px (AC-87)
  — 선·호·폴리선 구간·타원호의 끝점과 중점, 블록 내부 객체 포함(변환 적용). 원·전체 타원은 대상 없음(F-53 이전. 지금 대상은 5.18.1).
Measure
  DistanceResult Distance(Point2 a, Point2 b)            → { Distance, Dx, Dy }           AC-39
  double? AngleDegrees(Point2 vertex, Point2 p1, Point2 p2) / AngleDegrees(LineEntity l1, LineEntity l2)   AC-40 (0~180°, 방향이 정해지지 않으면 null)
  AreaResult Area(Entity e)                               → { IsClosed, Area, Perimeter, SelfIntersecting } | NotClosed   AC-41 (닫힌 폴리선(벌지 포함)·원)
  // [구현 반영] Measure는 정적 클래스.
```
- 공간 인덱스: 최상위 엔티티의 경계 상자를 균일 격자(`SceneIndex`, 자체 구현, 추가 의존성 없음)에 넣는다. `[구현 반영]` 현재는 편집 뒤 전체를 다시 만든다(O(n), 로그 단위 3 확인 항목). 편집 명령이 바꾼 핸들만 갱신하는 것은 성능 측정(M-5) 결과를 보고 판단한다.
- 문자 경계 상자는 글꼴 크기 계산이 필요하므로 Core는 `ITextMetrics`(Desktop이 Skia로 구현, 테스트는 가짜 구현)를 받는다.
- 표시 소수 자릿수는 `DrawingUnits`를 따른다(AC-18, AC-39). 단위 변환은 하지 않는다(Q-26).

### 5.7 표시 (DISP / CANVAS)
```
// [구현 반영] 이 절의 형식은 Core가 아니라 Desktop/Rendering에 있다(3.1 DISP). Core는 ITextMetrics만 가진다.
DisplayListBuilder.Build(DrawingModel m, space, FontResolver fonts, ITextMetrics metrics) → DisplayList
  DisplayList { Point2 LocalOrigin; BlockDisplay[블록별 원시 도형 1벌]; Item[엔티티별 원시 도형 또는 블록 인스턴스(변환 행렬)] }
  원시 도형: Polyline(로컬 좌표 float 배열, 닫힘), SolidFill(해치 SOLID), Text(문자열, 글꼴, 변환), 색 해석 전 CadColor + 소유 레이어
ColorResolver.Resolve(CadColor c, Layer layer, CadColor? blockColor, Background bg) → Rgb     // AC-10, AC-47
FontResolver.Resolve(TextStyle s) → ResolvedFont { Family; Source (Mapped | Default | TrueType) }   // AC-44
FontResolver.Report(DrawingModel m) → [(styleFont, ResolvedFont)]                                    // AC-45
Viewport { Point2 Center (double); double PixelsPerUnit; Size ViewSize; ToScreen/ToWorld; ZoomAt(screenPt, factor); Pan(dx,dy); ZoomExtents(extents);
           ZoomToWindow(corner1, corner2, minPixels=4) → ZoomWindowResult }   // [2026-12-13] 5.7.1. MaxScale=1e6은 휠·구역 줌 공통
SyncedViewport  — 비교 화면 두 캔버스가 같은 Center·PixelsPerUnit을 공유 (AC-67), 커서 도면 좌표 공유 (AC-106)
DiffStyleMap    — CompareResult.StatusA/B → 차이 종류별 색(ui-guide 토큰), 동일=흐리게, 종류별 숨김 (AC-63, AC-65).  [구현 반영] 별도 형식 없이 CanvasPalette(색)와 ViewVisibility.HiddenDiffKinds(숨김)가 맡는다
```
- 선종류: 1차는 모두 실선으로 그린다(AC-14, Q-12). 도움말 문구는 ui-guide. `[2026-12-13]` 선종류 변경(F-33)도 화면 모양을 바꾸지 않는다(AC-152). 색은 `ColorResolver`를 거쳐 즉시 바뀐다(ACI 0=BYBLOCK·256=BYLAYER 해석은 기존 규칙, AC-10·AC-47).
- 선 굵기: 1차는 화면 1픽셀(헤어라인)로 그린다 `[가정]`. 요구에 굵기 표시가 없다.
- 해치: 경계선 + SOLID 패턴만 채움. 무늬 패턴은 경계선만(AC-8 최소 기준).
- 치수: DIMENSION이 참조하는 익명 블록을 그린다(AC-8). 블록이 없으면 정의점 사이 선만 그리고 경고 집계.
- 스플라인: Core GEOM이 화면 허용 오차 기준으로 근사한 폴리선.

#### 5.7.1 구역 줌 (F-39, AC-161~AC-172, 2026-12-13 추가, auto dev)
**위치 결정**: 편집 명령이 아니라 **보기 기능**이므로 Core 명령·`EditSession`·`CommandStack`을 쓰지 않는다. `Viewport`가 Desktop에 있으므로(3.1) 계산과 상태 기계도 Desktop에 둔다: 계산은 `Viewport.ZoomToWindow(...)`(순수 계산, UI 의존 없음 → 헤드리스 단위 시험), 상태 기계는 `Desktop/Tools/ZoomWindowTool`(다른 대화형 도구와 같은 형식). Core에는 아무것도 추가하지 않는다. 근거: 줌은 도면 모델·저장과 무관하고 `Viewport`의 `MaxScale`·`SetView`가 이미 Desktop에 있다.
```
Viewport.ZoomToWindow(Point2 corner1World, Point2 corner2World, double minPixels = 4) → ZoomWindowResult { Applied | AppliedAtLimit | TooSmall }
ZoomWindowTool { State: Idle | WaitFirstCorner | WaitSecondCorner;  bool CanStart(DrawingViewState s);  Start(); Cancel();
                 void PointerDown(screenPt); void PointerMove(screenPt); void PointerUp(screenPt); void Escape();
                 Rect? Preview  // 지정 중인 화면 좌표 사각형(지정하는 캔버스에만 그림) ;  event Finished(ZoomWindowResult?) }
```
**상태 기계**: `Idle` →(시작: 단추·메뉴·Z, `CanStart`) `WaitFirstCorner`(커서 모양 변경, 상태 표시줄 "확대할 구역의 첫 모서리를 지정하세요") →(PointerDown) 첫 모서리를 **도면 좌표로 보관**하고 `WaitSecondCorner`. 끌기와 두 번 클릭 둘 다 지원한다: PointerUp 때 첫 모서리와 화면 거리가 4픽셀 이상이면 끌기로 보고 그 점을 둘째 모서리로 확정하고, 4픽셀 미만(클릭)이면 `WaitSecondCorner`를 유지해 다음 클릭을 둘째 모서리로 쓴다. 확정 시 `ZoomToWindow` 결과가 `Applied`/`AppliedAtLimit`이면 `Idle`로 돌아가고(AC-164, 선택 모드 복귀, 연속 줌 없음), `TooSmall`이면 안내("구역이 너무 작습니다. 다시 지정하세요")를 내고 **`WaitFirstCorner`로 되돌려 상태를 유지**한다(AC-166). `Esc`는 어느 상태에서든 `Idle`로 돌리고 뷰를 바꾸지 않는다(미리보기 중에는 뷰를 실제로 움직이지 않으므로 복원할 것이 없음, AC-165). 구역 줌 도구는 포인터 이벤트를 선택 도구보다 먼저 받아 소비하므로 클릭·끌기가 객체를 선택하지 않고 `SelectionSet`은 그대로다(AC-164). 사각형 미리보기는 선택 창(실선·점선)과 다른 모양·색(ui-designer가 정함, AC-163). 커서 좌표 표시(AC-18)는 도구와 무관하게 계속 갱신된다.

**계산식**(`Viewport`의 `Width`·`Height`는 DIP, 현재 `PixelsPerUnit = p`):
0. **가드 3가지 `[SP-10 확정, 필수]`**(가드 없는 프로토타입은 `Width=0`이면 배율이 `MinScale`로 붕괴하고, NaN 모서리면 NaN이 뷰에 들어간다): ① `Width ≤ 0 || Height ≤ 0`(창 최소화 등) → `TooSmall`, 뷰 불변. ② 두 모서리 중 하나라도 비유한(`NaN`·`Infinity`) → `TooSmall`, 뷰 불변(`dx < 4`는 NaN에서 거짓이라 아래 1번을 통과해 버리므로 먼저 막는다). ③ 계산한 `pNew`가 `MinScale` 미만이면 `MinScale`로 적용하고 `AppliedAtLimit`(구역이 최소 배율에도 안 들어갈 만큼 큼, 예: 2e9 단위). `Clamp` 전에 `double.IsFinite(pNew)`도 확인한다.
1. 두 모서리의 화면 거리 `dx = |w2.x−w1.x|·p`, `dy = |w2.y−w1.y|·p`. `dx < 4` 또는 `dy < 4`(두 점이 같은 경우 포함)이면 `TooSmall`, 뷰 불변(AC-166). 경계: 3.999 → `TooSmall`, 4.0 → `Applied`. 임계값 4픽셀은 `[가정]`(Q-30).
2. 중심 `c = ((w1.x+w2.x)/2, (w1.y+w2.y)/2)`(모서리 순서와 무관, AC-162).
3. **종횡비 맞춤**: `pNew = p · min(Width/dx, Height/dy)`. 구역 전체가 캔버스 안에 들어가고 가로·세로 중 더 빡빡한 쪽이 캔버스에 맞닿는다(여백 없음, 오차 1픽셀 이내 AC-162). 극단 종횡비(1000:1)도 `min`이 긴 변 기준이라 오류 없이 구역 전체가 보인다(AC-166, SP-10). `pNew`는 모서리 좌표의 크기가 아니라 **화면 거리의 비**로 정해져 큰 좌표에서도 정밀도를 잃지 않는다.
4. **확대 한계**: `pClamped = Clamp(pNew, MinScale, MaxScale)`. 한계는 **휠 확대와 같은 상수 `Viewport.MaxScale = 1e6` 픽셀/도면 단위**(5.9, AC-13)이고 같은 `Clamp`를 거친다(AC-167). `pNew > MaxScale`이면 **구역 중심을 유지한 채 `MaxScale`까지만** 확대하고 결과는 `AppliedAtLimit`(UI가 "더 이상 확대할 수 없습니다"를 표시, 오류 아님). 이미 한계 배율이라 `SetView`가 변화 없음으로 무시해도 `AppliedAtLimit`을 돌려준다.
5. `SetView(c, pClamped)` **한 번만** 호출(`Changed` 이벤트 1회 → 다시 그리기 1회, 100ms 목표 AC-172는 휠 확대와 같은 경로·O(1) 계산).
- 구역에 객체가 없거나 도면 범위 밖이어도 지정한 구역으로 이동한다(범위 검사 없음, AC-166). 전체 보기(`ZoomExtents`, AC-171)는 그대로 원래 보기로 돌아오는 수단이고, 직전 보기 복귀는 범위 밖(16절).
- 배치 탭(종이 공간)에서도 현재 공간의 `Viewport`에 같은 방식으로 적용한다(AC-168). 공간별 뷰를 따로 두는지는 기존 구현을 따르며 이 기능은 추가 상태를 만들지 않는다.

**`SyncedViewport`(비교 화면, AC-170)**: 구역 줌은 **지정을 시작한 쪽 `Viewport`(A 또는 B)** 에서 위 계산을 하고 `SetView`로 그 쪽을 바꾸면, 기존 `Follow`가 다른 쪽에 같은 `Center`·`PixelsPerUnit`을 복사한다(AC-67과 같은 경로, 변경 1회씩, 재귀는 `_syncing`이 막음). 사각형 미리보기는 지정하는 캔버스에만 그린다. **두 캔버스 크기가 다를 때 기준은 지정한 화면의 `Width`·`Height`**이다. 동기 규칙이 중심·배율 공유이므로 더 작은 반대편 화면에서는 구역 일부가 잘릴 수 있으나(두 화면은 보통 같은 크기), 표시 범위 차이 1픽셀 이하는 배율·중심이 같으므로 성립한다. 커서 동기(AC-106)와 차이 선택·강조(AC-66)는 줌과 무관하게 유지된다(`SyncedViewport.SetCursor`·`MatchMap`을 건드리지 않음). `SyncedViewport`에 새 메서드는 필요 없다(`A.ZoomToWindow`·`B.ZoomToWindow` 호출).

**편집과의 관계(AC-168, AC-169, AC-176)**
- **`IsEditAllowed`를 적용하지 않는다**: 시작 조건은 `HasDocument && !ActiveEditTool`뿐이다. 읽기 전용·저장 불가·저장 중·배치 탭에서도 활성이다(구역 줌은 `Viewport` 상태만 바꾸고 `DrawingModel`·`EditSession`·`IsDirty`·저장 파일을 건드리지 않으므로 3.5 불변식(저장 중 Core 상태 변경 금지)을 위반하지 않는다. 저장 중에도 표시 목록은 읽기만 한다).
- 편집 도구(이동·복사·회전·선·원·호·문자·레이어·색선종류 창 진행 중)가 활성이면 구역 줌 시작은 비활성(툴팁에 이유). 휠 확대·이동은 편집 중에도 그대로 쓴다(AC-169).
- 구역 줌 진행 중 편집 도구 단추·단축키가 눌리면 `ZoomWindowTool.Cancel()` 후 그 도구를 시작한다(도구 호스트가 새 도구 시작 전에 활성 보기 도구를 취소). 막대의 눌림 표시는 도구 상태(`WaitFirstCorner`·`WaitSecondCorner`)에 묶는다(AC-175). 실행 취소·다시 실행 단추와 키는 구역 줌과 무관하게 `IsEditAllowed` 규칙대로 동작하며 줌은 실행 취소 단계를 만들지 않는다.
- **큰 좌표 정밀도(AC-13)**: 구역 줌은 `Viewport.Center`(double)와 배율만 바꾸고 표시 목록의 `LocalOrigin`·로컬 float 좌표를 바꾸지 않는다. 확대 한계 `1e6`에서 `Center`가 1e9이면 double 간격(약 1.2e-7)이 1픽셀(1e-6)의 약 12%라 흔들림 가능성이 있다. **`[SP-10 확정]` 상수 `MaxScale=1e6`을 유지한다**: 좌표 1e9·배율 1e6에서 프레임 간 떨림 0.06픽셀(< 0.5픽셀), 구역 줌 위치 오차 ≤ 1e-13픽셀이며 상수가 안전한 범위는 좌표 약 2.1e9까지다. **요구 좌표 상한이 1e9 이하라는 `[가정]`** 아래 동적 한계 `min(1e6, 1/(4·ulp(max(|Cx|,|Cy|))))`는 필수가 아니라 선택(방어용, 좌표 4e9 이상에서만 효과, 넣으면 휠·구역 줌 양쪽 같은 함수로)이다. 좌표 1e10은 위치가 픽셀 단위로 어긋나므로 요구 밖이다. 참고(구현 선택): 드래그 이동은 누적 델타를 `Center`에 더하지 말고 드래그 시작 시점 `Center` + 전체 이동량으로 계산하면 큰 좌표의 누적 반올림(1e9에서 1.7픽셀)이 준다. **동기 화면의 크기가 다르면 작은 쪽에서 구역이 일부만 보이는 것이 정상 동작**이다(SP-10: 1000×700 지정 시 600×400 쪽은 34%, 배율은 같게 유지, AC-170·ui-guide에 명시). **응답 100ms**: 줌 계산+`SetView`+양쪽 `Follow`는 0.2µs(100ms의 0.000%)라 통과, **실제 그리기를 포함한 p95 ≤ 100ms는 미측정**이며 Windows 기준 PC에서 SP-3 방식(R-tree 컬링, 10만 객체)으로 **M-5 측정 항목**에 넣는다(AC-172).
- 표시·설정에는 영향이 없다(`AppSettings`에 저장하지 않음, 세션 간 유지 안 함).

### 5.8 설정·최근 파일 (SETM / SVC)
```
AppSettings {
  int SchemaVersion = 1;                         // 아직 배포 전이라 1 유지. 배포 후 필드 의미가 바뀔 때만 올린다
  FontMapping[] FontMappings;                    // 원래 글꼴 이름 → 대체 글꼴 패밀리 (AC-46)
  string DefaultFont = "<번들 한글 글꼴>";         // 기본 대체 글꼴 (AC-44)
  Background Background = Black;                 // Black | White (AC-47, ui-guide Q-2 기본 검정)
  CompareDefaults Compare { double Tolerance = 0.001; bool GeometryOnly = false }   // F-17. 제외 레이어 기본값은 두지 않음(ui-guide S-8)
  SnapDefaults Snap { bool Enabled = true; bool Endpoint = true; bool Midpoint = true; … }  // F-21·F-53, 전체 필드는 5.18.4
  bool Ortho = false;                            // F-52, 5.18.4
  WindowLayout Window {                          // ui-guide 9절 창·패널 복원 (Q-16)
    WindowBounds? Bounds { double X, Y, Width, Height }   // 일반(복원) 상태의 위치·크기, DIP. null이면 처음 실행 규칙
    bool IsMaximized = false;
    PanelState LayerPanel    { double Width = 240; bool IsCollapsed = false }   // 200~400
    PanelState PropertyPanel { double Width = 280; bool IsCollapsed = false }   // 240~420
    PanelState DiffListPanel { double Width = 380; bool IsCollapsed = false }   // 320~560 (S-6)
    bool DiffDetailCollapsed = false }           // S-6 "선택한 차이" 상세 접힘
  string LogLevel = "Information";               // 8절. Information | Debug. 화면 없음(파일 직접 수정) [가정]
  string? Language = null;                       // F-40, 5.10.1. "ko" | "en". null=아직 안 고름(첫 실행은 OS 언어 규칙, 고르기 전에는 저장 안 함). 인식 못 하는 값은 null로 취급
}
ISettingsStore { AppSettings Load(); void Save(AppSettings s) }   // %APPDATA%\IdpDrawingTool\settings.json
IRecentFilesStore { IReadOnlyList<string> Items; Add(path); Remove(path); Clear() }   // 최대 10, recent.json
```
- 기존 `bool SnapOn`은 `Snap.Enabled`로 옮겼고 `CompareDefaults`의 내용을 적었다. 나머지 필드는 추가다. `ISettingsStore`·`IRecentFilesStore` 계약은 그대로다.
- **각 값의 바뀌는 시점** `[가정]`
  - 글꼴 매핑·기본 글꼴·비교 기본값·스냅 기본값: S-8 `[확인]` 때 저장. 글꼴 매핑은 다음에 도면을 열 때 적용(ui-guide S-8 문구).
  - 배경: S-8과 도구 모음 `배경` 전환 모두 같은 값을 바꾸고 즉시 저장(다음 실행에도 유지).
  - 화면 언어(F-40): 상단 컨트롤과 S-8 항목이 같은 값을 바꾸고 즉시 저장(`[확인]`·`[취소]`와 무관, 5.10.4). 같은 값 재선택은 무시.
  - 스냅·직교: `[2026-12-25 F-52·F-53으로 대체]` 상태 표시줄·막대·F3·F8·S-8이 같은 값을 바꾸고 즉시 저장한다(5.18.4).
  - 창·패널 배치: 앱 종료 시 한 번 저장. 최대화 상태에서 끝나면 `IsMaximized=true`, `Bounds`는 마지막 일반 상태 값을 유지한다. 창 폭 1280 미만에서 속성 패널이 **자동으로** 접힌 것은 저장하지 않고, 사용자가 직접 접거나 편 것만 저장한다.
  - 같은 세션 안에서 S-5에 남는 직전 비교 값(ui-guide S-5)은 설정이 아니라 메모리 상태다.
- **복원 시 검증**(설정 파일은 사용자가 고칠 수 있는 입력으로 본다, 7절): `Bounds`가 현재 연결된 어느 화면의 작업 영역과도 겹치지 않으면(모니터 분리·해상도 변경) 버리고 처음 실행 규칙(작업 영역 90%, 가운데)을 쓴다. 크기는 최소 1024×680으로, 패널 너비는 각 범위로 자른다. JSON으로 읽히지만 값이 음수·NaN·범위 밖이면 해당 필드만 기본값(파일 전체를 버리는 것은 아래 읽기 실패 규칙일 때만). 허용 오차는 S-5와 같은 범위(0 초과 1000 이하)를 벗어나면 기본값.
- 앱 종료 시 배치 저장이 실패하면 사용자에게 알리지 않고 `Warning` 로그만 남긴다(종료를 막지 않음). S-8 `[확인]` 저장 실패는 ui-guide `error.settingsSaveFailed`.
- 설정 파일에는 경로·도면 내용이 없다(최근 파일은 `recent.json`). 로그에 설정 값 전체를 남기지 않는다.
- 읽기 실패·형식 오류·미래 `SchemaVersion`이면 기본값으로 시작하고 원래 파일을 `settings.json.invalid`로 남긴 뒤 경고 로그(설정 손상으로 앱이 못 뜨는 일 방지).
- 글꼴 매핑의 대체 글꼴은 **설치된 글꼴 패밀리 이름 또는 번들 글꼴만** 고를 수 있다. 임의 글꼴 파일 경로는 받지 않는다(7절).
- 저장소에는 가상 매핑 예시만 둔다(`samples/settings.example.json`, 예: `sample_kr.shx → 번들 한글 글꼴`). 회사 글꼴 이름은 넣지 않는다(Q-21).

### 5.9 렌더링 설계 (5.7 보충)
- **그리기 경로**: Avalonia 11 사용자 지정 컨트롤 `DrawingCanvas`가 `Render`에서 `ICustomDrawOperation`을 넘기고, 그 안에서 `ISkiaSharpApiLeaseFeature`로 얻은 `SKCanvas`에 직접 그린다. Avalonia 도형 객체는 만들지 않는다.
- **층 구분**: (1) 정적 층 — 도면 객체(표시 목록), (2) 오버레이 층 — 선택 강조, 편집 미리보기, 스냅 표시, 창 선택 사각형, 동기화 커서. 마우스 이동은 오버레이만 다시 그린다.
- **큰 도면 전략 (SP-3에서 확정)**: 화면 경계 컬링(공간 인덱스), 픽셀보다 작은 객체·2픽셀 미만 문자는 생략 또는 사각형(LOD), 블록 인스턴싱(블록별 표시 목록 1벌 + 변환 행렬), 상호작용 중 비트맵 변환 미리보기 후 입력이 멈추면 다시 그리기, `SKPicture`+R-tree 재생 중 측정이 좋은 방식.
- **원점 이동(AC-13)**: 표시 목록은 `LocalOrigin`(열 때 도면 범위 중심)을 뺀 로컬 좌표를 float로 저장한다. 화면 변환 행렬은 double로 계산한 뒤 Skia에 넘긴다. 아주 깊게 확대했을 때(화면 1픽셀 < 로컬 좌표 float 정밀도의 4배)는 화면 안 객체만 Core의 double 좌표에서 바로 화면 좌표를 계산해 그린다(이때 화면 안 객체 수가 적어 비용이 작다). 확대 범위는 1e-6 ~ 1e6 픽셀/도면 단위로 제한한다 `[가정]`.
- **한글·SHX(AC-12, AC-44~46)**: SHX 도형은 그리지 않고 `FontResolver`가 매핑 표 → 기본 대체 글꼴(번들 한글 글꼴) 순으로 TrueType 글꼴을 고른다. 문자 높이는 도면 높이 그대로, 폭 비율·기울기는 변환 행렬로 적용. AC1015·AC1018 도면은 헤더의 코드 페이지로 문자열을 디코딩하며, 앱 시작 시 `CodePagesEncodingProvider`를 등록한다(SP-4).
- **색**: `ColorResolver`가 ACI 256색 표(Core 상수)·BYLAYER·BYBLOCK(블록 참조 색 상속)·트루컬러를 처리하고, ACI 7은 배경 반대색(AC-47). 차이 표시 색은 ui-guide 토큰.
- **두 화면 동기화(AC-67)**: 두 캔버스가 `SyncedViewport` 하나를 바인딩한다. 같은 `Center`·`PixelsPerUnit`을 쓰므로 두 캔버스 크기가 같으면 표시 범위 차이는 0픽셀이다. 크기가 다르면 중심·배율이 같고 보이는 폭만 다르다(ui 메모 참고).

### 5.10 화면 언어 선택 (F-40, AC-177~AC-198, 2026-12-13 추가, auto dev, 재승인 대상)
> 전제 사실(코드 확인 2026-12-13): 문구 사전 `Resources/Strings.axaml`은 키 641개(한국어 원본, 신규 UI 키 약 5개가 더해져 영어 사전 기준 약 646개, 5.10.9 ②). `Strings.Get`·`Strings.Format` 호출은 `src/` 36개 파일에 350줄(그중 ViewModel 안 `=>` 속성식 104줄, 나머지는 대입·메서드 안 호출이며 줄 기준 근사로 약 229줄이 `=>` 없는 줄). XAML은 `StaticResource` 29곳(아이콘 16, 팔레트 템플릿 3, 색 토큰 10 — **문구 키는 0**), `DynamicResource` 356곳(문구·토큰·글꼴 포함). `AutomationProperties.Name` 23곳. Core·Dwg의 사용자 문구는 `Core/Compare/DiffCsvWriter.cs`의 `KoreanDiffTextFormatter`(`IDiffTextFormatter` 구현)뿐이고 `Strings` 호출은 Core·Dwg에 0건이다. 앱 전역에서 숫자·날짜는 이미 `CultureInfo.InvariantCulture`로 쓴다.
> 따라서 "StaticResource → DynamicResource 이관"은 **문구에 대해 필요 없다**(이미 전부 동적). 일이 되는 곳은 (1) ViewModel에 값으로 저장된 문구, (2) `Strings` 캐시, (3) Core의 CSV 문구, (4) 레이아웃이다.

**5.10.1 문구 사전 구조와 설정**
- 파일: `Resources/Strings.axaml`(한국어 원본, 지금 그대로, 항상 로드) + `Resources/Strings.en.axaml`(영어, 같은 키 이름). 키 이름·`{name}` 자리표시자는 두 파일이 같다. 근거: 기존 방식(리소스 사전, ui-guide 11절 키)을 유지하고 새 패키지(resx 등)를 들이지 않는다.
- **누락은 구조로 막는다**: 영어 사전은 *덧씌우는 사전*이다. 조회 순서가 영어 → 한국어이므로 영어에 없는 키는 한국어가 나온다(AC-187 대체 동작). 출시 기준(누락 0)은 시험으로 지킨다(5.10.8).
- `LocalizationService`(Desktop/Services, 신규): `AppLanguage { Ko, En }`, `Current`, `Set(AppLanguage)`, `event LanguageChanged`, `Resolve(AppSettings, CultureInfo uiCulture)`. 첫 실행(저장된 값 없음)은 `CurrentUICulture.TwoLetterISOLanguageName == "ko"`이면 Ko, 아니면 En `[가정]`(AC-182. 근거: Windows 표시 언어와 같은 값이고 설치 직후 사용자가 읽을 수 있는 쪽. 대안: 항상 한국어).
- `AppSettings`(5.8)에 `string? Language = null`("ko" | "en"; null이면 아직 고르지 않음) 추가. `SchemaVersion`은 1 유지(필드 추가만, 기본값 null). 인식 못 하는 값은 null로 보고 오류 없이 OS 규칙(AC-181). 사용자가 고르기 전에는 저장하지 않는다(AC-182). 고르면 **즉시 저장**(배경과 같은 규칙, 5.8). 저장 실패는 알림 띠(`error.settingsSaveFailed`)로 알리되 그 실행에서는 선택 언어가 유지된다. `AppSettings`는 하나의 메모리 인스턴스를 읽어 고쳐 쓴다(다른 값을 옛 값으로 덮지 않는다).
- 번역 안 하는 것(AC-183): 도면 안 이름·문자, 파일 경로, 로그, `ErrorCode` 이름, 설정 키. **주의**: `AppSettings.DefaultFontName = "<번들 한글 글꼴>"`은 화면에 보이는 한국어 값이 설정 파일에 저장되는 자리다. 구현 때 언어 중립 표지값(예: `"bundled"`)으로 바꾸고 화면에는 문구 키(`font.bundled`)로 보여 준다. 기존 저장값 `"<번들 한글 글꼴>"`은 읽을 때 표지값으로 인정한다(호환).

**5.10.2 실행 중 사전 교체 (재시작 없음, AC-178~AC-180, AC-186, AC-190)**
전환 순서(UI 스레드, `Set(lang)`):
1. `StringTable` 스냅샷 교체. `Strings.Get`은 지금의 `Application.TryGetResource` + 영구 캐시 대신, 두 사전에서 만든 **불변 사전**(영어 키 우선, 없으면 한국어)을 읽는다. 언어가 바뀌면 통째로 바꾼다(스레드 안전, 오래된 캐시가 남지 않음). `Strings.Format`·`Count` 시그니처는 그대로(호출처 350줄 수정 불필요).
2. `Application.Resources.MergedDictionaries`의 영어 덧씌움 사전을 넣거나 뺀다(한국어 사전은 항상 기본). **[SP-11 확정]** 나중에 추가한 사전이 이긴다 → 영어 사전은 **반드시 목록 끝에 추가**(한국어보다 앞에 넣으면 한국어가 이겨 무효). 교체는 같은 자리 대입(`md[i]=…`, 통지 1회) 한 번으로 하고 Remove+Add(통지 2회)는 쓰지 않는다. 영어에 없는 키는 한국어로 나온다. `{DynamicResource key}`(메뉴 `Header`, `ToolTip.Tip`, `AutomationProperties.Name`, 단추·레이블)는 **열린 메뉴·툴팁·컨텍스트 메뉴·모달 안 본문까지 즉시** 바뀐다(실측). **기각**: 단일 사전 641키 값 덮어쓰기(S-1 한 방향 p95 941ms, 덧씌움 교체는 1~5ms).
3. `LanguageChanged` 이벤트(약한 참조 구독, 대화상자 ViewModel이 쌓이지 않게): 구독자는 `ViewModelBase.OnLanguageChanged()`에서 `PropertyChanged(string.Empty)`를 낸다. **[SP-11 확정] `Set`은 아래 4가지를 모두 한다**(하나라도 빠지면 어긋남): (a) 사전 추가/교체 (b) `Strings` 캐시 비움 (c) `PropertyChanged("")` (d) `UpdateTitle()` 호출. `=>` 속성식은 **캐시 비움과 `PropertyChanged("")` 둘 다 있어야** 바뀐다(캐시만 비우면 TextBlock이 안 바뀌고, 통지만 하면 옛 문구를 다시 읽는다).

**갱신 안 되는 지점 8곳 (SP-11 실측, 구현 지시로 확정, 단위 ①~②에서 모두 처리)**
| # | 지점 | 원인 | 구현 지시 | 단위 |
|---|---|---|---|---|
| 1 | `WindowTitle` | `=>` 식이 아니라 `UpdateTitle()`가 값을 저장 | `OnLanguageChanged`에서 `UpdateTitle()` 호출 | ① |
| 2 | `StatusMessage`, 알림 띠 `NoticeViewModel.Text` | `Strings.Get` 값 저장 | `LocalizedText`(키+인자)로 보관 | ① |
| 3 | S-6 `DiffRow`·`LayerDiffRow`, `FilterChoice.Label`·`FontChoice.Label` | 생성자에서 문구 저장 | 행은 종류 enum + `LocalizationService.Version` MultiBinding(5만 행 21ms, 행 구독 불필요). 콤보 라벨은 `LocalizedText` 또는 재생성(`ItemsSource` 재설정은 선택이 해제되어 쓰지 않음) | ② |
| 4 | 대화상자 `Title` 8곳(S5·S8·S11·S9·S7·S12·레이어·`model.Title`) | 코드 비하인드 `Title = Strings.Get` 한 번 대입 | 열린 채 언어가 바뀌는 대화상자는 S-8·비모달 창뿐 → 이들만 `LanguageChanged`에서 제목 재설정(또는 XAML `Title={DynamicResource}`). 나머지 모달은 닫고 다시 열면 새 언어 | ① |
| 5 | `RebuildRecentMenu`의 "최근 목록 지우기" | 코드로 만든 `Header` | `OnLanguageChanged`에서 재호출 | ① |
| 6 | `MessageDialogModel`(제목·본문·단추) | 문자열 보관, 모달 | **허용**: 닫고 다시 열면 새 언어(영어 상태에서 새로 연 것 확인) | - |
| 7 | `ComboBoxItem Content={DynamicResource}`의 닫힌 선택 상자 | `SelectionBoxItem`이 값을 복사 | 제품에는 없음. **이 패턴 금지**(`ItemTemplate`+VM 라벨 속성 갱신). 시험으로 막는다 | ② |
| 8 | 캔버스 스냅 라벨(`CanvasLayers.cs`) | 그릴 때 `Strings.Get`(캐시를 비우면 다음 프레임부터 새 언어) | 전환 직후 캔버스 `InvalidateVisual` | ① |
- 문제 없음(실측): 닫힌 컨텍스트 메뉴 항목은 열릴 때 현재 언어로 해석, `AutomationProperties.Name`·UIA 피어 이름 갱신(`AutomationId` 98개 집합 전후 동일), VM 바인딩 툴팁은 통지만 필요.
4. 설정 저장(비동기). UI 갱신이 끝난 뒤에 하므로 1초 목표(AC-178)에 파일 쓰기가 들어가지 않는다.
- **ViewModel에 값으로 저장된 문구**(줄 기준 약 229줄, 구현 단위 ①에서 전수 분류): (a) 알림 띠·상태 안내·오류 안내처럼 *남아 있는 일회성 안내* → 문자열 대신 `LocalizedText`(키 + 인자, `ToString()`이 현재 언어로 만든다)를 보관하고 언어가 바뀌면 다시 그린다(AC-180 기본 경로). 인자의 도면 값(레이어 이름, 파일 이름)은 번역하지 않는다. (b) 선택 대상에서 만드는 목록(속성 패널 `PropertyRow` 등) → 언어 변경 시 만드는 메서드를 다시 호출한다. (c) `static readonly`·`const`에 담긴 문구(코드에서 1곳) → 호출 시점 조회로 바꾼다. (d) 기록·진단용 문자열은 대상 아님. 분류에서 (a)로 옮기기 어려운 일회성은 "다음 표시부터 새 언어"로 둔다(AC-180이 허용, `[가정]`, 목록은 handoff 8절에 적는다).
- **작업이 끝난 뒤 만드는 문구**: 저장·열기·비교·편집 작업은 결과를 `ErrorCode`·값으로 돌려주고, 문구는 *표시하는 순간* 현재 언어로 만든다(`ErrorPresenter`가 이미 그렇다). 작업 시작 때 문구를 만들어 쥐고 있지 않는다(AC-185).
- **긴 목록**(S-6 차이 목록 등 가상화 행): 행마다 구독하지 않는다. 행 문구는 종류 enum을 보관하고 XAML이 `LocalizationService.Version`(언어가 바뀔 때마다 1 증가하는 정수)과 함께 변환기로 문구를 만든다(MultiBinding) — 보이는 행만 갱신되고 5만 행이어도 비용이 늘지 않는다. 방식은 SP-11에서 행 1,000개로 확인한다.
- **AutomationName은 바뀌고 AutomationId는 유지**(AC-190): 이름은 위 DynamicResource 경로를 따르고 `AutomationId`는 XAML·코드의 리터럴이며 문구 사전에서 만들지 않는다. 시험이 두 언어에서 `AutomationId` 집합이 같고 이름은 달라짐을 확인한다. 코드 비하인드에서 이름·툴팁을 `Set`하는 곳(현재 `AutomationProperties.SetName` 0건)이 새로 생기면 `LanguageChanged`에서 다시 설정한다.
- **상태 유지**(AC-186): 창·도면·선택·Undo·뷰포트는 건드리지 않는다(문구 교체는 리소스·표시 속성 갱신뿐). 변경 표시(*)와 `CommandStack`은 언어 변경과 무관하다. 같은 언어를 다시 고르면 아무 일도 하지 않는다(AC-198).

**5.10.3 숫자·날짜·CSV (AC-184, AC-193, AC-194)**
- **서식 고정 `[가정]`**: `CurrentCulture`·`CurrentUICulture`를 언어에 맞춰 바꾸지 **않는다**. 숫자는 `InvariantCulture`(소수점 `.`, 천 단위 `,`: `Strings.Count`), 날짜·시각은 `yyyy-MM-dd HH:mm`(두 언어 같음). 근거: 코드가 이미 전부 Invariant이고, 문화권을 바꾸면 입력 파싱·CSV·내부 직렬화가 흔들린다(AC-193의 소수점 `.` 요구와 일치). 영어 사용자도 같은 표기라 혼동이 없다. (`LayerPicker`의 `CurrentCultureIgnoreCase` 검색은 OS 문화권이고 언어 선택과 무관하게 둔다.)
- **CSV**: 파일 구조는 언어와 무관(열 수·순서·BOM·핸들·위치 값). 머리글·차이 종류·객체 종류 이름·변경 요약 문장은 **내보내는 시점의 선택 언어**(AC-194 `[가정]`). 구현: Core는 이미 `IDiffTextFormatter`(`DiffCsvWriter.Write(..., formatter)`)로 문구를 주입받는다. Desktop에 `LocalizedDiffTextFormatter`(문구 사전 키 `csv.header.*`, `diff.kind.*`, `entity.kind.*`, `diff.summary.*`)를 두고 화면(S-6)과 CSV가 **같은 공급자**를 쓴다(AC-184: 화면·CSV 용어 일치). Core의 `KoreanDiffTextFormatter`는 Core 단독 시험·기본값으로 남기고, 시험이 "한국어 사전 값 = `KoreanDiffTextFormatter` 값"을 확인해 두 곳이 어긋나지 않게 한다. Core에 영어 문구를 새로 하드코딩하지 않는다(Core는 문구 출처를 모른다). 비교 판정·정렬은 문구와 무관(AC-184).
- **대안(사람 확인)**: CSV 머리글·종류 이름을 영어(또는 코드 값)로 **고정**. 장점: 언어가 다른 사람이 만든 CSV를 스크립트·엑셀 매크로로 같은 열 이름으로 처리, 시험 단순. 단점: 한국어 화면 사용자가 엑셀에서 영어 머리글을 본다. 추천은 현재안(선택 언어): 요구(AC-194)가 사용자 읽기를 우선했고 구조(열 순서)는 같아서 자동 처리는 열 번호로 가능하다.

**5.10.4 언어 컨트롤 배치 (AC-177, AC-189, AC-197, AC-198)** — 세부 모양은 ui-designer가 정하고 아래는 설계 제약이다.
- 위치: `MainWindow` 최상단 줄(메뉴 줄)의 오른쪽 끝에 고정, 도구 모음 줄과 별도. 메뉴는 왼쪽, 언어 컨트롤은 `DockPanel`의 오른쪽 도킹이라 메뉴·도구 모음이 커져도 밀려나지 않는다. 폭은 고정(약 120~140px) → 최소 창 1024×680에서 항상 보임(AC-177). 시작 화면(S-1)·도면 보기(S-4)·비교(S-5·S-6)는 같은 `MainWindow`의 화면 전환이라 한 컨트롤이 모두 덮는다.
- 형태 제안 `[가정]`: 두 칸 선택(RadioButton 두 개를 칸 모양으로 스타일: `한국어` | `English`, 선택 칸 강조). 근거: 항목이 2개라 드롭다운보다 한 번에 보이고, 방향키·Space로 키보드 조작이 되며, 현재 선택이 시각·접근성 모두 노출된다(AC-189). 컨테이너 `AutomationId` = `Main.Language`, 칸은 `Main.Language.Ko`·`Main.Language.En` `[가정]`(최종 식별자는 ui-guide). 접근성 이름은 `화면 언어`/`Language`(문구 키), 칸 이름 `한국어`·`English`는 **번역하지 않는 고정 표기**(자기 언어로 보여야 길을 잃지 않는다).
- `Alt+L`은 제안값: 컨트롤의 액세스 키 `_L`. 시험이 언어별 메뉴·단추의 액세스 키가 같은 범위에서 겹치지 않음을 확인한다(영어 사전은 한국어와 **같은 알파벳**을 액세스 키로 쓴다: `파일(_F)` ↔ `_File`, 단축키표·사용 습관 유지).
- **모달 대화상자 중 동작**(AC-185): Avalonia 모달은 주 창 입력을 막으므로 대화상자가 열린 동안 상단 컨트롤은 눌리지 않는다(AC-185 예비 경로). 설정 S-8에는 같은 값의 언어 항목(AC-198)이 있고 S-8이 열린 동안 바꾸면 **즉시 적용·저장**한다(`[확인]`·`[취소]`와 무관, 배경과 같은 규칙. 근거: 언어를 `[취소]`로 되돌리면 방금 읽던 화면이 다시 바뀌어 혼란). S-8의 같은 값 갱신은 `LanguageChanged`로 양방향 동기화(상단 컨트롤 ↔ S-8 항목 둘 다 한 상태를 구독, 같은 값 재선택은 무시). 그 밖의 모달(오류·확인·값 입력·진행)은 사용자가 닫은 뒤 바꾼다. **[SP-11 정정]** 이미 열린 모달 안의 `{DynamicResource}` 문구도 **즉시 바뀐다**(S-8 열린 채 실측). 따라서 "모달 안 문구는 바뀌지 않는다"는 전제는 틀렸다. 혼재가 남는 것은 값으로 쥔 것뿐이다: 대화상자 제목(위 표 4번)과 콤보 라벨(3번)은 S-8에서 `LanguageChanged`로 다시 설정하고, `MessageDialogModel`(6번) 같은 그 밖의 모달은 언어를 바꿀 수 없으므로(주 창 입력 차단) 혼재가 생기지 않는다.
- 비모달 작업 중(저장·열기·비교·편집 명령 대기)에도 컨트롤은 활성이고 작업에 영향을 주지 않는다(5.10.2). 편집 명령 안내줄("끝점을 지정하세요" 등)은 `LocalizedText`라 즉시 새 언어로 바뀐다.

**5.10.5 글꼴·레이아웃 (AC-191, AC-192)**
- UI 글꼴: 언어별로 바꾸지 않고 **하나의 글꼴 목록**을 토큰 `FontUi`로 정한다(예: `Segoe UI, Malgun Gothic, Apple SD Gothic Neo, Noto Sans KR`). 라틴 글자는 앞 글꼴, 한글은 문자별 대체로 뒤 글꼴이 맡는다. 근거: 언어 전환 때 글꼴이 바뀌면 줄 높이·너비가 변해 레이아웃이 흔들린다. `°`·`×`·`…` 지원은 SP-12에서 확인. 도면 캔버스 글꼴(`FontResolver`)은 별개라 영향 없음. 번들 한글 글꼴은 여전히 보류(16절).
- **영어가 길어지는 문제**: 한국어 한 글자(≈1em)가 영어로는 대개 2~2.5자(≈1.1~1.4em)가 된다. 위험 지점: 메뉴 줄·도구 모음(텍스트 단추), 상태 표시줄 안내(좁은 칸), 고정 폭 레이블이 있는 대화상자(설정·비교 설정·값 입력·색선종류), S-6 차이 목록 열 머리글, 툴팁 없는 아이콘 단추 옆 글자. 규칙: (1) 텍스트 컨트롤에 고정 `Width`를 쓰지 않고 `MinWidth`+내용 맞춤, (2) 대화상자는 `SizeToContent`+`MaxWidth`+`TextWrapping`, (3) 한 줄에 둘 수밖에 없는 곳은 `TextTrimming=CharacterEllipsis`+툴팁 전체 문구, (4) 영어 사전은 도구 모음·메뉴·단추에 **짧은 표현**을 쓴다(**[SP-12 확정]** 상대 예산 "한글×2.0·≤16자"는 폐기, 절대 예산: 단추 ≤12자, S-6 도구 모음 텍스트 단추 합계 ≤95자, S-4 ≤80자, 최상위 메뉴 ≤10자, 상태 안내 ≤44자+말줄임·툴팁. 값과 근거는 ui-guide 9.2와 같다), (5) 도구 모음은 폭이 모자라면 일부를 `더보기(»)` 넘침 메뉴로 보내지 않고(스크롤 금지, AC-192) 단추 문구를 줄이는 쪽으로 정한다 — 이를 위해 SP-12가 최소 창에서 도구 모음 폭 여유를 먼저 잰다. 최종 배치는 ui-designer.

**5.10.6 성능**
- 목표: 언어 전환 1초 이내(AC-178 `[가정]`), 10회 왕복 후 메모리 증가 1MB 이하. 사전 교체는 644~646개 문자열 조회 표 교체 + 리소스 통지 1회이고, 비용은 보이는 컨트롤의 다시 계산에 비례한다(가상화 목록은 보이는 행만). 예상 수백 ms 이내이나 `[가정]`이므로 SP-11이 S-4(도면 열림)·S-6(차이 1,000건)에서 측정한다. 영구 구독이 메모리 증가의 주원인이라 약한 구독·교체 사전 1개만 유지(이전 영어 사전 객체는 로드 후 캐시, 새로 만들지 않음)로 억제한다.
- **[SP-11 실측, Mac Headless]** 전환 완료까지 p95: S-4(선 2만) 20.7ms, S-6 1,000건 14.2ms, S-6 5만 건 106ms(40회) → 1초 목표 통과(Windows 미측정). 10왕복 메모리는 `GC.GetTotalMemory` 잡음 ±2~4MB(빈 사전 교체 대조군도 같음)라 **1MB 판정 불가, 누수 증거 없음**(단조 증가 없음, 200왕복 기울기 −18~+12KB). 이 기준은 **Windows 사람 확인으로 이관**(5.10.9 ③, dotMemory 등).

**5.10.7 보안·로그**
- 네트워크·새 파일 없음(AC-196). 영어 사전은 앱에 내장된 리소스이고 사용자가 편집하지 않는다. 설정 파일의 `Language`는 "ko"/"en" 외 값을 무시(7절 설정 파일은 입력으로 본다). 로그에는 시작 시 언어 코드 한 필드만 남기고 문구·도면 내용은 남기지 않는다. `ErrorCode`·로그 메시지 템플릿은 언어와 무관(AC-195). 오류 대화상자의 기술 상세·코드는 원문 그대로.

**5.10.8 시험 설계** (세부 계획은 qa-tester)
- 단위(Desktop.Tests, Headless 없이): (1) 한국어·영어 사전의 키 집합 동일, 값이 비어 있지 않음(AC-187), (2) `{name}` 자리표시자 집합 동일, (3) 영어 값이 한국어와 똑같은 항목은 시험이 *목록으로 출력*(실패 아님, 사람 확인), (4) 소스에서 `Strings.Get/Format`의 문자열 리터럴 키와 XAML `{DynamicResource ...}` 키를 정규식으로 모아 모두 사전에 존재(AC-188). 문자열 연결로 만든 키(`"version." + v`, `"dlg.style.aciName." + aci`, `"err.InvalidArgument.aci"` 등)는 대응 enum 값 전체·ACI 번호 범위를 순회해 키 존재를 확인, (5) 한국어 `LocalizedDiffTextFormatter` = `KoreanDiffTextFormatter`, 같은 도면 쌍을 두 언어로 비교해 차이 핸들 집합 동일(AC-184), (6) 설정 저장·복원·OS 언어 규칙·잘못된 값(AC-181·182), (7) XAML에서 문구 키를 `StaticResource`로 참조하지 못하게 하는 검사(새로 생기는 퇴행 방지).
- Headless UI: 창을 만들고 한↔영 10회 전환 — 오류 없음, 같은 `AutomationId` 집합, 이름·툴팁·메뉴 `Header`·대화상자 문구 변경, 뷰포트·선택·Undo·열린 파일 유지(AC-178~AC-190), 열린 메뉴·툴팁 팝업 갱신(SP-11 결과에 따라). 메모리 증가(AC-178)는 PerfTests 성격이라 수동·콘솔 측정. 두 언어 스크린샷을 1024×680에서 생성해 사람이 눈으로 확인(AC-192·AC-191).
- 사람 확인: 영어 번역 품질, Windows에서 글꼴 모양, 영어 사용자 시나리오 한 번.

**5.10.9 구현 단위 분해 제안** (frontend-dev, 데스크톱 독립 앱이라 backend-dev 없음)
| 단위 | 범위 | 끝났다고 볼 기준 |
|---|---|---|
| ① 전환 인프라·컨트롤·설정 | `LocalizationService`·`StringTable`·`Strings` 교체, 영어 덧씌움 사전을 **끝에 추가**(빈 `Strings.en.axaml` 골격 + 시험용 일부 키, 교체는 `md[i]=`), `Set` 4동작(사전·캐시 비움·`PropertyChanged("")`·`UpdateTitle()`), `AppSettings.Language`·OS 언어 규칙·즉시 저장, 언어 컨트롤(`Main.Language`)·S-8 항목 동기화, `LocalizedText`·`ViewModelBase.OnLanguageChanged`, **`FontUi` 토큰(전역 스타일, 한↔영 줄 높이 점프 3px 방지)**, 지점 표 1·2·4·5·8(`UpdateTitle`·`StatusMessage`/`Notice`→`LocalizedText`·S-8/비모달 제목 재설정·`RebuildRecentMenu` 재호출·캔버스 무효화), `DefaultFontName` 표지값, ViewModel 저장 문구 약 229줄 분류표(handoff 8절에 일회성 목록), `LocalizedDiffTextFormatter` 골격 | SP-11 통과(2026-12-13 부분 통과, 전환 방식 채택 가능). 컨트롤로 전환 시 한국어↔(부분)영어가 열린 창에서 바뀌고 상태 유지, 같은 `TextBlock` `Bounds.Height`가 두 언어에서 같음, 설정 시험(6), 한국어 화면 회귀 없음(기존 852개 시험 통과) |
| ② 영어 사전·화면 이관 | `Strings.en.axaml` 전체 번역(한국어 641키 + 신규 UI 키: `lang.control`·`lang.tip`·`dlg.settings.language`·`dlg.settings.languageNote`·`compare.csvPrefix` 5개 `[가정]`, CSV 포매터 키 `csv.header.*`·`entity.kind.*`·`diff.summary.*`는 이 단계에서 목록 확정; 자리표시자·액세스 키 규칙 준수), 길이 예산(단추 ≤12자·S-6 ≤95자·S-4 ≤80자·메뉴 ≤10자·안내 ≤44자)을 번역 규칙으로, **ui-guide 11.7 B-2 영어 단추 별칭 키 등록**(`Setup…`·`Recompare`·`Previous`·`Next`·`Export CSV…`·`Close`; 별칭 단추는 툴팁·접근성 이름에 정식 용어), 지점 표 3(`DiffRow`·`LayerDiffRow`·`FilterChoice`·`FontChoice`)·(a)(b)(c) 분류대로 ViewModel 문구를 `LocalizedText`·재생성으로 이관, CSV·S-6 종류 이름 키화, `KoreanDiffTextFormatter` 일치 시험, **시험 추가: `ComboBoxItem`에 `DynamicResource` 금지(표 7), 영어 상태에서 새로 연 모달(`MessageDialogModel`) 문구 확인(표 6)** | 5.10.8의 (1)~(5) 시험 통과, 영어 키 누락 0, 문구 키·빈 문자열 노출 0, 위 시험 2종 통과 |
| ③ 시험·레이아웃 보정 | Headless 전환 시험(AutomationId·이름·상태 유지·10회), 1024×680 영어 스크린샷, **고정 폭 수정**(ui-guide 9.2 13번: S-6 차이 목록 열 `36,56,80,*`, S-11 단축키 표 `90,*,160,90`, S-8 콤보 `Width`, S-1 드롭 안내), **상태 표시줄 안내 칸 `TextTrimming`+툴팁**, **도구 모음 글자 수 예산 시험**(자연 폭 합계로 단추 12자·S-6 95자·S-4 80자·안내 44자 위반을 목록 출력), 비ASCII 기호 아이콘화(ui-guide 10.1b), **Windows 사람 확인 절차서**(`docs/spikes/human-check-*` 형식): (1) 전환 p95 ≤1초(S-4·S-6 1,000건), (2) 10왕복 메모리 ≤1MB(dotMemory 등, Mac 판정 불가분), (3) 실제 글꼴(Segoe UI·맑은 고딕) 글리프 24종 두부 글자 0, (4) 배율 150·200% 레이아웃, (5) 열린 메뉴·툴팁 팝업 깜빡임·체감 | AC-177·AC-189~AC-192 시험·스크린샷 통과, Windows 확인 항목을 handoff 8절에 정리(결과 기록은 사람) |
- **편집 도구 막대 세로 스크롤**(알림 띠 있을 때 필요 571 > 514~549)은 한국어 기준선 문제라 이번 범위 밖(영어 시험은 기준선으로 뺀다).
- ①은 ②보다 먼저(전환이 되어야 ②의 영어가 화면에서 확인된다). ②의 번역 일부와 ③의 레이아웃 측정은 섞일 수 있어 ③은 ② 뒤에 하되 SP-12가 ① 전에 위험을 미리 알린다. 병렬은 하지 않는다(같은 ViewModel·XAML을 건드린다).
- 영향: ui-guide(언어 컨트롤 위치·형태·식별자, 11절 영어 문구 전체, `FontUi` 토큰, 길이 예산), test-plan(AC-177~AC-198, 5.10.8), devops(README·매뉴얼 언어 안내는 한국어만 — 제외 범위), requirements Q-31 확인.


### 5.11 문자 추가 (F-31, AC-199~AC-232, 2026-12-13 추가, auto dev, 재승인 대상)
기존 패턴 그대로다: Core 명령 + `CommandStack` 한 단계 + 임시 핸들 + `ApplyHandleRemap`(5.4, 5.4.1 `AddCircleCommand`와 같은 구조), 도구 상태 기계는 Desktop(5.4 대화형 입력). 새 아키텍처 요소는 없다. 기술 근거는 SP-13(`docs/spikes/results-sp13.md`, 통과, ZWCAD 표시만 사람 확인 대기). 네트워크·새 파일 없음, 로그에 문자 내용·좌표를 남기지 않는다(8절, AC-227·AC-195 원칙).

#### 5.11.1 범위와 결정
| 결정 | 근거 |
|---|---|
| 새 객체는 **TEXT 한 종류**, 정렬 왼쪽·기준선(`HAlign=0`, `VAlign=0`, `AlignPoint=null`), 폭 비율·기울기는 선택한 스타일 값 복사 | AC-201·AC-218·AC-232. 정렬은 제외 범위 |
| 새 **문자 스타일은 만들지 않는다**. 도면의 기존 `TextStyle` 이름만 참조 | AC-209. SP-13: 스타일 개수 불변 확인 |
| 입력 정제·검증 규칙은 Core의 순수 함수 `TextInputRules`에 한 벌만 둔다. UI(실시간 안내)와 명령(권위 있는 검증)이 같은 함수를 호출 | 두 곳이 어긋나지 않게 하기 위해(AC-203~AC-208) |
| **미리보기용 객체와 확정 객체를 같은 `TextEntityFactory.Build`로 만든다** | 미리보기와 결과가 같아야 한다(AC-217) |
| 각도는 UI가 **도(°)로 입력받아 파싱·정규화**하고 명령에는 **라디안 [0, 2π)** 으로 넘긴다. 수직은 90°(`π/2`), 세로쓰기 플래그는 건드리지 않는다 | AC-214·AC-215·AC-232. 회전 기능(5.4.1)은 각도를 라디안으로 받는 것과 같은 단위. SP-13: TEXT `Rotation`은 라디안 |
| 연속 배치 없음. 한 번 만들면 선택 모드로 돌아가고 새 객체가 선택된다 `[가정]` | AC-220, AC-139와 같음 |

#### 5.11.2 Core 계약
```
// Core/Editing
AddTextCommand(EditSession session, Point2 insert, string text, double height,
               double rotationRad, string styleName, int colorIndex)                     F-31 / AC-199~AC-232
   Name = "AddText". 현재 레이어는 생성자에서 session.CurrentLayer로 고정(AddCircleCommand와 같음).
   읽기 속성(실행 뒤): bool CurrentLayerHidden (레이어가 꺼짐·동결 → UI가 "보이지 않음" 안내, AC-219), string SanitizedText.
// Core/Editing/TextInputRules (순수 정적 함수, 단위 시험 대상)
   SanitizeContent(string raw) → (string Text, bool LineBreaksReplaced)
        1. CR LF·CR·LF 한 묶음마다 공백 1개로 바꾼다(LineBreaksReplaced=true, AC-206).
        2. 탭·그 밖의 제어 문자(U+0000~001F, U+007F~009F)는 제거한다. 짝이 없는 서로게이트도 제거 `[가정]`.
        3. 앞뒤 공백은 **유지**(AC-203). `%%d`·`\` 서식 표기는 건드리지 않는다.
   ValidateContent(string sanitized) → ErrorCode?       // 공백(U+0020)·탭만이거나 비었으면 TextEmpty, UTF-16 길이 > 256이면 TextTooLong(자르지 않음)
   ValidateHeight(double h) → bool                      // 유한 && 0 < h ≤ 1,000,000 (AC-208). 0.0001은 허용
   ParseAngleDegrees(string s) → AngleParse{ double? Degrees; AngleError? }   // 회전(F-25, AC-122)과 같은 파서·문구 규칙 재사용: 십진수, 끝 ° 허용, 지수·쉼표·@ 불가, 절댓값 ≤ 1e12, 빈 칸은 오류(AC-216)
   NormalizeAngleRad(double deg) → double               // 0 ≤ r < 2π (450→90°, -90→270°, 360→0). 0도도 정상값, NoChange 없음(AC-215)
   const MaxLength=256, MaxHeight=1e6, DefaultHeight=2.5, MaxCoordinate=1e12
// Core/Editing/TextEntityFactory
   Build(Handle h, string layer, Point2 insert, string text, double height, double rotationRad, TextStyle style, CadColor color) → TextEntity
        선종류 "ByLayer", HAlign=0, VAlign=0, AlignPoint=null,
        WidthFactor = style.WidthFactor(유한하고 > 0이 아니면 1), Oblique = style.Oblique(유한하지 않으면 0)
```
- **검증 순서**(5.4.1 공통 순서와 같은 정신, 한 번에 하나만 보고): ① 읽기 전용은 `CommandStack`이 `DocumentReadOnly`로 거절(3.4) → ② 위치가 유한하고 `|x|,|y| ≤ 1e12`, 각도가 유한, `colorIndex`가 0..256이 아니면 **`InvalidArgument`**(AC-202, AC-212) → ③ 내용 정제 → `TextEmpty`/`TextTooLong` → ④ 높이 `InvalidHeight` → ⑤ 현재 레이어: 없음 `LayerNotFound`, 잠김 `LayerLocked`(`CheckCurrentLayer`, AC-219, AC-137) → ⑥ 스타일 이름이 `model.TextStyles`에 없음 `TextStyleNotFound` → ⑦ 적용. 거절이면 모델·`PendingSaveHandles`·Undo 스택 불변.
- **새 `ErrorCode` 4개**: `TextEmpty`, `TextTooLong`, `InvalidHeight`, `TextStyleNotFound`. 근거: 5.4.1과 같다. 사용자 문구가 코드마다 달라 UI가 코드로 문구를 고른다(AC-204 "문자 내용을 입력하세요", AC-205 "256자까지", AC-208 "문자 크기가 올바르지 않습니다", AC-211 스타일 없음). 위치·색은 기존 `InvalidArgument`, 레이어는 기존 `LayerLocked`·`LayerNotFound`를 재사용한다. 스타일이 도면에 **하나도 없는** 경우(AC-211)는 명령 이전에 도구가 시작 단계에서 안내하고 시작하지 않는다(`TextStyleNotFound`와 같은 문구 사전 키 `err.NoTextStyle`를 따로 둔다). 각도 입력 오류는 명령 이전 UI 단계에서 `AngleParse`로 보인다(회전의 AC-124와 같은 위치).
- **실행·취소**: `Execute`는 `_text ??= TextEntityFactory.Build(session.NewTempId(), …)` 후 `ModelSpace.Add`. `Undo`는 `RemoveHandles`, `Redo`는 같은 객체(같은 임시 ID)를 다시 `Add`(AC-220). `RemapHandles`는 자기 핸들만 교체. 명령이 끝나면 새 핸들을 `EditSession.Selection`에 선택(기존 새 객체 선택 규칙과 같음, AC-218). `TouchedHandles`는 새 핸들 하나.
- 이 앱이 만든 TEXT는 일반 TEXT와 같다: `MoveCommand`·`CopyCommand`·`RotateCommand`·`ChangeLayerCommand`·`ChangeColorLinetypeCommand`·`EditTextCommand`·`DeleteCommand` 대상이다(AC-231). `EditTextCommand`는 `%%`·정제 규칙을 적용하지 않는 기존 동작을 유지한다(F-30은 변경 없음, AC-231).
- 비교(AC-226): 변경 없음. 새 TEXT는 핸들이 없던 객체라 "추가"로 판정되고, 비교 속성(내용·높이·색·스타일·각도·위치)은 저장된 값 그대로다. 왕복 값 일치는 SP-13으로 확인했다.

#### 5.11.3 문자 스타일 조회와 기본 선택
```
// Core/Model (추가)
DrawingModel.CurrentTextStyleName : string?      // 어댑터가 열 때 채움. 읽기 실패·존재하지 않는 이름이면 null
DrawingModel.TextStyleChoices() → IReadOnlyList<TextStyleChoice { TextStyle Style; TextStyleFontInfo Font }>
        // TextStyles 중 이름이 비지 않고 '|'(외부 참조 스타일)가 없는 것, 이름 순서(ordinal-ignore-case)
TextStyleDefaults.Pick(DrawingModel m) → string?
        // ① CurrentTextStyleName이 목록에 있으면 그것 ② "Standard"(대소문자 무시)가 있으면 ③ 목록 첫 스타일 ④ 목록이 비면 null (AC-210, AC-211)
TextStyleFontInfo { StyleFontKind Kind (TrueType|Shx|Unknown); string FontName; string? BigFontName }
        // TrueTypeFamily가 있으면 TrueType(FontName=패밀리). 없고 FontFile이 .shx이면 Shx. FontFile이 .ttf/.ttc/.otf이면 TrueType(파일 이름).
        // FontFile이 비어 있으면 Unknown(새 도면의 Standard). 화면에는 파일 이름을 도면 그대로 보인다(번역 안 함, AC-209, AC-229)
TextStyleAdvice.MayLackHangul(TextStyle s, string content) → bool
        // 내용에 한글(U+AC00–D7A3, U+1100–11FF, U+3130–318F)이 있고 Shx 스타일이며 BigFont가 없을 때 true `[가정]` (AC-210의 "한 번 안내" 근거, 스타일 이름별로 한 세션에 한 번은 Desktop이 기억)
```
- `Dwg/Reading/ModelMapper`: `document.Header.CurrentTextStyleName`을 `try/catch`로 읽는다. **SP-13**: 읽기는 왕복 후 조회되고(ST_KR 유지), setter만 없는 이름에 `KeyNotFoundException`이므로 **어댑터는 헤더에 쓰지 않는다**(앱은 현재 스타일을 바꾸지 않음, 저장 때 원본 값 유지, 3.3). `TextStyles` 매핑(`MapStyle`)은 기존 그대로다.
- 화면 표시 글꼴: 새 문자의 그리기는 기존 `FontResolver.Resolve(TextStyle)`(5.7). `Source != TrueType`이면(대체 글꼴을 쓰면) 선택 근처 안내를 보이고(AC-210), 한글은 번들·대체 한글 글꼴로 그려 □·?가 없다(AC-12).

#### 5.11.4 Dwg 쓰기와 저장
- **쓰기 코드 변경은 거의 없다.** `EntityWriter.CreateText`가 이미 `Value·InsertPoint·Height·Rotation(라디안)·WidthFactor·ObliqueAngle·Style·정렬`을 쓰고, 새 엔티티에 `ApplyStyle`(색·선종류)을 쓴다(5.3). 추가·확인할 것: (a) `StyleOrDefault`는 **스타일 이름이 없으면 조용히 `Standard`로 폴백**하는데, 추가 문자에서 이는 의도와 다른 결과이므로 새 TEXT의 스타일 이름이 도면에 없으면 `ApplyException(InvalidTarget)`로 그 저장을 거절한다(명령이 이미 `TextStyleNotFound`로 막으므로 방어선). 복사본·기존 객체의 동작은 바꾸지 않는다. (b) `AddText`로 만든 임시 ID가 `Add` 뒤 실제 핸들로 바뀌고 대응표로 `ApplyHandleRemap`이 호출되는 흐름은 원·호와 같다(3.3). (c) 임시 핸들 대응표에는 새 규칙이 없다.
- 저장 버전: 한글 안전한 AC1021 이상만 저장한다(5.3 `WritableVersions`). **SP-13: AC1021·AC1024·AC1027·AC1032에서 한글·공백·기호·`%%d`·256자·높이 0.0001·회전 0/90/45.5/270/315°·색 BYLAYER/BYBLOCK/ACI 1·255가 재열기 후 모두 일치(66/66)**. 읽은 도면에 TEXT를 `Add`해도 핸들이 부여되고 객체 수가 +1로 왕복한다.
- 요구 AC-203(`%%d` 그대로 저장)과 ZWCAD 표시 차이는 5.11.8 위험·15절에 올린다.

#### 5.11.5 Desktop 도구 상태 기계 (`AddTextTool`, TOOLS)
```
Idle ──시작(메뉴·단축키 T·막대 단추)──▶ 사전 검사 ──실패──▶ Idle (+안내, 도면 불변)
        사전 검사: IsEditAllowed(읽기 전용·저장 불가·저장 중·배치 탭 아님, AC-223) / TextStyleChoices 비어 있지 않음(AC-211) /
                   현재 레이어 존재·잠기지 않음(AC-219: 시작 때 한 번, 확정 때 명령이 다시 검사)
        통과 ──▶ Collecting { Draft, Position? }
Collecting:
  - 입력 패널(또는 창, 형태는 ui-designer)을 연다. Draft = { Content, HeightText, StyleName, ColorText, AngleChoice(수평|수직|숫자), AngleText }
  - 기본값: Content "", HeightText = 직전 사용값(앱 실행 중) 또는 2.5, StyleName = TextStyleDefaults.Pick, 색 256(매번 BYLAYER), 각도 0 (AC-207, 210, 213, 214)
  - 위치: 캔버스 클릭(스냅 켜짐이면 끝점·중점 후보 SnapService, AC-201) 또는 좌표 입력 `x,y`·`@dx,dy`(기존 점 입력 형식·오류 안내 AC-202, 단계 유지). 위치가 이미 있어도 다시 클릭하면 위치만 바뀐다 `[가정]`
  - 순서는 자유(위치 먼저/설정 먼저, ui-designer). 상태 표시줄 안내는 Position이 없으면 "문자를 넣을 위치를 지정하세요", 있으면 확정 안내(문구는 5.10 사전)
  - Draft가 바뀔 때마다 `TextInputRules`로 필드별 오류(색 외에 글자로, AC-230)를 계산해 보인다. 각도 선택지와 숫자 칸은 같은 값을 보여 준다(수직↔90, AC-214)
  - 확정 가능 조건: Position 있음 && 모든 필드 오류 없음. 확정 → `AddTextCommand` 생성·`CommandStack.Execute`. 거절(`LayerLocked` 등)이면 입력·위치 유지하고 안내
  - 확정 성공 ──▶ 새 TEXT 선택, 도구 종료 ──▶ Idle(선택 모드), `LastHeight` 갱신(세션 메모리만, 설정 파일에 쓰지 않음, AC-207)
  - Esc·취소 단추(어느 단계든, 입력 창에 포커스가 있어도) ──▶ Cancelled ──▶ Idle. 모델·선택·Undo 스택·IsDirty 변화 없음(AC-224)
  - 캔버스 클릭은 입력 내용을 지우지 않는다(AC-224). 언어 전환 때 Draft·Position·단계는 그대로(문구만 갱신, AC-229, `LocalizedText`)
  - 다른 편집 도구 단추를 누르면 Cancelled(입력 버림), 반대로 문자 추가 시작은 진행 중 도구를 취소(AC-225, 기존 도구 상호 배제 규칙 `ToolManager`). 구역 줌은 편집 진행 중 시작 불가(5.7.1). 실행 취소·다시 실행·삭제는 도구 활동 중 비활성 `[가정, 기존 도구 규칙 따름]`. 모달 창(S-10·색·선종류)이 열려 있으면 시작 불가
  - 저장 시작 때 도구가 진행 중이면 저장이 기다리거나 도구를 취소한다(기존 편집 도구와 같은 규칙, AC-223)
```
- **미리보기(AC-217)**: `Collecting` 동안 `TextEntityFactory.Build`에 임시 핸들(`Handle.Preview` 같은 모델에 넣지 않는 표지값)로 만든 `TextEntity`를 도구가 **캔버스 오버레이 목록**으로 내보낸다(회전 미리보기와 같은 경로, 모델 불변, 실행 취소 대상 아님). 위치가 없으면 커서(스냅 반영), 있으면 지정 위치. 내용이 비면 위치 표시만. 높이·각도·내용이 유효하지 않으면 마지막 유효 미리보기를 유지하거나 위치 표시만 `[가정]`. 그리기는 기존 `DisplayListBuilder` 문자 경로 + `FontResolver`이므로 새 렌더러가 없다.
- 입력 컨트롤의 접근성·식별자·단축키·형태·아이콘은 ui-designer. 이 설계는 필드·검증·상태만 정한다(AC-230 요구: 모든 컨트롤에 `AutomationId`).
- 문구 키(5.10.1 규칙, 한국어 원본+영어): 메뉴·툴팁·접근성 이름(`Main.Menu.AddText`, `S4.EditBar.AddText`), 입력 창 제목·레이블·단추·각도 선택지(수평·수직), 상태 안내, 오류·경고(`err.TextEmpty`·`err.TextTooLong`·`err.InvalidHeight`·`err.TextStyleNotFound`·`err.NoTextStyle`·줄바꿈 공백 변환 안내·SHX 대체 안내·한글 미지원 안내·레이어 숨김 안내). 도면 안 이름(스타일·글꼴·입력 내용)은 번역하지 않는다(AC-229). 이 키들은 5.10.8 시험(누락·자리표시자·호출 키)에 그대로 걸린다(AC-228).
- `FontUi`·길이 예산(5.10.5): 입력 창 영어 문구가 1024×680에서 막대 16단추·창 레이아웃을 깨지 않는지는 구현 단위 ③에서 같은 스크린샷 시험에 포함(AC-228).

#### 5.11.6 성능·보안
- 성능(AC-227): 명령은 O(1) 추가 + `SceneIndex` 갱신(5.4.1과 같은 비용). 미리보기는 TEXT 한 개 오버레이라 프레임당 비용이 문자 하나다. 측정은 AC-174와 같은 방법(M-5).
- 보안·견고함: 내용은 사용자가 입력하는 외부 입력이므로 `SanitizeContent`가 제어 문자·짝 없는 서로게이트를 제거해 DWG 쓰기·로그·CSV로 비정상 문자가 가지 않게 한다. 로그에는 내용·좌표·스타일 이름을 남기지 않고 명령 이름과 `ErrorCode`만 남긴다. CSV 비교 출력의 수식 주입 방어(5.5)는 새 문자에도 그대로 적용된다.

#### 5.11.7 구현 단위 분해 제안 (frontend-dev, 병렬 없음, ①→②→③)
| 단위 | 범위 | 끝났다고 볼 기준 |
|---|---|---|
| ① Core·Dwg | `TextInputRules`·`TextEntityFactory`·`TextStyleDefaults`·`TextStyleFontInfo`·`TextStyleAdvice`, `DrawingModel.CurrentTextStyleName`·`TextStyleChoices()`, `ModelMapper`의 현재 스타일 읽기(try/catch), `ErrorCode` 4개, `AddTextCommand`, `EntityWriter`의 스타일 없음 방어(5.11.4 (a)), `docs/spikes/results-sp13.md` 시나리오를 `Dwg.Tests` 왕복 시험으로 이관 | Core·Dwg 단위·왕복 시험 통과(수평·수직·임의 각도, 한글, 색 BYLAYER·ACI, 256자, 스타일 3종, AC1021·AC1032), 거절 코드별 시험, Undo·Redo 같은 임시 ID, 추가→저장→재열기 핸들 변환, 읽기 전용 거절, 잠긴 레이어 `LayerLocked`, 린트·빌드 경고 0 |
| ② Desktop | `AddTextTool` 상태 기계, 입력 패널/창·ViewModel, 미리보기 오버레이, 메뉴·단축키 T·막대 16번째 단추, 도구 상호 배제·비활성 규칙, 상태 표시줄 안내·알림, 문구 사전 한국어·영어 키 | Headless 시험: 시작 → 위치·내용 → 확정 → 선택·Undo, Esc 취소(도면 불변), 오류 안내(AC-202·204·205·206·208·211·216·219), 도구 충돌(AC-225), 읽기 전용·배치 탭 비활성, 언어 전환 중 상태 유지(AC-229), 5.10.8 사전 시험 통과 |
| ③ 시험·마무리 | AC-199~AC-232 시험 이름 연결, 접근성(키보드만, `AutomationId`, AC-230), 영어 스크린샷 1024×680(AC-228), 성능 M-5(AC-227), 사람 확인 절차(H5-1~H5-3, handoff 8절), README·CHANGELOG(devops) | AC 매핑 100%, 사람 확인 목록 등록 |
- 영향: ui-guide(막대 16번째 단추·AC-115 목록·입력 창·미리보기·문구·단축키 T·AutomationId), test-plan(AC-199~AC-232), requirements(아래 5.11.8 확인 사항), devops(README·user-guide·CHANGELOG·handoff). db-design 해당 없음(DB 없음).

#### 5.11.8 위험·`[가정]`·사람이 판단할 사항
| 항목 | 내용 |
|---|---|
| `%%d`·`%%c`·`%%p` 표시 차이 `[판단 필요]` | 저장은 그대로(SP-13 통과)이나 ZWCAD는 표시할 때 °·Ø·±로 바꿔 그린다. 앱 화면은 그대로 보이므로 같은 도면이 두 프로그램에서 다르게 보일 수 있다. 추천: 설계는 요구대로 그대로 저장, 사람 확인 H5-3 후 필요하면 요구 AC-203을 "ZWCAD에서는 제어 표기가 변환되어 보인다"로 고치고 입력 창에 한 줄 안내를 둔다 |
| 한글 미지원 판정 휴리스틱 `[가정]` | 파일만으로 SHX가 한글을 그리는지 알 수 없어 "SHX이고 BigFont가 없으면 한글 미지원 가능"으로 안내한다(오탐·미탐 가능, 안내만 하고 막지 않음) |
| 현재 문자 스타일 불변 | 앱은 `CurrentTextStyle`을 바꾸지 않는다(저장 시 원본 유지). AC-210의 "알 수 없으면" 폴백은 읽기 실패·없는 이름일 때이며 손상 파일로 읽기 실패하는 경우는 구현 때 FX-BAD에 한 건 추가해 확인 |
| 외부 참조 스타일(`xref|이름`) 제외 `[가정]` | 목록에서 뺀다(참조가 끊길 수 있음). 요구에 없는 세부값 |
| 높이 상한 1e6·좌표 상한 1e12 | 요구 AC-208·AC-202 값 그대로(ACadSharp 쪽 제한 없음, SP-13은 0.0001과 일반 값까지 확인) |
| 스타일 고정 높이 | 스타일에 고정 높이가 있어도 입력 높이가 우선(AC-207). 엔티티 `Height`가 곧 그리기 높이이므로 구현은 단순 |
| 연속 배치 없음 | 한 번 만들면 선택 모드(AC-220) |
| SP-13 한계 | ZWCAD 표시(수평·수직·임의 각도·한글·SHX) 미확인: H5-1~H5-3 `[사람 확인 대기]`. 실패 시 대안: 해당 스타일 종류 안내 강화 또는 새 TEXT를 TrueType 스타일로 제한 |

### 5.12 끌어서 이동 (F-41, AC-243~AC-256, 2026-12-13 추가, auto dev, 재승인 대상)
- 구성: 캔버스 입력은 `Controls/DrawingCanvas.cs`, 상태와 확정 규칙은 `ViewModels/DrawingViewModel.DragMove.cs`, 미리보기 그리기는 `Controls/CanvasLayers.cs`.
- 상태 흐름: 대기 → 누름(`CheckDragStart`: 명령 대기·선택된 객체 5 DIP 이내일 때만 `Allowed`, 제한 상태면 `Blocked`, 그 밖은 `None`로 기존 선택 처리) → 끌기 시작(캔버스가 누른 점에서 4 DIP 이상 움직이면 `BeginDragMove`, 누른 점은 스냅하지 않음) → 끌기 중(`UpdateDragMove`가 변위만 갱신, 도면 데이터 불변, 목표점에만 스냅 적용) → 놓기(`CommitDragMove`: 변위 0이면 도면·실행 취소 단계 불변, 아니면 F-23의 `MoveCommand`를 한 번 실행해 실행 취소 한 단계) 또는 취소(`CancelDragMove`: Esc, 마우스 캡처 상실, 언어 전환, 도면 교체).
- 이동 규칙은 새로 만들지 않고 F-23 이동 명령을 재사용한다(잠긴 레이어 제외, 지원하지 않는 종류 제외, 핸들 유지). 끌기 중에는 Ctrl+Z·Delete·단축키·F2·휠을 무시한다.
- 미리보기: 선택 객체를 변위만큼 옮긴 모습을 점선으로 그린다. 대상이 1000개(`DragPreviewFullLimit`)를 넘으면 외곽선 상자로 줄인다(`DragPreviewIsBox`). 변위 ΔX·ΔY는 명령 안내줄(`DragPrompt`)에 표시한다.
- 제한: 읽기 전용·저장 불가·저장 중·배치 탭은 `Blocked`(안내만). 비교 화면(S-6)에는 이 경로가 없다.
- 시험: `tests/IdpDrawingTool.Desktop.Tests/DragMoveTests.cs`(Headless). 성능과 화면 모양은 사람 확인(`docs/handoff.md` 8.6절 61~65번).

### 5.13 손 도구 (F-42, AC-257~AC-282, 2026-12-14 추가, auto dev, 재승인 대상)
- 구성: 켜짐 상태와 전환은 `ViewModels/DrawingViewModel.Hand.cs`(`IsHandMode`, `ToggleHand`, `EndHand`, 변경 알림). 편집 막대 단추는 `ViewModels/MainWindowViewModel.EditBar.cs`, 보기 메뉴·H 키는 `ViewModels/MainWindowViewModel.Zoom.cs`와 `Views/MainWindow.axaml`. 캔버스 입력은 `Controls/DrawingCanvas.cs`(켜짐 동안 끌기를 화면 이동으로만 처리), 비교 화면은 `Controls/CompareCanvas.cs`와 `ViewModels/CompareWorkspaceViewModel.cs`(한쪽 끌기로 두 패널 동기 이동).
- 상태: 켜짐은 화면 상태일 뿐이다. 저장하지 않고 도면 교체·재시작 때 꺼진다. Core 명령을 만들지 않으므로 실행 취소 단계와 변경 표시(dirty)를 바꾸지 않는다(AC-270).
- 이동: 뷰 변환(화면 좌표 평행 이동)만 바꾼다. 배율·도면 데이터·선택 집합은 그대로다. 켜짐 동안에는 선택·창 선택·끌어서 이동(F-41) 경로를 건너뛴다. 편집 명령이 진행 중이면 명령을 취소하고 켠다(AC-276). 명령이 시작되지 못하면 손 도구를 유지한다.
- 끄기: Esc, 선택 단추, H, 다른 편집 명령 시작. 비교 화면 진입 때 도면 쪽은 끈다(AC-263).
- 커서: Avalonia 기본 커서(켜짐 Hand, 끄는 중 SizeAll)로 대체한다. 열린·쥔 손 비트맵은 쓰지 않는다 `[가정]`.
- 제한: 읽기 전용·저장 불가·저장 중·배치 탭에서도 동작한다. 시작 화면(S-1)에서는 단추·메뉴가 비활성이고 H는 무시한다(AC-259).
- 시험: `tests/IdpDrawingTool.Desktop.Tests/HandToolTests.cs`(Headless). 태그 없는 AC 262·268·277·279·280은 `docs/test-plan.md` 1.10절에 따로 적었다.

### 5.14 심볼 (F-43·F-44, AC-283~AC-324, 2026-12-14 추가, auto dev, 재승인 대상)
기존 패턴 그대로다: Core 명령 + `CommandStack` 한 단계 + 임시 핸들 + `ApplyHandleRemap`(5.4.1·5.11), 도구 상태 기계는 Desktop. 새 요소는 둘: **블록 정의 생성을 저장 반영에 더하는 것**과 **사용자 심볼 라이브러리 파일**. 기술 근거는 SP-14(`docs/spikes/results-sp14.md`, 118/118 통과, ZWCAD 열림만 사람 확인 `[사람 확인 대기]`: H14-1·H14-2). 네트워크 없음. 로그에는 심볼 이름·좌표를 남기지 않고 명령 이름·`ErrorCode`·개수만 남긴다.

#### 5.14.1 결정
| 결정 | 근거 |
|---|---|
| 심볼은 도면에서 **블록 정의(BLOCK_RECORD)+INSERT**. 정의는 원점(0,0) 기준, 안의 객체는 레이어 `0`·색·선종류 **BYBLOCK** | AC-283·AC-295. SP-14: 왕복·재사용 통과 |
| 블록 이름: 내장 `IDP_SYM_<코드>`, 내 심볼 `IDP_USR_<이름>` | AC-283·AC-313. SP-14(c): 한글·공백·`-`·`_` 왕복 통과 |
| 이름 충돌은 **거부하지 않고 `_2`~`_99` 접미로 새 정의**. 같은 이름 정의의 **내용이 같으면 그것을 재사용**(`_n` 포함) | AC-295 `[가정]` 허용안. 사용자 블록은 불변. SP-14(d): 같은 이름 `Add`는 `ArgumentException`이라 사전 검사 필수 |
| 정의는 **내용 비교로 재사용**(블록 이름만 믿지 않음) | 다른 도구가 만든 같은 이름 블록을 심볼로 오인하지 않기 위해 |
| 새 정의는 **저장 반영 때(`ChangeApplier`) BlockRecord로 만든다**. 모델에는 명령 실행 때 `BlockDefinition`을 넣는다 | 5.4 방침(모델 변경은 명령, 파일 반영은 어댑터). 반영은 멱등(이미 BlockRecord가 있으면 건너뜀) |
| 실행 취소로 정의가 모델에서 사라져도 저장된 파일의 정의는 지우지 않는다(고아 정의 허용) | AC-296 `[가정]`·PURGE 제외(11절). 비교는 정의를 대상에 넣지 않음(AC-300) |
| 비균등 배율·뒤집기는 만들지 않는다. 읽기는 지원(SP-14(e)) | AC-292·AC-302 |
| 내 심볼 객체의 색·선종류는 **BYBLOCK으로 통일**, 레이어는 `0`. 문자 스타일 이름은 유지(없는 도면이면 `Standard`) `[가정]` | 내장과 같은 표시 규칙(INSERT 색을 따름). 원본 색 손실은 requirements 확인 사항(반환 참고) |

#### 5.14.2 내장 심볼 정의 (Core/Symbols)
```
SymbolSource { Builtin, User }
SymbolDefinition(string Id, SymbolSource Source, string BlockBaseName, string? NameKey, string? UserName,
                 IReadOnlyList<Entity> Shapes, Bounds2 Extent)
   // Shapes: LineEntity·CircleEntity·ArcEntity·PolylineEntity(내 심볼은 TextEntity도). 핸들은 Handle.Preview 표지값, Layer "0", Color/Linetype ByBlock
   // Builtin: Id=코드(ARROW…), BlockBaseName="IDP_SYM_"+코드, NameKey="sym.<코드>"(한국어·영어 사전, AC-306). 모양은 -0.5~0.5, 문자·속성 없음
   // User:    Id=GUID 문자열, BlockBaseName="IDP_USR_"+UserName, 좌표는 기준점이 원점
BuiltinSymbols.All : IReadOnlyList<SymbolDefinition>          // 10종을 코드로 정의(데이터 파일 없음)
SymbolGeometry.Instantiate(SymbolDefinition d, Point2 at, double scale, double rotationRad) → IReadOnlyList<Entity>
   // 미리보기·S-14 썸네일용. 모델에 넣지 않는다
```
- 10종 모양은 `BuiltinSymbols.cs`에 선·원·호 좌표로 둔다(가상의 일반 도형). 단위 시험이 ① 전부 -0.5~0.5 안 ② 문자·속성 없음 ③ 코드·이름 키 중복 없음 ④ 사전 두 벌에 키 존재를 확인한다.
- 모양을 코드로 두는 이유: 사용자가 수정 못 하고(AC 범위), 파일 읽기 실패 요인이 없어 "내장은 항상 동작"(AC-320·AC-324)이 쉬워진다.

#### 5.14.3 `AddSymbolCommand`·`EditInsertCommand` (Core/Editing)
```
AddSymbolCommand(EditSession session, SymbolDefinition def, Point2 insert, double scale, double rotationRad, string layer)   F-43 / AC-288~AC-299
   Name = "AddSymbol". 읽기 속성: string BlockName(확정 이름), bool CreatedDefinition, bool LayerHidden(AC-294 알림)
   검증 순서: ① 읽기 전용은 CommandStack(DocumentReadOnly) → ② 위치 유한·|x|,|y| ≤ 1e12, 각도 유한이 아니면 InvalidArgument
              → ③ 배율 0.001~1000 유한이 아니면 새 ErrorCode InvalidScale → ④ layer 없으면 LayerNotFound, 잠기면 LayerLocked
              → ⑤ 이름 확정(SymbolBlockResolver) 실패면 새 ErrorCode SymbolNameConflict
   SymbolBlockResolver.Resolve(DrawingModel m, SymbolDefinition d) → (string Name, bool NeedsCreate)
        base 이름 → base_2 … base_99 순으로 보며 ① 같은 이름(대소문자 무시) 정의가 없으면 그 이름·NeedsCreate ② 있고 내용이 같으면 그 이름·재사용 ③ 다르면 다음 후보. 모두 소진이면 실패
        "내용이 같다" = 객체 종류·개수·좌표·반지름·각도·bulge가 1e-9 이내, 문자는 내용·높이 같음
   Execute: 이름 확정 → NeedsCreate면 Model.SetBlock(BlockDefinition(이름, (0,0), false, false, null, Shapes, 임시 핸들)) + session.AddPendingBlock(이름)
            → InsertEntity(session.NewTempId(), layer, ByLayer, "ByLayer", 이름, insert, (s,s), rotationRad, 빈 속성)를 ModelSpace.Add. 선택은 바꾸지 않는다(연속 배치)
   Undo: INSERT 제거. 이 명령이 정의를 만들었다면 정의도 모델에서 제거(Model.RemoveBlock, 새 internal)·AddPendingBlock 취소. 정의가 이미 있었으면 그대로(AC-296)
   Redo: 같은 객체·같은 임시 핸들로 되돌림. RemapHandles: 자기 INSERT 핸들만 교체
EditInsertCommand(EditSession session, Handle insert, double? scale, double? rotationRad, string? layer)                       F-43 수정 / AC-301~AC-303
   바뀐 항목만 넘긴다. 삽입점·핸들·블록 이름 불변. 배율은 X=Y=scale(삽입점 고정). 각도는 절대값(정규화 0 ≤ r < 2π). 레이어는 INSERT 것만
   비균등(X≠Y) INSERT에 scale을 주면 InvalidArgument(AC-302 UI는 입력 비활성). 속성(ATTRIB)이 있는 INSERT는 scale·각도를 주면 InvalidArgument — 속성 위치를 따라 옮기지 않아 블록과 어긋나기 때문 `[가정]`, 레이어만 허용
   값이 모두 같으면 NoChange(실행 취소 단계 없음, AC-303). 검증은 AddSymbolCommand ③④와 같다. Undo는 이전 값 복원
```
- **저장 반영(Dwg)**: `EditSession`에 `PendingBlocks`(이름 집합) 추가. `ChangeApplier.Apply` 1) 준비 단계에서 `PendingBlocks` 중 모델에 있고 `cad.BlockRecords.Contains(name)`이 아닌 것을 `BlockRecord`+내부 엔티티(`EntityWriter.Create`, 색 BYBLOCK, 레이어 `0`)로 만들되 문서 변경은 2) 직전에 한꺼번에 한다. INSERT 생성은 기존 `EntityWriter`의 INSERT 경로를 그대로 쓴다(블록 조회는 이미 존재). 저장 성공 뒤 정의 핸들은 `ApplyDimensionBlocks`와 같은 방식으로 모델에 돌려준다. 읽기(`ModelMapper`)는 **변경 없음**(SP-14 (f)).
- **기존 명령**: 이동·복사·회전·삭제·레이어는 이미 INSERT를 지원(5.4.1)하므로 변경 없음(AC-298). 복사된 INSERT는 같은 블록 이름을 가리킨다. `SceneIndex`는 `Blocks`를 이미 본다.
- **새 `ErrorCode` 2개**: `InvalidScale`, `SymbolNameConflict`(사용자 문구가 달라 UI가 코드로 고름, 5.11.2와 같은 근거).
- 비교(AC-300): 변경 없음. INSERT는 추가·삭제·변경(삽입점·배율·회전)으로 판정되고 정의는 대상이 아니다.

#### 5.14.4 사용자 심볼 라이브러리 (F-44, AC-313·AC-319~AC-321)
```
// Core/Symbols  (IO 없음)
SymbolNameRules.Normalize(string raw) → string                // 앞뒤 공백 제거, 연속 공백은 유지
SymbolNameRules.Validate(string name, IEnumerable<string> existingUserNames) → NameError?
        // 1~31자(UTF-16)·허용 문자(한글·영문·숫자·공백·_·-)·내 라이브러리 중복(대소문자 무시)·내장 표시 이름(한국어·영어 사전 값 둘 다)과 같음 → 거부
UserSymbolFile (DTO)        { int Version=1; List<UserSymbolRecord> Symbols }
UserSymbolRecord            { string Id(GUID); string Name; string CreatedUtc(ISO); List<ShapeRecord> Shapes }
ShapeRecord                 { string Kind("line"|"circle"|"arc"|"poly"|"text"); 숫자 필드들 }   // 좌표는 기준점 원점
ISymbolLibraryStore         { LoadResult Load(); SaveResult Add(UserSymbolRecord); SaveResult Rename(string id, string newName); SaveResult Delete(string id); }
LoadResult { IReadOnlyList<SymbolDefinition> Symbols; LibraryState State(Ok|Missing|Corrupt|NewerVersion|IoError); }
```
- **파일**: 앱 설정 폴더의 `symbols.json`(`AppPaths.SymbolsFile` 추가, 기존 `settings.json`·`recent.json`과 같은 폴더 `%APPDATA%\IdpDrawingTool`). 구현은 `Desktop/Services/JsonSymbolLibraryStore`(기존 `JsonSettingsStore`와 같은 위치·방식). JSON을 쓰는 이유: 사람이 열어 확인 가능, 이미 쓰는 System.Text.Json, 별도 DWG 의존 없음. DWG를 라이브러리로 쓰지 않는다(ACadSharp는 Dwg 프로젝트에만, 3.2) `[가정]`.
- **버전**: `version` 필드 정수 1. 더 큰 값이면 `NewerVersion`: 읽지 않고(내장만) **쓰기도 막는다**(새 앱이 쓴 데이터를 옛 앱이 깎는 것 방지) + 안내. 필드는 무시 가능한 추가에만 호환.
- **읽기**: 파일 ≤ 10MB, 심볼 ≤ 500개, 심볼당 객체 ≤ 1000개, 숫자는 유한(NaN·무한 거부)이어야 하며 검증을 통과한 심볼만 쓴다. 파일 전체가 파싱 불가·구조 오류면 `Corrupt`. **어느 경우도 파일을 고치거나 지우지 않는다**(`.invalid`로 옮기는 설정 저장소와 다르게 사용자 데이터이므로 그 자리 보존). 없음은 `Missing`(정상, 빈 목록). 실패 시 내장만 쓰고 "내 심볼을 불러오지 못했습니다" 안내(AC-320).
- **쓰기(원자적)**: 모든 변경은 **파일 잠금 → 최신 파일 다시 읽기 → 변경 적용 → 임시 파일(같은 폴더, 고유 이름)에 쓰고 `Flush(true)` → `File.Replace`(없으면 `Move`)** 순서. 이전 파일은 `symbols.json.bak`으로 한 벌 남는다. 실패하면 원본 불변(AC-320). `Corrupt` 상태에서 새로 만들기를 하면 **기존 파일을 `symbols.json.corrupt-<시각>`으로 복사해 보존한 뒤** 새 파일을 만든다 `[가정]`(사용자 데이터 손실 방지). `NewerVersion`이면 만들기·이름 바꾸기·삭제 모두 거부.
- **동시 실행**: 프로세스 사이 잠금은 `symbols.json.lock` 파일을 `FileShare.None`으로 열어(최대 3초 재시도) 얻는다(.NET 이름 있는 Mutex는 Mac에서 프로세스 간 불가). 읽기-수정-쓰기를 잠금 안에서 하므로 두 앱이 만든 심볼이 서로 덮어쓰이지 않는다. 잠금을 못 얻으면 저장 실패 안내(입력 유지). S-14를 열 때마다 파일을 다시 읽어 다른 앱의 변경이 보인다. 이미 열린 앱의 목록은 S-14를 다시 열 때 갱신(실시간 감시 없음) `[가정]`.
- 이름 바꾸기: 파일의 `Name`만 바꾼다(`Id`·모양 불변). 도면 안 블록 이름은 그대로(AC-319). 삭제는 파일에서만 지운다. 이후 같은 모양을 새 이름으로 넣으면 새 정의가 생긴다(내용이 같아도 이름이 다른 후보라 5.14.3 규칙으로 별도 정의 `[가정]`).
- 개인정보(AC-321): 이름·모양·생성 시각·Id만 저장(도면 경로·사용자 이름 없음). 로그에 이름 안 남김.

#### 5.14.5 사용자 심볼 만들기 (Core/Symbols·Editing, AC-309~AC-317)
```
SymbolFromSelection.Build(DrawingModel m, IReadOnlyCollection<Handle> selected, Point2 basePoint, string name)
        → SymbolBuildResult { SymbolDefinition? Definition; IReadOnlyList<Handle> Used; int ExcludedCount; ErrorCode? Error }
   포함: LineEntity·CircleEntity·ArcEntity·PolylineEntity(LWPOLYLINE)·TextEntity. 그 밖(치수·해치·MTEXT·INSERT·타원·스플라인·미지원)은 제외하고 개수만 센다(AC-311)
   지원 객체 0개 → EmptyTarget, 1000개 초과 → 새 ErrorCode SymbolTooLarge. 좌표는 모두 −basePoint 이동, 색·선종류 BYBLOCK, 레이어 "0"
SymbolFromSelection.DefaultBase(DrawingModel m, handles) → Point2     // 지원 객체 경계 상자의 중심(AC-314)
CreateSymbolReplaceCommand(EditSession session, SymbolDefinition def, IReadOnlyCollection<Handle> used, Point2 insertAt, string layer)   (AC-312)
        "원본 교체" 한 단계: used 삭제(잠긴 레이어 객체가 있으면 LayerLocked로 전체 거절) + AddSymbolCommand와 같은 방식으로 INSERT(배율 1·각도 0) 추가·정의 생성. 레이어는 used 중 가장 많은 레이어, 같으면 현재 레이어(AC-312)
```
- **순서와 실패 처리**(`CreateSymbolFlow`, Desktop 서비스): ① 이름·기준점 검증 → ② `ISymbolLibraryStore.Add` → 실패면 안내하고 입력 유지, 도면 불변 → ③ 원본 교체 옵션이 켜져 있으면 `CreateSymbolReplaceCommand` 실행 → 이 명령이 거절하면(레이어 잠김 등) **라이브러리에는 이미 저장됐음**을 안내한다(되돌릴 수 없음, AC-316). 교체 옵션이 꺼져 있으면 도면·Undo 스택·dirty 불변(AC-310·AC-324).
- 만든 직후 목록에 반영: Add 성공 시 `SymbolCatalog`(내장+내 심볼 합본, 내장 위·내 심볼 이름순, AC-318)를 다시 구성.

#### 5.14.6 새로 그려서 만들기 (AC-317, 가장 작은 구조 `[가정]`)
- **임시 작업 도면 = 파일 없는 메모리 `DrawingDocument`를 새 `DrawingViewModel`로 감싸 별도 창(`SymbolWorkWindow`)에 띄운다.** `DrawingViewModel`의 생성자가 `(DrawingDocument, LoadReport, AppSettings)`이고 비교 화면도 이미 도면 둘을 쓰므로 인스턴스가 하나뿐이라는 가정이 없다(구현 첫 작업으로 확인). 새 문서: 빈 `DrawingModel`(레이어 `0`만, 헤더 현재 레이어 `0`), `SourceInfo`는 가짜 경로 `(작업 도면)`·`IFormatSession=null`, 파일 서비스·저장·최근 파일·`ChangeApplier`를 거치지 않는다(열기·저장 메뉴 없음).
- 기존 그리기·편집 도구(선·원·호·문자·이동·복사·회전·삭제·실행 취소)를 같은 `ToolManager`·같은 명령으로 재사용한다(새 명령 없음). 이 창의 막대는 기존 편집 막대에서 심볼 단추를 뺀 것(심볼 안 심볼 방지). 원래 도면 `EditSession`과 상태를 공유하지 않으므로 원래 도면은 불변(AC-317).
- **"심볼로 저장"**: 작업 도면의 모든 객체(선택 불필요)에 `SymbolFromSelection.Build`를 적용하고 5.14.5의 이름·기준점·라이브러리 저장 흐름을 같은 서비스로 쓴다(기본 기준점 = 경계 상자 중심). 저장 성공 시 창을 닫고 S-14 목록 갱신. 닫기·취소 때 객체가 있으면 확인(AC-317). 좌표 입력·스냅은 그대로 동작.
- 크기 한도·성능은 같은 규칙(객체 1000개, AC-323). 대안(구조가 안 맞을 때): 같은 창 안에 작업 도면 탭을 두는 것은 비교·탭 구조 변경이라 채택하지 않고, 위 구조가 막히면 구현 단위 ②를 멈추고 팀장에게 올린다.

#### 5.14.7 Desktop 상태 기계 (`SymbolTool`, TOOLS, AC-284~AC-291·AC-301~AC-305)
```
Idle ──시작(막대 17번째 단추·편집 메뉴 "심볼 삽입…"·I)──▶ 사전 검사 ──실패──▶ Idle (+안내, 도면 불변)
      사전 검사: IsEditAllowed(읽기 전용·저장 불가·저장 중·배치 탭 아님, AC-284·AC-304)
      선택이 INSERT 정확히 1개 ──▶ Dialog{Mode=Edit}; 선택 없음 ──▶ Dialog{Mode=Add}; 그 밖(여러 개·혼합) ──▶ 비활성+이유 안내(AC-301)
Dialog(S-14): SymbolCatalog(목록·구분 글자·미리보기 `SymbolGeometry.Instantiate`), Draft{ SymbolId, ScaleText, AngleChoice/AngleText, Layer }
      기본값: 처음은 첫 심볼(ARROW)·배율 1·각도 0·현재 레이어, 이후 직전 값(세션 메모리만, AC-287)
      검증은 Core 순수 함수 `SymbolInputRules`(배율·각도는 5.11 `TextInputRules.ParseAngleDegrees`·`NormalizeAngleRad` 재사용) 한 벌을 UI와 명령이 같이 쓴다
      확인(Add) ──▶ Placing{Settings}    확인(Edit) ──▶ EditInsertCommand 실행 ──▶ Idle    취소 ──▶ Idle(도면·선택·Undo 불변, AC-305)
Placing: 안내줄 "심볼 삽입 위치를 지정하세요", 커서에 미리보기 오버레이(`Instantiate`, 모델 불변·Undo 대상 아님, 스냅 반영)
      클릭 또는 좌표 입력(x,y·@dx,dy, 기존 점 입력·오류 안내 AC-290) ──▶ AddSymbolCommand 즉시 실행 ──▶ 다시 Placing(같은 설정, 한 배치=한 Undo 단계, AC-291·AC-296)
      거절(LayerLocked 등)이면 안내하고 Placing 유지. LayerHidden이면 알림 한 번(AC-294)
      Esc·막대 단추·다른 편집 명령 시작 ──▶ Idle(만든 것은 남고 미리보기만 사라짐). 심볼 단추·I 다시 누름 ──▶ Dialog 다시(진행 중 배치 종료)
      휠·Space 이동은 허용(AC-305). Ctrl+Z는 방금 배치를 취소하고 Placing 유지 `[가정]`. 도면 닫기·교체 시 배치 취소(AC-305)
```
- 두 번 클릭으로 수정 모드: 캔버스 더블클릭이 INSERT 위에서 일어나면 Edit 대화상자(기존 선택 규칙 위에 얹음). F-41(끌기)·F-42(손 도구)와 충돌하지 않게 손 도구 켜짐이면 건너뛴다.
- 미리보기 상한: 심볼 객체가 1000개를 넘는 경우는 없지만(한도) 연속 배치 중 프레임 비용은 객체 수에 비례하므로 `DragPreviewFullLimit`(5.12)과 같은 값이면 외곽선 상자로 대체.
- 만들기 진입(F-44): 편집 메뉴 "심볼 만들기…"(선택 ≥ 1에서 활성, AC-309)와 S-14의 "새로 그려서 만들기…"·"이름 바꾸기"·"삭제". 이름 바꾸기·삭제는 확인 대화상자 후 `ISymbolLibraryStore`를 호출한다. 문구 키는 5.10.1 규칙(`sym.*`, `S4.EditBar.Symbol`, `Main.Menu.AddSymbol`, `Main.Menu.CreateSymbol`, 내장 이름 `sym.<코드>`), 사용자 이름은 번역하지 않는다(AC-322).

#### 5.14.8 구현 단위 (frontend-dev, 병렬 없음, ①→②)
| 단위 | 범위 | 끝났다고 볼 기준 |
|---|---|---|
| ① 내장 심볼 넣기·수정 (F-43, AC-283~AC-308) | Core `SymbolDefinition`·`BuiltinSymbols`·`SymbolGeometry`·`SymbolBlockResolver`·`SymbolInputRules`, `Model.RemoveBlock`·`EditSession.PendingBlocks`, `AddSymbolCommand`·`EditInsertCommand`, `ErrorCode` 2개, Dwg `ChangeApplier` 블록 정의 생성(+`Dwg.Tests` SP-14 시험 이식), Desktop `SymbolTool`·S-14(내장만, 구분·미리보기)·막대 17번째 단추·메뉴·I·더블클릭 수정·문구 키·미리보기, 비교·이동·복사·삭제 회귀 | AC-283~AC-308 시험(이름에 `AC-n`), 저장→재열기 정의 1개·INSERT 일치, 심볼 안 쓴 도면 바이트 비교 회귀(AC-308), 영어 1024×680 스크린샷(막대 17단추), 사람 확인 H14-1·H14-2 등록 |
| ② 사용자 심볼 (F-44, AC-309~AC-324) | Core `SymbolNameRules`·`UserSymbol*` DTO·`SymbolFromSelection`·`CreateSymbolReplaceCommand`·`ErrorCode.SymbolTooLarge`, Desktop `JsonSymbolLibraryStore`(잠금·원자적 쓰기·상태)·`AppPaths.SymbolsFile`·`SymbolCatalog`, 만들기 창, S-14의 이름 바꾸기·삭제·"새로 그려서 만들기", `SymbolWorkWindow`(5.14.6) | AC-309~AC-324 시험, 라이브러리 파일 오류 7종(없음·빈 파일·잘린 JSON·중복 Id·큰 버전·객체 한도 초과·읽기 전용 폴더)에서 내장 정상·파일 보존, 두 프로세스 동시 쓰기 시험, 성능(AC-323: 100개 열기 500ms, 1000객체 저장 1초) |
- 영향: ui-guide(S-14, 만들기 창, 작업 도면 창, 막대 17단추, 메뉴, 키 I, 문구), test-plan(AC-283~AC-324), requirements(5.14.9), devops(README·user-guide·CHANGELOG, handoff에 H14-1·H14-2와 라이브러리 위치 안내 AC-321). db-design 해당 없음.

#### 5.14.9 위험·`[가정]`·pm 확인 사항
| 항목 | 내용 |
|---|---|
| ZWCAD 열림 `[사람 확인 대기]` | SP-14는 ACadSharp 왕복만 확인. H14-1·H14-2. 실패 시 대안: BYBLOCK 대신 BYLAYER 고정, 내 심볼에서 TEXT 제외 |
| 속성(ATTRIB) 있는 INSERT 수정 | AC-302는 "속성은 수정 안 함"인데 배율·각도를 바꾸면 속성이 블록과 어긋난다. 설계는 이 경우 레이어만 허용 `[가정]` → pm: AC-302 문구 확인 |
| 내 심볼 색 | AC-313~AC-315에 색 규칙이 없다. 설계는 BYBLOCK으로 통일(원본 색 손실). 원본 색 보존이 필요하면 요구 추가 → pm 확인 |
| AC-295 "거부 또는 `_2`" | 설계는 `_2`~`_99` 접미(사용자 블록 불변). 100개 모두 점유 같은 경우는 `SymbolNameConflict` 거부 |
| 라이브러리 목록 갱신 | 다른 앱 변경은 S-14를 다시 열 때 반영(실시간 감시 없음) |
| 작업 도면 창 구조 | `DrawingViewModel` 이중 인스턴스 가정을 구현 첫날 확인. 안 되면 팀장에게 반환 |
| 성능 | 연속 배치 INSERT는 O(1)+`SceneIndex` 갱신, 정의 1개라 파일 크기는 INSERT 수에 비례(AC-299). 측정은 M-5 방법 |
| 보안 | 라이브러리·이름은 외부 입력: 이름 규칙 검증, 크기·개수·유한 숫자 한도, JSON 파싱 오류는 `Corrupt`로만 처리(예외가 앱을 중단하지 않음), 로그에 이름·좌표 없음 |

### 5.15 앱 자체 파일 열기·저장 창 (F-45, AC-325~AC-341, 2026-12-23 추가, auto dev, 재승인 대상)

- **배경·결정**: 개인 Windows PC에서 기본 선택창(StorageProvider)이 뜬 뒤 마우스가 먹지 않고 약 5초 후 앱이 종료됐다. 선택창 호출 자체를 없앤다. 대체(폴백) 경로는 두지 않는다. `IFileDialogService`(열기·다른 이름으로 저장·CSV 저장 3개 메서드)는 그대로 두고 구현만 `Views/InAppFileDialogService`로 교체했다(`AvaloniaFileDialogService` 삭제, `AppComposition`에서 연결). 호출부 4곳(주 창 열기, 비교 설정 A·B, 다른 이름으로 저장, CSV 내보내기)은 변경 없음. 끌어다 놓기·최근 파일은 이 창을 거치지 않는다.
- **구조**: Core `Files/FileBrowsing.cs`(`FolderReader` 비동기 폴더 읽기·드라이브 목록, `EntryComparer` 폴더 먼저·자연 정렬, `PathInput` 경로 해석(따옴표·공백 정리, `..` 정규화, UNC 허용), `SaveFileName` 이름 검사·확장자 부여). Desktop `FileDialogViewModel`(상태·명령), `FileDialogWindow`(S-15, 모달), `LastFolderStore`.
- **폴더 읽기(AC-335·AC-336)**: `Task.Run`으로 UI 스레드 밖에서 읽고 취소 토큰·10초 제한(`FolderReader.DefaultTimeout`)을 건다. 응답 없는 UNC는 읽기 작업을 버려 두고 `TimedOut`을 돌려준다. 새 이동이 시작되면 이전 읽기를 취소하고 낡은 결과는 버린다(세대 번호). 숨김·시스템 항목은 건너뛰고, 항목 단위 읽기 오류는 그 항목만 건너뛴다. 이름·수정 일시·크기만 읽는다. 목록은 `ListBox` 가상화(한 번에 교체한 리스트).
- **마지막 폴더(AC-331)**: `%APPDATA%\IdpDrawingTool\lastfolder.json`에 폴더 경로 하나만 저장. `[가정]` settings.json에 넣지 않은 이유: 주 창이 종료 때 자기 복사본으로 settings.json 전체를 다시 저장하므로 중간에 쓴 값이 덮어써진다. 시작 폴더 순서는 호출자가 준 폴더(다른 이름으로 저장 시 원본 폴더) → 마지막 폴더 → 문서 폴더 → 드라이브 목록이며, 후보 실패는 오류로 보이지 않는다.
- **소유 창**: 비교 설정 같은 모달 위에서도 열려야 하므로 `IClassicDesktopStyleApplicationLifetime.Windows`에서 보이는 가장 위의 창(진행 창 제외)을 소유 창으로 쓰고, 없으면 주 창.
- **보안·로그**: 경로는 로그에 남기지 않는다(새 로그 호출 없음). 덮어쓰기 확인·.bak은 기존 저장 흐름이 그대로 맡는다(이 창은 경로만 반환). 네트워크 이웃 검색은 없고 UNC는 입력으로만.
- **시험**: Core `FileBrowsingTests`(임시 폴더, 5000개 읽기·취소·정렬·경로·확장자), Desktop `FileDialogTests`(ViewModel·Headless 창·키 입력). 기존 `FakeFileDialog`는 유지. Windows 실기기 확인은 handoff 8절 항목(AC-338).

### 5.17 그리기 확장: 폴리선·사각형·원 2점/3점·호 중심·시작·끝 (F-48~F-51, AC-390~AC-424, 2026-12-24 추가, auto dev, 재승인 대상)
기존 방식 그대로다: Core 명령 + `CommandStack` 한 단계 + 임시 핸들 + `ApplyHandleRemap`(5.4), 단계 흐름은 `EditController`(5.11과 같은 선례). 새 계층·라이브러리·파일 형식은 없다. **Dwg 어댑터는 바꾸지 않는다**: 새 LWPOLYLINE은 기존 `EntityWriter.CreatePolyline` 경로를 타며 SP-15(`docs/spikes/results-sp15.md`, 450/450)로 확인했다. Q-39의 가정을 그대로 따른다.

#### 5.17.1 Core 계약
```
// Core/Geometry (순수 함수, 만들 수 없으면 null. tol = 0.001, maxRadius = 1e9)
RectangleGeometry.FromCorners(Point2 a, Point2 b) → IReadOnlyList<Point2>?
        // |dx| ≤ tol 또는 |dy| ≤ tol 이면 null. 순서 (minX,minY)→(maxX,minY)→(maxX,maxY)→(minX,maxY): 지정 방향과 무관(AC-401·402)
CircleGeometry.FromDiameter(Point2 a, Point2 b) → (Point2 Center, double Radius)?        // 거리 ≤ tol, 반지름 > maxRadius 이면 null (AC-408)
CircleGeometry.FromThreePoints(a, b, c) → (Center, Radius)?     // ArcGeometry.FromThreePoints 결과의 중심·반지름을 쓴다(일직선·겹침·상한 판정 공유, AC-409·410)
ArcGeometry.FromCenterStartEnd(Point2 center, Point2 start, Point2 end) → ArcGeometry?
        // r = |start-center| ∈ (tol, maxRadius], |end-center| > tol. startAngle·endAngle = atan2를 [0,2π)로. 끝점은 각도만 쓴다(AC-416)
        // sweep = (end-start) mod 2π. r·min(sweep, 2π-sweep) ≤ tol 이면 null(360° 호를 만들지 않음, AC-417). 항상 반시계(AC-415)

// Core/Editing
AddPolylineCommand(EditSession session, IReadOnlyList<Point2> vertices, bool closed)      // 폴리선·사각형 공용, Name "AddPolyline"
        // 입력 목록은 복사해 둔다. 비유한 → InvalidArgument. 점 수 < 2(닫힘이면 < 3) → InvalidArgument.
        // 이웃 꼭짓점(닫힘이면 끝-첫 꼭짓점 포함) 거리 ≤ 0.001 → DegenerateGeometry. 현재 레이어 규칙 CheckCurrentLayer(LayerNotFound·LayerLocked)
        // PolylineEntity(임시 ID, 현재 레이어, ByLayer, "ByLayer", bulge 0, closed, PolylineSource.LightWeight, Elevation 0)
AddArcCommand(EditSession session, ArcGeometry geometry)      // 생성자 추가. 3점 생성자와 동작은 그대로. 각도 비유한·반지름 범위 밖 → DegenerateGeometry
AddCircleCommand                                             // 변경 없음. 2점·3점은 Core 기하로 중심·반지름을 구해 그대로 호출
// Core/Snapping
SnapService.Find(cursor, tolWorld, modes, filter, IReadOnlyList<Point2>? pendingPath = null)
        // pendingPath의 꼭짓점 = Endpoint, 이웃 구간 중점 = Midpoint 후보를 더한다. 스냅 종류 설정을 따르고 레이어 필터는 적용하지 않으며 Source = Handle.None (AC-400)
```
- `MoveCommand` 등 기존 명령, `PolylineEntity`, 선택·측정·비교·심볼 코드는 바꾸지 않는다. 결과가 일반 LWPOLYLINE·CIRCLE·ARC라 자동으로 적용된다(닫힌 폴리선 면적 측정 포함).

#### 5.17.2 단계 흐름 (Desktop `EditController`)
| 도구 (`EditTool`) | `EditStage` 순서 | `@` 기준점 | 완료 |
|---|---|---|---|
| `Polyline`(신규) | PolylineFirst → PolylineNext(반복) | 직전 꼭짓점 | Enter·더블클릭(열림), C(닫힘), 첫 점 재지정(닫힘) |
| `Rectangle`(신규) | RectFirst → RectSecond | 첫 모서리 | 둘째 점 |
| `Circle` 중심·반지름 | CircleCenter → CircleRadius | 기존 | 기존(AC-406) |
| `Circle` 2점 / 3점 | CircleP1 → CircleP2 (→ CircleP3) | 직전 점 | 마지막 점 |
| `Arc` 3점 | ArcStart → ArcMid → ArcEnd | 기존 | 기존(AC-413) |
| `Arc` 중심·시작·끝 | ArcCenter → ArcCenterStart → ArcCenterEnd | 중심, 그다음 시작점(AC-419) | 끝점 |

- 새 단계는 모두 `NeedsPoint`에 넣고, `Polyline`·`Rectangle`은 `BlockedWhileSaving` 대상에 더한다(AC-423). 시작 시 `WarnIfCurrentLayerHidden`(AC-422). 완료하면 `Rearm()`으로 같은 도구·방식의 첫 점 단계로 돌아간다(선·폴리선·사각형·원·호, AC-427~AC-431, 2026-12-25 개정). 점 없는 단계의 Enter·Esc·다른 도구 선택·저장·비교 진입이 도구를 끄고, 실행 취소·다시 실행은 도구를 유지한다. 새 객체를 자동 선택하지는 않는다 `[가정]`(근거: 선·원·호와 같음. AC-420의 "속성 패널에 보임"은 선택했을 때로 해석. 문자 추가만 자동 선택).
- 명령이 거절되면(잠긴 레이어 등) 점을 버리지 않고 마지막 단계에 머문다(기존 원·호와 같음).
- **폴리선 규칙**: 점 목록 `_points`는 컨트롤러에만 있고 모델에는 넣지 않는다(AC-398·399·423). 점 판정 순서: ① 직전 점과 ≤ 0.001 → "같은 점"(AC-395) ② 첫 점과 ≤ 0.001 → 점 3개 이상이면 닫고 완료, 2개면 "3개 이상 필요"(AC-394) ③ 추가. Enter: 0점 = 조용히 도구 종료, 1점 = "2개 이상 필요" 안내 후 그 점만 버리고 도구 유지(AC-396·428), 2점 이상 = 열린 폴리선.
- **점 되돌리기** `UndoPoint()`: 마지막 점 제거, `_lastInput`을 새 마지막 점(비면 명령 시작 전 값)으로, 0점이면 PolylineFirst. 연결: 캔버스 U·Backspace, 입력 상자의 `U`+Enter·빈 상태 Backspace·빈 상태 Ctrl+Z, `DrawingViewModel.Undo()`(점이 있으면 `UndoPoint`를 부르고 스택은 건드리지 않음). `CanUndo`는 점이 있으면 true이고 `Edit.Changed`에서 갱신 알림을 낸다. 점이 있는 동안 다시 실행은 비활성 `[가정]`(도면을 바꾸지 않기 위해).
- **입력 상자**: `SubmitText`는 폴리선 단계에서 좌표 해석보다 먼저 빈 문자열(=Enter)·`C`·`U`(대소문자 무관)를 처리한다. PolylineFirst의 빈 Enter는 도구 종료. 선·사각형·원·호의 첫 점 단계와 선 잇기 단계의 빈 입력도 캔버스 Enter와 같다(AC-428). `TextBox`가 Backspace·Ctrl+Z를 먼저 처리하므로 빈 상자 처리는 **터널 `KeyDown`** 으로 붙인다(XAML `KeyDown`으로는 안 온다).
- **더블클릭**(AC-392): 더블클릭의 첫 번째 누름이 이미 그 위치를 점으로 냈으므로, 두 번째 누름(`ClickCount >= 2`, 폴리선 진행 중)은 점을 내지 않고 `FinishPolyline()`만 부른다. 화면 좌표 몇 픽셀 차이로 점이 두 번 들어가지 않는다. 직전 누름이 점 입력으로 소비됐으면(첫 점 재지정으로 이미 닫힌 경우 포함) `DrawingViewModel.DoubleClick`(문자 수정)을 부르지 않는다. 그리기 도구(선·사각형·원·호)에서 누름(끌기 제외)이 객체를 완성한 경우에도 더블클릭의 두 번째 누름은 삼켜 다음 객체의 점이 되지 않게 한다(AC-428).
- 다른 명령 시작·Esc·도면 닫기는 기존 `Reset()`이 점을 버린다(AC-398).
- **방식 선택**(AC-405·413): `enum CircleMode { CenterRadius, TwoPoint, ThreePoint }`, `enum ArcMode { ThreePoint, CenterStartEnd }`. `DrawModeMemory`(앱 실행 중 메모리, 저장 안 함)를 모든 `EditController`(주 창·심볼 작업 창)가 공유한다(`DrawModeMemory.Shared`, 시험은 새 인스턴스 주입). `SetCircleMode`/`SetArcMode`는 기억을 바꾸고, 해당 도구가 진행 중이면 지정한 점·입력을 버리고 새 방식의 첫 단계로 간다. 컨트롤 모양·키는 ui-guide.

#### 5.17.3 미리보기
| 단계 | 표시 (`CanvasLayers.DrawEdit`, 모델에 넣지 않음) |
|---|---|
| PolylineNext | 새 속성 `PreviewPath`(꼭짓점 + 커서). 닫힘 예고 구간 표시 여부는 ui-guide(AC-399) |
| RectSecond | `PreviewPath` = `FromCorners(첫 점, 커서)` 닫힘. null이면 표시 없음(AC-404) |
| CircleP2 | 2점: `PreviewCircle`(지름 원). 3점: `PreviewFrom` 직선 |
| CircleP3 | `PreviewCircle` = 3점 원, 불가면 없음(AC-411) |
| ArcCenterStart | `PreviewFrom` = 중심(반지름 선), `PreviewCircle` = 반지름 안내원 |
| ArcCenterEnd | `PreviewArc` = `FromCenterStartEnd`, `PreviewFrom` = 중심. 불가면 호 없음(AC-418) |

#### 5.17.4 저장 (LWPOLYLINE 신규)
- 경로: `ChangeApplier` 생성 목록 → `EntityWriter.CreateNew` → `CreatePolyline`(LwPolyline) → `Add` 직후 실제 핸들 대응. 저장 뒤 이동·실행 취소·다시 실행은 기존 갱신·삭제·재추가 규칙(3.3)을 따른다(SP-15에서 확인).
- 저장 형식: AC1021·1024·1027·1032 모두 통과, AC1015·AC1018 원본은 AC1032로 저장 통과(5.3 정책 그대로). **DXF는 해당 없음**: 앱은 DXF 저장을 지원하지 않는다(Q-6).
- CIRCLE·ARC는 기존 검증 경로와 같다(새 생성 코드 없음).
- ZWCAD 2024 열림은 사람 확인 대기(AC-420).

#### 5.17.5 심볼 '새로 그려서 만들기' 창
- `SymbolWorkViewModel`은 같은 `DrawingViewModel`·`EditController`를 쓰므로 명령·단계·미리보기·스냅·점 되돌리기가 그대로 동작한다. 추가 작업은 `SymbolWorkWindow`에 폴리선·사각형 단추, 원·호 방식 선택 컨트롤, `IsPolylineActive`·`IsRectangleActive` 알림, 입력 상자 키 처리(주 창과 공유하는 도우미 하나)뿐이다(AC-424).
- 폴리선은 `SymbolFromSelection`·`symbols.json`의 기존 `poly` 형식(닫힘 포함)을 쓴다. 꼭짓점 상한 100,000은 손 입력으로 닿지 않는다. 형식 변경 없음.
- 이 창에는 Ctrl+Z 단축키가 원래 없다. 점 되돌리기는 U·Backspace·실행 취소 단추로 한다(AC-397의 "중 하나" 충족) `[가정]`.

#### 5.17.6 구현 순서 (단위마다 시험 포함, 순차)
| 단위 | 범위 | AC |
|---|---|---|
| ① 폴리선 | `AddPolylineCommand`, 점 목록·되돌리기·끝내기·닫기·더블클릭, 진행 중 스냅, `PreviewPath`, 막대·메뉴·작업 창, 저장 왕복 시험(Dwg.Tests) | AC-390~400, 420~424 중 해당분 |
| ② 사각형 | `RectangleGeometry` + ① 명령 재사용 | AC-401~404 |
| ③ 원 2점·3점 | `CircleGeometry`, `DrawModeMemory`, 방식 선택 UI | AC-405~412 |
| ④ 호 중심·시작·끝 | `ArcGeometry.FromCenterStartEnd`, `AddArcCommand` 생성자 | AC-413~419 |

공통(AC-420~424: 임시 핸들·저장, Undo 한 단계, 레이어, 차단 상태, 문구 ko/en·AutomationId·작업 창)은 각 단위에서 함께 끝낸다. 문구 사전 두 파일의 키 집합을 같게 유지한다. 시험: Core(기하 경계값 0.001·1e9, 명령 Undo/Redo·거절), Desktop(단계 흐름·키·방식 기억·스냅·기존 원/호 시험 무수정 통과), Dwg(새 LWPOLYLINE 왕복: SP-15 항목을 시험으로 옮김).

#### 5.17.7 위험
| 위험 | 대응 |
|---|---|
| 새 LWPOLYLINE이 ZWCAD 2024에서 안 열림·다르게 보임 | ACadSharp 왕복은 SP-15 통과. 사람이 확인(handoff 8절) |
| 입력 상자가 Backspace·Ctrl+Z·Enter를 가로채 점 되돌리기·끝내기가 안 됨 | 터널 처리 + Headless 키 입력 시험 |
| 더블클릭의 두 번째 누름이 점·문자 수정 창을 만듦 | 5.17.2 규칙 + 캔버스 입력 시험 |
| 저장 중·읽기 전용 전환 시 진행 중 점 목록 잔존 | `BlockedWhileSaving`에 새 도구 포함 |
| `EditController`가 더 커짐 | 새 도구는 부분 클래스 파일 `EditController.Draw.cs`로 분리(기존 선·원·호 코드는 옮기지 않음) |

### 5.18 정확히 찍기: 직교·객체 스냅 추가·좌표 입력 확장 (F-52~F-54, AC-435~AC-460, 2026-12-25 추가, auto dev, 재승인 대상)
새 계층·라이브러리·파일 형식은 없다. 도면 모델·명령·Dwg 어댑터는 바꾸지 않는다(점을 정하는 방법만 바뀐다). Q-42의 가정을 따른다.

#### 5.18.1 Core 계약
```
// Core/Snapping
[Flags] SnapModes { None=0, Endpoint=1, Midpoint=2, Center=4, Intersection=8, Quadrant=16, Perpendicular=32, Tangent=64, All=127 }
enum SnapKind { Endpoint, Midpoint, Center, Intersection, Quadrant, Perpendicular, Tangent }
SnapResult? SnapService.Find(Point2 cursor, double tolWorld, SnapModes modes, VisibilityFilter filter,
        IReadOnlyList<Point2>? pendingPath = null, Point2? from = null)      // from = 직전 점. null이면 수직·접점 없음(AC-449)

// Core/Geometry (순수 함수)
PointConstraint.Ortho(Point2 from, Point2 p) → |dx| >= |dy| ? (p.X, from.Y) : (from.X, p.Y)        // 같으면 수평(AC-436)
CurveMath.Intersect(seg|arc, seg|arc) → 점 0~2개          // 선분·호 범위 안만. 평행·겹침·동심은 없음. 접촉은 0.001 허용. 커서 기준 상대좌표로 계산(큰 좌표 정밀도)
CurveMath.PerpendicularFeet(from, seg|arc) → 점 0~2개     // 선분·호 범위 안만(연장선 제외). from=중심이면 없음
CurveMath.TangentPoints(from, arc) → 점 0~2개             // |from-C| ≤ R+0.001 이면 없음. θ = atan2(from-C) ± acos(R/d), 호 범위 안만
```
**후보 수집**: `SceneIndex.Query(커서 ± tol)` 결과를 지금처럼 블록(치수 블록 포함 `[가정]`)까지 풀고, 표시 레이어만 본다(잠금 포함).

| 종류 | 대상 | 후보 조건 |
|---|---|---|
| 끝점·중점 | 기존 그대로 | 점이 tol 안 |
| 중심 | 원·호·타원·폴리선 호 구간 | 중심점이 tol 안(점 후보). 원·호는 선이 tol 안이어도 중심(3순위) |
| 사분점 | 원, 호·폴리선 호 구간(범위 안만) | 점이 tol 안 |
| 교차점 | 선분·원·호·폴리선 구간·진행 중 구간 | tol 안을 지나는 곡선만 모아, 200개 초과면 가까운 200개로 줄인 뒤 쌍 계산. 교점이 tol 안 |
| 수직·접점 | 선·폴리선 구간·원·호(접점은 원·호) | 곡선이 tol 안이고 `from`이 있음. 결과점은 멀어도 된다. 해가 둘이면 커서에 가까운 쪽 |

- 타원·스플라인·문자·해치·솔리드 윤곽은 교차점·사분점·수직·접점 대상이 아니다. 가로·세로 배율이 다른 블록(`!Transform2.IsSimilarity`) 안의 원·호도 사분점·교차점·수직·접점에서 뺀다(직선 구간은 유지, 중심·끝점·중점은 유지). 거울 삽입의 호는 `EntityShapes.AddArc`의 변환 규칙을 그대로 쓴다.
- **우선순위(AC-450)**: 후보를 모두 모은 뒤 한 번에 고른다. (1) 점 후보의 최소 거리 d를 구하고 d + tol/10(=1px) 안에서 끝점 > 교차점 > 중점 > 중심 > 사분점 (2) 없으면 수직, 그다음 접점 (3) 없으면 원·호 선 위에서 잡은 중심. 같은 순위끼리는 가까운 것.
- **경계 밖 중심**: 호·폴리선 호의 중심은 객체 경계 상자 밖일 수 있어 `SceneIndex` 질의에 안 잡힌다. `SnapService`가 그런 중심(블록 안 포함, 블록 정의별 1회 계산)만 X 정렬 배열로 갖고 이분 탐색한다. 중심 스냅이 켜졌을 때 모델 `Version`이 바뀌면 다시 만든다. 레이어 필터는 조회 때 적용한다.

#### 5.18.2 적용 위치 (Desktop)
점을 정하는 함수를 `DrawingViewModel.ResolvePoint(raw)` 하나로 모은다: **스냅 후보가 있으면 그 점, 없고 직교가 유효하고 직교 기준점이 있으면 `Ortho`, 아니면 raw**(AC-440). `UpdateCursor`·`Click`(편집·측정)·직접 거리 입력이 모두 이것을 쓴다.

`EditController`에 `LastPoint`(직전 점: 스냅 `from`, `@`·직접 거리의 기준)와 `OrthoBase`를 둔다.

| 단계 | LastPoint | OrthoBase | 직접 거리 |
|---|---|---|---|
| NextPoint / PolylineNext | `_last` / `_points[^1]` | 같음 | 받음 |
| TargetPoint(이동·복사) | `_base` | 같음 | 받음 |
| RotateAngle·RotateEnd | `_base`(회전축) | 같음 | 각도(기존) |
| CircleRadius | `_base` | 같음 | 반지름(기존) |
| CircleP2 / P3 | `_circleP1` / `_circleP2` | 같음 | 안 받음 |
| RectSecond | `_base` | **없음**(AC-439) | 안 받음 |
| ArcMid / ArcEnd | `_arcStart` / `_arcMid` | 같음 | 받음 |
| ArcCenterStart | `_base`(중심) | 중심 | 받음 |
| ArcCenterEnd | `_arcStart` | **중심**(AC-437) | 받음(시작점 기준, AC-454) |
| 첫 점·기준점·문자·심볼 위치 | 없음 | 없음 | 안 받음 |
| 측정 거리·각도의 둘째 점 이후 | 직전 측정점 | 같음 | 해당 없음 |

- **끌어서 이동**: `from` 없음, 스냅이 없으면 `Ortho(누른 점, 커서)`(AC-438). 누른 점은 지금처럼 스냅하지 않는다.
- **선택·선택 창·구역 확대·손 도구**는 `ResolvePoint`를 타지 않는다. 사각형 끌어 그리기는 `Click`을 타지만 RectSecond는 `OrthoBase`가 없다.
- **Shift 임시 반전**: 유효 직교 = `Drafting.Ortho ^ ShiftHeld`. 캔버스 포인터 이벤트의 `KeyModifiers`와 주 창·작업 창의 Shift KeyDown/KeyUp(터널)으로 갱신하고 창 비활성화 때 푼다. 바뀌면 마지막 위치를 다시 계산한다. 끌기는 누른 뒤의 Shift만 해당(누를 때 Shift는 기존 선택 동작).
- **즉시 반영(AC-435·443)**: `LastPointerWorld`(캔버스에서 마지막으로 가리킨 도면 좌표, 포인터가 나가도 지우지 않음)를 두고, 직교·스냅·Shift가 바뀌면 캔버스 위에 있을 때 `UpdateCursor`를 다시 부른다. 명령·찍은 점·입력 글자는 건드리지 않는다.
- **단축키·화면**: F8(주 창·작업 창 `KeyBinding`, TextBox에 커서가 있어도 동작), 도구 메뉴, 상태 표시줄 직교·스냅 글자 단추, 종류 선택 목록(위치·모양·표시 도형·문구는 ui-guide). `DrawSnap`은 종류별 7가지 도형 + 종류 이름(AC-451).

#### 5.18.3 좌표 입력 파서
- `PointParser.Parse`: `@` 없는 `거리<각도`를 원점 기준 절대점으로 받는다(`IsRelative=false`, 직전 점 불필요, AC-453). 나머지 형식·범위·오류 키는 그대로. 기존에 이를 오류로 기대한 시험은 고친다.
- `LooksLikePoint`(원 반지름 단계)에 `<`를 더한다.
- **직접 거리**: `SubmitText`에서 각도·반지름 분기 **뒤**, 위 표의 "받음" 단계에서 입력이 숫자 하나면(기존 `NumberPattern`, 지수 표기 불가) 처리한다. ≤ 0 → 거리 오류, > 1e12 → 범위 오류. 방향 = `ResolvePoint(LastPointerWorld)` − `LastPoint`(Shift 임시 반전은 제외하고 설정값으로, 입력 중 Shift 글자에 흔들리지 않게). 가리킨 적이 없거나 길이 ≤ 0.001 → "방향을 정할 수 없습니다". 결과점 `LastPoint + 단위벡터 × 거리`를 다시 제한하지 않고 `SubmitPoint`. "안 받음" 단계의 숫자 하나는 기존 좌표 형식 오류(AC-456).

#### 5.18.4 설정과 호환
```
AppSettings { + bool Ortho = false }
SnapDefaults { Enabled, Endpoint, Midpoint  + Center = true, Intersection = true, Quadrant = false, Perpendicular = false, Tangent = false }
```
- `SchemaVersion`은 1 유지. 이전 파일에 없는 항목은 초기값으로 읽히고 있던 값은 유지된다(AC-459, 시험으로 고정). 0.9.0이 새 파일을 읽으면 모르는 항목을 무시한다(그 판에서 저장하면 새 항목은 사라짐).
- 공유 객체 `DraftingSettings`(직교, 스냅 전체, 종류. `Changed` 이벤트)를 주 창이 만들어 모든 `DrawingViewModel`(심볼 작업 창 포함)에 넘긴다. `DrawingViewModel.SnapModes`·`SetSnapEnabled`의 세션별 상태는 이것으로 바꾼다.
- **바뀌면 즉시 저장**(5.8의 "토글은 세션에만" 규칙을 대체). 저장 실패는 `Warning` 로그만. S-8은 같은 값을 보여 주고 `[확인]` 때 `DraftingSettings`에 반영한다. S-8의 `SnapDefaults` 생성 코드는 새 항목을 빠뜨리지 않는다. 도면 파일에는 저장하지 않는다.

#### 5.18.5 성능
- AC-460: SP-16(`docs/spikes/results-sp16.md`, Mac 참고값)에서 10만 객체는 전 객체가 10픽셀에 들어가는 극단(p95 21.7ms) 외에는 p95 5ms 이하였다. 교차점 사전 계산·블록별 캐시는 만들지 않는다.
- 규칙: 쌍 계산 전에 커서 거리 > tol 곡선 제외, 200개 상한, 수직·접점은 같은 곡선 목록 재사용, 꺼진 종류는 수집하지 않음. `tests/IdpDrawingTool.PerfTests`에 10만 객체·7종 시나리오를 더하고 기준 PC(M-5)에서 판정한다.

#### 5.18.6 구현 순서 (단위마다 시험 포함, 순차)
| 단위 | 범위 | AC |
|---|---|---|
| ① 설정·스냅 종류 뼈대 | `SnapDefaults`·`Ortho`·`DraftingSettings`·즉시 저장·S-8·상태 표시줄·F3 | 443, 458, 459 |
| ② 직교 | `PointConstraint`, `ResolvePoint`·`LastPoint`·`OrthoBase`, 끌기·측정, F8·Shift | 435~439, 441, 442 |
| ③ 좌표 입력 | `PointParser`, 직접 거리, 문구 ko/en | 453~457 |
| ④ 중심·사분점 | 곡선 수집 재구성, 중심 색인, 우선순위, 표시 도형 | 440, 444, 446, 450~452 |
| ⑤ 교차점 | `CurveMath.Intersect`, 200 상한, 성능 시나리오 | 445, 460 |
| ⑥ 수직·접점 | `PerpendicularFeet`·`TangentPoints`, `from` 전달 | 447~449 |

시험: Core(직교 동률, 교차·수직·접점 경계값과 큰 좌표, 블록·거울·비균일, 우선순위 1px, 200 상한), Desktop(단계별 기준점, Shift, 직접 거리, 이전 설정 파일, 작업 창). 원이 후보가 없다고 보는 기존 스냅 시험은 기대값을 고친다. 수동: 표시 도형·F8·Shift의 실기 느낌, 실제 도면의 교차점 속도.

#### 5.18.7 위험·`[가정]`
| 위험·가정 | 대응 |
|---|---|
| 커서를 입력 상자로 옮기는 길에 직접 거리 방향이 바뀜(AC-455 "마지막으로 가리킨 위치") | 미리보기가 방향을 보여 준다. 불편하면 캔버스에서 바로 타이핑하는 방식 검토 |
| AC-437(직교는 중심 기준)과 AC-454(거리는 직전 점)가 중심·시작·끝의 끝점 단계에서 기준이 다름 | AC 문구대로 둔다. pm 확인 |
| AC-437의 "면적 측정"은 객체를 고르는 방식이라 직교 대상 점이 없음 | 거리·각도에만 적용 `[가정]` |
| 끌어서 이동 중 수직·접점은 없음(누른 점은 직전 점으로 보지 않음) `[가정]` | 사람 확인 |
| 편집 뒤 첫 이동에서 인덱스·중심 색인 재생성 지연 | M-5 측정(16절). 100ms를 넘으면 증분 갱신 |

### 5.19 다듬기: 간격띄우기·자르기·연장·대칭 (F-55~F-58, AC-461~AC-499, 2026-12-25 추가, auto dev, 재승인 대상)
기존 방식 그대로다: Core 순수 기하 + 편집 명령 한 단계 + 임시 핸들(3.3), 단계 흐름은 `EditController`(5.17과 같은 선례), 직교·스냅·좌표 입력은 5.18 재사용. 새 계층·라이브러리·파일 형식은 없다. 근거 실험은 SP-17(`docs/spikes/results-sp17.md`)이고 **Dwg 어댑터 수정이 필요하다**(5.19.4).

#### 5.19.1 Core 기하 (`Core/Geometry`, 순수 함수, tol = 0.001)
```
MirrorGeometry.Mirror(Entity e, Point2 a, Point2 b, ITextMetrics m) → Entity?     // |ab| ≤ tol 이면 호출 전 거부(AC-489). 지원 외 종류 null(AC-493)
OffsetGeometry.ByDistance(Entity e, double distance, Point2 side) → Entity?       // 0 < distance ≤ 1e9. 핸들은 호출자가 임시 ID 부여
OffsetGeometry.ThroughPoint(Entity e, Point2 through) → Entity?                   // 거리 = 원본까지 최단 거리, 원본 위의 점이면 null(AC-462)
TrimGeometry.Trim(Entity target, Point2 pick, IReadOnlyList<Curve2> boundaries) → ModifyPlan 또는 실패 사유
ExtendGeometry.Extend(Entity target, Point2 pick, IReadOnlyList<Curve2> boundaries) → ModifyPlan 또는 실패 사유
ModifyPlan(Entity? Kept, IReadOnlyList<Entity> Added, Handle? Removed, 미리보기용 없어질·늘어날 Curve2 목록)
```
- **교차 계산은 `CurveMath` 재사용**(`Curve2`, `Intersect(a, b, origin: pick)`: 범위 안 교차만, 접촉 0.001, AC-474·480). `SnapService`의 폴리선에서 `Curve2`를 만드는 부분(`BulgeArc`)은 공용 `Core/Geometry` 함수로 옮겨 함께 쓴다. `SnapService`의 200개 상한은 쓰지 않는다. 겹치는 일직선·동심 호는 교차점이 없는 것으로 본다 `[가정]`.
- **간격띄우기만** 범위 밖 교차(무한 직선·온 원)가 필요하다. `CurveMath.IntersectUnbounded`를 더한다. 접선 연속(직선-호)인 이웃은 옮긴 끝점이 같으면 그대로 잇고, 교차 후보가 둘이면 원래 꼭짓점에 가까운 것을 쓴다. 뒤집힘(직선 방향 반대, 호 sweep 방향 반대·반지름 ≤ tol), 교차 없음, 원본·결과 자기교차는 null(AC-466). 자기교차 검사는 경계 상자로 거른 쌍 비교이며 정점 5,000개 초과 폴리선은 거부한다 `[가정]`(근거: O(n²) 상한).
- **대칭**(θ = 대칭선 각도): 선·점·솔리드는 점 반사, 원은 중심 반사, 호는 중심 반사 + `start' = 2θ-end`, `end' = 2θ-start`, 폴리선은 정점 반사 + **bulge 부호 반전**(순서·닫힘·폭 유지). TEXT·MTEXT는 글자 상자 중심 c를 `ITextMetrics`로 구하고 `r' = 2θ-r`을 (-90°, 90°]로 접은 뒤 `p' = reflect(c) + R(r'-r)(p-c)`를 삽입점·정렬점에 똑같이 적용한다(AC-492).
- **자르기**: 대상 위 교차점을 대상 매개변수로 정렬하고 pick이 든 구간을 없앤다. 길이 ≤ 0.001 조각은 만들지 않는다. 열린 객체는 시작점 쪽 조각이 `Kept`, 나머지는 `Added`(AC-476). 원은 `Removed` + 호 `Added`(AC-477). 닫힌 폴리선은 잘린 끝에서 시작하는 열린 폴리선이 `Kept`. 잘린 호 구간 bulge = `tan(sweep/4)`(부호 유지). 폴리선 자신의 구간은 경계에서 뺀다(AC-478).
- **연장**: pick에 가까운 끝을 진행 방향(직선 반직선, 같은 원)으로 늘여 처음 만나는 경계에서 멈춘다. 호는 sweep < 360°. 결과는 `Kept` 하나(AC-479~481).
- **경계 수집**(`Selection`, `SceneIndex.Query`): 모형 공간 최상위의 보이는 LINE·CIRCLE·ARC·폴리선(2D·폭 있는 것 포함, 잠긴 레이어 포함, AC-473). 자르기는 대상 경계 상자로 질의한다. 연장은 진행 경로(직선은 도면 범위까지의 반직선, 호는 온 원)의 상자로 질의한다. 전체 교차점 사전 계산은 없다(AC-487).

#### 5.19.2 편집 명령 (`Core/Editing`)
```
ModifyEntitiesCommand(EditSession s, string name, replace: Entity[], add: (Entity, Handle source, DeriveKind)[], remove: Handle[])
        // 실행 취소 한 단계. 대상이 잠겼거나 없으면 아무것도 바꾸지 않고 거절. Redo 는 같은 임시 ID
EditSession.DerivedSources   // 새 임시 핸들 → 원본 핸들. CopySources 와 같은 수명(저장 후 제거, Undo 때 해제, RemapHandles 대상)
```
| 용도 | replace | add (DeriveKind) | remove |
|---|---|---|---|
| 대칭, 원본 유지 | - | 사본 (Clone: `RegisterCopy`) | - |
| 대칭, 원본 지우기 | 반사한 객체(핸들 유지, AC-490) | - | - |
| 간격띄우기 | - | 결과 (Inherit) | - |
| 자르기·연장 | 유지 객체 | 새 조각 (Clone) | - |
| 원 자르기 | - | 호 (Inherit) | 원 |
- **Clone**: 원본을 복제해 형상만 덮는다(선종류 축척·두께·선 굵기·Z 상속). **Inherit**: 새로 만든 뒤 원본에서 Z(elevation)·선종류 축척·선 굵기만 옮긴다. 폭·XData·확장 사전은 옮기지 않는다(AC-467). 원본이 아직 저장 전이면 `CopySources`·`DerivedSources`를 따라 파일에 있는 원본을 찾고, 없으면 Core 값만 쓴다.
  - Clone이라도 사슬이 `DerivedSources`를 거치면 복제하지 않고 새로 만든 뒤 찾은 원본에서 Inherit한다(폭·XData·종류가 따라오지 않게). 복제할 수 없는 경우(원 → 호처럼 종류 불일치)에도 Inherit한다.
  - 저장 반영에서 지운 선·원·호·폴리선은 `AcadSession.Removed`에 원래 핸들로 보관한다. 실행 취소·다시 실행으로 되살릴 때의 복제 원본이며, 사슬 조회도 여기서 찾는다.
- 새 객체는 그리기 순서 맨 뒤에 둔다. 결과 레이어는 원본 레이어다(현재 레이어 아님, Q-43).

#### 5.19.3 모델 확장: 폭
`PolylineEntity`에 `bool HasWidth { get; init; }`(기본 false)만 더한다. `ModelMapper`가 일정 폭 또는 정점·폴리선 시작/끝 폭 중 0이 아닌 값이 있으면 true로 둔다. 쓰임은 자르기·연장 대상 거절(AC-485)뿐이다. 폭 값 자체는 Core에 두지 않는다. 근거: 화면은 폭을 그리지 않고, 폭 있는 객체는 정점 수가 바뀌는 편집을 하지 않으며, 대칭·간격띄우기는 파일 쪽 값 유지 또는 복사 안 함으로 충분하다. 간격띄우기 결과는 `HasWidth = false`.

#### 5.19.4 Dwg 어댑터 (cad-acadsharp 규칙: ACadSharp 타입은 Dwg 안에서만)
1. `UpdatePolyline`: 정점 수가 같으면 위치와 **bulge**를 쓴다. LWPOLYLINE의 수가 다르면 정점 목록을 비우고 다시 채운다(SP-17 A1·A3). `IsClosed`도 쓴다.
2. 쓸 수 없는 경우(2D 폴리선 수 변경, 폭 있는 LWPOLYLINE 수 변경)는 **조용히 넘기지 않고** `ApplyException`으로 저장을 실패시킨다.
3. `ChangeApplier`: `DerivedSources`(Inherit)를 처리한다. 원본 조회는 삭제(4단계)보다 먼저인 준비 단계에서 한다.
4. 왕복 시험 필수: 꼭짓점 수 감소·증가, bulge, 닫힘에서 열림, 원에서 호, 분할(핸들 유지·중복 없음), Inherit의 Z, 저장 후 Undo 후 재저장(AC-472·486·495).

#### 5.19.5 화면 흐름 (`EditController`)
- 네 도구는 기존 편집 도구와 같은 활성 조건·Esc·도구 전환·유지 규칙(AC-496~499). 문구는 `Strings*.axaml` 두 사전에만 둔다.
- 간격띄우기: 거리(또는 통과점) → 객체 → 쪽(점). 마지막 거리는 앱 실행 동안만 메모리에 둔다. 자르기·연장: 클릭 한 번 = 명령 한 번, Shift로 서로 바꿈. 잠긴 객체 클릭은 잠금 안내를 위해 잠긴 레이어까지 한 번 더 히트 판정한다(AC-485). 대칭: 선택 → 점 2개 → 원본 지우기 확인(기본 아니오).
- 미리보기는 같은 기하 함수의 결과를 그린다(모델 변경 없음). 없어질 부분은 색과 선 모양을 함께 다르게 한다(AC-483, 모양은 ui-guide).

#### 5.19.6 구현 단위 순서
| 단위 | 내용 | 끝 기준 |
|---|---|---|
| 1 대칭 | `MirrorGeometry`, `ModifyEntitiesCommand`, 어댑터 bulge 쓰기, 화면 | AC-488~495 |
| 2 간격띄우기 | `OffsetGeometry`, `IntersectUnbounded`, `DerivedSources`, 화면 | AC-461~472 |
| 3 자르기 | `HasWidth`, 경계 수집, `TrimGeometry`, 정점 수 변경 저장, 화면 | AC-473~478, 483~487 |
| 4 연장 | `ExtendGeometry`, Shift 전환 | AC-479~482, 483~487 |

공통 AC-496~499는 단위마다 확인한다. 순서 근거: 대칭은 교차 계산 없이 명령·저장 뼈대를 먼저 검증하고, 자르기·연장은 경계 수집을 공유한다.

#### 5.19.7 위험·한계
- 연관 해치·치수는 경계 객체를 따라 갱신하지 않는다(기존 이동과 같음). 원 자르기로 원이 삭제되면 그 원을 참조하던 연관이 끊긴다. 미검증.
- 저장한 뒤 원 자르기를 Undo하면 원은 새 핸들로 되살아난다. Z·선종류 축척은 보관한 객체에서 복제해 유지하지만 XData·확장 사전은 없다(3.3의 알려진 한계).
- 법선이 +Z가 아닌 객체와 곡선 맞춤 2D 폴리선은 기존 읽기 방식의 한계를 그대로 갖는다. 미검증.
- ZWCAD 2024 표시·동작 대조는 사람 확인이다.

## 6. 인증·권한
- 앱 자체 로그인·권한 없음(요구 3절). 파일 접근은 Windows 계정의 파일 시스템 권한을 따른다. 쓰기 권한이 없으면 `SaveTargetReadOnly`로 알리고 다른 이름으로 저장을 권한다.
- 토큰·비밀값 없음. 클라이언트가 하나뿐이고 서버가 없어 API 버전 호환·강제 업데이트 정책은 해당 없음.
- 앱 버전: `VERSION` 파일(시맨틱 버전)을 빌드 때 어셈블리 버전으로 넣고 "정보" 화면에 표시(9.6). 업데이트는 새 폴더로 수동 교체. 설정 파일은 `SchemaVersion`으로 새 판이 옛 설정을 읽을 수 있게 한다(옛 판이 새 설정을 만나면 기본값, 5.8).

## 7. 보안 설계 (위협 요약)
| 자산·위협 | 대응 | 점검 대상 |
|---|---|---|
| 손상·조작 DWG로 앱 종료·멈춤(파서 예외, 무한 반복, 스택 넘침) | 읽기 예외 전부 포착 → `CorruptFile`. 시간 제한 120초, 메모리 감시(작업 집합 3GB `[가정]` 초과 시 `OutOfMemoryGuard`로 중단). `[구현 반영]` 현재 구현은 읽기 중 `OutOfMemoryException`을 포착해 `OutOfMemoryGuard`로 바꾸는 것까지이며, **작업 집합 3GB 감시는 미구현**(16절 보류). 잡을 수 없는 종료 사례가 SP-5에서 나오면 작업자 프로세스 분리 | DWG 어댑터, SP-5 결과, FX-BAD 테스트 |
| 핸들 관리값(HANDSEED) 비정상 파일을 편집·저장하다 문서 오염(`Add` 예외, 중복·충돌 핸들) | 열 때 점검 → 읽기 전용(3.4), `CommandStack`·`SaveAsync`·어댑터 3중 차단, 저장 중 예외 시 세션 오염 표시 후 저장 거부, `RestoreHandles()`·리플렉션 핸들 지정 금지 | 3.4 차단 지점 테스트, code-reviewer(금지 API grep) |
| 과도한 크기·개수(메모리 고갈) | 200MB 초과 경고(AC-34), 블록 중첩 깊이 32 제한·순환 참조 차단, 근사 분할 수 상한(곡선 하나당 최대 점 수) | Core GEOM·DISP, 어댑터 매퍼 |
| 원본 도면 손상(저장 실패, 중간 종료) | 임시 파일 → 검증 → 교체, `.bak`, 실패 시 임시 파일 삭제(AC-79, AC-80). 열기·비교는 읽기 전용(AC-5, AC-53) | `SafeFileSaver` 단위 테스트(쓰기 실패 흉내) |
| 기밀 도면 내용 유출(로그, 임시 파일, 캐시) | 로그에 문자 내용·좌표 목록·전체 경로 금지, 파일 이름만(`SafeLogValue`). 디스크 캐시 없음. 임시 파일은 원본과 같은 폴더(같은 권한)이고 성공·실패 모두 정리. 네트워크 통신 코드 없음(`HttpClient` 등 사용 0건) | 로그 호출부 리뷰, 의존성 목록 |
| 비교 결과 CSV 수식 주입(엑셀에서 열 때) | `= + - @`로 시작하는 값 앞에 `'` | `DiffCsvWriter` 테스트 |
| 설정 파일 변조·손상 | JSON 검증, 실패 시 기본값. 글꼴은 이름만(파일 경로 로드 없음) | 설정 저장소 테스트 |
| 최근 파일 경로(사용자 이름·프로젝트 이름 포함) | 사용자 설정 폴더에만, "목록 지우기" 제공, 로그에 남기지 않음 | 최근 파일 서비스 |
| 의존성 공급망·라이선스 | NuGet 버전 고정(`Directory.Packages.props`), `dotnet list package --vulnerable` CI 점검, GPL 금지, `THIRD-PARTY-NOTICES.md`와 정보 화면에 고지(ACadSharp MIT, Avalonia MIT, SkiaSharp MIT, CommunityToolkit MIT, Serilog Apache-2.0, 번들 글꼴 OFL) | devops·code-reviewer |
| 서명하지 않은 exe(SmartScreen·백신 차단) | 코드 서명 여부는 사람 판단(15절). 서명 인증서는 저장소에 넣지 않음 | devops |
| 저장소에 사내 정보 유입 | 테스트·예시는 가상 도면만. `dwg/`는 팀장 확인된 가상 샘플만. 회사 도면은 회사 PC 수동 확인 | qa-tester, code-reviewer |

## 8. 오류 처리·로깅
- **오류 처리**
  - 예상되는 실패는 결과 형식 + `ErrorCode`(5.2). ViewModel이 ui-guide 문구 사전의 코드별 문구로 보여 준다. 예외 메시지·스택은 화면에 보이지 않는다(AC-36).
  - 전역 처리기: `AppDomain.UnhandledException`, `TaskScheduler.UnobservedTaskException`, `Dispatcher.UIThread.UnhandledException`에서 `Fatal` 로그 + 일반 문구("예기치 않은 오류가 발생했습니다. 로그 파일: …") 표시. 가능하면 앱을 계속 쓰게 한다.
  - 비교에서 A·B 중 실패한 쪽은 `CompareTarget`(A/B)과 `ErrorCode`를 함께 돌려준다(AC-51).
- **로그**
  - 위치: `%LOCALAPPDATA%\IdpDrawingTool\logs\app-YYYYMMDD.json` (Mac 개발 시 같은 규칙의 사용자 폴더). 하루 단위 파일, 보관 14일, 파일당 10MB `[가정]`.
  - 형식: Serilog Compact JSON 한 줄 하나. 공통 필드 `@t`(UTC), `@l`, `@mt`, `AppVersion`(전역 속성)과 호출마다 필요한 값(`ErrorCode`, `DwgVersion`, `FileName`(이름만), 소요 시간(ms), 객체 수). `[구현 반영]` `OperationId`·`Stage` 필드는 구현하지 않았다(16절 보류). 오류 구분은 `ErrorCode`와 메시지 템플릿(`@mt`)으로 한다.
  - 금지: 전체 경로, 문자 내용, 레이어·블록 이름, 좌표 목록, 사용자 이름. **`[구현 반영, 리뷰 R1]` 예외는 메시지를 기록하지 않고 예외 형식(`ExceptionType`)만 남긴다**(메시지에 전체 경로·내용이 들어갈 수 있고 치환 규칙을 모든 호출부가 지키기 어렵다). 전역 처리기(`Fatal`)는 형식과 스택 추적을 남긴다. 파일은 `SafeLog.FileName`으로 이름만 쓴다. 알려진 불일치: 열기 흐름의 예기치 않은 예외 로그(`DrawingOpener.LogException`)는 아직 경로를 파일 이름으로 치환한 메시지를 남긴다(16절 보류, 정정 대상).
  - 수준: 기본 `Information`(열기·저장·비교의 시작·끝·소요 시간), 설정에서 `Debug` 켜기 가능(문서화만, 화면 노출 여부는 ui-designer 판단).
  - 화면 언어(F-40): 시작 때 언어 코드(ko/en) 한 필드만 기록한다. 로그 메시지·`ErrorCode`는 언어와 무관(AC-195, 5.10.7).
  - 감사 로그 없음(요구 9.4). 원격 전송 없음.

## 9. 성능·규모 가정
| 항목 | 가정 | 근거 |
|---|---|---|
| 사용자 | PC 1대 1명, 동시 문서 보기 1개·비교 2개 | 요구 3절, Q-9 |
| 기준 PC | Windows 10/11 64비트, 4코어, 8GB, 내장 그래픽 | 요구 9.2 |
| 성능 기준 도면 | 약 20MB, 객체 약 10만(블록 참조 포함) | 요구 9.2, SP-3 FX-PERF |
| 열기 | ≤ 10초 (판별 + 읽기 + 변환 + 표시 목록) | 요구 9.2. 읽기 단계 시간은 라이브러리 의존 → SP-3 측정 |
| 화면 반응 | 확대·축소·이동 후 갱신 ≤ 100ms (p95) | AC-19. 5.9 전략 |
| 비교 | 5만+5만 ≤ 30초 | AC-54. 핸들 사전·버킷으로 평균 선형 |
| 메모리 | ≤ 1.5GB (보기: 모델 + 보관 문서 + 표시 목록, 비교: 모델 2개, 문서 보관 안 함) | 요구 9.2, 3.3의 `retainForSave=false` |
| 상한 | 파일 200MB 경고, 열기 120초 중단 | AC-34, AC-35 |
| 확장 명령 `[2026-12-13]` | 회전·색선종류는 대상 수에 선형(선택 1,000개 이하 ≤ 100ms, AC-174). 원·호 추가는 O(1). 구역 줌은 계산 O(1)+다시 그리기 1회(AC-172, 휠 확대와 같은 경로). 편집 뒤 `SceneIndex` 전체 재생성(O(n))이 100ms를 넘는지는 M-5 측정(16절) | AC-172, AC-174 |
| 화면 언어 전환 `[2026-12-13]` | 전환 ≤ 1초(S-4 도면 열림·S-6 차이 1,000건에서), 10회 왕복 메모리 증가 ≤ 1MB | AC-178 `[가정]`. 사전 교체는 문구 약 646개 표 교체 + 리소스 통지 1회, 비용은 보이는 컨트롤 수에 비례. 측정은 SP-11(5.10.6) |
| Undo | 100단계 보관(요구 최소 50). 불변 레코드라 단계당 메모리는 바뀐 객체 수에 비례 | AC-86 |


#### 5.11.6 수정 모드 (2026-12-13, F-30 흡수, AC-233~AC-242, auto dev)
- **Core 명령 `EditTextCommand(handle, newText?, height?, styleName?, colorIndex?, rotationRad?)`**: null이 아닌 속성만 바꾸는 한 번의 실행 취소 단계. TEXT는 내용(정제 후 `ValidateContent`)·높이·스타일(도면에 있어야 함, 아니면 `TextStyleNotFound`)·색(0..256)·각도를 바꾸고 삽입점·레이어·핸들·선종류·폭 비율·기울기는 그대로. MTEXT는 내용(RawText)만(다른 값이 오면 `InvalidArgument`). 바뀐 것이 없으면 `NoChange`. 잠긴 레이어는 `EmptyTarget`(기존 규칙).
- **Desktop**: `AddTextViewModel`에 수정 모드 생성자(대상 Entity)를 둔다. 현재 값으로 채우고(직전 값 기억 미적용) 확정하면 `Change`(`TextEditChange`, 사용자가 건드린 속성만)를 만든다. ACI 밖의 색은 `KeepColor`(변경 안 함). MTEXT는 내용만 활성(`AttributesEnabled=false`). 진입은 `EditTextCommand`(막대·메뉴·F2: 선택 없음=추가, TEXT/MTEXT 1개=수정)와 두 번 클릭(`TextEditRequested`)이고 T는 항상 추가 모드. S-10(`TextEditViewModel`·`TextEditDialog`)은 삭제했다.
- **Dwg**: 기존 TEXT 쓰기가 높이·스타일도 반영한다(스타일 이름이 도면에 없으면 그대로 둠).

### 9.1 보기 + 비교 동시 메모리 정책 (승인 후 보완, ui-guide Q-4·R-3)
- **문제**: ui-guide는 비교하는 동안 보기 중 도면(S-4)을 메모리에 유지한다(Q-4). 이때 메모리 = 보기(모델 + 보관 문서 `CadDocument` + Undo + 표시 목록·공간 인덱스·Skia 캐시) + 비교(모델 2개 + 표시 목록 2벌, 문서 보관 안 함). 요구 9.2의 1.5GB는 "성능 기준 도면을 열었을 때"(보기 하나)의 기준이고, 9절 표는 비교 단독도 1.5GB 안을 목표로 한다. 둘을 동시에 두는 경우는 요구에 수치가 없지만, 성능 기준 도면(10만) 보기 + 5만+5만 비교를 합치면 1.5GB를 넘을 수 있다. 비율(파일 크기당 메모리)은 아직 측정값이 없다.
- **결정: 조건부 유지** `[가정]`. 근거: 대부분의 비교 대상은 기준 도면보다 작아 유지해도 상한 안에 들어갈 가능성이 높고, 유지하면 비교를 닫을 때 바로 돌아오는 편의(Q-4)를 얻는다. 넘을 때만 사용자에게 알리고 보기 도면을 닫아 상한을 지킨다. "항상 허용"은 8GB 기준 PC에서 메모리 부족·스왑으로 반응 목표(AC-19, AC-54)를 깰 수 있고, "항상 닫기"는 작은 도면에서도 매번 다시 열게 해 편의를 잃는다.
  1. **항상**(`[구현 반영]` 비교 성공 후 작업 공간이 열릴 때 해제): 비교 작업 공간이 열려 있는 동안 보기 도면의 **다시 만들 수 있는 캐시**(표시 목록, 공간 인덱스, `SKPicture`·비트맵)는 해제한다. 모델·보관 문서·Undo·선택·뷰포트·`ViewVisibility`는 유지한다(저장하지 않은 편집과 실행 취소를 잃지 않게). 비교를 닫으면 백그라운드로 표시 목록·인덱스를 다시 만들고 그동안 캔버스에 "표시 준비 중…"(ui-guide S-4 상태 그대로).
  2. **비교 시작 전 예산 확인**(SVC `MemoryBudget`, Desktop 서비스. Core 계약 변경 없음): `예상 = (현재 프로세스 작업 집합) + k × (A 크기 + B 크기)`. `k`는 비교 모드에서 파일 1바이트당 메모리 배수로 **SP-3에서 측정해 상수로 정한다**(측정 전 임시값 25 `[가정]`, 20MB 파일 1개가 약 500MB). 파일 크기는 S-5 `ProbeAsync`의 `SizeBytes`를 쓴다. `[구현 반영]` 구현은 `Desktop/Services/MemoryBudget`(`IMemoryBudget.EstimateBytes(sizeA, sizeB)`·`IsWithinBudget`)이며 `작업 집합 = Environment.WorkingSet`, `k = 25`(`DefaultMultiplier`), 한도 1.5GB(`DefaultLimitBytes` = 1,610,612,736바이트)로 위 식과 같다. **다른 점**: 작업 집합은 캐시를 해제하기 **전** 값으로 재서 더 보수적이고(해제는 비교 성공 후 작업 공간이 열릴 때 `ReleaseCaches()`), 따라서 "넘으면 닫기 확인"이 문서 의도보다 약간 일찍 뜰 수 있다. 측정 전 값이므로 SP-3 후 `k`·시점을 다시 정한다.
     - `예상 ≤ 1.5GB` → 유지하고 비교.
     - `예상 > 1.5GB` → 확인 대화상자 "비교를 시작하면 보기 중 도면을 닫습니다."(문구는 ui-guide가 정함, Q-4에 이미 예고). 보기 도면에 `*`가 있으면 먼저 저장 확인(AC-77, S-7 (a)) 흐름을 거친다. 취소하면 S-5로 돌아간다. 확인하면 보기 도면을 닫은 뒤 비교하고, 비교를 닫으면 S-1로 간다.
  3. **보조 안전장치**: 실제 작업 중 상한은 기존 메모리 감시(7절, 작업 집합 3GB `[가정]` → `OutOfMemoryGuard`)가 맡는다. 비교가 이 감시로 중단되면 비교만 실패하고 보기 도면은 그대로 남는다(비교 결과는 성공 후에만 만들기 때문).
- 보기 도면이 없으면(S-1에서 비교 시작) 1·2는 해당 없고 3만 적용된다.
- **SP-3 측정 항목 추가 필요**(spike-plan.md는 이 문서에서 고치지 않음, 팀장 경유 반영): (a) 비교 모드에서 파일 크기당 메모리 배수 `k`(FX-PERF에서 잘라 만든 5만 객체 쌍 + 더 작은 쌍 1개 이상으로 선형성 확인), (b) 보기(FX-PERF, 원본 문서 보관) 상태에서 캐시(표시 목록·인덱스·Skia) 해제 전후 작업 집합, (c) 보기 유지 + 5만+5만 비교의 최대 작업 집합(1.5GB와 비교, 결과는 정보로 기록하고 성공 기준으로 삼지 않음), (d) 비교를 닫은 뒤 표시 목록·인덱스 재생성 시간.
- `k`와 1.5GB 비교 기준이 SP-3 측정 뒤 맞지 않으면(예: 유지해도 거의 항상 넘음) "항상 닫기"로 단순화하는 것을 사람에게 올린다.

## 10. 사내 연동 지점
- 없음. 서버·DB·사내 시스템 연동, 환경변수 접속 정보 없음. 패키지 미러 주소는 devops가 환경변수로만 다룬다(AGENTS.md).

## 11. 디렉터리 구조
```
IdpDrawingTool.sln
Directory.Build.props            # net10.0, nullable, 경고=오류, 분석기
Directory.Packages.props         # 중앙 패키지 버전 고정 (ACadSharp 3.8.67, Avalonia 11.3.23 …)
VERSION, CHANGELOG.md, THIRD-PARTY-NOTICES.md
src/
  IdpDrawingTool.Core/
    Model/  Geometry/(Measure.cs, ITextMetrics.cs 포함)  Files/  Editing/
    Selection/  Snapping/  Compare/  Settings/
    # [구현 반영] Tools/·Display/·Diagnostics/ 폴더는 없다(3.1: TOOLS·DISP는 Desktop, ErrorCode는 Files)
  IdpDrawingTool.Dwg/            # ACadSharp는 여기서만 참조
    AcadDrawingFileService.cs  AcadSession.cs(불투명 세션)  AdapterHooks.cs(시험용 접점)
    Reading/(ModelMapper, FileProbe, HandleScanner, ColorMap)  Writing/(ChangeApplier, EntityWriter, SafeFileSaver, ApplyException)
  IdpDrawingTool.Desktop/
    App.axaml  Program.cs  Composition/(DI 구성)
    Views/  ViewModels/
    Controls/                    # DrawingCanvas, CompareCanvas, CanvasLayers, SkiaDrawOperation
    Rendering/                   # 표시 목록·색·글꼴 해석, Viewport·SyncedViewport, CanvasPalette, SkiaTextMetrics
    Services/                    # 열기 흐름(DrawingOpener), 설정·최근 파일 저장소, 메모리 예산, 로그 구성, 안전 로그 값, 전역 예외, 문구(Strings), 오류 문구(ErrorPresenter), 화면 언어(LocalizationService·LocalizedText `[F-40, 신규]`)
    Resources/ Themes/           # 문구 사전(Strings.axaml 한국어 원본, Strings.en.axaml 영어 `[F-40, 신규]`), 디자인 토큰(+FontUi)
    # [구현 반영] Assets/Fonts/(번들 한글 글꼴)는 아직 없다(SP-4 이후, 16절 보류)
tests/
  IdpDrawingTool.Core.Tests/     # 기하·편집·Undo·비교·스냅·측정·색·글꼴 해석 (Mac·Windows)
  IdpDrawingTool.Dwg.Tests/      # 형식 판별, 읽기 매핑, 왕복, 손상 파일, 저장 원자성
  IdpDrawingTool.Desktop.Tests/  # Avalonia.Headless: 화면 흐름, 바인딩, 스크린샷
  IdpDrawingTool.PerfTests/      # 성능 측정 콘솔(기준 도면 생성 후 측정, CI 기본 제외)
  fixtures/                      # 공개 샘플·직접 만든 가상 도면만 + MANIFEST.md(출처·라이선스·내용)
    compare/                     # 비교 정답 쌍 + 정답 목록 JSON (AC-62)
tools/
  IdpDrawingTool.FixtureGen/     # 가상 도면 생성기(FX-PERF, FX-BAD, 비교 쌍). 큰 파일은 커밋하지 않고 생성
spikes/                          # 스파이크 버리는 코드 (솔루션 밖)
samples/settings.example.json    # 가상 글꼴 매핑 예시
docs/spikes/                     # spike-plan.md, SP-n-result.md
scripts/                         # devops: .sh/.ps1 쌍
```

## 12. 배포 구성
| 대상 | 형태 | 환경 |
|---|---|---|
| Windows 사용자 PC | `dotnet publish -r win-x64 --self-contained -c Release` 결과 폴더를 `IdpDrawingTool-<버전>-win-x64.zip`으로 압축. 압축 해제 후 `IdpDrawingTool.exe` 실행, 관리자 권한 불필요, .NET 설치 불필요 | Windows 10/11 64비트, 오프라인 |
| 개발 (Mac) | `dotnet run --project src/IdpDrawingTool.Desktop` (osx-arm64/x64). 배포 대상 아님 | 개발자 Mac |
| CI | Mac·Windows 러너에서 빌드·테스트, Windows 러너에서 publish·zip 산출 | devops가 정함 |
- 설정·로그는 앱 폴더가 아닌 사용자 폴더에 있어 새 버전 폴더로 바꿔도 유지된다(9.6).
- 단일 파일·ReadyToRun·코드 서명 여부의 세부는 devops가 이 결정(폴더 배포 기본) 안에서 문서화한다.

## 13. 테스트 전략
| 계층 | 범위 | 도구 | 수동 확인 필요 |
|---|---|---|---|
| Core 단위 | 기하(변환, 근사, 거리·각도·면적 경계값), 색 해석, 글꼴 해석, 선택(클릭·창·교차·잠금), 스냅(끝점·중점), 편집 명령 실행·Undo·Redo(100단계, 저장 후 Undo), 비교 판정(AC-55~AC-62, AC-73~AC-75, AC-105, 블록 정의), CSV(BOM, 수식 주입). 모델을 코드로 만들어 파일 없이 테스트 | xUnit (Mac·Windows) | 없음 |
| 어댑터 통합 | 형식 판별(AC-31), 손상 파일(AC-32), 미지원 객체·XREF 집계(AC-33, AC-37), 읽기 매핑(AC-8~AC-12), **왕복**(읽기→저장→읽기: 객체 수·종류·좌표·레이어·핸들, AC-83), 편집 후 저장 결과, 저장 원자성(쓰기 실패 주입, AC-79), `.bak`(AC-80), 원본 해시·수정 일시 불변(AC-5, AC-53) | xUnit + `tests/fixtures/` | 없음 |
| 읽기 전용·저장 버전 | 비정상 HANDSEED 픽스처(FixtureGen이 HANDSEED를 낮춰 만듦)로 열기 성공·`IsReadOnly`·사유 코드(AC-110, 111), 편집 6종·저장·다른 이름으로 저장 거절과 문서·원본 파일 불변(AC-112, 113), 비교 가능(AC-114). `SaveVersionPolicy`(AC1015·AC1018 원본 → 선택 필요, 목록에 AC1015·AC1018 없음, 저장 후 현재 버전 갱신, AC-78, AC-107, AC-108). 한글 AC1015·AC1018 → AC1021 이상 저장 → 재읽기 문자열 일치(AC-109). 저장 중 `Add` 예외 주입 시 `SessionCorrupted` 반환과 이후 저장 거부(일반 `SaveFailed`와 구별, 원본 파일 불변), `SaveVersionPolicy`의 다른 이름으로 저장(AC1021 이상 원본은 창 없음·원본 형식 제안). 임시 ID → `Add` 직후 대응표가 Undo 스택·선택·`PendingSaveHandles`에 반영(AC-91, AC-86) | xUnit (Core: 정책·스택 거절, Dwg: 열기·저장 통합) | 읽기 전용 표시·사유 안내·선택 창 문구는 ui-guide 기준 눈 확인 |
| 호환성 세트 | `tests/fixtures/`의 판별(AC1015~AC1032) 가상·공개 샘플 전체 열기 성공률(지표 1) | xUnit (데이터 기반) | 회사 PC에서 실제 도면 열기 성공률 (사람) |
| UI (Headless) | 열기·취소 흐름, 레이어 패널, 속성 패널, 저장 확인(AC-77), 비교 화면 건수·필터·동기화(AC-64, AC-65, AC-67 1px), 단축키. 주요 화면 스크린샷을 Mac에서 생성 | Avalonia.Headless.XUnit | 그리기 결과 눈 확인(기준 이미지 갱신은 사람) |
| 성능 | 열기 10초, 반응 100ms, 비교 30초, 메모리 1.5GB | PerfTests 콘솔 + FixtureGen | Windows 기준 PC 측정(사람 또는 CI Windows 러너, 수치는 기준 PC 기준) |
| ZWCAD 호환 | 이 앱이 저장한 세트가 ZWCAD 2024에서 열림(AC-84), ZWCAD 개정본 핸들 유지(SP-2) | - | **회사 PC 수동 확인 목록**(test-plan) |
- 문자 추가(F-31): Core 단위(`TextInputRules` 경계: 빈·공백·탭·257자·CRLF 변환·제어 문자·높이 0·1e6·NaN, 각도 정규화 450·-90·360, `TextStyleDefaults` 폴백 3단, 거절 코드 순서, Undo·Redo 임시 ID), Dwg 왕복(SP-13 시나리오를 시험으로 이관: AC1021·AC1032 × 수평·수직·임의 각도·한글·색), Headless(상태 기계·Esc·충돌·언어 전환 중 유지). 수동: ZWCAD 표시 H5-1~H5-3(AC-222). 설계는 5.11.
- 화면 언어(F-40): 사전 키·자리표시자 동일성, 호출 키 존재, 두 언어 Headless 전환·AutomationId 집합, 1024×680 두 언어 스크린샷. 설계는 5.10.8.
- 테스트 이름에 `AC-n` 포함. 세부 계획은 qa-tester가 `docs/test-plan.md`에 쓴다.
- 비교 정답 쌍(AC-62)은 FixtureGen이 A를 만들고 정해진 편집을 적용해 B와 정답 JSON을 함께 만든다. 이 방식은 ACadSharp 쓰기로 만든 파일만 검증하므로, ZWCAD로 만든 가상 개정본 쌍(FX-REV)을 별도로 하나 이상 둔다.

## 14. 위험과 대안
| 위험 | 영향 | 대응·대안 | 확인 |
|---|---|---|---|
| ACadSharp DWG 쓰기 결과가 ZWCAD 2024에서 안 열리거나 손상 경고 | F-19 핵심 실패 | 형식 바꾸기 → 새 문서 쓰기 방식 비교 → ODA SDK(유료) 검토 → 범위 축소(pm 재호출) | SP-1 |
| ZWCAD가 저장할 때 핸들을 다시 매김 | AC-56 전제 붕괴 | 기하 대응 중심 비교로 재설계(요구 변경). SP-2 1·2단계(ACadSharp 기준)는 통과했으나 ZWCAD 개정본(3·4단계)은 `[사람 확인 대기]`이므로 해소로 보지 않는다 | SP-2 3·4단계 |
| ACadSharp가 `Add` 때만 핸들을 부여(setter internal) → Core가 핸들을 정할 수 없음, 복합 객체 핸들 예측 불가, 저장 후 삭제 객체 Undo 시 핸들 변경 | 새 객체 ID가 저장 전·후 달라져 Undo·선택·Pending 목록이 어긋날 수 있음 | 임시 ID + `Add` 직후 대응표(3.3), `RemapHandles` 일괄 적용, 재시도 때 재`Add` 금지, 대응표 테스트 | SP-2 2단계 결과 + 구현 테스트 |
| 비정상 HANDSEED 파일에서 `Add`가 예외를 내고 문서가 오염 | 편집·저장 데이터 오염 | 열 때 점검 → 읽기 전용(3.4). 실제 파일에서 얼마나 흔한지 모름(SP-2는 인위 상태만 시험). 점검 누락에 대비해 저장 중 예외 시 세션 오염 처리 | SP-2 2단계, AC-110~114 |
| AC1015·AC1018 저장 시 한글 `?` 치환 | 문자 손상 | 저장 대상에서 제외(2.1, AC-78). 열기 때 한글 디코딩은 SP-4 | SP-1 2b단계 |
| 미지원 객체가 알림 없이 버려져 AC-33·AC-81 집계 불가(`KeepUnknownEntities` 기본 False) | 경고 누락 | `true` + 알림 수집(5.2). 실제 파일로 동작 확인, 불가하면 요구 조정 | SP-5·구현 |
| ZWCAD가 만든 실제 DWG 읽기 미확인(SP-1 입력은 ACadSharp 생성 파일) | 호환성 과대평가(지표 1) | FX 판(c) 도면을 같은 도구로 재시험 `[사람 확인 대기]` | SP-1 보완 |
| 10만 객체 반응 100ms 미달(내장 그래픽) | AC-19 | 비트맵 미리보기·LOD·인스턴싱, 그래도 미달이면 기준 조정 협의 | SP-3 |
| 보기 유지 + 비교 동시 메모리가 1.5GB 초과 | 기준 PC에서 스왑·반응 저하 | 9.1 조건부 유지(캐시 해제 + 예산 확인 후 필요 시 보기 도면 닫기), 측정 후 "항상 닫기"로 단순화 검토 | SP-3 추가 측정(9.1) |
| 한글 코드 페이지·글꼴 배치 차이 | AC-12 | 어댑터 직접 디코딩, 정렬 차이 도움말 고지 | SP-4 |
| 손상 파일로 프로세스 종료·중단 불가 | AC-32, AC-35 | 작업자 프로세스 분리 | SP-5 |
| 치수·해치 이동·복사 저장 불량 | AC-90, AC-91 일부 | 해당 종류 이동·복사 제외. 선행 사실: 치수는 `UpdateBlock()` 필수, 복사는 `Block=null` 후 `Add`(5.4) | SP-6 |
| 치수·해치·속성 블록 회전, 회전한 ELLIPSE·SPLINE 저장 불량 | AC-129, AC-125 일부 | **해소(조건부)**: `ApplyTransform` 불가, 종류별 직접 쓰기로 전 종류 가능(5.4.1). 남은 위험은 ZWCAD 표시(치수 문자 방향·연관 해치) 사람 확인 H4-2·H4-5와 ZWCAD가 만든 실제 `*D` 구조의 다양성. 예비책은 기존대로 해당 종류 제외 | SP-7(조건부) |
| ARC 3점 변환·시계 방향·큰 호 왕복 불일치 | AC-141, AC-142, AC-145 | **해소(기계 검증)**: 값 왕복 오차 0, 끝각<시작각도 그대로 저장. 남은 확인은 ZWCAD 모양 H4-1 | SP-8(통과) |
| 색·선종류 쓰기(선종류 참조·BYBLOCK·치수 *D·해치·트루컬러 덮어쓰기) 불량 | AC-153, AC-157 | **부분 해소**: 값·참조 통과. 새 `LineType` 대입은 빈 정의를 등록하므로 문서 소유 객체만 대입 + 준비 단계 검증(5.4.1). 치수는 `*D` 내부를 ByBlock으로 맞춤. 남은 위험: ZWCAD 치수 표시(H4-6)·해치 경계 색(H4-4), 안 맞으면 치수 제외·안내 | SP-9(조건부) |
| 확대 한계·큰 좌표 정밀도 | AC-167, AC-13 | **해소(조건부)**: 상수 `MaxScale=1e6` 유지(좌표 ≤ 1e9 `[가정]`), 가드 3가지 필수(5.7.1), 동적 한계는 선택. 남은 위험: 그리기 포함 100ms는 미측정(M-5) | SP-10(조건부) |
| 새 TEXT가 ZWCAD에서 다르게 보임(`%%d` 변환, SHX 한글 미지원, 수직 90도) | AC-203, AC-210, AC-222 | **ACadSharp 기계 검증 통과**(SP-13 66/66). 남은 위험은 ZWCAD 표시 H5-1~H5-3. 대안: 안내 강화 또는 TrueType 스타일로 제한(5.11.8) | SP-13(통과), 사람 확인 |
| ACadSharp 판 올림 때 동작 변화 | 회귀 | 버전 고정, 올릴 때 호환성 세트·왕복 테스트 재실행(스킬 규칙) | CI |
| Avalonia 11.x 지원 종료 시점 | 장기 유지보수 | Core가 UI 독립이라 12.x 이전 비용은 화면층에 한정 | 15절 판단 |
| 비교 정답 쌍이 ACadSharp 생성 파일뿐이면 실제 ZWCAD 개정과 차이 | 지표 3 과대평가 | FX-REV(사람이 ZWCAD로 만든 가상 개정본) 추가 | test-plan |
| 언어 전환 때 일부 문구가 갱신되지 않음(열린 메뉴·툴팁 팝업, ViewModel에 저장된 문구 약 229줄, 가상화 목록 행) | AC-178~AC-180, AC-190(한 화면 한국어·영어 혼재) | 문구는 이미 전부 DynamicResource라 XAML은 문제가 작다. 저장 문구는 `LocalizedText`·재생성으로 이관, 목록은 `Version` 변환기. 안 되는 일회성은 AC-180 허용 범위로 두고 handoff 8절에 목록 | SP-11 |
| 영어 문구가 길어 최소 창 1024×680에서 잘림·겹침 | AC-192, AC-177(컨트롤 가림) | 길이 예산·고정 폭 제거·말줄임+툴팁·문구 단축(5.10.5). 언어 컨트롤은 고정 폭 오른쪽 도킹 | SP-12 |
| 영어 번역 품질·용어 일관성(번역자 없음, AI·개발자 번역) | 영어 사용자의 이해 | 번역은 의미 우선·짧게. 영어 화면을 사람이 한 번 훑어 확인(Q-31). 시험은 누락·자리표시자만 보증 | 사람 확인 |
| 한국어 문구를 값으로 저장한 설정·코드(`DefaultFontName` `<번들 한글 글꼴>`, 연결로 만든 키) | 영어 화면에 한국어 노출, 키 누락 | 표지값으로 교체, 연결 키는 enum 순회 시험(5.10.1, 5.10.8) | 시험 |
| 영구 구독·캐시로 인한 메모리 증가(10회 전환 1MB) | AC-178 | 약한 구독, 사전 객체 재사용, 전환 시 스냅샷 1개 교체 | SP-11 |

## 15. 사람이 판단할 사항
> 승인 ①(2026-12-12)에서 1·2·3·5번은 추천안대로 채택됐다. 아래에 결과를 함께 적는다.
1. **Avalonia 11.3(스킬 기준) vs 12.2(최신 안정판)**: 추천 11.3.23. 근거: 팀 스킬 규칙이 11.x이고 Headless 테스트·주변 패키지가 검증됐다. 12.x를 원하면 스킬 갱신이 먼저다. → **채택: Avalonia 11.3(11.3.23).**
2. **번들 한글 글꼴(OFL) 포함**: 추천 포함. 근거: Mac·Windows 화면 일치, 설치 글꼴과 무관한 한글 표시. 배포 크기 수 MB 증가. 후보(Noto Sans KR / 나눔고딕) 선택. → **채택: 포함.** 후보 중 어느 글꼴인지는 미정(SP-4 비교 후 결정).
3. **기본 저장 형식 AC1032(DWG 2018)**: SP-1로 확정하되 ZWCAD 2024 확인은 사람(회사 PC)이 해야 한다. → **채택: AC1032 `[가정]`, 회사 PC에서 ZWCAD 2024로 확인 필요.** SP-1(2026-12-12): ACadSharp 재읽기는 통과, ZWCAD 열림 `[사람 확인 대기]`. 열지 못하면 AC1027 → AC1024 순으로 낮춘다(2.1). 저장 목록은 AC1021 이상으로 제한(요구 AC-78).
4. **코드 서명**: 서명하지 않은 exe는 SmartScreen·백신 경고가 날 수 있다. 사내 인증서로 서명할지, 사내 배포 경로(허용 목록 등)로 해결할지.
5. **SP-6 실패 시 DIMENSION·HATCH 이동·복사 제외 허용 여부**. → **채택: 허용**(SP-6 실패 시 두 종류를 이동·복사 대상에서 뺀다, 5.4).
6. `[가정]` 세부값 확인: 기존 `.bak` 덮어쓰기, 현재 레이어(CLAYER) 저장, 각도 비교 방식, `GeometryOnly`에서도 레이어 비교, 제외 레이어 판정(A·B 어느 쪽이든), 차이 목록 정렬, 선 굵기 무시, 확대 범위, 메모리 감시 3GB, 로그 보관 14일·10MB, MTEXT 서식 코드 편집 방식. (2026-12-12 변경에서 추가) 점검 자체가 실패할 때 읽기 전용(`HandleCheckFailed`)으로 여는 것 `[가정]`(3.4), VIEWPORT를 경고 집계 대상에서 뺀 것 `[가정]`(5.2), 경고 제외로 둔 스플라인 매듭 파라미터화 등(5.3 표), 경고 제외 항목을 `UnreadInfoCount`에 셀지, 저장 후 삭제 객체 Undo 때 핸들이 바뀌는 한계 수용(3.3). (승인 후 보완에서 추가) 보기+비교 조건부 유지와 메모리 배수 임시값 `k=25`(9.1), S-5 크기 경고에서 `[비교]`=계속(5.2), 스냅 도구 모음 변경은 세션 한정·배경 전환은 저장(5.8), 로그 수준 설정은 파일 직접 수정(5.8).
7. `[가정]`(F-40, Q-31) 화면 언어: (a) 언어 컨트롤 형태(두 칸 선택, 대안 드롭다운), (b) `Alt+L`, (c) 첫 실행 언어(OS가 한국어면 한국어, 그 밖 English, 대안 항상 한국어), (d) CSV 머리글·종류 이름이 선택 언어를 따름(대안: 영어 고정, 장단점 5.10.3), (e) 숫자·날짜 서식 고정(Invariant, `yyyy-MM-dd HH:mm`), (f) 언어는 S-8 `[취소]`와 무관하게 즉시 적용·저장, (g) 한국어 안내 문서(README·사용 설명서)의 영어판 제외, (h) 영어 번역은 AI·개발자가 쓰고 사람이 훑어 확인. → 추천안대로 진행 중(auto dev).

### 15.1 스파이크 SP-7~SP-10 결과 요약 (2026-12-13, auto dev, 사람 미승인)
기계 검증은 끝났고 ZWCAD 표시 확인(`docs/spikes/human-check-sp7-sp10.md`)만 사람에게 남았다. 결과 문서: `docs/spikes/SP-7-result.md` ~ `SP-10-result.md`.
- **SP-7 회전: 조건부 통과.** 전 종류 회전 가능하나 `ApplyTransform`/`ApplyRotation`은 각도를 반대 부호로 더해 쓸 수 없고 종류별 직접 쓰기로 대체(5.4.1). Core는 회전각·기준점을 어댑터에 직접 넘김. 기존 치수 이동 결함 발견(5.4.1 "함께 고칠 기존 결함"). 사람 확인 H4-2(치수 문자 방향·전 종류 모양)·H4-5(연관 해치).
- **SP-8 호: 통과.** 3점→호 왕복 오차 0(6개 버전), 시험 기준은 `max(1e-9·r, 4·ulp)`. 사람 확인 H4-1.
- **SP-9 색·선종류: 부분 통과.** 값·참조 통과, 새 `LineType` 대입이 빈 정의를 등록하는 사실로 문서 소유 객체만 대입, 치수 `*D`는 ByBlock 맞춤 필요. 사람 확인 H4-4·H4-6.
- **SP-10 구역 줌: 조건부 통과.** 가드 3가지 필수, `MaxScale=1e6` 유지(좌표 ≤ 1e9), 그리기 포함 100ms는 M-5에서 측정.

## 16. 보류·미구현 (구현 마무리 2026-12-13 기준)
설계에는 있으나 구현 1~5·코드 리뷰 수정(r1·r2) 뒤에도 구현하지 않았거나 문서와 다르게 둔 항목이다. 요구 AC는 모두 자동 시험 또는 수동 항목으로 연결돼 있고(test-plan), 아래는 AC를 깨지 않는 보완·시험 시임이다. 근거는 `docs/auto-dev-log.md` 단위 5·B1 행과 리뷰 r1 R4·r2 N5~N9.
| 항목 | 설계 위치 | 현재 상태 | 비고·필요한 것 |
|---|---|---|---|
| 저장 진행 대화상자(2초 초과) | ui-guide S-4·S-7 | 미구현. 저장 중에는 상태 표시줄 "저장하는 중…"(`status.saving`)과 입력 차단만 | 저장 중 창 닫기 시도에 대한 안내 표시 없음(리뷰 N9)과 함께 처리 |
| 실행 취소 툴팁에 명령 이름 | ui-guide S-4 | 미구현 | Core에 "다음 실행 취소·다시 실행할 명령 이름" 조회 메서드(`CommandStack`) 필요 |
| 정보 손실 경고의 상세 버튼 `S7.LossWarning.Details` | ui-guide S-7 (c) | 버튼 없음(미구현). 손실 경고 대화상자는 `저장 / 다른 이름으로 저장 / 취소` 3지선다만 | 상세 목록(미지원 객체 종류별 건수) 연결 |
| S-9 글꼴 대체 현황의 매핑 추가 버튼 | ui-guide S-9 | 버튼 없음(미구현). 글꼴 대체 현황은 목록·요약·닫기만 | S-8 매핑 편집과 연결 |
| 레이어 목록의 현재 레이어 표시 | ui-guide S-4 | 미구현(도구 모음 콤보로는 지정·표시됨) | 레이어 패널 행 표시 |
| 작업 집합 3GB 감시(`OutOfMemoryGuard`) | 7절 | 감시 미구현(읽기 중 `OutOfMemoryException` 포착만 구현) | 구현 시 작업 집합 측정을 주입하는 시험용 시임이 필요(시험 불가 상태) |
| coverlet 커버리지 측정 | 13절 | 미구현 | 패키지 추가 결정 필요(devops) |
| 번들 한글 글꼴 | 5.9, 15절 2번 | 미포함. 설치된 글꼴 후보를 순서대로 찾는다 | SP-4 비교 후 결정, `Assets/Fonts/` 추가 |
| `OperationId`·로그 `Stage` 필드 | 5 공통 규칙, 8절 | 미구현 | 로그 상관은 파일 이름·`ErrorCode`로 대체 |
| 열기 예외 로그의 메시지 | 8절 | `DrawingOpener.LogException`이 경로를 치환한 메시지·스택을 남김 | 예외 형식만 남기도록 정정(`src` 수정, frontend-dev) |
| 비교 실패의 `CompareTarget`(A/B) 형식 | 8절 | 별도 형식 없음. 비교 설정 VM이 실패한 쪽(A인지)을 `FailedSideA`로 보관 | 동작(AC-51)은 충족 |
| 대량 복사 뒤 저장의 UI 멈춤 | 5.3 (2)(8) | 측정 안 함 | 기준 PC 성능 측정 M-5(리뷰 N8) |
| 재읽기 객체 수 비교의 오탐 가능성 | 5.3 (4) | ACadSharp가 읽되 쓰지 못하는 객체가 든 도면에서 저장이 `SaveFailed`가 될 수 있음 | 실제 도면 표본 확인(리뷰 Q4) |
| 비교 시 두 도면 VM 해제·구독 누수 | 3.5 | 확인 못 함 | 열기·닫기 반복 시 메모리 수동 확인(리뷰 Q2) |
| 트루컬러(RGB) 지정 | 5.4.1 | 설계 범위 밖. 읽은 트루컬러는 유지·표시하고 ACI 적용 시 ACI로 바뀜 | Q-30. 다음 단계 후보 |
| 직전 보기 복귀(줌 이전 보기) | 5.7.1 | 설계 범위 밖. 전체 보기로 복귀 | AC-171, 다음 단계 후보 |
| 호 입력 방식 추가(중심·시작·끝, 시작·끝·반지름 등) | 5.4.1 | 3점만 | F-28, 다음 단계 후보 |
| 선종류 화면 표시(점선 등), 새 선종류 정의 만들기 | 5.7, 5.4.1 | 실선 표시, 도면에 있는 이름만 선택 | AC-14·AC-151, 다음 단계 후보 |
| `AcadSession.Originals`(해치·스플라인·치수의 처음 상태 보관) 항목 삭제 | 3.3, 5.4.1 | 항목을 개별로 지우지 않는다. 세션(열린 도면) 하나가 닫히거나 파일을 다시 읽어 새 세션이 되면 세션 객체와 함께 해제된다. 저장 성공 뒤에도 Undo 스택을 지우지 않으므로(AC-86) 저장 시점에 지우면 Undo 후 재저장이 어긋난다 | 규모: 보류 객체 수에 비례하는 복제본(객체당 수 KB). 오래 열어 둔 도면에서 수만 개를 회전·복사하면 메모리가 커질 수 있어 M-5에서 측정(리뷰 r1 R3) |
| 구역 줌 연속 사용(한 번 쓰면 선택 복귀)·단축키 유지 모드 | 5.7.1 | 한 번만 | AC-164 |
| 큰 좌표(1e9 이상) 동적 확대 한계 | 5.7.1 | **결정(SP-10)**: 기본은 상수 1e6 유지, 동적 한계는 선택(좌표 상한 1e9 `[가정]`). 좌표 4e9 이상 지원이 필요해지면 도입 | SP-10 |
| 스파이크 SP-7~SP-10 ZWCAD 표시 확인 | 5.4.1, 5.7.1 | 기계 검증 완료(15.1). ZWCAD 확인은 `[사람 확인 대기]`: H4-1(호 모양), H4-2(회전 전 종류·치수 문자 방향), H4-4(색·선종류·해치 경계), H4-5(연관 해치 회전), H4-6(치수 `*D` ByBlock). 결과가 다르면 해당 종류 제외·안내로 후퇴 | `docs/spikes/human-check-sp7-sp10.md` |
| 구역 줌 그리기 포함 100ms p95 | 5.7.1, AC-172 | 미측정(계산만 0.2µs) | M-5, Windows 기준 PC에서 SP-3 방식 |
| ZWCAD가 저장한 실제 `*D`(DIMSTYLE 오버라이드 포함)·지름·좌표·지시선 치수의 직접 변환 | 5.4.1 | SP-7은 가상 입력의 선형·정렬·반지름·각도 치수만 검증 | 실제 도면 표본 확인, 지름·좌표·지시선 치수는 편집 대상 종류인지 확인 |
| 확장 명령 후 `SceneIndex` 전체 재생성 지연 | 5.6 | 선택 1,000개·10만 객체에서 미측정 | M-5, AC-174 |
| 화면 언어(F-40) 중 즉시 갱신이 어려운 일회성 안내 | 5.10.2 | 설계만(구현 전). 분류에서 (a)로 못 옮긴 항목은 "다음 표시부터 새 언어"(AC-180) | 구현 단위 ①에서 목록 확정 → handoff 8절 |
| 문자 추가(F-31) 제외 범위 | 5.11.1 | 설계 범위 밖: MTEXT 새로 만들기, 정렬 선택, 폭 비율·기울임·세로쓰기, 새 문자 스타일, 연속 배치, 트루컬러, 선종류 선택, 현재 문자 스타일 변경 | 다음 단계 후보(요구 11절) |
| 사용 설명서(`docs/user-guide.md`)·README의 영어판 | 5.10.7 | 제외(요구 11절) | 필요 시 사람이 요청 |
| 번들 글꼴 없이 Windows 기본 글꼴 목록(`FontUi`)에 의존 | 5.10.5 | 설치된 글꼴 대체. 번들 한글 글꼴 보류와 같은 이유(16절) | SP-4 이후 |
| 새 그리기의 제외 범위 | 5.17 | 폴리선 호 구간·폭·꼭짓점 편집, 기울어진·모따기·둥근 사각형, 원의 접선 방식, 길이·각도 입력란, 우클릭 종료 없음 | requirements 11절, 다음 묶음 |
| 정확히 찍기의 제외 범위 | 5.18 | 지연 수직·접점, 연장선·가상 교차점, 타원·스플라인 교차, 스냅 추적·극좌표 추적 없음 | requirements 11절, 다음 묶음 |
| 스냅 7종 계산 시간(AC-460) | 5.18.5 | SP-16 Mac 참고값만 있음 | M-5(기준 PC) |
| 새 LWPOLYLINE의 ZWCAD 2024 열림 | 5.17.4 | SP-15는 ACadSharp 왕복만 확인 | 사람 확인(handoff 8절) |

> 알려진 한계(코드 리뷰 r2 P1, 2026-12-13): 같은 `Apply`에서 새로 만든 복사본을 다시 복사하면 원본이 임시 핸들이라 `FindCopySource`가 null이 되어 `CreateNew` 경로로 가며 해치 무늬선·시드점·스플라인 접선을 잃는다(회전 무관, `c7e476a` 이전부터). 후속: `Create`를 `Add`·`Record`와 교차 실행. handoff 8.1 #9d.

### 다듬기(F-55~F-58)에서 하지 않는 것 (2026-12-25)
타원·스플라인·블록·해치·치수의 간격띄우기·자르기·연장, 2D·폭 있는 폴리선의 자르기·연장, 둥근·모따기 모서리, 자기교차 자동 정리, 연관 해치·치수 갱신, 분할 조각으로의 XData 복제(SP-17 `[가정]`).

## 17. 변경 이력
| 날짜 | 변경 내용 | 사유 | 영향받는 문서 |
|---|---|---|---|
| 2026-12-12 | 최초 작성(검토 대기). 스택(Avalonia 11.3.23, .NET 10, ACadSharp 3.8.67), Core 계약, 스파이크 SP-1~SP-6 | 요구사항 검토 대기본 기반 설계 | docs/spikes/spike-plan.md(신규), ui-guide(작성 예정), test-plan(작성 예정) |
| 2026-12-12 | 승인 ① 시 합의한 후속 보완: 5.8 `AppSettings` 필드 추가(창·패널 배치, 스냅 끝점·중점, 배경 기본 검정, 로그 수준)와 저장·복원 규칙, 5.2 S-5 선택 즉시 `ProbeAsync` 흐름, 9.1 보기+비교 동시 메모리 정책(조건부 유지), 15절 채택 결과 표시(Avalonia 11.3, 번들 OFL 글꼴, AC1032 `[가정]`, SP-6 실패 시 DIMENSION·HATCH 제외), 4절 추적표 F-13·F-21 연결 보강, 14절 위험 1행 | ui-designer 지적(ui-guide 13.2 Q-2·Q-4·Q-16, 13.3 R-1~R-3)을 승인 때 합의 | spike-plan(SP-3 측정 항목 추가 필요), ui-guide(9.1 비교 시작 확인 문구, S-5 크기 경고 방식 확인), test-plan(설정 복원·S-5 Probe·메모리 정책 시험) |
| 2026-12-12 | **스파이크 SP-1·SP-2 결과와 요구 변경 2건(AC-78 수정, AC-107~AC-114) 반영 (재승인 대상).** 바뀐 것: (1) 2.1 호환성 표를 확인된 사실로 갱신: 읽기 AC1015~AC1032 확인, 저장 가능은 AC1021 이상(`WritableVersions`), AC1015·AC1018은 열기 전용(한글 `?` 치환, SP-1 2b), 기본 저장 AC1032 `[가정, ZWCAD 2024 확인 대기]`, 실패 시 AC1027 → AC1024. (2) **핸들 정책 변경(3.3, 5.3, 5.4)**: `EditSession.AllocateHandle()`(HANDSEED 발급)과 `SaveResult.HandleRemap`(저장 후) 삭제. 대신 `Handle.IsTemporary`·`EditSession.NewTempId()`·`EditSession.ApplyHandleRemap()`·`IEditCommand.RemapHandles()` 추가(어댑터가 `Add` 직후 실제 핸들 대응표 갱신, Undo 스택 ID 포함). `RestoreHandles()`·리플렉션 핸들 지정 금지 명시. `SaveResult.Success`는 `SavedVersion`·`RemappedHandleCount` 추가, `HandleRemap` 제거. (3) **읽기 전용 상태 추가(3.4, 5.2, 5.4)**: `EditSession.IsReadOnly`·`ReadOnlyReason`, `LoadReport.ReadOnlyReason`, `ErrorCode.DocumentReadOnly`, 열 때 HANDSEED 점검, 차단 지점 `CommandStack`·`SaveAsync`·어댑터. (4) 저장 버전 정책(2.1, 5.3): `SaveVersionPolicy` 추가, `UnsupportedSaveVersion` 사용처를 방어용 하나로 정리, 저장 후 현재 버전 갱신. (5) 5.4 치수 반영 규칙(이동 후 `UpdateBlock()`, 복사 순서 `Block=null` → 이동 → `Add` → `UpdateBlock()`)을 SP-6 입력으로 기록. (6) 5.2 어댑터 읽기 주의(`Arc`→`Circle` 순서, `*D`·VIEWPORT 분리, `KeepUnknownEntities`). (7) 5.3 경고 대상 정보 정의(SP-1 3단계). (8) 4절 추적표(AC-78 수정, AC-107~AC-114), 7·13·14·15절, 11절 어댑터 폴더 설명. **바꾸지 않은 것**: 계층·스택·`IDrawingFileService`·편집 명령 6종·비교 엔진·표시 설계의 골격. | SP-1(AC1015·AC1018 한글 보존 불가, 치수 이동·복사 동작)·SP-2(핸들 setter internal, `Add` 때 부여, 비정상 HANDSEED에서 `Add` 예외·문서 오염) 결과와 사람의 요구 변경 결정(requirements 변경 이력 2026-12-12) | spike-plan(SP-1 4단계·SP-2 3·4단계 `[사람 확인 대기]` 유지, SP-5에 `KeepUnknownEntities` 확인, SP-6에 치수 규칙·Core 표시 후보, SP-3에 HANDSEED 점검 시간), ui-guide(저장 버전 선택 창 AC1021 이상·AC1015/1018 안내, 읽기 전용 표시·사유 안내·편집·저장 비활성, 임시 핸들 표시, 오염 세션 안내), test-plan(AC-78 수정, AC-107~AC-114, 비정상 HANDSEED·한글 AC1015/1018 픽스처, 대응표·Undo 테스트) |
| 2026-12-12 | (후속, 재승인 대상에 포함) 3.3·5.2에 `ErrorCode.SessionCorrupted` 추가(저장 중 `Add` 예외 후 세션 오염을 일반 `SaveFailed`와 구별), 5.3 `SaveVersionPolicy.Resolve` 주석 정리(원본 AC1021 이상은 다른 이름으로 저장도 창 없이 원본 형식 제안, 선택 창은 원본 AC1015·AC1018일 때만), 13절 시험 행 보강 | ui-guide R-7·R-8 | ui-guide(`error.SessionCorrupted`, Q-19 이미 반영), test-plan(SessionCorrupted·다른 이름 저장 시험) |
| 2026-12-13 | **구현 결과 동기화(설계 변경 아님, 상태는 `자동 진행(auto dev)` 유지).** 코드를 읽어 문서를 실제와 맞춤. (1) 5.2: 편집 거절용 `ErrorCode` 6개(`EmptyTarget`·`LayerLocked`·`LayerNotFound`·`InvalidTarget`·`InvalidArgument`·`NoChange`)의 의미·발생 조건 표, `SaveAsync`의 스레드 계약(호출한 동기화 문맥에서 이어짐, 문맥 없는 호출자는 단일 스레드 사용 전제). (2) 5.3: 저장 순서에 스레드 구분 추가(문서 반영 (2)·기준점/`Source` 갱신 (8)은 UI 스레드, 쓰기·재읽기·`.bak`·교체만 백그라운드), 재읽기 "객체 수 확인" 정의(모델 공간 엔티티 수, `UnknownEntity` 양쪽 제외), `.bak` 이름·세션 정책 정정. (3) 3.5: 새 불변식 "Core 상태는 UI 스레드에서만 바꾼다"와 저장 중 입력 차단. (4) 5.4: `EditSession`·`CommandStack`·명령 시그니처를 코드에 맞춤(`CopyCommand`·`AddLineCommand`는 `EditSession` 수신, `Undo`/`Redo`가 `EditResult` 반환, `SetCurrentLayer`는 `EditSession` 메서드), `ApplyHandleRemap`은 선택이 실제로 바뀔 때만 `Selection.Changed`. (5) 5.5·5.6·5.7: `CompareEngine` 클래스·`DiffCsvWriter.Write`·`PropertyChange.Delta`·`SceneIndex`·`SelectionSet`·`Measure` 시그니처 정정. (6) 3.1·11: 컴포넌트 위치 정정(DISP·TOOLS는 Desktop, `SafeFileSaver`는 Dwg, `ErrorCode`는 Core/Files, Core에 Tools·Display·Diagnostics 폴더 없음). (7) 7·8: 3GB 감시 미구현 표시, 예외 메시지 미기록 원칙과 `OperationId` 미구현. (8) 9.1: `MemoryBudget` 구현값(`k=25`, 1.5GB, 캐시 해제 전 작업 집합) 반영. (9) 16절 신설: 보류·미구현 목록. | 구현 1~5와 코드 리뷰 r1(B1·R1~R4·N1~N3)·r2(N5~N9, Q1~Q4) 결과 | ui-guide(S-4·S-7 저장 중 입력 차단, 12절 `S4.*` 이름), test-plan(`Shell.*` AutomationId 제안은 구현이 `S4.*`를 써서 정정 필요: qa-tester), src(`DrawingOpener.LogException` 메시지 제거: frontend-dev) |
| 2026-12-13 | **확장 기능 설계 추가(auto dev, 재승인 대상, 상태는 `자동 진행(auto dev)` 유지).** (1) 5.4.1 신설: `RotateCommand`·`AddCircleCommand`·`AddArcCommand`·`ChangeColorLinetypeCommand`의 시그니처·검증·거절 코드, 종류별 처리 표(이동·복사·회전·색선종류), 3점→호 변환 알고리즘, 색(ACI 0~256)·선종류 표현, 저장 반영기의 선종류 검증(준비 단계), 비교 엔진 일관성. (2) 5.7.1 신설: 구역 줌 상태 기계·계산식·확대 한계(=휠 `MaxScale`)·`SyncedViewport` 연결·편집과의 관계(Desktop에 둠, Core 변경 없음). (3) 새 `ErrorCode` 2개(`DegenerateGeometry`, `LinetypeNotFound`)와 5.2 표 갱신. (4) 5.1: `DrawingModel.Linetypes`, `DimensionEntity.BlockRotation`, `Entity.Rotate`·`WithStyle`, `CadColor.FromIndex`. (5) 4절 추적표에 F-25·27·28·33·38(AC-115~120 누락 보충)·39 추가, 9절 성능 행, 14절 위험 4행, 16절 보류 7행. (6) `EntityWriter.Update`가 색·선종류·호 각도·문자 회전 등을 쓰도록 확장 필요(어댑터 구현 변경). 스파이크 SP-7~SP-10 추가(`docs/spikes/spike-plan.md`). **바꾸지 않은 것**: `IEditCommand`·`CommandStack`·`EditSession` 계약, 비교 엔진, 저장 순서 골격, 핸들 정책. | requirements 2026-12-13 변경(F-25·27·28·33·39, AC-121~AC-176) | ui-guide(막대 단추 위치·순서·아이콘·단축키 R·Z, 색·선종류 창, 구역 줌 커서·사각형, 문구), test-plan(AC-121~AC-176), spike-plan(SP-7~SP-10), src(Core 명령 4개, Dwg 반영기, Viewport, TOOLS, 막대·창) |
| 2026-12-13 | **스파이크 SP-7~SP-10 결과 반영(auto dev, 설계 확정, 상태 `자동 진행(auto dev)` 유지, 재승인 대상에 포함).** (1) 5.4.1 회전 종류별 표 정정: `ApplyTransform`/`ApplyRotation`/`UpdateBlock()` 폐기, 종류별 직접 쓰기(ARC 각 가산·정규화, ELLIPSE `MajorAxisEndPoint`, SPLINE 맞춤점 접선, TEXT·MTEXT·INSERT+ATTRIB, HATCH 무늬선·`PatternAngle` 세터 뒤 덮어쓰기·연관 끊기 `[가정]`, DIMENSION 정의점·`Rotation`·`*D` 내부 도형 강체 변환). 제외 종류 없음. Core가 어댑터에 점 쌍 대신 회전각·기준점을 직접 전달. `-0.0`→`+0.0`. (2) 기존 `UpdateDimension` 이동 결함을 "구현 단위에서 함께 고칠 기존 결함"으로 명시(치수 이동도 `*D` 직접 변환). (3) 5.4.1 색·선종류: 문서 소유 `LineType`만 대입·`LinetypeNotFound` 준비 단계 거절, 기본 이름 세 가지 제외, 0..256 검사가 유일한 방어, 치수 `*D` ByBlock. (4) 5.7.1 구역 줌 가드 3가지, `MaxScale=1e6` 유지, 100ms 그리기 포함은 M-5. (5) ArcGeometry 시험 기준에 `max(1e-9·r, 4·ulp)`. (6) 14절 위험 4행 갱신, 15.1 결과 요약 신설, 16절 보류 3행 추가·1행 결정. **바꾸지 않은 것**: 명령 계약(`IEditCommand`·`CommandStack`), 핸들 정책, 저장 순서, 비교 엔진. | SP-7~SP-10 결과(`docs/spikes/SP-7-result.md` ~ `SP-10-result.md`) | ui-guide(동기 화면 크기가 다를 때 구역 일부만 보임 안내 문구, 치수 색·선종류 변경 제외 시 안내 문구 대기), test-plan(종류 × 각도 4종 × 연속·이동 조합, 반지름·각도 치수 이동·복사, `LineTypes` 개수 불변, 색 −1·257 거부, 구역 줌 가드 3가지·경계 3.999/4.0, 큰 좌표 허용 오차), src(`EntityWriter.Update`·`UpdateDimension`·`ApplyStyle`, `Entity.Rotate`, `Viewport.ZoomToWindow`, `ArcGeometry`), spike-plan(SP-3 방식 구역 줌 그리기 측정 M-5) |
| 2026-12-13 | **화면 언어 선택(F-40) 설계 추가(auto dev, 재승인 대상, 상태는 `자동 진행(auto dev)` 유지).** 5.10 신설(문구 사전 구조·누락 대체, 실행 중 전환 순서, `LocalizedText`·`LanguageChanged`, 서식 고정, CSV 문구 공급자 `LocalizedDiffTextFormatter`, 컨트롤 배치 제약·모달 중 동작, 글꼴·레이아웃 규칙, 시험 설계, 구현 단위 ①②③), 5.8 `AppSettings.Language`, 4절 F-40 행·빠진 요구 없음, 8·9·11·13·14·15·16절 보강, 스파이크 SP-11(전환 갱신 범위)·SP-12(영어 레이아웃) 추가. 코드 사실 확인: 문구 키 641, `Strings` 호출 350줄·36파일, `StaticResource` 29(문구 0), `DynamicResource` 356 | requirements 2026-12-13(F-40, AC-177~AC-198, Q-31) 반영 | docs/spikes/spike-plan.md, ui-guide(언어 컨트롤·영어 문구 11절·`FontUi`·길이 예산), test-plan(AC-177~AC-198), docs/doc-map.md, PROJECT.md, src(Strings·App·MainWindow·ViewModel·Settings·DiffCsv 공급자, 구현 단위 ①~③) |
| 2026-12-13 | **SP-11·SP-12 결과 반영, 구현 단위 ①~③ 범위 확정 (auto dev, 상태 `자동 진행(auto dev)` 유지, 재승인 대상).** (1) 5.10.4 정정: 열린 모달의 `DynamicResource` 문구도 즉시 바뀐다(S-8 실측), 혼재는 값으로 쥔 제목·콤보 라벨만. (2) 5.10.2: `Set` 4동작(사전·캐시 비움·`PropertyChanged("")`·`UpdateTitle()`), 영어 사전은 목록 끝에 추가, 교체는 `md[i]=`, 단일 사전 641키 덮어쓰기 기각(p95 941ms), 갱신 안 되는 지점 8곳 표(구현 지시). (3) 5.10.5 길이 예산을 절대 예산으로 교체(ui-guide 9.2와 동기화), 키 수 정리(한국어 641 + 신규 UI 5 + CSV 포매터 키는 ②에서 확정). (4) 5.10.6 실측 요약, 메모리 1MB는 Mac 판정 불가라 Windows 확인으로 이관. (5) 5.10.9 단위 재분해: ①에 `FontUi`·`UpdateTitle`·`RebuildRecentMenu`·캔버스 무효화·제목 갱신, ②에 영어 별칭 키·`ComboBoxItem`+`DynamicResource` 금지 시험, ③에 고정 폭·상태 줄 `TextTrimming`·글자 수 예산 시험·Windows 사람 확인 절차. | spikes/results-sp11-sp12.md | spike-plan(SP-11·SP-12 상태), ui-guide(11.7 B-2 별칭, 9.2는 이미 동기화), test-plan(5.10.8에 `ComboBoxItem` 시험·예산 시험·모달 신규 문구 시험 추가), frontend-dev(①~③ 범위), devops(handoff 8절 Windows 확인 항목) |
| 2026-12-13 | **끌어서 이동(F-41) 설계 추가(5.12, auto dev, 재승인 대상, 상태 `자동 진행(auto dev)` 유지).** 캔버스 끌기 상태 흐름, 이동 명령 재사용, 미리보기 기준(1000개), 제한 상태 | 사람 요청(끌어서 이동) |
| 2026-12-13 | **문자 추가(F-31) 설계 추가(auto dev, 재승인 대상, 상태는 `자동 진행(auto dev)` 유지).** (1) 5.11 신설: `AddTextCommand` 시그니처·검증 순서, `TextInputRules`(정제·256자·높이·각도 정규화)·`TextEntityFactory`, `ErrorCode` 4개(`TextEmpty`·`TextTooLong`·`InvalidHeight`·`TextStyleNotFound`), 문자 스타일 조회·현재 스타일·기본 선택·글꼴 종류·한글 미지원 안내, Dwg 쓰기(변경 거의 없음, 스타일 없음 방어), `AddTextTool` 상태 기계와 미리보기, 구현 단위 ①~③, 위험. (2) 5.1 `DrawingModel.CurrentTextStyleName`, 5.4 명령 목록, 5.2 오류 코드, 4절 추적표(F-31 AC-199~AC-232 연결, 빠진 요구 없음), 13절 시험, 14절 위험, 16절 제외 범위. (3) 스파이크 SP-13 직접 실행: 통과(66/66), 결과 `docs/spikes/results-sp13.md` | 사람 요청 F-31 되살림, requirements 2026-12-13 문자 추가 | ui-guide(막대 16번째 단추·입력 창·미리보기·문구·단축키 T·AutomationId), test-plan(AC-199~AC-232), requirements(`%%d` 표시 차이 확인), frontend-dev, devops(README·CHANGELOG·handoff 확인 항목 H5-1~H5-3), spike-plan(SP-13 추가). db-design 해당 없음 |
| 2026-12-14 | **손 도구(F-42) 설계 추가(5.13, auto dev, 재승인 대상, 상태는 `자동 진행(auto dev)` 유지).** 켜짐 상태의 위치(화면 상태만, 저장 안 함), 입력 경로 분기(선택·창 선택·F-41 건너뜀), 끄기 규칙, Avalonia 기본 커서 대체 `[가정]` | 사람 요청(손 도구) | requirements F-42·AC-257~282, ui-guide(막대 16단추·S-6 보기 메뉴·H·문구), test-plan 1.10절, handoff 8.7절, user-guide, CHANGELOG 0.5.0, devops(README·PR 본문) |
| 2026-12-14 | **심볼(F-43·F-44) 설계 추가(5.14, auto dev, 재승인 대상, 상태 `자동 진행(auto dev)` 유지).** 내장 심볼 데이터 구조·`AddSymbolCommand`·`EditInsertCommand`·블록 정의 생성 반영, 사용자 심볼 라이브러리(`symbols.json`, 원자적 쓰기·잠금·버전), 선택에서 만들기·새로 그려서 만들기(메모리 작업 도면), `SymbolTool` 상태 기계, 구현 단위 ①②. 스파이크 SP-14 통과 | 사람 요청(심볼 기능) | requirements(5.14.9 확인 3건), ui-guide, test-plan, devops, spikes/spike-plan.md |
| 2026-12-24 | **그리기 확장(F-48~F-51) 설계 추가(5.17, auto dev, 재승인 대상, 상태 `자동 진행(auto dev)` 유지).** Core: `AddPolylineCommand`, `RectangleGeometry`·`CircleGeometry`·`ArcGeometry.FromCenterStartEnd`, `AddArcCommand` 생성자 추가, `SnapService`의 진행 중 점 스냅. Desktop: 도구 2개·단계 추가, 점 되돌리기, 방식 선택 기억, 미리보기, 심볼 작업 창. Dwg 변경 없음(SP-15 통과). 4절·16절 갱신 | 사람 요청(그리기 기능 확장), requirements 2026-12-24 | ui-guide(단추·메뉴·방식 선택·단축키·미리보기·문구·AutomationId), test-plan(AC-390~424), frontend-dev, qa-tester, devops(VERSION 0.8.0·CHANGELOG·user-guide·handoff). db-design 해당 없음 |
| 2026-12-25 | 그리기 도구 유지 반영(AC-427~AC-431, auto dev): 완성 뒤 선택 모드 서술을 `Rearm()`(도구 유지)으로 개정, 빈 입력 Enter·더블클릭 두 번째 누름 규칙 | 사람 지시 | requirements, ui-guide, test-plan |
| 2026-12-25 | **정확히 찍기(F-52~F-54) 설계 추가(5.18, auto dev, 재승인 대상).** 직교·스냅 7종·절대 극좌표·직접 거리, 설정 2항목군 추가와 즉시 저장(5.8의 "스냅 토글은 세션에만" 규칙 대체), SP-16 성능 참고 측정 | 사람 지시: 정확히 찍기 auto dev | ui-guide(단추·목록·표시 도형·문구·S-8 "스냅 기본 켜짐" 라벨), test-plan, frontend-dev, qa-tester, user-guide·CHANGELOG·handoff |
| 2026-12-25 | 5.19 다듬기(간격띄우기·자르기·연장·대칭) 설계, 4절 추적표, 16절 제외 항목 추가. SP-17 실행: 라이브러리는 통과, 어댑터가 정점 수 변경·bulge를 버리는 것을 확인해 수정 대상으로 지정. auto dev, 재승인 대상 | F-55~F-58, AC-461~499 | ui-guide, test-plan, 구현(frontend-dev), qa-tester, docs/spikes/results-sp17.md |

### 5.16 POINT·SOLID 지원 (F-46, AC-342~AC-366, 2026-12-23 추가, auto dev)
- **모델**: `PointEntity(Position)`, `SolidEntity(Vertices)`(3점이면 삼각형, `Outline`은 DXF 순서 1-2-4-3). `EntityKind.Point/Solid` 추가(지원 객체 14종). `DrawingModel.PointStyle(Mode, Size)`에 헤더 PDMODE·PDSIZE를 담는다(읽기 실패·알 수 없는 값 = 십자 `Fallback(2, 0)` `[가정]`, AC-343 우선).
- **읽기**: `ModelMapper.MapEntity`가 `Cad.Point`·`Cad.Solid`를 변환한다(`Cad.Arc`·`Circle` 등과 같은 자리, `UnsupportedEntity` 앞). 좌표가 NaN·무한대·|값|>1e15이면 `UnsupportedEntity("POINT"/"SOLID")`로 두어 기존 "표시하지 못한 객체" 집계에 들어간다(AC-359). **TRACE**: ACadSharp 3.8.67에는 TRACE 형식이 없고 DXF의 TRACE는 `Cad.Solid`로 읽혀 SOLID와 같이 지원된다(시험 `AC345`). DWG의 TRACE는 시험 도면을 만들 수 없어 미확인(handoff 확인 항목).
- **쓰기**: `EntityWriter`가 새로 만들기(`CreateNew`)·기존 맞추기(`UpdateCore`)에 두 종류를 추가한다. 복사는 기존 `TryClone` 경로(원본 `Clone()`)로 두께·법선·XDATA가 보존된다. 3점 솔리드는 4번째 점 = 3번째 점으로 쓴다. Z와 두께·법선은 건드리지 않는다. 헤더 PDMODE·PDSIZE는 읽기만 하고 저장 때 손대지 않는다(AC-360).
- **선택·스냅**: `EntityShapes`가 점을 길이 0 선분(`SegPrim`), 솔리드를 `FillPrim`(윤곽 1-2-4-3)으로 푼다. 스냅은 새 종류 없이 `Endpoint` 하나로 점의 위치·솔리드의 중복 제외 꼭짓점을 낸다. 면적 측정은 지원하지 않는다(AC-363).
- **비교**: `EntityComparer`가 점 위치·솔리드 꼭짓점을 허용 오차로 비교하고(`Geometry` 변경, 같은 이동량이면 `Delta`), 종류 이름은 사전 키 `label.entityKind.*`·`entity.kind.*`(점·솔리드 / Point·Solid)와 `KoreanDiffTextFormatter`다.
- **표시(Desktop)**: `OpKind.Point`(점 위치 한 개)를 `DisplayPainter`가 화면 크기 표식으로 그린다. 세계 변환 위에서 헤어라인으로 그리되 반크기를 `픽셀/ppu`로 환산한다: PDSIZE>0 = 한 변이 도면 단위(반크기 `Size·ppu/2`), 0 = 반폭 6픽셀, <0 = 화면 높이 %(최소 3픽셀), 최대 반크기 100픽셀(AC-366), 반크기 0.5픽셀 미만이면 1픽셀 점. PDMODE 0=작은 점, 1=없음, 2=십자, 3=X, 4=위쪽 세로선, +32 원, +64 사각형. 표식은 회전하지 않는다. 점 항목(`DisplayItem.Marker`)은 LOD 컬링에서 크기 0이어도 거르지 않고, 화면 가장자리 컬링은 표식 반폭만큼 넓혀 판정한다. 솔리드는 `Fill` 연산(윤곽선 없음), 넓이 0이면 선, 한 점이면 `Dot` 연산. 선택 강조는 점 위치 둘레 10픽셀 상자(PDMODE 1 포함).
- **성능**: 시험 `AC357`이 점 5만+솔리드 2만을 0.1배율로 다시 그리는 시간을 느슨한 한도(500ms)로 회귀 감시한다. 기준 PC 100ms 측정은 사람 몫(test-plan M-5).
- **비정상 좌표**(r1 N4, 의도): 표시하지 못한 점·솔리드는 `UnsupportedEntity`로 남아 AC-81 경고 건수에 포함되고, 저장 때 원본은 그대로 둔다. **점 선택**(r1 R3): 위치에서 5px 허용 거리, 표식 크기와 무관.
