# 코드 리뷰 r3: feature/add-text (끌어서 이동 F-41, 커밋 1571fba)

- 대상: 변경분 HEAD~1..HEAD. 린트·빌드·테스트 1102개 통과는 팀장이 확인. 이전 리뷰 `feature-add-text-r2.md`.
- 결과: **차단 0, 권장 4, 참고 4**
- 확인됨: 끌기 시작 판정이 클릭·창·교차 선택·두 번 클릭·Shift·패닝과 충돌 없음, 취소 경로(Esc·캡처 상실·언어 전환)가 도면·선택·실행 취소 스택을 건드리지 않음, MoveCommand 재사용·변위 0·잠금·읽기 전용·저장 중 차단, 스냅은 목표점만, 미리보기와 실제 이동이 같은 변위.

## 권장
1. `DragMoveTests.cs:308` `AC253...DoubleClickTextUnaffected`가 두 번 클릭 문자 수정을 단정하지 않음. Shift+끌기·창·교차 선택 회귀·문자 두 번 클릭 단언 추가 또는 이름 정정.
2. `DragMoveTests.cs:344` AC-255 시험이 1000개 초과 상자 미리보기 분기(CanvasLayers.cs:145-169)와 시간(1초, 100ms)을 단정하지 않음. 이름 정정 또는 시간 단언.
3. AC-251 비교 화면 시험 없음, 저장 중 상태 문구 미단정, AC-252 선택이 모두 잠긴 경우(`err.EmptyTarget.locked`) 시험 없음.
4. test-plan·architecture·CHANGELOG·user-guide·handoff 문서 미갱신 → 마무리 단계에서.

## 참고
1. 마우스 이동마다 Hits.Pick 한 번 더 호출(대형 도면 지연 실측 권장).
2. 끌기 중 Ctrl+Z·Delete·명령 단축키 동작 가드 없음(확인 필요) → 팀장 결정: 끌기 중에는 무시한다.
3. 끌기 중 Drawing 속성 변경 시 캔버스 _dragStarted·Cursor 초기화 안 됨(확인 필요).
4. 시작 문턱 `>` 4(사각형)와 `>=` 4(끌기) 혼재(일관성만).
