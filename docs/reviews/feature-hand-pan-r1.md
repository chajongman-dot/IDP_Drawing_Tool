# 코드 리뷰 r1: feature/hand-pan (손 도구 F-42, 커밋 80232ea)

- 대상: 변경분 HEAD~1..HEAD. 린트·빌드·테스트 1120개 통과는 팀장이 확인.
- 결과: **차단 0, 권장 3, 참고 4**
- 확인됨: 손 도구 중 클릭·두 번 클릭·창 선택·끌어서 이동 차단, 끌기 중 상태 정리(Esc·캡처 상실·도면 교체), 끄는 경로 일관, 비교 화면 동기화·차이 선택 차단·Esc 순서, 휠·Space 패닝 회귀 없음, 사전 키·AutomationId 일치.

## 권장
- **R1** `DrawingViewModel.cs:531`(DeleteSelection)·`:636`(MoveSelectionToLayer)·`MainWindowViewModel.Edit.cs:125-128`(EditText)·`:325`(스타일 대화상자): `EndHand()`가 `targets.Count == 0` 검사보다 앞에 있어, 시작되지 못한 명령도 손 도구를 끔(AC-263 d 위반). 실제 명령 실행 직전으로 옮기고 EditText는 `RequestTextEdit()`가 true일 때만 끈다.
- **R2** `MainWindowViewModel.Zoom.cs:66-77,92-97`: 손 도구가 켜진 채 비교를 닫으면 상태 표시줄의 `prompt.hand` 안내가 남을 수 있음. `oldValue` 처리에서 손 도구를 끄거나 안내를 갱신.
- **R3** `HandToolTests.cs` 시험 공백: AC-264(클릭·두 번 클릭 선택 불변·문자 수정 창 안 뜸), AC-265(Shift+클릭·창 선택 차단), AC-266(캡처 상실 시 손 도구 유지), AC-270, AC-276, AC-278·280·281, R1의 선택 없음 Delete.

## 참고
- N1 AC-275 토글 상태 보조기술 노출은 기존 `Classes.active` 관례를 따름, UI 자동화 속성 시험 확인 필요.
- N2 `tests/fixtures/generators/make-large/*`는 F-42와 무관(이 커밋엔 미포함 확인).
- N3 커서는 Hand/SizeAll 대체 → handoff에 사람 확인 항목으로.
- N4 DrawingCanvas·CompareCanvas 중복(허용 범위).
