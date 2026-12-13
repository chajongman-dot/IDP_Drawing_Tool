# PR 제목: feat: 손 도구로 화면 이동 (F-42, v0.5.0)

**auto dev로 진행됨.** 브랜치: `feature/hand-pan`. **머지와 승인(approve)은 사람이 한다.** auto dev의 판단 근거는 [`docs/auto-dev-log.md`](../auto-dev-log.md)(2026-12-13 "손 도구 F-42" 행들)에 있고, 사람 확인 항목의 원본은 [`docs/handoff.md`](../handoff.md) 8.7절이다.

> **기준 브랜치 안내**: 이 브랜치는 `feature/more-edit-tools`(0.2.0) 위에 쌓여 있다. 이력에는 `feature/i18n-language`(0.3.0), `feature/add-text`(0.4.0, PR #3 병합 커밋 `8490937`)도 들어 있다. 그래서 `feature/more-edit-tools`를 기준으로 열면 문자 추가·끌어서 이동·화면 언어 변경도 diff에 함께 보인다. 기준 브랜치는 사람이 정한다.
> **머지 순서 경고**: 앞 브랜치(PR #1 `feature/requirements` → `feature/edit-toolbar` → `feature/more-edit-tools` → `feature/i18n-language` → `feature/add-text`)는 아직 `main`에 머지되지 않았다. 앞 PR이 머지되기 전에 이 PR만 `main`에 머지하지 않는다.

## 요약
- **손 도구 (F-42, US-41, AC-257~AC-282)**: 편집 도구 막대의 **손 모양 단추**(선택 단추 바로 아래), 보기 메뉴 **손 도구(화면 이동)**, 단축키 **H**로 켜고 끈다. 켜진 동안 캔버스에서 왼쪽 버튼을 누르고 끌면 화면만 움직인다. 클릭·선택·창 선택·끌어서 이동(F-41)·편집은 하지 않는다.
- 끄기: Esc, 선택 단추, H, 다른 편집 명령 시작. 읽기 전용·저장 중에도 켤 수 있다. 비교 화면(S-6)에서는 보기 메뉴·H로 켜고 두 도면을 함께 움직인다.
- 켜짐 상태는 저장하지 않는다(재시작·도면 교체 시 꺼짐). 실행 취소 단계와 변경 표시(dirty)는 바뀌지 않는다.
- **편집 도구 막대 15단추 → 16단추**(AC-258이 AC-115·AC-173·AC-200 문장의 수를 갱신).
- 버전 `VERSION` 0.4.0 → **0.5.0**(`[가정]` 호환되는 기능 추가의 minor, `scripts/bump-version.sh minor`). 릴리스·태그 아님.
- 의존성 변경 없음(제품 `.csproj`·`Directory.Packages.props`·`packages.lock.json` 변경 없음).

## 변경 범위
- ViewModel: `src/IdpDrawingTool.Desktop/ViewModels/DrawingViewModel.Hand.cs`(켜짐 상태·전환·끄기), `MainWindowViewModel.EditBar.cs`(막대 단추), `MainWindowViewModel.Zoom.cs`(보기 메뉴·H), `CompareWorkspaceViewModel.cs`(S-6 동기 이동).
- 캔버스·View: `Controls/DrawingCanvas.cs`(켜짐 동안 입력을 화면 이동으로만 처리), `Controls/CompareCanvas.cs`, `Views/MainWindow.axaml`(단추·메뉴 항목).
- 문구: `Resources/Strings.axaml`(한국어)·`Strings.en.axaml`에 손 도구 키 추가(두 사전 키 집합 일치).
- 시험: `tests/IdpDrawingTool.Desktop.Tests/HandToolTests.cs`(Headless 18개 메서드, AC 추적은 `docs/test-plan.md` 1.10절).
- 문서: requirements(F-42·US-41·AC-257~282·Q-34), architecture 5.13, ui-guide(막대 16단추·S-6 메뉴·H), CHANGELOG `[0.5.0]`, README, user-guide(3·5·7절), PROJECT.md 2절, status, handoff 8.7절, test-plan 1.10절·9절·11절.
- 밖으로 뺀 것: 작업 폴더의 `spikes/out/human/` 아래 DWG 수정본(이 기능과 무관, 커밋하지 않음).

## 인수 조건 대응
- **AC-257~AC-282 26개**(`docs/requirements.md` F-42, 설계 `docs/architecture.md` 5.13).
- 자동 태그가 붙은 AC 21개는 `HandToolTests.cs`로 시험한다. 태그 없는 5개는 아래와 같다.

| 상태 | AC | 비고 |
|---|---|---|
| 사람 확인 | AC-262 | 커서 모양(켜짐 Hand, 끄는 중 SizeAll, 비트맵 미사용 `[가정]`) |
| 미측정 | AC-277 | 성능(객체 5만 개 끌기 지연 100ms) |
| 미시험 | AC-268·AC-279·AC-280 | 배율 한계, 화면 위치 유지, 일시 이탈 후 복귀 |

## 테스트 결과
Mac(.NET 10, Avalonia Headless). 실제 실행 출력 기준(`./scripts/lint.sh && ./scripts/build.sh && ./scripts/test.sh`, 2026-12-14 실행):
```
lint.sh   종료 코드 0 (dotnet format --verify-no-changes 및 취약점 점검 포함)
build.sh  0 Warning(s), 0 Error(s), 종료 코드 0
Passed!  - Failed: 0, Passed: 461, Skipped: 0  (IdpDrawingTool.Core.Tests.dll)
Passed!  - Failed: 0, Passed: 148, Skipped: 0  (IdpDrawingTool.Dwg.Tests.dll)
Passed!  - Failed: 0, Passed: 518, Skipped: 0  (IdpDrawingTool.Desktop.Tests.dll)
test.sh   종료 코드 0
```
합계 **1127개 통과**(실패 0, 건너뜀 0). `.ps1`과 GitHub Actions·Jenkins는 실행하지 않았다(Mac에서 `.sh`만).

## 스크린샷
손 도구 화면 스크린샷은 없다. 화면 모양·커서는 Windows에서 확인하지 않았다.

## 리뷰 의견
리뷰 기록: [`docs/reviews/feature-hand-pan-r1.md`](feature-hand-pan-r1.md)(1회차).
- **r1 (1회차)**: 차단 0, 권장 3(반영), 참고 4(리뷰 파일 참조).
  - 권장 반영: 시작되지 않은 명령은 손 도구를 끄지 않고 유지, 비교 화면을 닫을 때 안내 정리, 시험 7건 추가(커밋 `a0e9fc9`·`2a32b7d`).
- 재리뷰는 하지 않았다(r1 권장 반영분은 시험과 코드 추적으로 확인).

## 사람이 확인할 항목 (원본은 [`docs/handoff.md`](../handoff.md) 8.7절)
1. **66 Q-34 S-6 단추**: 비교 화면에 손 단추가 필요한지(현재는 보기 메뉴·H만).
2. **67 읽기 전용·저장 중**에서 켜고 끌리는지(AC-259).
3. **68 끌기 중 Esc**: 이동한 위치를 남기고 끄는지(AC-266).
4. **69 재시작 시 꺼짐**: 켜짐 상태를 저장하지 않는다(`[가정]`).
5. **70 커서 모양**(AC-262 문구와 맞는지).
6. **71 Windows 실제 마우스**, 최소 창 1024×680에서 편집 막대 16단추 스크롤, 화면 확인.

## 알려진 한계
- 커서는 Avalonia 기본 커서로 대체했다(`[가정]`).
- 성능(AC-277)과 미시험 AC 268·279·280은 확인하지 않았다(`docs/test-plan.md` 1.10절).

🤖 Generated with [Claude Code](https://claude.com/claude-code)
