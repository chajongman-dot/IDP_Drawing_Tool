## 요약
- 오른쪽 편집 막대를 **두 줄 + 묶음 이름**(선택 / 그리기 / 수정 / 속성 / 기록·보기)으로 바꿈. 모든 도구는 그대로 한 번에 누른다. 막대 폭 40 → 76.
- 버전 0.9.0. auto dev로 진행됨(경량 경로, `docs/auto-dev-log.md`). 머지·승인은 사람.

## 인수 조건
AC-432~434 (F-38 개정).

## 테스트 결과 (Mac)
lint·build·test 종료 0, 경고 0. Core 657, Dwg 195, Desktop 772 통과(팀장 실행). Windows는 실행하지 않음.

## 화면
`docs/screenshots/S-4-toolbar-groups-ko.png`, `-en.png`

## 리뷰 의견
`docs/reviews/feature-toolbar-groups-r1.md`: 차단 0 / 권장 2(시험 보강·test-plan 갱신, 다음 PR에서) / 참고 2 / 확인 필요 1(화면 읽기 프로그램의 묶음 이름).

## 확인할 것
Windows 글꼴·배율에서 묶음 이름 잘림, 높이 680에서 단추가 더 늘면 스크롤 가능성(`docs/handoff.md` 8.13).

## 의존성 변경
없음.

🤖 Generated with [Claude Code](https://claude.com/claude-code)
