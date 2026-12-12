# PR 제목: feat: 도면 도구 1차 구현 — DWG 보기·비교·간단 편집·저장 (Avalonia 데스크톱 앱, v0.1.0)

브랜치: `feature/requirements` → `main`. **머지와 승인(approve)은 사람이 한다.**

## 요약
- ZWCAD 없이 Windows PC에서 DWG를 열어 보고(F-1~F-12), 같은 도면의 두 개정본을 핸들 기반으로 비교하고(F-13~F-18), 간단한 2D 편집 6종(삭제·이동·복사·선 그리기·문자 수정·레이어 변경)과 실행 취소, 안전 저장(F-19~F-32)을 하는 .NET 10 / Avalonia 데스크톱 독립 앱. 서버·DB 없음.
- 진행 모드: **auto dev로 진행됨.** 승인 ① 이후 변경분(요구 변경 AC-107~AC-114 포함)과 설계 문서 동기화는 사람 승인 없이 자동으로 다음 단계로 넘겼고, 근거는 `docs/auto-dev-log.md`에 있다. 설계 문서 `상태`는 `자동 진행(auto dev)`이며 `승인됨`이 아니다.
- **이 PR의 앱은 사람이 확인하지 못한 항목이 남아 있다**: ZWCAD 2024에서 저장 DWG가 열리는지, 개정본 핸들 유지, Windows 실제 창, 기준 PC 성능. 아래 "사람이 확인할 항목" 참고.

## 변경 범위
- `src/IdpDrawingTool.Core`(모델·편집 명령·비교·선택·스냅·측정), `src/IdpDrawingTool.Dwg`(ACadSharp 어댑터, 안전 저장), `src/IdpDrawingTool.Desktop`(Avalonia 화면, SkiaSharp 캔버스)
- `tests/`: Core·Dwg·Desktop(Headless) 시험, PerfTests(성능 측정 콘솔, `test`에 미포함), 가상 도면 fixtures
- `scripts/`(.sh/.ps1 쌍), `.github/workflows/ci.yml`, `ci/Jenkinsfile`, `Directory.Packages.props`(버전 고정)·`packages.lock.json`
- 문서: `README.md`, `CHANGELOG.md`(0.1.0), `THIRD-PARTY-NOTICES.md`, `docs/`(requirements, architecture, ui-guide, test-plan, handoff, reviews, spikes, auto-dev-log, status), `PROJECT.md`
- 버전: `VERSION` 0.1.0(릴리스·태그 아님)
- 지원 범위: 열기 DWG R2000~2018, 저장은 AC1021 이상만(AC1015·AC1018은 한글 보존 불가), HANDSEED 이상 파일은 읽기 전용, 선종류는 실선 대체, 외부 참조는 개수만 알림. 1차 제외 기능과 미구현·보류 14행은 `CHANGELOG.md`, `docs/architecture.md` 16절.

## 인수 조건 대응
유효 AC 104개 전체 표는 `docs/test-plan.md`(1.6절 추적, 9·10절 결과). 요약:
| 구분 | 건수 | 내용 |
|---|---|---|
| 자동 시험으로 검증 | 102 | Core 단위, Dwg 통합·왕복, Desktop Headless |
| 자동 시험 없음 | 2 | AC-19 성능(기준 PC 필요), AC-84 ZWCAD 2024 열림(사람 확인) |
| 부분 통과 | 2 | AC-12·AC-109 구형 한글 파일(FX-KOREAN-LEGACY를 사람이 ZWCAD로 제작해야 함) |
위 건수는 QA 보고(532개 시점) 기준이다. 리뷰 수정 후 시험 8개가 추가됐다(540개).

## 테스트 결과
Mac(.NET 10, Avalonia Headless)에서 실제 실행(2026-12-13, 마무리 단계에서 다시 실행):
| 명령 | 결과 |
|---|---|
| `./scripts/lint.sh` | 통과 (서식 검사, 취약 패키지 0) |
| `./scripts/build.sh` | 통과 (Release, 경고 0, 오류 0) |
| `./scripts/test.sh` | 통과: Core 254, Dwg 101, Desktop 185 = **540**, 실패 0, 건너뜀 0 |
| `./scripts/publish.sh` | win-x64 zip 생성 확인(232개 파일, 약 46MB, `THIRD-PARTY-NOTICES.md` 포함) |

**실행하지 못함**: Windows(`.ps1` 전체, 실제 창), GitHub Actions(ubuntu·windows), Jenkins, ZWCAD 2024 열림, 기준 PC 성능, 코드 커버리지(coverlet 미도입), 전체 보안 점검. 수동 항목 M-1~M-11은 대기(`docs/test-plan.md` 10절).

## 화면 스크린샷
Headless 캡처, 가상 데이터. 실제 Windows 창이 아니다.
- 편집 화면(S-4): `docs/screenshots/S-4-editing.png`
- 비교 결과(S-6): `docs/screenshots/S-6-compare-result.png`
시안(`docs/ui-mockups/`)과의 시각 비교는 사람이 Windows에서 확인한다(미확인).

## 리뷰 의견
리뷰 기록: `docs/reviews/feature-requirements-r1.md`, `docs/reviews/feature-requirements-r2.md` (code-reviewer, auto dev, lint·build·test 직접 실행).

### 1회차 (r1): 차단 1 / 권장 4 / 참고 4 (확인 필요 3)
- 차단
  - **B1** 저장이 백그라운드 스레드에서 도면 모델·선택·실행 취소 스택을 바꿈(저장 중 편집 경합). → **수정 완료**(r2에서 해결 확인)
- 권장
  - R1 비교 크래시 로그에 `ex.Message`를 남김 → 수정 완료
  - R2 안전 저장의 재읽기 검증이 객체 수를 확인하지 않음 → 수정 완료(모델 공간 엔티티 수 비교)
  - R3 저장 실패 후 재저장·객체 중복 없음 시험 확인 → 수정 완료(시험 추가)
  - R4 보류 항목(저장 진행 대화상자, 손실 경고 상세·S-9 매핑 추가 버튼, 레이어 목록의 현재 레이어, 실행 취소 툴팁 이름, coverlet, OutOfMemoryGuard 시험) → **보류**
- 참고
  - N1 `.bak` 정책: 다른 이름으로 저장한 새 경로는 이후 덮어쓸 때 `.bak`이 없음(AC-80에 명시 권장) → 보류
  - N2 `SelectionSet.Remap`이 변경이 없어도 `Changed`를 발생 → 수정 완료
  - N3 architecture에 반영되지 않은 ErrorCode 6개 → architecture에 반영함(r2 이후 문서 동기화)
  - N4 양호: 저장 흐름, 읽기 전용 우회 방지, 핸들 대응표, 열기, CSV 수식 주입 방지, 로그·CI에 사내 정보·비밀값 없음, CI 권한 `contents: read`
- 확인 필요: Q1 비교 매칭·SceneIndex 성능(기준 PC 측정), Q2 비교 종료 시 VM 해제·구독 누수, Q3 시험 Trait와 requirements 번호 표본 대조

### 2회차 (r2, 재리뷰): 차단 0 / 권장 0 / 참고 5 (확인 필요 Q1~Q4)
- 차단: 없음. B1·R1·R2·R3·N2 해결됨, 수정이 만든 새 문제 없음.
- 권장: 없음
- 참고
  - N5 저장 어댑터 `SaveAsync` 주석에 "동기화 문맥이 있는 호출자(UI) 전제"를 명시하면 좋음
  - N6 Desktop `S7_B1_SaveResultIsAppliedOnTheUiThread_...`는 이름보다 약한 검증(VM 쪽 반영 위치만 확인)
  - N7 `OnSaved`가 `try` 안에 있어 파일은 저장됐는데 `OnSaved` 예외 시 "저장 실패" 대화상자가 뜰 수 있음
  - N8 UI 스레드 동기 구간(`ChangeApplier.Apply`, 객체 수 세기 O(n))은 대량 복사 뒤 저장에서 UI 멈춤 가능 → 기준 PC 측정 M-5에 포함
  - N9 저장 중 창 닫기 시도에 대한 표시가 없음(저장 진행 표시와 함께)
  - 보류 유지: N1, N3(문서 반영은 완료), R4
- 확인 필요
  - **Q4** 재읽기 객체 수 비교가 ACadSharp가 읽되 쓰지 못하는 객체(OLE·프록시 등)가 든 도면의 정상 저장을 `SaveFailed`로 만들 수 있음. 실제 도면 표본 확인 필요. Q1~Q3도 유효.

## 사람이 확인할 항목 (`docs/auto-dev-log.md`)
전체 번호 목록과 절차는 `docs/handoff.md` 8절. 우선순위 순:
1. **ZWCAD 2024(회사 PC)**: 앱이 저장한 DWG(기본 AC1032)가 열리는지, ZWCAD 개정본에서 핸들이 유지되는지(SP-1·SP-2 구간 A~D, `docs/spikes/human-check-sp1-sp2.md`). 실패하면 기본 저장 형식·비교 설계를 다시 결정해야 한다.
2. ZWCAD로 `tests/fixtures/zwcad/` 도면 제작(FX-KOREAN-LEGACY 포함), 구형 한글 도면 왕복(M-3·M-10), 비정상 HANDSEED 실제 사례(M-11), ZWCAD 실제 파일에서 정상 저장이 `SaveFailed`가 되지 않는지(재읽기 객체 수 비교 오탐, Q4), Wipeout·실제 OLE·프록시 객체 집계
3. **Windows 실제 창**(M-4·M-9): 끌어다 놓기, 한글 IME 조합 중 Enter, 배율 125~200%·다중 모니터, 저장 대화상자, 창 닫기 미저장 확인, 읽기 전용 안내·툴팁의 실제 표시, 두 캔버스 동기 체감, **저장 중 입력 차단 체감**, 다른 프로그램이 연 파일(`FileLocked`), **`File.Replace` 실패(잠긴 파일) 시나리오**, 시안과 시각 비교, ACI 색 원표 일치, 한글 글꼴 대체 모양
4. **기준 PC 성능**(M-5, 4코어·8GB): AC-19 마우스 반응 p95 100ms, AC-54 비교 30초, 열기 10초, 메모리 1.5GB, 대량 복사 뒤 저장의 UI 멈춤(N8), 대형 도면 렌더링, SceneIndex 재구성 비용, 비교 VM 해제 누수(Q2)
5. 결정·검토: 가정 ①~⑧(AC1015·AC1018 항상 저장 불가, 읽기 전용 안내 방식, 기본 저장 형식 AC1032, 한글 글꼴 번들 후보, 스냅 범위 등), 비교에서 색·선종류만 바뀐 객체를 변경으로 볼지, 잠긴 레이어 편집 규칙, `.bak` 이름(`a.dwg.bak`)·정책(AC-80), 3GB 작업 집합 감시 구현 여부, `DISP`·`TOOLS`가 Desktop에 있는 구조 승인, 코드 서명 여부, 앱 표시 이름("도면 도구" 임시), 번들 글꼴, 보류 14행 중 이번에 할 것
6. CI: GitHub Actions(ubuntu·windows)와 `.ps1` 첫 실행, Jenkins 연결(`<사내값>` 채우기)

## 의존성 변경
신규 프로젝트라 모두 신규 추가이며 버전은 `Directory.Packages.props`에 고정, `packages.lock.json` 커밋. 라이선스 확인 결과는 `THIRD-PARTY-NOTICES.md`.
| 패키지 | 버전 | 이유 | 라이선스 |
|---|---|---|---|
| ACadSharp | 3.8.67 | DWG 읽기·쓰기(`IdpDrawingTool.Dwg`에서만 참조) | MIT |
| Avalonia, Desktop, Themes.Fluent, Skia | 11.3.23 | 데스크톱 UI | MIT |
| Avalonia.Diagnostics | 11.3.23 | 개발 도구(F12), Debug에서만 포함 | MIT |
| SkiaSharp | 2.88.9 | 캔버스 그리기(Avalonia.Skia 참조 판과 같게) | MIT |
| CommunityToolkit.Mvvm | 8.4.2 | MVVM | MIT |
| Microsoft.Extensions.DependencyInjection | 10.0.16 | 의존성 주입 | MIT |
| Serilog, Sinks.File, Formatting.Compact | 4.4.2, 8.0.0, 3.1.0 | 로그(경로·좌표·도면 내용 비기록) | Apache-2.0 |
| xunit, xunit.runner.visualstudio, Microsoft.NET.Test.Sdk, Avalonia.Headless.XUnit | 2.9.3, 3.1.5, 18.13.0, 11.3.23 | 시험 전용 | Apache-2.0 / MIT |
`확인 필요`로 남은 고지(SkiaSharp 네이티브 포함 소프트웨어 전문, ANGLE 전문, .NET 런타임 고지의 배포물 포함)는 `THIRD-PARTY-NOTICES.md`에 표시했다.

## 사내 정보 미포함 확인
- [x] 비밀값, 사내 스키마·시스템명·URL 없음 (마무리 단계에서 문서·스크립트·CI 포함 패턴 검색, 회사 이름·실제 URL·계정·사내 경로 없음. 사내 값은 `<사내값>` 자리표시자)
- [x] 도면은 모두 가상 데이터(`tests/fixtures/`), 회사 실제 도면 없음
- [ ] 사람 확인 필요: 앱 표시 이름·가상 도면 내용이 사내 정보와 겹치지 않는지

## 머지
**머지(승인 ②)는 사람이 한다.** 머지 후 태그 `v0.1.0`은 사람이 지시할 때만 만든다. 회사 Bitbucket으로 옮길 때는 `docs/handoff.md` 1절을 따른다.

🤖 Generated with [Claude Code](https://claude.com/claude-code)
