# 코드 리뷰: feature/edit-toolbar (r1, 경량 경로·변경분만)

- 대상: feature/requirements...feature/edit-toolbar / e1832fc..3aa6fd9
- 일시: 2026-12-13 · 리뷰어: code-reviewer (auto dev)
- 변경 요약: F-38 편집 도구 막대(우측 세로 40px, 10단추) 추가, 상단 도구 모음 편집 단추 8개 제거, AutomationId `S4.Toolbar.*` → `S4.EditBar.*`
- 관련 ID: F-38, AC-115~AC-120, S-4
- 보안 점검: 미수행. 새 파일·문서에 사내 정보 없음.

## 실행 결과
| 명령 | 결과 | 비고 |
|---|---|---|
| ./scripts/lint.sh | 통과 | 취약 패키지 없음 |
| ./scripts/build.sh | 통과 | 경고 0, 오류 0 |
| ./scripts/test.sh | 통과 | Core 254 + Dwg 101 + Desktop 212 = 567, 실패 0·건너뜀 0 |

## 차단
없음.

## 권장
- **R1.** `docs/ui-guide.md:1063~1065` 12절에 옛 AutomationId(`S4.Toolbar.Move`, `.Delete · .Move · .Copy · .Line · .EditText · .ChangeLayer · .Undo · .Redo`)가 남아 같은 절 안에서 모순된다. 옮겨 간 8개를 지우고 `S4.EditBar.*`로 정정.
- **R2.** 배치 탭 비활성 미구현이 문서에 명시되지 않음. `tip.editbar.layoutBlocked` 문구는 있으나 연결되지 않았다(앱에 배치 탭이 없어 AC는 깨지지 않음). ui-guide에 `[구현 반영]`으로 "배치 탭 도입 시 연결"을 적는다.
- **R3.** `MainWindow.axaml.cs:82-83` `OnEditBarClick`이 막대 안의 모든 Click 뒤에 캔버스로 포커스를 옮겨, 키보드(Space/Enter)로 실행해도 막대에서 포커스가 빠져 방향키 이동 흐름(AC-119)이 끊긴다. 마우스 클릭일 때만 복귀하게 한다.

## 참고
- **N1.** 선택 단추는 편집·측정이 진행 중일 때만 `Cancel()`, 대기 상태에서는 아무 일도 하지 않고 선택 유지(설계와 다르나 AC 위반 아님, 시험이 확인).
- **N2.** 삭제·문자 수정 선제 비활성. 읽기 전용·저장 중·저장 불가·도면 없음에서 막대 단추로 편집을 시작하는 우회 경로는 찾지 못함. Undo·Redo는 기존 `CanUndo`·`CanRedo` 바인딩과 같은 조건.

## 확인 결과(양호)
이벤트 구독·해제 대칭, 막대 가시성(시작 화면·S-6 숨김), Body 열 번호 이동 반영, `S4.Toolbar.` 잔여 참조는 정당한 것만 남음, 정정된 시험 의미 유지, 신규 시험 17개 의미 있음.

## 확인 필요
- **Q1.** 막대 클릭 직후 캔버스 포커스 복귀가 점 입력 상자·한글 IME 조합과 충돌하는지(Windows 실제 확인).
- **Q2.** Windows에서 `TabNavigation="Once"`와 `XYFocus.NavigationModes="Keyboard"`의 방향키 이동(헤드리스 통과, 대체안은 일반 Tab).

---
차단 0 / 권장 3 / 참고 2 (확인 필요 2) | lint 통과, build 통과(경고 0), test 통과(567, 실패 0)
