# IDP_Drawing_Tool — 프로젝트 개요

모델·도구에 관계없이 이 파일 하나만 읽어도 프로젝트를 파악할 수 있게 유지한다. (Claude Code, 사내 하네스, 사람 모두 대상)
상세 규칙은 `AGENTS.md`, 진행 상태는 `docs/status.md`.

## 1. 서비스 한 줄 설명
ZWCAD 없이 Windows PC에서 DWG 도면을 열어 보고, 두 도면의 차이를 비교하고, 간단한 2D 편집 후 ZWCAD에서 열 수 있는 DWG로 저장하는 데스크톱 독립 앱.

## 2. 현재 단계
사용 설명서(F-59, `feature/manual`, 0.12.0, auto dev): 앱 도움말에서 여는 HTML 설명서 추가, PR #18 머지됨. 이어서 CI 수정 PR #19도 머지됨(2026-12-25, `main` CI 성공, 자동 시험 1809개). 현재 상태는 `docs/status.md`.
이전: `feature/modify-tools`(PR #17 머지, 0.11.0, 다듬기 F-55 간격띄우기·F-56 자르기·F-57 연장·F-58 대칭, AC-461~499, auto dev): 구현·QA·리뷰 r1(차단 1 수정)·재리뷰 r2(차단 0)·마무리 문서 완료, PR 본문 준비(base `main`). 자동 시험 Core 740·Dwg 219·Desktop 840 통과(Mac, 팀장 실행, 건너뜀 0). 사람 확인은 `docs/handoff.md` 8.15절. 앞 브랜치 `feature/precision-input`(0.10.0, 정확히 찍기 F-52~F-54, 8.14절)과 `feature/toolbar-groups`(0.9.0, 8.13절)는 PR #14·#15로 `main`에 머지되었다. 그 앞 `feature/draw-tools`(0.8.0, 8.12절)도 `main`에 반영되어 있다.
(이전 기록, 상세는 docs/status.md) 구현·QA·코드 리뷰 완료, push·PR 대기(auto dev, 당시 브랜치 `feature/point-solid` 0.6.2, 미머지 선행 `feature/in-app-file-dialog` 위에 쌓임). POINT·SOLID 지원(F-46, AC-342~366, 지원 객체 12종→14종, 리뷰 r1 차단 0·권장 반영, 자동 시험 1391개 통과(Mac), 사람 확인 `docs/handoff.md` 8.10절 97~104번). 0.1.0(PR #1), 편집 도구 막대(`feature/edit-toolbar`), 새 편집 기능 5종(`feature/more-edit-tools`, 0.2.0), 화면 언어 한국어/English(`feature/i18n-language`, F-40, 0.3.0), 문자 추가·수정(`feature/add-text`, F-31, 0.4.0), 손 도구(`feature/hand-pan`, F-42, AC-257~282, 0.5.0, 편집 막대 16단추), 심볼(`feature/symbols`, 내장 심볼 F-43·사용자 심볼 F-44, AC-283~324, 0.6.0, 편집 막대 17단추)이 이 순서로 쌓여 있다. 끌어서 이동(F-41, AC-243~256)도 이 브랜치에 포함(선택 객체를 끌어 이동, 이동 명령 재사용). 자동 시험 1311개 통과(Mac, Core 553 + Dwg 161 + Desktop 597), 빌드 경고 0, 린트 서식 검사 통과(취약점 점검은 이 환경에서 외부 응답 오류로 미완료). 문자 추가·수정 AC-199~242 중 AC-222(ZWCAD 표시)는 사람 확인, AC-227(성능)은 미측정. 끌어서 이동은 끌기 화면·커서 모양, 성능(10,000개 1초, 미리보기 100ms) 미측정, Q-33(선택 안 된 객체를 바로 끄는 방식) 사람 결정 대기. 사람 확인 항목 대기(ZWCAD 2024 열림·핸들 유지·새 기능 결과, 문자 추가 H5-1~3, 수정 모드 화면·F2 선택 없음 동작·위치 변경 요구 여부, Windows 실제 창, 기준 PC 성능, 화면 언어 Windows 5항목·영어 번역 품질). 버전 0.6.0(미릴리스). 앱 자체 파일 열기·저장 창(`feature/in-app-file-dialog`, F-45 S-15, AC-325~341, 버전 0.6.1, 리뷰 r2 차단 0, 자동 시험 1362개 통과 보고, 원인 미규명 우회라 Windows 실사용 확인 필요, 사람 확인은 `docs/handoff.md` 8.9절). 심볼 사람 확인은 docs/handoff.md 8.8절(ZWCAD 블록 정의·BYBLOCK 색, 한글 블록 이름, 라이브러리 파일 등). 손 도구 사람 확인은 docs/handoff.md 8.7절(Q-34 등). 상세는 docs/status.md, docs/handoff.md 8절 레이어 필터(F-47, `feature/layer-filter`, 0.7.0, PR #11)는 구현·리뷰 r1(차단 0)·문서까지 끝나 머지 대기(auto dev).
## 3. 기술 스택
(architecture 2절 결정. 패키지 버전 원본은 `Directory.Packages.props`, SDK는 `global.json`)
| 영역 | 선택 | 버전 |
|---|---|---|
| 서비스 유형 | 데스크톱 독립 앱 (서버·DB·로그인 없음, 오프라인) | - |
| 런타임 | .NET (C# latest, nullable, 경고=오류) | .NET 10 SDK 10.0.x (`global.json` 10.0.100 이상, latestFeature) |
| 클라이언트 | 데스크톱 Avalonia (MVVM: CommunityToolkit.Mvvm, DI: Microsoft.Extensions.DependencyInjection) | Avalonia 11.3.23, CommunityToolkit.Mvvm 8.4.2, M.E.DependencyInjection 10.0.16 |
| 캔버스 그리기 | `ICustomDrawOperation` + SkiaSharp | SkiaSharp 2.88.9 (Avalonia.Skia 11.3.23과 같은 판) |
| DWG 읽기·쓰기 | ACadSharp (MIT, `IdpDrawingTool.Dwg`에서만 참조) | 3.8.67 |
| 로깅 | Serilog + File + Compact JSON | Serilog 4.4.2, Sinks.File 8.0.0, Formatting.Compact 3.1.0 |
| 백엔드 | 없음 | - |
| DB | 없음 | - |
| 테스트 | xUnit v2, Avalonia.Headless.XUnit (UI·스크린샷), 성능 측정 콘솔(PerfTests) | xunit 2.9.3, runner 3.1.5, Microsoft.NET.Test.Sdk 18.13.0, Avalonia.Headless.XUnit 11.3.23 |
| 린트·포맷 | `dotnet format` + `.editorconfig`, 빌드 분석기(AnalysisLevel latest), NuGet 취약점 점검 | SDK 포함 |
| 배포 | `dotnet publish -r win-x64 --self-contained` 폴더 + zip (단일 파일·트리밍 없음, 코드 서명 미정) | - |
| CI | GitHub Actions (ubuntu + windows), 회사용 예시 `ci/Jenkinsfile` | - |

## 4. 문서 지도
| 무엇이 궁금한가 | 문서 |
|---|---|
| 무엇을 만드는가, 인수 조건 | docs/requirements.md |
| 구조, 스택 결정 근거, 요구사항 추적표 | docs/architecture.md |
| API 계약 (서버가 있을 때) | docs/api/openapi.yaml |
| 기술 검증(스파이크) 결과 | docs/spikes/ |
| 테이블, 마이그레이션 | docs/db-design.md, db/migrations/ |
| 화면, UI 규칙 | docs/ui-guide.md, docs/ui-mockups/ |
| 사람이 준 화면 시안 (PPT·이미지) | docs/ui-input/ |
| 구현 화면 스크린샷 | docs/screenshots/ |
| 사용자 매뉴얼(한 장) | docs/user-guide.md |
| 코드 리뷰 기록 | docs/reviews/ |
| auto dev 진행 근거 | docs/auto-dev-log.md |
| 테스트 계획과 결과 | docs/test-plan.md |
| 회사 PC에서 이어받기, 사람 확인 항목 | docs/handoff.md |
| 제품 소개·지원 범위·빌드 | README.md |
| 릴리스 변경 기록 | CHANGELOG.md |
| 오픈소스 라이선스 고지 | THIRD-PARTY-NOTICES.md |
| PR 본문 초안 | docs/reviews/pr-body-feature-requirements.md (0.1.0), docs/reviews/pr-body-feature-more-edit-tools.md (0.2.0), docs/reviews/pr-body-feature-i18n-language.md (0.3.0) |
| 새 편집 기능 시험 결과 (AC-121~176) | docs/test-results-more-edit-tools.md |
| 화면 언어 시험 결과 (AC-177~198), Windows 확인 절차서 | docs/test-results-i18n-language.md, docs/spikes/human-check-i18n.md |
| 보안·데이터 규칙 | docs/security-rules.md |
| 코딩 규칙, 금지 사항 | AGENTS.md |

## 5. 실행·테스트 명령
스크립트는 `scripts/`에 `.sh`/`.ps1` 쌍이며 같은 일을 하고 같은 종료 코드를 낸다(0 성공). 저장소 루트에서 실행한다.
| 단계 | Mac (bash) | Windows (PowerShell) |
|---|---|---|
| 설치 | `./scripts/setup.sh` | `.\scripts\setup.ps1` |
| 개발 환경 | 해당 없음 (DB·서버 없음. .NET 10 SDK만 필요) | 해당 없음 |
| 마이그레이션 | 해당 없음 (DB 없음) | 해당 없음 |
| 실행 | `./scripts/run.sh` | `.\scripts\run.ps1` |
| 린트 | `./scripts/lint.sh` | `.\scripts\lint.ps1` |
| 테스트 | `./scripts/test.sh` | `.\scripts\test.ps1` |
| 계약 테스트 | 해당 없음 (API 없음. Core 계약은 단위 테스트로 검증) | 해당 없음 |
| E2E | 해당 없음 (UI는 Headless 테스트로 `test`에 포함) | 해당 없음 |
| 빌드 | `./scripts/build.sh` | `.\scripts\build.ps1` |
| 배포 zip | `./scripts/publish.sh` (기본 win-x64) | `.\scripts\publish.ps1` |
| 버전 올리기 | `./scripts/bump-version.sh patch` (minor, major, X.Y.Z) | `.\scripts\bump-version.ps1 patch` |
| 설명서 그림 | `./scripts/manual.sh` | `.\scripts\manual.ps1` |

- 테스트 일부만: `./scripts/test.sh --filter "FullyQualifiedName~AC31"` (추가 인자는 `dotnet test`로 전달). 결과 TRX는 `artifacts/test-results/`. 성능 측정 콘솔 `tests/IdpDrawingTool.PerfTests`는 `test`에 포함되지 않는다.
- 산출물: `artifacts/publish/IdpDrawingTool-<버전>-win-x64/`, `artifacts/IdpDrawingTool-<버전>-win-x64.zip` (`artifacts/`는 커밋하지 않음). `THIRD-PARTY-NOTICES.md`가 앱 폴더에 함께 복사된다.
- `.ps1`과 GitHub Actions·Jenkins는 아직 한 번도 실행되지 않았다(Mac에서 `.sh`만 실행). 처음 Windows·CI에서 돌릴 때 확인한다(docs/handoff.md).
- 환경변수: `NUGET_SOURCE_URL`(사내 NuGet 미러, 없으면 nuget.org), `CONFIGURATION`(기본 Release, run은 Debug), `LOCKED_MODE=1`(lock 파일 불일치 시 실패, CI에서 사용), `SKIP_VULN_CHECK=1`(취약점 점검 생략, 미러에 감사 데이터가 없을 때).
- 서식 자동 수정: `dotnet format IdpDrawingTool.sln`. 의존성을 바꾸면 `packages.lock.json`도 함께 커밋한다.
- 버전 원본은 루트 `VERSION` 파일 하나이고 빌드 때 모든 어셈블리 버전에 들어간다.

## 6. 핵심 규칙 (요약. 전체는 AGENTS.md)
- 사내 업무정보(실제 스키마, 시스템명, 계정, URL)를 저장소에 넣지 않는다.
- 승인된 설계(architecture, db-design)를 따른다. 벗어나야 하면 문서를 먼저 고친다.
- SQL은 파라미터 바인딩, 비밀값은 환경변수, 보호 엔드포인트는 권한 검사.
- main에 직접 push하지 않는다. 머지는 사람이 한다.

## 7. 용어
| 용어 | 뜻 |
|---|---|
