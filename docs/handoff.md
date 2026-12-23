# 회사 PC 이어받기

회사에서는 이 저장소를 Bitbucket으로 옮겨 계속 개발한다. 회사 CI는 Jenkins/Bamboo, 패키지는 사내 미러를 쓴다. (devops가 최신으로 유지. 최종 갱신 2026-12-23, 버전 0.6.2, devops 2차, 브랜치 `feature/point-solid`. 이 브랜치는 미머지 `feature/in-app-file-dialog` 위에 쌓였다)

이 앱은 **데스크톱 독립 앱**이다. 서버·DB·로그인·API가 없으므로 Docker, 마이그레이션, `/health`, 계약 테스트, E2E 단계가 없다. 사내 정보(회사 이름, URL, 계정, 사내 경로)는 이 저장소에 쓰지 않고 자리표시자 `<사내값>`으로 둔다.

## 0. 먼저 알아 둘 것 (정직한 현황)
- 자동 시험 929개(Core 377, Dwg 138, Desktop 414; 0.2.0 때 852개, 0.1.0 때 540개)와 린트·빌드는 **Mac에서만** 실행했다. 0.2.0의 AC별 결과는 `docs/test-results-more-edit-tools.md`, 0.3.0(화면 언어)은 `docs/test-results-i18n-language.md`.
- **한 번도 실행되지 않은 것**: `scripts/*.ps1` 전부, `.github/workflows/ci.yml`(GitHub Actions), `ci/Jenkinsfile`. 문법·동작은 `.sh`와 같게 짠 것이고 실제 Windows·CI 서버에서 처음 돌릴 때 고칠 곳이 나올 수 있다.
- **사람이 확인하지 못한 것**: ZWCAD 2024에서 이 앱이 저장한 DWG가 열리는지, ZWCAD 개정본에서 핸들이 유지되는지, Windows 실제 창 동작, 기준 PC 성능. 8절에 표로 모았다.
- 코드 서명, 번들 한글 글꼴은 미정이다(9절).

## 1. GitHub → Bitbucket 이전
```
git clone --mirror <GitHub 저장소 URL>
cd <저장소>.git
git push --mirror <Bitbucket 저장소 URL>
```
- 이전 후: main 브랜치 보호, PR 기본 설명에 `docs/templates/pr-template.md` 내용 등록
- 이후 PR은 Bitbucket 웹 화면에서 만든다. 팀장 지침의 `gh pr create`/`gh pr review`는 쓰지 못하므로, PR 본문은 `docs/templates/pr-template.md` 형식(PR 초안: 0.1.0 `docs/reviews/pr-body-feature-requirements.md`, 0.2.0 `docs/reviews/pr-body-feature-more-edit-tools.md`, 0.3.0 `docs/reviews/pr-body-feature-i18n-language.md`)을 붙여 넣고, 리뷰 기록은 `docs/reviews/<브랜치>-r<회차>.md`로 남긴다. 머지·승인은 사람이 한다.
- **브랜치 머지 순서**: PR #1(`feature/requirements`, 0.1.0) → `feature/edit-toolbar`(편집 도구 막대) → `feature/more-edit-tools`(0.2.0) → `feature/i18n-language`(0.3.0). 뒤 브랜치는 앞 브랜치 위에 쌓여 있어, 앞이 머지되기 전에 `main` 기준으로 PR을 만들면 앞 변경이 함께 보인다. 쌓인 PR이면 기준 브랜치를 바로 앞 브랜치로 둔다.
- `.claude/`(에이전트·스킬)는 git에서 제외되어 있어 이전되지 않는다. `AGENTS.md`가 안내하는 스택 규칙 파일(`.claude/skills/*/SKILL.md`)이 필요하면 팀 저장소(sw_agent_team)의 `.claude/skills/`를 회사 PC의 프로젝트 폴더에 직접 복사한다(커밋하지 않는다).

## 2. 개발 환경과 패키지 미러 (사내 주소는 저장소에 쓰지 않는다)
### 2.1 .NET 10 SDK
- `global.json`이 .NET 10 SDK 10.0.100 이상(최신 기능 버전)을 요구한다. 확인: `dotnet --version`, `dotnet --list-sdks`. 없으면 사내 소프트웨어 배포 경로로 .NET 10 SDK를 설치한다(설치 파일 위치는 `<사내값>`).
- 이 저장소에 `nuget.config`는 없다(사내 주소를 쓰지 않으려는 의도).

### 2.2 NuGet 미러
| 도구 | 환경변수 | 확인 방법 |
|---|---|---|
| NuGet (스크립트) | `NUGET_SOURCE_URL` | `dotnet nuget list source` |
- `NUGET_SOURCE_URL`은 **`scripts/`의 복원 단계에만 적용**된다. 값이 있으면 그 미러만 쓰고, 없으면 nuget.org 또는 사용자 NuGet 설정을 쓴다.
- PowerShell 설정 예: `$env:NUGET_SOURCE_URL = '<사내값: NuGet 미러 주소>'` (영구 설정은 Windows 사용자 환경변수).
- **Visual Studio·Rider로 열 때는 이 환경변수를 읽지 않는다.** 사용자 NuGet 설정(도구 > NuGet 패키지 관리자 > 패키지 원본)에 사내 미러를 직접 등록한다. 저장소에는 넣지 않는다.
- 미러에 취약점 감사 데이터가 없으면 `lint`의 취약점 점검이 실패할 수 있다. 그때만 `$env:SKIP_VULN_CHECK = '1'`로 생략하고 이유를 PR에 적는다.
- `LOCKED_MODE=1`이면 `packages.lock.json`과 다를 때 복원이 실패한다(CI 기본값). 의존성을 바꾸면 lock 파일도 함께 커밋한다.
- 미러에 있어야 할 패키지(전이 의존 포함, 버전은 `Directory.Packages.props`와 `packages.lock.json`): ACadSharp 3.8.67, Avalonia 11.3.23 계열(Avalonia, Desktop, Themes.Fluent, Skia, Win32, Controls.ColorPicker, Remote.Protocol, Themes.Simple, Diagnostics, BuildServices 11.3.2, Angle.Windows.Natives 2.1.25547.20250602, Native·FreeDesktop·X11), SkiaSharp 2.88.9와 NativeAssets, HarfBuzzSharp 8.3.1.1과 NativeAssets, MicroCom.Runtime 0.11.0, Tmds.DBus.Protocol 0.21.3, CommunityToolkit.Mvvm 8.4.2, Microsoft.Extensions.DependencyInjection(+Abstractions) 10.0.16, Serilog 4.4.2, Serilog.Sinks.File 8.0.0, Serilog.Formatting.Compact 3.1.0. 시험용: xunit 2.9.3, xunit.runner.visualstudio 3.1.5, Microsoft.NET.Test.Sdk 18.13.0, Avalonia.Headless.XUnit 11.3.23. **없는 패키지가 있으면 미러 관리자에게 추가를 요청**하고 그 목록을 PR에 적는다.
- 자체 포함 배포(`-r win-x64`)는 런타임 팩(Microsoft.NETCore.App.Runtime.win-x64 등)을 NuGet에서 받으므로 이것도 미러에 필요할 수 있다: 확인 필요(`publish.ps1` 첫 실행 때 복원 오류로 드러남).

## 3. 빌드·테스트·배포 (PowerShell, `PROJECT.md` 5절과 같다)
저장소 루트에서 실행한다. `.sh`(Mac·Linux)와 `.ps1`은 같은 일을 하고 같은 종료 코드(0 성공)를 낸다.
```
.\scripts\setup.ps1          # SDK 확인 + NuGet 복원
.\scripts\lint.ps1           # 서식(dotnet format 검사) + 취약 패키지 점검
.\scripts\build.ps1          # Release 빌드, 경고 0이 기준(경고=오류)
.\scripts\test.ps1           # 단위·통합·Headless UI 시험 (TRX는 artifacts\test-results\)
.\scripts\publish.ps1        # win-x64 자체 포함 폴더 + zip
.\scripts\run.ps1            # 앱 실행(Debug)
.\scripts\bump-version.ps1 patch   # 또는 minor, major, X.Y.Z (VERSION만 바꾼다)
```
- 배포 산출물: `artifacts\IdpDrawingTool-<버전>-win-x64.zip`(안에 `IdpDrawingTool.exe`, `THIRD-PARTY-NOTICES.md` 포함). 풀어서 실행하며 설치·관리자 권한이 필요 없다. 업데이트는 새 zip으로 교체한다.
- Mac에서는 `publish.sh`로 같은 zip을 만들 수 있고 이번 단계에서 생성(232개 파일, 약 46MB)을 확인했다. Windows에서 만든 zip과 파일 목록이 같은지는 확인하지 않았다.
- 버전은 `VERSION` 한 곳. `bump-version`은 `VERSION`만 바꾸고 `Directory.Build.props`가 빌드 때 읽는다. 커밋·태그는 하지 않는다. 올린 뒤 `CHANGELOG.md`에 항목을 추가한다. 태그(`vX.Y.Z`)는 사람이 머지한 뒤 지시할 때만 만든다. 모바일·서버가 없어 `versionCode`·강제 업데이트 기준은 없다.
- Docker 없이 실행: 이 앱은 DB·서버가 없어 Docker가 필요 없다. .NET 10 SDK만 있으면 된다.

## 4. 회사 CI 연결
### 4.1 GitHub Actions (`.github/workflows/ci.yml`, 개인 Mac 쪽 저장소용)
- PR·main push·수동 실행: ubuntu(`.sh`)와 windows(`.ps1`)에서 setup → lint → build → test, TRX를 아티팩트로 저장. windows에서 `publish.ps1 win-x64` 후 zip을 아티팩트로 저장.
- 로직은 모두 `scripts/`에 있고 CI 파일은 순서대로 부르기만 한다. 권한은 `contents: read`, 비밀값 사용 없음.
- **한 번도 실행되지 않았다.** 첫 실행에서 액션 버전, ubuntu에서의 Avalonia Headless 시험 동작, windows의 `.ps1`이 처음 검증된다. 코드 서명 단계는 없다(TODO 주석).
### 4.2 Jenkins (`ci/Jenkinsfile`)
- 같은 스크립트를 같은 순서로 부르는 예시다(setup, lint, build, test, publish). Windows 에이전트는 `powershell './scripts/<name>.ps1'`, Linux 에이전트는 `sh './scripts/<name>.sh'`로 바꾼다.
- 채울 값: 에이전트 라벨 `<사내값: windows-agent-label>`, 에이전트 또는 Jenkins 전역 환경변수 `NUGET_SOURCE_URL`. 저장소에는 쓰지 않는다. 서버 주소·자격 증명은 추정하지 않았다.
- **한 번도 실행되지 않았다.** TRX는 `archiveArtifacts`로 보관만 한다(결과 표시는 플러그인 설치에 따름, 확인 필요).
### 4.3 Bamboo
같은 스크립트를 Task(Script, PowerShell)로 순서대로 등록하면 된다: `.\scripts\setup.ps1` → `lint` → `build` → `test` → `publish`. 환경변수 `NUGET_SOURCE_URL`은 플랜 변수 또는 에이전트 환경에 둔다. 아티팩트 정의 패턴: `artifacts/test-results/**`, `artifacts/*.zip`.
### 4.4 필요한 자격 증명 (이름만)
- 현재 없음. 코드 서명을 도입하면 인증서와 비밀번호를 GitHub Secrets / Jenkins Credentials에만 둔다.

## 5. 사내 환경에서 채울 값 (실제 값은 쓰지 않는다)
| 환경변수 | 용도 | 비고 |
|---|---|---|
| `NUGET_SOURCE_URL` | 사내 NuGet 미러 | 스크립트에만 적용. VS·Rider는 사용자 NuGet 설정에 직접 등록 |
| `LOCKED_MODE` | `1`이면 lock 파일 불일치 시 실패 | CI에서 사용 |
| `SKIP_VULN_CHECK` | `1`이면 취약점 점검 생략 | 미러에 감사 데이터가 없을 때만 |
| `CONFIGURATION` | 빌드 구성 | 기본 Release(run은 Debug) |
| (Jenkins) 에이전트 라벨 | `ci/Jenkinsfile` | `<사내값>` 자리표시자 |

## 6. 사내 환경에서 바꿀 것
- 사내 연동 어댑터: 없다(오프라인 독립 앱, 서버·사내 시스템 연동 없음).
- DB 스키마 매핑: 해당 없음.
- 배포 경로: 사내 배포 경로(공유 폴더, 소프트웨어 배포 시스템 등)는 사람이 정한다: `<사내값>`.

## 7. 이전 후 설정
- Bitbucket: main 보호, PR 기본 설명 등록(위 1절). Jenkins/Bamboo에서 저장소·브랜치 감지 연결은 `<사내값>`.
- `.claude/` 스킬 복사(위 1절)가 필요한 경우만.

## 8. 사람이 확인할 항목 (우선순위 순)
`docs/auto-dev-log.md`의 "사람이 확인할 항목"을 중복 없이 모았다. 이 앱은 auto dev로 진행되어 아래 항목과 가정이 사람 검토 전이다. 검토 후 auto-dev-log의 "사람 검토 일시"를 채우고 문서 `상태`를 `승인됨`으로 바꾼다.
공통 원칙: 회사 도면은 앱 저장소·로그·문서로 옮기지 않는다. 가상 도면으로만 확인하고 결과는 건수·통과 여부만 적는다(`docs/test-plan.md` 10.1절).

### 8.1 가장 먼저: ZWCAD 열림·핸들 유지 (회사 PC, ZWCAD 2024)
| # | 항목 | 절차·근거 | 실패하면 |
|---|---|---|---|
| 1 | 앱이 저장한 DWG(기본 AC1032)가 ZWCAD 2024에서 열림 (M-1, AC-84·78·83) | `docs/spikes/human-check-sp1-sp2.md` **구간 A(5분, 먼저), 구간 B(저장 형식별)**. 문제가 있으면 구간 A에서 멈추고 알린다 | 기본 저장 형식 재결정(AC1027 → AC1024), 설계 일부 재결정 |
| 2 | ZWCAD 개정본에서 핸들 유지 (M-2, AC-56, SP-2) | 같은 문서 **구간 D**(D-1 핸들 일치, D-2 FX-REV 만들기, D-3 앱→ZWCAD→앱). 손대지 않은 객체 핸들 유지 100% | 비교(F-14)를 핸들 기반에서 바꿔야 함 |
| 3 | 편집 반영 파일(치수 이동·복사)이 ZWCAD에서 맞게 보임 | 같은 문서 **구간 C** (SP-6 치수 표시 방식 확정 근거) | 치수·해치 이동·복사 제외 검토 |
| 4 | ZWCAD로 `tests/fixtures/zwcad/` 도면 제작 (M-3) | `tests/fixtures/zwcad/README.md` 표의 6종(FX-BASIC-ZW, FX-NESTED-ZW, FX-KOREAN-ZW, **FX-KOREAN-LEGACY-AC1015·AC1018**, FX-UNSUP-ZW, FX-REV-A·B+정답 목록). 만든 뒤 `tests/fixtures/README.md` 파일 목록에 한 줄씩 추가하고 qa-tester에 알린다 | AC-12·AC-109는 부분 통과로 남음 |
| 5 | 구형(AC1015·AC1018) 한글 도면 왕복과 ZWCAD 열림 (M-10, AC-109) | `docs/test-plan.md` 10.1 M-10 | 한글 손상 시 저장 버전 정책 재검토 |
| 6 | 실제 ZWCAD 파일에서 읽기 전용 오탐·HANDSEED (M-11, AC-110) | M-11. ZWCAD로 `AUDIT` 후 재저장하면 읽기 전용이 풀리는지, 정상 가상 도면이 잘못 읽기 전용이 되지 않는지 | 사유 대화상자 힌트 문구 유지·삭제 결정 |
| 7 | **실제 ZWCAD 파일에서 정상 저장이 `SaveFailed`가 되지 않는지** (재읽기 객체 수 비교 오탐, 리뷰 Q4) | Wipeout·OLE·프록시 등이 든 가상 도면(FX-UNSUP-ZW)을 열어 편집 없이 저장해 본다. 미지원 객체 집계(Wipeout·실제 OLE·프록시)도 같이 확인 | 객체 수 비교에서 읽되 쓰지 못하는 종류 제외 |
| 8 | 회사 도면 열기 성공률 (M-8, 지표 1) | 형식별 시도 수·성공 수·실패 ErrorCode 수·읽기 전용 건수만 기록, 95% 이상이 기준 | |
| 9 | ZWCAD와 화면 눈 비교 (M-6) | FX-BASIC-ZW 등을 ZWCAD와 앱에 같은 범위로 띄워 비교(한글 □·? 없음, ACI 색 원표 일치) | |
| 9a | **새 편집 기능 ZWCAD 확인 (H4-1·2·4·5·6)**: 3점 호·270° 호 모양, 전 종류 회전 모양과 치수 문자 방향, 색·선종류·해치 경계, 연관 해치 회전(연관 끊김), 치수 `*D` 블록 따름 표시 | `docs/spikes/human-check-sp7-sp10.md`, 파일 `spikes/out/human/H4-new-tools/` | 해당 종류를 회전·색선종류 대상에서 제외(치수 제외 문구와 설정 상수 `StyleSupportsDimension` 준비됨) |
| 9b | 원 그리기 ZWCAD 확인 (N-M06): 별도 H4 파일이 없어 기존 편집 반영본(M-1)에 앱에서 원 1개를 추가해 저장한 파일이 ZWCAD 2024에서 열리고 원 위치·레이어가 맞는지 | `docs/test-results-more-edit-tools.md` | 원 그리기 저장 경로 재검토 |
| 9c | **S-12 색·선종류 창 실화면 확인**: 시안(`docs/ui-mockups/S-12-style-dialog.html`)과 모양 대조, 트루컬러·치수 안내·선종류 안내·색·선종류 오류가 모두 보이는 최악 조합에서 [적용] 단추가 잘리지 않는지(코드 리뷰 r2 Q1, 창 최대 높이 580·스크롤 없음), 팔레트 팝업 방향키, 키보드 포커스 순서 | `docs/reviews/feature-more-edit-tools-r2.md` Q1 | 창에 스크롤 추가 또는 안내 접기 |
| 9d | **저장 전 복사본을 다시 복사하는 경우(알려진 한계 P1)**: 해치·스플라인을 복사하고 저장하기 전에 그 복사본을 또 복사하면 두 번째 복사본이 해치 무늬선·시드점, 스플라인 접선을 잃을 수 있다(회전 여부와 무관, 이 브랜치 이전부터 있던 한계). 화면은 정상이고 저장된 DWG만 달라질 수 있어, 해치·스플라인은 복사본을 저장한 뒤에 다시 복사하는 것이 안전하다 | `docs/reviews/feature-more-edit-tools-r2.md` P1 | `ChangeApplier`에서 복사본 생성을 추가·핸들 등록과 교차 실행하도록 수정(후속 작업) |

### 8.2 다음: Windows 실제 창 (Windows PC, zip을 풀어 실행)
| # | 항목 | 비고 |
|---|---|---|
| 10 | Windows exe 스모크 (M-4): .NET 미설치 PC에서 zip 실행, 탐색기 끌어다 놓기(여러 파일은 첫 DWG만), 열기 중 창 이동·취소, ZWCAD가 연 파일 열기(AC-6), 배율 125~200% 레이아웃, 마우스 휠·가운데 버튼 이동, 두 캔버스 동기 체감, CSV를 엑셀에서 열기, 정보 화면 버전, SmartScreen·백신 경고 기록 | |
| 11 | 한글 IME 조합 중 Enter (S-10 등), 고DPI·다중 모니터 창 위치 복원, 최근 파일 메뉴, 한글 글꼴 대체 모양(SP-4) | |
| 12 | 읽기 전용·저장 형식·세션 오염 안내의 실제 표시 (M-9): 제목 `[읽기 전용]`, 알림 띠, 비활성 도구의 툴팁이 실제로 뜨는지, AC1015·AC1018 저장 형식 창 문구 | |
| 13 | 저장 흐름 (Windows): 저장 대화상자, 창 닫기 미저장 확인, 실제 DWG 저장(AC1015·AC1018 원본 버전 선택, `.bak`, 읽기 전용 파일), **저장 중 입력 차단 체감**, 다른 프로그램이 연 파일(`FileLocked`), **`File.Replace` 실패(잠긴 파일) 시나리오** | 코드는 실패 시 원본 보존이나 Windows에서 실제로 확인한 적 없음 |
| 14 | 시안(`docs/ui-mockups/`)과 시각 비교, 스크린샷은 Headless 캡처뿐 | |
| 15 | 창 닫기 중 저장 중이면 표시가 없음(리뷰 N9) 체감 | |

### 8.3 성능 (기준 사양 Windows PC: 4코어·8GB·내장 그래픽)
| # | 항목 | 기준 |
|---|---|---|
| 16 | M-5: AC-19 마우스 반응 p95 100ms, AC-54 비교 30초(`[비교]` 클릭 → 결과 화면), 열기 10초, 메모리 1.5GB. `tests/IdpDrawingTool.PerfTests`(콘솔 앱, `test`에 포함되지 않음)와 성능 기록 | 기준 PC 준비 담당은 사람(T-6). Mac 값(5만 쌍 비교 54ms)은 참고만 |
| 17 | **대량 복사 뒤 저장 시 UI 멈춤**(`ChangeApplier.Apply`·재읽기 객체 수 세기가 UI 스레드에서 O(n), 리뷰 N8) | 위 측정에 포함 |
| 18 | 대형 도면 렌더링 속도, 편집 시 `SceneIndex` 전체 재구성(O(n)) 비용, 비교 매칭 성능(리뷰 Q1), 열기·닫기·비교 반복 시 메모리 누수(리뷰 Q2, 두 도면 VM 해제) | 수동 관찰 |

### 8.4 기타 결정·검토 (사람 판단)
| # | 항목 | 현재 값(가정) |
|---|---|---|
| 19 | 가정 ①~⑧ 검토: AC1015·AC1018 저장은 항상 불가, HANDSEED 점검 오류도 읽기 전용, 저장 후 삭제 객체 Undo 시 새 핸들, 원본 AC1021+는 다른 이름 저장도 형식 창 없음, 읽기 전용 안내는 알림 띠, 기본 저장 형식 AC1032, 한글 글꼴 번들(후보 Noto Sans KR·나눔고딕), 스냅 끝점·중점(토글은 세션 한정) | `docs/auto-dev-log.md` 1행 |
| 20 | 비교에서 색·선종류만 바뀐 객체를 변경으로 볼지 (현재 변경, GeometryOnly면 무시) | 변경 |
| 21 | 편집 규칙 가정: 잠긴 레이어의 객체는 편집 제외, 잠긴 레이어로의 이동은 허용 | |
| 22 | `.bak` 이름이 `a.dwg.bak`(확장자 포함)이어도 되는지, 다른 이름으로 저장한 새 경로는 이후 덮어쓸 때 `.bak`이 없어도 되는지 (AC-80, 리뷰 N1) | 허용으로 구현 |
| 23 | 작업 집합 3GB 감시를 구현할지, 요구를 조정할지 (현재 미구현, 시험 시임 필요) | |
| 24 | `DISP`·`TOOLS`가 설계와 달리 Desktop에 있는 구조를 승인할지 | 구현 현실에 맞춰 문서 수정 |
| 25 | 코드 서명 여부(사내 인증서 서명 / 사내 배포 경로) | 미정, 서명 없이 빌드 |
| 26 | 앱 표시 이름("도면 도구" 임시) | 임시 |
| 27 | 번들 한글 글꼴 결정(SP-4 비교 후), 비교 메모리 추정 상수 25(SP-3 전 임시값) | 미정 |
| 28 | 미구현·보류 14행 중 이번 PR에서 할 것 선택(저장 진행 대화상자 등, `docs/architecture.md` 16절) | 보류 |
| 29 | 리뷰 N5(저장 어댑터 주석에 UI 문맥 전제 명시)·N6(시험 이름)·N7(`OnSaved` 예외 위치)·`DrawingOpener.LogException`이 치환된 메시지를 로그에 남김 정정 | `src` 수정 필요, 이번 단계에서 미수정 |
| 30 | coverlet 커버리지 측정 패키지 추가 여부 | 미결 |
| 31 | CI Windows 러너에서 `test.ps1` 실행(`WindowsOnly` 시험 포함), Mac 시험과 결과가 같은지 | 4.1절 |
| 32 | 시험 Trait와 requirements AC 번호 표본 대조(리뷰 Q3), architecture 변경(ErrorCode 6개 등)은 반영됨(`docs/architecture.md` 17절) | |

### 8.5 화면 언어(F-40, 0.3.0) 사람 확인 — 이 절이 원본이다
이 기능은 auto dev로 진행되어 아래가 전부 사람 확인 전이다. status·test-plan·PR 본문·`docs/test-results-i18n-language.md`에는 요약과 이 절 링크만 둔다. 시험 ID L-M은 `docs/test-plan.md` 1.8.4절. **Windows 확인 5항목(33~37번)의 절차서·합격 기준·결과 기입란은 `docs/spikes/human-check-i18n.md`.**

#### 8.5.1 Windows PC에서 확인 (L-M01~L-M05)
| # | 항목 | 시험 ID | 기준 | 실패하면 |
|---|---|---|---|---|
| 33 | 언어 전환 시간: S-4 선 2만 개, S-6 차이 1,000건에서 p95 | L-M01 (AC-178) | 1초 이하. Mac 실측 20~106ms는 참고 | 갱신 범위 축소(큰 도면에서는 `DrawingViewModel`·레이어 항목 통지 범위 재검토, 리뷰 N3) |
| 34 | 한↔영 10왕복 뒤 메모리 증가 | L-M02 (AC-178) | 1MB 이하(Mac은 GC 잡음 ±2~4MB라 판정 못 함) | 통지 대상 해제(`LanguageNotifier`) 점검 |
| 35 | 실제 글꼴(Segoe UI·맑은 고딕)에서 사전의 비ASCII 기호 24종 글리프, 한↔영 줄 높이 점프 | L-M03 (AC-191) | 두부 글자·□·? 0, 줄 높이 점프 없음 | 기호를 벡터 아이콘으로 교체(6종은 이미 교체) 또는 글꼴 목록 조정 |
| 36 | 배율 100·150·200%와 최소 창 1024×680에서 두 언어의 모든 화면 잘림·겹침·스크롤 | L-M04 (AC-177·192) | `artifacts/i18n-screenshots/`(자동 시험이 만든 한·영 12화면 스크린샷)와 대조해 새 잘림 없음. **영어 대화상자 S-7·S-9·S-10·S-12는 자동 시험이 없으므로 여기서 직접 열어 본다**(아래 40번) | 해당 화면 길이 예산·고정 폭 보정 |
| 37 | 열린 메뉴·툴팁의 전환 깜빡임, 전환 직후 내레이터의 이름 재낭독 | L-M05 (AC-178·180·190) | 깜빡임이 거슬리지 않음 | 열린 팝업 닫고 전환 |

#### 8.5.2 그 밖의 사람 확인 (L-M06~L-M08, 번역·환경)
| # | 항목 | 시험 ID | 비고 |
|---|---|---|---|
| 38 | **영어 번역 품질**: 용어표(`docs/ui-guide.md` 11.7)와 일치, 어색한 문구. 영어 사용자 시나리오 1회(열기 → 편집 → 비교 → CSV) | L-M06 (AC-183·187) | 영어 가능한 사람. 번역은 AI가 썼다 |
| 38a | **번역이 불확실하다고 표시된 14키**(`src/IdpDrawingTool.Desktop/Resources/Strings.en.axaml` 맨 위 주석): `s9.note`, `save.version.defaultNote`, `prompt.rotateAngle`, `prompt.circleRadius`, `btn.closeAndReopen`(Reopen), `btn.discardContinue`(Discard), `btn.compareWithoutSave`(Don't Save), `btn.saveThenCompare`(Save+Compare), `status.decimals`, `s6.positionNone`, `diff.prop.LayerOn`(Visibility), `label.font.default`, `dlg.style.current.more`, `prop.ratio` | L-M06 | 먼저 이 14개만 보면 된다 |
| 39 | OS 표시 언어가 한국어/영어인 Windows에서 첫 실행 언어(설정 파일 삭제 후) | L-M07 (AC-182) | PC 2대 또는 표시 언어 변경. 규칙: `ko`·`ko-KR` → 한국어, 그 밖 → English |
| 39a | 영어로 내보낸 CSV를 엑셀에서 열기: 한글 레이어 이름·머리글이 깨지지 않음(UTF-8 BOM) | L-M08 (AC-194) | |

#### 8.5.3 자동 시험이 덮지 못해 사람으로 넘긴 것 (QA "통과(공백)" 5건, `docs/test-results-i18n-language.md` 4절)
| # | 항목 | 관련 AC | 상태 |
|---|---|---|---|
| 40 | **영어 대화상자 S-7(저장 버전)·S-9·S-10·S-12(색·선종류) 화면**: 1024×680에서 잘림·겹침 없는지, 이동·복사·회전·원·호 값 입력, 글꼴 대체 현황, 비교 설정 대화상자를 영어로 띄워 문구 확인 | AC-179·192 | 자동 시험 없음(키 존재만 확인). 리뷰 r1 R4: 위험 중간 |
| 41 | 모달 대화상자가 열려 있을 때 주 창 입력이 실제로 막히는지, 모달 중 전환 | AC-185 | 소유 관계만 시험함(플랫폼 계약). 위험 낮음 |
| 42 | 기존 메뉴 액세스 키(`Alt+F` 등) 동작 불변 | AC-189 | 자동 시험 없음. Space/Enter로 언어 변경은 리뷰 r1 처리 때 시험이 추가되었다(`docs/auto-dev-log.md` 18:19 행, 929개에 포함) |
| 43 | 저장 불가 상태·배치(종이 공간) 탭에서 언어 전환과 사유 문구 | AC-197 | 저장 불가 상태 제목은 리뷰 뒤 시험 추가. 배치 탭은 자동 시험 없음 |

#### 8.5.4 결정·호환·알려진 한계
| # | 항목 | 내용 |
|---|---|---|
| 44 | **큰 도면에서 전환 지연** (리뷰 N3) | `ViewModelBase`가 `DrawingViewModel`·`LayerItemViewModel`·`FilterChoice`까지 넓어져 한 번의 통지로 레이어 수천 개가 다시 읽힌다. 33번 측정에 큰 도면(레이어 수천 개)을 포함해 확인 |
| 45 | **CSV 기본 파일 이름 형식 변경** (코드로 확인) | 이전 `<A>-<B>-diff.csv`에서 `<접두어>_<A>_<B>_<yyyyMMdd-HHmm>.csv`로 바뀌었다. 접두어는 한국어 `비교`, 영어 `compare`이고 A·B 부분은 파일 이름 그대로다. 이 파일 이름을 읽어 자동 처리하는 사내 스크립트·규칙이 있으면 영향받는다(이 저장소에는 없음). 사용자는 저장 대화상자에서 이름을 바꿀 수 있다 |
| 46 | **CSV 머리글·비교 종류 이름이 선택 언어를 따름** (기본 방침 `[가정]`) | 언어가 다른 CSV를 자동 처리해야 하면 영어 고정 선택지가 필요하다(`docs/architecture.md` 5.10.3). 한국어 CSV는 기존과 바이트 동일(시험 확인) |
| 47 | **`settings.json` 호환(`AppSettings.DefaultFontName`)** | 기본값이 `"bundled"`로 바뀌었다. 옛 값이 저장된 `settings.json`은 `IsBundledFont`·검증기·`FontResolver.Concrete`가 인정한다(리뷰 r1 확인). 새 키 `Language`는 `ko`·`en`만 인정하고 다른 값은 오류 없이 무시해 OS 언어 규칙을 따른다. 설정 쓰기가 실패하면 선택은 유지되고 알림 띠만 뜬다 |
| 48 | **R3 중복 키 12쌍 보류** | `entity.kind.*`와 `label.entityKind.*`가 같은 값으로 중복(`Strings.axaml`, 영어 사전도 동일). `entity.kind.*`는 `LocalizedDiffTextFormatter`에서만 쓴다. 한쪽만 번역이 바뀔 위험이 있어 나중에 `label.entityKind.*`로 통일하고 키 집합 시험을 줄일 것(번역 변경 금지 규칙 때문에 이번 범위 밖) |
| 49 | **"다음에 열 때부터 새 언어"인 일회성 목록** | 오류·확인·값 입력·진행 같은 일회성 모달은 이미 열린 것은 그대로 두고 다음에 열 때 새 언어다. 설정(S-8)이 열린 채 바뀌는 것은 설정 창뿐이다. 이미 표시 중인 알림 띠·상태 안내는 새 언어로 다시 그려진다(AC-180, 리뷰 R1로 스타일 적용 상태 안내까지 수정). 열린 일회성 모달 전체 목록은 `docs/ui-guide.md` 4.0.2절 "모달 중" 항목과 코드 확인이 필요하며 이 문서에서 전수 확인하지 못함 |
| 50 | 영어 번역은 AI가 작성, 사용자 매뉴얼 영어판은 이번 범위 제외, 영어 앱 이름 임시 `Drawing Tool` | 38번과 같이 검토 |
| 51 | S-6 도구 모음의 영어 단축 별칭(`Previous`/`Next`/`Close` 등)을 쓰는 것이 AC-173과 충돌하는지 | 스파이크 SP-12의 열린 질문(`docs/spikes/results-sp11-sp12.md`). 최종 채택 내용은 `docs/ui-guide.md` 11.7절을 따르며, 실제 Windows 화면에서 확인한 적은 없다 |

### 8.6 문자 추가·수정(F-31)·끌어서 이동(F-41), 0.4.0 사람 확인 — 이 절이 원본이다
이 절은 0.4.0의 두 기능(문자 추가·수정, 끌어서 이동)을 함께 다룬다. auto dev로 진행되어 아래가 전부 사람 확인 전이다. 근거는 `docs/auto-dev-log.md`(문자 추가·끌어서 이동 행), 설계 `docs/architecture.md` 5.11·5.12, 스파이크 `docs/spikes/results-sp13.md`. 확인은 가상 도면으로만 한다(위 공통 원칙). 번호는 8.5에 이어 50번부터(50~60 문자, 61~65 끌어서 이동).

| # | 항목 | 절차·근거 | 실패하면 |
|---|---|---|---|
| 50 | **H5-1** 앱이 추가한 TEXT(수평·90°·45°)의 ZWCAD 2024 표시: 위치·높이·각도·색·레이어 (AC-222) | 앱에서 세 방향 문자를 넣고 저장한 DWG를 ZWCAD 2024에서 연다 | 삽입점·회전 저장 방식 재검토(architecture 5.11.2·5.11.4) |
| 51 | **H5-2** SHX 한글 스타일(`simplex.shx` + BigFont `hanguldb.shx`)로 넣은 한글이 ZWCAD에서 보이는지 | 한글 문자를 SHX 스타일로 넣어 ZWCAD에서 연다. SHX가 한글을 담는지는 파일로 알 수 없다 | 한글 안내 문구 강화, TrueType 스타일 권장 |
| 52 | **H5-3** `%%d`·`%%c`·`%%p`가 ZWCAD 화면에서 °·Ø·±로 바뀌는지 | 파일에는 입력 그대로 저장된다(`results-sp13.md` 발견 1). 바뀌어 보이면 AC-203 문구 재확인 | AC-203 문구·도움말 수정, 해석 규칙 결정 |
| 53 | Windows 실제 창: 문자 추가·수정 입력 창(S-13) 모양, 한글 입력기로 내용 입력, 편집 도구 막대 15단추의 최소 창(1024×680) 스크롤 | 자동 시험은 Headless. 절차는 `docs/ui-guide.md` S-13·S-4 | 창 크기·배치 수정 |
| 54 | 영어 번역(문자 추가 관련 키 24쌍) 품질 | `src/IdpDrawingTool.Desktop/Resources/Strings.en.axaml`의 문자 추가 항목 | 번역 수정 |
| 55 | AC-227 성능 측정(기준 PC 4코어·8GB): 문자 추가 명령 처리 시간 | 8.3절(16번)과 같은 방법. 미측정 | 성능 기준 재검토 |
| 56 | Q-32 가정 확인: 높이 기본 2.5·상한 1e6, 256자, 단축키 T, 정렬 왼쪽 아래 고정, 입력 중 실행 취소·삭제 비활성, 글꼴은 도면 문자 스타일 중 선택 | `docs/auto-dev-log.md`, `docs/requirements.md` Q-32 | 값만 바꾸면 됨(코드 상수) |
| 57 | 시험 공백: 현재 스타일 읽기 실패 경우(FX-BAD) 미수행, 리뷰 참고 N1·N2 | `docs/reviews/feature-add-text-r1.md` | 시험 추가 |
| 58 | **수정 모드 화면**: 선택한 TEXT를 F2 또는 더블클릭으로 열었을 때 S-13이 현재 값(내용·높이·글꼴·색·각도)을 채운 채 열리는지, 확정 뒤 실행 취소 한 단계로 되돌아가는지, MTEXT는 내용만 바뀌는지. 스크린샷 미확인 | 자동 시험은 Headless 기준. 절차는 `docs/ui-guide.md` S-13 | 수정 모드 화면·문구 재작업 |
| 59 | **F2 선택 없음 동작**: 선택한 문자가 없을 때 F2가 추가 모드(T와 같음)로 열리는지(AC-233 가정) | `docs/reviews/feature-add-text-r2.md` R1 | 동작 규칙 수정 |
| 60 | **위치 변경 요구 여부**: 수정 창에서 위치를 바꾸도록 요구할지(현재는 위치·레이어를 창에서 바꾸지 않음) | 사람 결정 | 요구 변경 시 pm 재호출, 문서 재승인 |
| 61 | **끌어서 이동 화면**: 선택 객체를 끌 때 점선 미리보기, 명령 안내줄의 ΔX·ΔY, 선택 1000개 초과 외곽선 상자, 커서 모양(SizeAll)이 Windows에서 보이는지 (AC-245·AC-255·AC-254). 스크린샷 없음 | 자동 시험은 Headless라 화면 모양·커서를 보지 않음. 사용법은 `docs/user-guide.md` 5절 "끌어서 이동" | 미리보기·커서·안내 문구 수정 |
| 62 | **Q-33 끌어서 이동 방식**: 선택되지 않은 객체를 바로 끌어 옮기는 방식을 원하는지(현재는 선택된 객체 위에서만 시작, 그 밖은 기존 창·교차 선택) | 사람 결정. 근거 `docs/requirements.md` F-41·Q-33 | 요구 변경 시 pm 재호출, 문서 재승인 |
| 63 | **Windows 마우스·고배율 화면**: 4픽셀 시작 기준(AC-243·AC-244)과 끌기 중 Esc·마우스 캡처 상실 취소(AC-248)가 실제 마우스·배율에서 자연스러운지 | Windows 실제 창에서 선택 후 끌기 | 시작 기준·취소 동작 조정 |
| 64 | **끌어서 이동 성능**: 10,000개 객체 이동 1초, 미리보기 100ms(AC-255 등). 미측정 | 8.3절(16번)과 같은 방법, 기준 PC 4코어·8GB | 성능 기준 재검토 |
| 65 | **대형 도면 끌기 지연**: 큰 도면에서 끌기 중 마우스 이동 지연 실측 | 기준 PC에서 가상 대형 도면으로 측정 | 미리보기 간소화(외곽선 상자 기준 조정) 검토 |

### 8.7 손 도구(F-42), 0.5.0 사람 확인 — 이 절이 원본이다
이 절은 0.5.0의 손 도구 하나만 다룬다. auto dev로 진행되어 아래가 전부 사람 확인 전이다. 근거는 `docs/auto-dev-log.md`(손 도구 행), 설계 `docs/architecture.md` 5.13, 요구 `docs/requirements.md` F-42·Q-34, 시험 추적 `docs/test-plan.md` 1.10절, 코드 리뷰 `docs/reviews/feature-hand-pan-r1.md`. 확인은 가상 도면으로만 한다(공통 원칙). 번호는 8.6에 이어 66번부터.

| # | 항목 | 절차·근거 | 실패하면 |
|---|---|---|---|
| 66 | **Q-34 S-6(비교 화면) 단추 필요 여부**: 현재 비교 화면에는 손 단추 없이 보기 메뉴와 H만 있다 | 사람 결정. 근거 `docs/requirements.md` Q-34, AC-257·AC-259 | 단추 추가 요구 시 pm 재호출, ui-guide·문서 재승인 |
| 67 | **Q-34 읽기 전용·저장 중에서 손 도구가 켜지고 끌리는지**(AC-259) | 가상 읽기 전용 도면(AC-110~114 조건)으로 확인 | 활성 규칙 수정 |
| 68 | **Q-34 끌기 중 Esc**: 지금까지 이동한 위치를 남기고 손 도구를 끄는지(AC-266) | 가상 도면에서 끌다가 Esc 후 화면 위치 확인 | 취소 규칙을 "원위치 복귀"로 바꾸면 요구 변경 |
| 69 | **Q-34 재시작·도면 교체 시 꺼짐**: 켜짐 상태를 저장하지 않는다(`[가정]`) | 켠 채 앱 종료 후 다시 열어 단추·메뉴 상태 확인 | 저장 요구 시 설정 항목 추가(architecture 5.8) |
| 70 | **커서 모양**: 켜짐 Hand, 끄는 중 SizeAll(AC-262). 열린·쥔 손 비트맵은 쓰지 않았다(`[가정]`) | Windows에서 켠 상태로 커서 확인. 문구·모양이 AC-262와 다르면 알린다 | 커서 리소스 추가(비트맵 제작) 검토 |
| 71 | **Windows 실제 마우스·최소 창**: 끌기 시작 판정, 편집 막대 16단추의 최소 창(1024×680) 스크롤, 화면 스크린샷(미확인) | Windows 실제 창에서 `docs/ui-guide.md` S-4 절차 확인. 자동 시험은 Headless | 막대 높이·배치 수정 |

- 자동 시험이 덮지 못한 항목은 `docs/test-plan.md` 1.10절 표를 따른다. 미시험 AC 268·279·280, 미측정 AC 277(성능: 5만 객체 끌기 100ms)은 사람 판단으로 시험 추가 여부를 정한다.
- 손 도구의 자동 시험은 Mac(bash)에서만 실행했다. Windows에서는 3절의 `.\scripts\test.ps1`로 같은 시험을 다시 돌린다.

### 8.8 심볼(F-43·F-44), 0.6.0 사람 확인 — 이 절이 원본이다
이 절은 0.6.0의 심볼 두 기능(내장 심볼 삽입·수정 F-43, 사용자 심볼 만들기·내 라이브러리 F-44)을 다룬다. auto dev로 진행되어 아래가 전부 사람 확인 전이다. 근거는 `docs/auto-dev-log.md`(심볼 행 4개와 마무리 행), 설계 `docs/architecture.md` 5.14, 요구 `docs/requirements.md` F-43·F-44·Q-35(가정 (1)~(22)는 658~659행), 시험 추적 `docs/test-plan.md` 1.11절, 코드 리뷰 `docs/reviews/feature-symbols-r1.md`·`-r2.md`. 확인은 가상 도면으로만 한다(공통 원칙). 번호는 8.7에 이어 72번부터.

| # | 항목 | 절차·근거 | 실패하면 |
|---|---|---|---|
| 72 | **H14-1 ZWCAD 2024에서 블록 정의·INSERT·BYBLOCK 색**: 이 앱이 저장한 심볼(정의 `IDP_SYM_`·`IDP_USR_`, 선·원·호 BYBLOCK)이 ZWCAD에서 정의·배치·색이 맞게 보이는지 | 가상 도면에 심볼을 넣고 저장한 DWG를 ZWCAD 2024로 열어 확인(8.1절 절차 준용). 근거 SP-14(`docs/spikes/results-sp14.md`)·auto-dev-log 심볼 행 | 블록 정의 쓰기 방식 수정(architecture 5.14). 실행 전 8.1의 1·2번 선행 |
| 73 | **H14-2 한글·공백 블록 이름**: 사용자 심볼 이름에 한글·공백이 들어간 블록(`IDP_USR_<이름>`)이 ZWCAD에서 열리고 INSERT가 맞게 보이는지 | 가상 이름(예: `심볼 시험 1`)으로 만들어 저장한 뒤 ZWCAD에서 열기 | 이름 규칙(Q-35 (15)) 변경 또는 블록 이름 인코딩 수정 |
| 74 | **창 스크린샷 미작성**: 심볼 삽입 창 S-14, 새로 그려서 만들기 창, 심볼 만들기 창, 관리(이름 바꾸기·삭제) 화면 | Windows 실제 창에서 화면 확인 후 `docs/screenshots/` 추가. 자동 시험은 Headless | ui-guide S-14 절 수정 |
| 75 | **기준점 입력 방식**: 새로 그려서 만들기의 기준점은 x,y 좌표 입력만 된다(화면 클릭·스냅 지정 미구현, `[가정]`). 요구 Q-35 (16)은 기본 경계 상자 중심 | 실제 사용에서 클릭 지정이 필요한지 판단 | 클릭·스냅 지정 추가(별도 작업) |
| 76 | **내 심볼 원본 색 미보존**: 사용자 심볼의 선·원·호는 BYBLOCK으로 통일되어 만든 원본의 색·선종류는 남지 않는다(architecture 5.14, 가정 (2)) | 색을 보존해야 하는지 판단 | 보존 요구 시 요구 추가(pm 재호출) |
| 77 | **속성 있는 INSERT·앱이 만들지 않은 INSERT**: 블록 이름은 읽기 전용이고 속성이 있는 INSERT는 레이어만 수정(AC-302, 가정 (1)) | ZWCAD에서 만든 INSERT를 앱에서 열어 배율·각도·레이어 수정 시도 | 수정 범위 확대 여부 판단 |
| 78 | **라이브러리 파일**: 위치 `%APPDATA%\IdpDrawingTool\symbols.json`(Windows), 동시 실행(`.lock`, 3초 대기 후 실패 안내), 손상 시 `symbols.json.corrupt-<시각>` 백업 후 내장 심볼만 사용(가정 (21)). 다른 앱이 바꾼 파일은 S-14를 다시 열 때 반영 | 두 인스턴스 동시 실행·손상 파일을 가상으로 만들어 안내와 백업 확인 | 형식·잠금 방식 재설계(architecture 5.14.4) |
| 79 | **Windows 시험 건너뜀 여부**: 읽기 전용 폴더 시험의 조용한 return은 리뷰 r1 반영(R4)에서 없앴다. 지금은 라이브러리 파일 자리에 같은 이름 폴더를 두거나 `.lock`을 `FileShare.None`으로 점유해 쓰기 실패를 만들므로 Windows·root에서도 돈다(점유 시험은 약 3초). Windows에서 `.\scripts\test.ps1`은 아직 실행하지 않았다 | 3절의 `.\scripts\test.ps1` 실행 후 결과 확인 | Windows에서만 실패하면 시험의 파일 점유 방식을 점검 |
| 80 | **모양 검증 `AreShapesValid` 직접 시험 없음**: 이 함수를 직접 부르는 시험이 없고, 저장·불러오기 시험이 간접 근거다 | 정상·비정상 모양 입력을 가상으로 넣어 거절·통과 확인 | 직접 시험 추가 |
| 81 | **리뷰 r2 참고: 허용오차 1e-9**: 블록 정의 내용 비교(`SameContent`)의 허용오차가 DWG 저장·읽기 정밀도 안에서 유지되는지, `CadColor` 값 동등 비교가 맞는지 코드로 확인하지 못했다 | DWG 왕복 저장 후 정의 비교가 재사용·교체를 잘못 판단하지 않는지 확인 | 허용오차 조정 또는 비교 방식 수정 |
| 82 | **리뷰 r1 확인 필요 Q1~Q3**: Q1(모델 블록의 임시 핸들 잔존)과 Q2(저장 실패 뒤 재시도)는 r1 반영에서 시험으로 확인·해결했다(저장→실행 취소→같은 이름 삽입→재열기, 실패 후 재시도). **Q3(화면 언어 전환 중 열린 심볼 창·작업 창 상태)는 확인하지 못했다** | 심볼 창·새로 그려서 만들기 창을 연 채 화면 언어를 바꿔 문구와 상태가 유지되는지 확인 | 문제가 있으면 수정 요청 |
| 83 | **Q-35 가정 (1)~(22)**: 요구 문서 Q-35의 가정 전체(배치 옵션, 지원 객체, 이름 규칙, 기준점, 원본 교체 기본 꺼짐, 실행 취소 대상 제외, 실패 시 내장만 사용 등). 원문은 `docs/requirements.md` 658~659행 | 가정마다 사람이 "맞다/바꾼다"를 표시 | 바뀐 가정은 pm 재호출 후 재승인(auto dev 로그에 기록) |
| 84 | **Windows·ZWCAD 실행 전제**: 8.1절 1·2번(ZWCAD 열림·핸들 유지) 결과가 나오기 전에는 심볼 DWG 결과도 확정하지 않는다 | 8.1절 선행 확인 후 72~73번 진행 | 8.1 결과에 따라 설계 재결정 |

- 자동 시험이 덮지 못한 항목은 `docs/test-plan.md` 1.11절 표를 따른다. 심볼 시험은 Mac(bash)에서만 실행했다(Core 553, Dwg 161, Desktop 597, 1311개 통과). Windows에서는 3절의 `.\scripts\test.ps1`로 같은 시험을 다시 돌린다.
- **Windows에서 옮길 때 CI 설정**: Jenkins·Bamboo는 `ci/Jenkinsfile`(Windows 에이전트는 `.ps1`, Linux 에이전트는 `.sh`)을 쓴다. Bamboo를 쓰면 같은 스크립트를 단계(Task)로 부르면 된다. 제품 프로젝트의 패키지 의존성(`.csproj`·`Directory.Packages.props`·`packages.lock.json`)은 바뀌지 않았다(스파이크 `spikes/SP-14-symbols/`의 csproj만 추가). 사내 미러에 새로 필요한 패키지는 없다.

### 8.9 앱 자체 파일 열기·저장 창(F-45, S-15), 0.6.1 사람 확인 — 이 절이 원본이다
이 절은 0.6.1의 앱 자체 파일 창을 다룬다. Windows 기본 선택창이 개인 PC에서 먹통이 되던 문제를 **원인 규명 없이 우회**한 것이므로, 아래 항목은 전부 사람 확인 전이다. 근거는 `docs/auto-dev-log.md` 2026-12-23 행, 요구 `docs/requirements.md` F-45·Q-36(가정), 시험 추적 `docs/test-plan.md` 1.12절, 코드 리뷰 `docs/reviews/feature-in-app-file-dialog-r1.md`·`-r2.md`. 확인은 가상 폴더·가상 파일로만 한다(공통 원칙). 번호는 8.8에 이어 85번부터.

| # | 항목 | 절차·근거 | 실패하면 |
|---|---|---|---|
| 85 | **AC-338 개인 Windows PC 무응답·종료 0건**: 열기·저장 각 10회 연속 조작(클릭·더블클릭·스크롤·창 이동·크기 조절)에서 마우스 무응답과 앱 종료가 0건인지. 열린 채 5분 이상 두어도 종료되지 않는지 | 가상 폴더 여러 개를 오가며 열기 10회, 저장 10회를 연속으로 한다. 같은 조작을 도면 화면에서도 한다(선택·휠·끌기) | 원인 재조사. 우회가 안 먹으면 F-45 재검토(pm 재호출) |
| 86 | **응답 없는 UNC 경로**: `\\서버\공유\폴더`처럼 응답이 없는 경로를 경로 입력칸에 넣고 Enter를 누르면 창이 멈추지 않고 진행 표시가 보이며, 10초 뒤 "경로에 접근할 수 없습니다" 안내가 나오는지(AC-329) | 실제 사내 서버가 아니라 응답이 없는 가상 경로(존재하지 않는 서버 이름)로 확인. 사내 서버 주소는 쓰지 않는다 | 시간 제한 값·표시 문구 조정 |
| 87 | **빈 이동식 드라이브 진입**: 미디어가 없는 이동식 드라이브(SD 카드 리더기 등)를 드라이브 목록에서 고르면 창이 꺼지지 않고 "이 폴더를 열 수 없습니다" 안내가 나오며 이전 폴더가 유지되는지(AC-335) | 빈 리더기 또는 빈 드라이브 문자로 확인 | 드라이브 읽기 시한·안내 조정 |
| 88 | **숨김 폴더 필터**: 탐색기에서 숨김 속성을 준 폴더가 창 목록에 나오지 않는지(AC-326). 숨김 폴더는 경로 입력으로만 들어갈 수 있다(`[가정]`) | 가상 숨김 폴더를 만들어 목록 확인 후 경로 입력으로 진입 | 숨김 폴더 표시 여부 결정(요구 변경 시 pm 재호출) |
| 89 | **UNC 정규화 시험(AC-341)**: `..`·긴 경로·UNC 입력의 정규화 시험은 Windows에서만 실행되며, Mac에서는 건너뛴다 | Windows에서 `.\scripts\test.ps1`을 실행해 `AC341` 시험 결과 확인 | Windows에서만 실패하면 정규화 방식 점검 |
| 90 | **S-15 스크린샷 없음**: 열기·저장·비교 설정 위에 뜬 창의 화면을 작성하지 않았다 | Windows 실제 창에서 화면을 확인하고 `docs/screenshots/`에 추가. 화면 규칙은 `docs/ui-guide.md` S-15 | ui-guide S-15 절 수정 |
| 91 | **AC-337 Tab 순서·접근성 시험 없음**: 경로 입력칸 → 상위 폴더 → 드라이브 목록 → 파일 목록 → 파일 이름 칸(저장) → 열기/저장 → 취소 순서, 시작 포커스, AutomationId를 자동 시험하지 않았다 | 키보드만으로 열기·저장·취소를 해 보고 Tab 순서가 맞는지 확인(Narrator 확인은 사람 판단) | 포커스 순서 수정(ui-guide S-15) |
| 92 | **원인 미규명 우회**: 기본 선택창의 먹통 원인은 찾지 못했다. 이 우회는 기본 선택창을 쓰지 않는 방식이다. 새 창에서도 마우스가 먹지 않으면 기본 선택창 문제가 아니라 **앱 쪽 포커스·입력 처리**(모달 창 소유, 창 포커스 루프, 입력 처리 스레드)를 의심한다 | 85번에서 먹통이 다시 보이면 같은 조작을 도면 화면 자체(선택·휠)에서도 해서 앱 전체 문제인지 구분 | 앱 쪽 포커스·입력 처리 조사(별도 작업, 원인 재규명) |
| 93 | **리뷰 r2 권장 1 — 방치된 작업 스레드**: 응답 없는 경로 작업이 OS 시한(30~90초)까지 스레드 풀 스레드를 점유한다. 무응답 UNC에서 Enter를 반복하면 쌓일 수 있다(단일 사용자 앱이라 실영향은 작음) | 85번 조작 중 무응답 경로에서 Enter를 여러 번 눌러 응답 확인 | 취소·재사용 방식 개선 |
| 94 | **리뷰 r2 권장 2 — 예외가 시간 초과로 표시**: 작업이 예외로 실패해도 드물게 "시간 초과"로 보고될 수 있다(가능성 낮음) | 가상 경로에서 여러 실패 유형 확인 | 실패 분류 개선 |
| 95 | **리뷰 r2 권장 3 — 저장 모드 최악 20초**: 저장 모드에서 확인이 Invalid일 때 10초 확인이 두 번 순차로 돌아 최악 20초가 걸릴 수 있다 | 무응답 경로를 저장 위치로 넣고 확인 시간 측정 | 확인 단계 병렬화 또는 시한 단축 |
| 96 | **리뷰 r2 권장 4 — 초기화 중 이동 실패 시 빈 상태**: 초기화 도중 사용자가 이동했는데 그 이동이 실패하면 현재 폴더와 드라이브 목록이 없는 상태가 될 수 있다(오류 문구는 보인다) | 마지막 폴더를 응답 없는 UNC로 설정한 뒤 시작 직후 다른 폴더를 골라 빈 상태 여부 확인 | 실패 뒤 드라이브 목록 복귀 방식 수정 |

- 자동 시험이 덮지 못한 항목은 `docs/test-plan.md` 1.12절 표를 따른다. 자동 시험은 Mac(bash)에서 실행했고 리뷰 r2 시점 1362개가 통과했다(Core 586, Dwg 161, Desktop 615). Windows에서는 3절의 `.\scripts\test.ps1`로 같은 시험을 다시 돌린다.
- **Windows에서 옮길 때**: 이 기능은 `Environment.SpecialFolder`로 설정 폴더를 얻고 하드코딩 경로가 없다. 새 패키지 의존성은 없다. 사내 미러에 새로 필요한 패키지는 없다.

### 8.10 POINT·SOLID 지원(F-46), 0.6.2 사람 확인 — 이 절이 원본이다
이 절은 0.6.2의 점(POINT)·솔리드(SOLID) 지원을 다룬다. 지원 종류가 12종에서 14종이 되었고, 실제 도면에서 두 종류가 보이지 않던 문제를 해결했다. 아래 항목은 전부 사람 확인 전이다. 근거는 `docs/auto-dev-log.md` 2026-12-23(POINT·SOLID) 행, 요구 `docs/requirements.md` F-46·AC-342~366·AC-347a·AC-354a·Q-37, 설계 `docs/architecture.md` 5.16, 코드 리뷰 `docs/reviews/feature-point-solid-r1.md`(차단 0, 권장 4건 반영). 확인은 가상 도면·가상 파일로만 한다(공통 원칙). 번호는 8.9에 이어 97번부터.

| # | 항목 | 절차·근거 | 실패하면 |
|---|---|---|---|
| 97 | **AC-355 ZWCAD 2024 열림**: 점·솔리드를 추가·이동·회전한 뒤 저장한 도면을 ZWCAD 2024에서 열었을 때 같은 위치·모양·레이어·색으로 열리고 오류가 없는지. 점은 ZWCAD의 점 스타일(PDMODE)에 따라 보이며 앱 표식과 크기가 다를 수 있다 | 가상 도면(점 몇 개, 솔리드 몇 개)을 앱에서 편집 후 저장해 ZWCAD에서 연다. 결과를 가상 파일 이름과 함께 기록 | 저장 경로(점·솔리드 쓰기) 점검, 필요하면 F-46 재검토(pm 재호출) |
| 98 | **AC-345 실제 DWG TRACE 표시**: DWG 안의 TRACE가 SOLID와 같이 보이는지. 자동 시험은 DXF TRACE만 확인했다(ACadSharp이 `Solid`로 읽음). DWG TRACE는 이 앱으로 만들 수 없어 실제 파일이 필요하다 | 가상으로 ZWCAD에서 TRACE를 그려 DWG로 저장한 뒤 앱에서 연다. 보이면 지원, 집계되면 미지원으로 남는다(도면 열기는 성공해야 한다) | 미지원으로 두고 CHANGELOG 한계 항목 유지 |
| 99 | **AC-357 기준 PC 성능**: 점 5만 개·솔리드 2만 개의 가상 도면에서 열기 10초 이내, 확대·축소·이동 후 갱신 100ms 이내, 메모리 1.5GB 이하. 화면 밖 객체는 그리지 않아야 한다. 메모리 수치는 직접 측정이 필요하다(리뷰 N2) | 기준 사양(4코어·8GB·내장 그래픽) Windows PC에서 PerfTests와 8.1 절차로 측정. 수치는 Mac에서 나온 값으로 대신하지 않는다 | 점 항목 생성(LINQ)·표식 크기 계산 최적화(리뷰 N1) |
| 100 | **PDMODE별 점 표식 육안 확인**: PDMODE 0~4와 +32·+64·+96 조합(예: 100), PDSIZE 양수·0·음수(화면 비율)에서 표식 모양·크기가 ZWCAD 설정과 맞게 보이는지. 알 수 없는 값은 십자 표식(`[가정]`)으로 보인다 | 같은 가상 도면을 PDMODE·PDSIZE만 바꿔 여러 개 만들고 ZWCAD 화면과 나란히 비교 | 모양 규칙 수정(AC-343, AC-366 `[가정]` 재결정) |
| 101 | **점 선택 범위(AC-347a)**: 점은 **위치에서 5px 안**만 선택된다(표식 안이 아님). 큰 표식(PDSIZE가 큰 도면)을 보고 고르면 불편할 수 있다 | Windows 실제 창에서 큰 표식 점을 클릭해 보고 판단. 불편하면 표식 반크기를 허용 거리에 반영하는 변경을 요청한다(코드 변경 필요, 팀장 경유) | 표식 반크기 반영(AC-347a 재결정) |
| 102 | **비정상 좌표 객체(AC-354a)**: 좌표가 NaN·무한대이거나 |값|>1e15인 점·솔리드는 표시하지 않고 "미지원"으로 남아 AC-81 저장 경고 건수에 포함된다. 저장 때 원본은 건드리지 않는다(의도). 점·솔리드만 있고 값이 정상이면 경고 없이 저장된다 | 가상 도면에 극단 좌표 점을 넣어 열기 알림과 저장 경고 건수 확인 | 경고 대상 제외 여부를 사람이 결정(요구 변경 시 pm 재호출) |
| 103 | **점·솔리드 화면 스크린샷 없음**: 점 표식·솔리드 채움·속성 창의 실제 화면을 작성하지 않았다 | Windows 실제 창에서 가상 도면으로 화면을 확인하고 `docs/screenshots/`에 추가. 화면 규칙은 `docs/ui-guide.md` | ui-guide 수정 |
| 104 | **점마다 표시 항목 할당(리뷰 N1·N2)**: 점마다 표시 항목(WOp·DisplayOp·DisplayItem)을 만들고 항목 생성에 LINQ를 쓴다. 5만 개는 문제없다고 보지만, 더 커지면 점 전용 배열을 검토한다. 표식 크기는 점마다 계산하지만 한 프레임에서 값이 같으므로 한 번만 구해도 된다 | 99번 성능 측정 결과가 기준을 넘을 때 우선 검토. 규모가 커지면 점 전용 배열 도입을 별도 변경으로 요청 | 점 전용 배열(설계 변경, architect 재호출) |
| 105 | **상단 단추·언어 단추 글자 잘림 수정(2026-12-23)**: 고정 높이·폭을 내용 맞춤으로 바꿨다. 이 Mac에서는 Windows 글꼴을 재현하지 못했다 | 개인 Windows PC에서 화면 배율 100·125·150%, 한국어·English 각각으로 상단 단추(열기·비교·저장·스냅·측정·전체 보기·배경)와 오른쪽 위 언어 단추의 글자가 위아래·좌우로 잘리지 않는지 확인. 그래도 잘리는 단추가 있으면 어느 단추인지와 배율을 알려 달라 | 사람 확인 |

## 9. 알려진 위험·미정
- **재읽기 객체 수 비교 오탐 가능성**: 저장 검증이 모델 공간 엔티티 수를 비교한다. ACadSharp가 읽되 쓰지 못하는 객체가 든 도면의 정상 저장이 `SaveFailed`가 될 수 있다(원본 파일은 보존). 8.1의 7번으로 확인.
- **대량 복사 후 저장 UI 멈춤**: 도면 반영(`ChangeApplier.Apply`)이 UI 스레드에서 돈다(Core 상태를 UI 스레드에서만 바꾸는 불변식 때문). 8.3의 17번.
- **`File.Replace` 잠긴 파일**: 교체 대상 파일을 다른 프로그램이 잡고 있으면 실패한다. 실패 시 원본·임시 파일 처리는 코드로 확인했으나 Windows 실제 시나리오는 시험하지 않았다. 8.2의 13번.
- **코드 서명 미정**: 서명하지 않은 exe는 SmartScreen·백신 경고가 날 수 있다. 서명 인증서·절차는 사람이 정한다. 결정되면 `ci.yml`·`Jenkinsfile`의 TODO(code-signing) 자리에 서명 단계를 넣고 인증서는 Secrets/Credentials에 둔다. 설치 파일(MSIX, Inno Setup 등)은 만들지 않았다(포터블 zip만).
- **한글 글꼴 번들 미정**(SP-4): 지금은 설치된 글꼴 후보를 순서대로 찾는다. PC에 후보 글꼴이 없으면 한글이 네모로 보일 수 있다. 번들하면 라이선스를 `THIRD-PARTY-NOTICES.md`에 추가한다.
- 제3자 고지 일부(SkiaSharp 네이티브 포함 소프트웨어, ANGLE 전문, .NET 런타임 고지)의 배포물 포함은 `확인 필요`로 남아 있다(`THIRD-PARTY-NOTICES.md`).
- 이 앱이 만든 DWG를 ZWCAD가 여는지는 아직 사람이 확인하지 않았다. 배포 전 8.1의 1·2번이 선행 조건이다.

## 10. 수정할 때 알아둘 것
- **0.4.0 인수 내용(문자 추가·수정 F-31)**: 실행·배포·CI 방법은 바뀌지 않았고 새 패키지 의존성도 없다. 문자 추가 로직은 `src/IdpDrawingTool.Core/Editing/TextAdd.cs`, 입력 창은 `src/IdpDrawingTool.Desktop/Views/AddTextDialog.axaml`, 시험은 `tests/IdpDrawingTool.Dwg.Tests/AddTextTests.cs`와 Desktop 시험. 설계는 `docs/architecture.md` 5.11. 사람 확인은 8.6절.
- **0.3.0 인수 내용(화면 언어)**: 실행·배포·CI 방법은 바뀌지 않았고 새 패키지 의존성도 없다(스파이크 프로젝트 `spikes/SP-11-i18n-switch/`만 추가). 영어 사전 `src/IdpDrawingTool.Desktop/Resources/Strings.en.axaml`(697키, 한국어 `Strings.axaml`과 같은 키 집합을 시험이 확인), 전환 인프라 `Services/LocalizationService.cs`. 사람 확인 항목은 위 8.5절, Windows 절차서 `docs/spikes/human-check-i18n.md`, 시험 결과 `docs/test-results-i18n-language.md`, 코드 리뷰 `docs/reviews/feature-i18n-language-r1.md`.
- **0.2.0 인수 내용**: 실행·배포·CI 방법은 바뀌지 않았고 새 패키지 의존성도 없다(제품 `.csproj`·`Directory.Packages.props` 변경 없음, `THIRD-PARTY-NOTICES.md` 그대로). 새 시험 도면은 `tests/fixtures/newtools/`(6개), 스파이크 코드는 `spikes/SP-7-10-newtools/`(결과 `docs/spikes/SP-7-result.md`~`SP-10-result.md`), ZWCAD 확인용 파일은 `spikes/out/human/H4-new-tools/`(목록 `MANIFEST.md`, 절차 `docs/spikes/human-check-sp7-sp10.md`). 코드 리뷰 `docs/reviews/feature-more-edit-tools-r1.md`·`-r2.md`. 사람 확인 항목은 위 8.1절 9a~9d.
- 설계 의도는 `docs/architecture.md`(16절 보류, 17절 변경 이력), 요구는 `docs/requirements.md`, 화면 규칙은 `docs/ui-guide.md`.
- 코딩 규칙은 `AGENTS.md`, 명령은 `PROJECT.md` 5절. 의존성을 바꾸면 PR에 이유를 쓰고 `packages.lock.json`과 `THIRD-PARTY-NOTICES.md`도 갱신한다.
- ACadSharp 버전을 올릴 때는 `Directory.Packages.props` 주석대로 호환성 세트·왕복 시험을 다시 돌린다(`.claude/skills/cad-acadsharp/SKILL.md`가 있으면 참고).
- 중요한 불변식: Core 상태(문서 모델·선택·실행 취소 스택)는 UI 스레드에서만 바꾼다. 저장의 파일 쓰기만 백그라운드다. `ACadSharp`는 `IdpDrawingTool.Dwg`에서만 참조한다. `CadDocument.RestoreHandles()`는 호출하지 않는다.
- 로그에는 파일 경로·좌표·도면 내용을 남기지 않는다(파일 이름과 예외 형식만).
