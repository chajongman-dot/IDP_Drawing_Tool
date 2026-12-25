## 요약
- 다듬기 F-55 간격띄우기(OFFSET, 거리·통과점), F-56 자르기(TRIM), F-57 연장(EXTEND), F-58 대칭(MIRROR). 단축키 F·X·E·V, 자르기·연장은 Shift로 서로 바꿈. 버전 0.11.0.
- 기준 브랜치: `main`. `main`에 반영된 0.10.0(PR #14·#15 머지)을 포함하며, 이 브랜치와 `main`의 내용 차이는 다듬기 변경뿐이다(병합 커밋만 다름).
- **auto dev로 진행됨**: 사람 대신 넘긴 지점과 `[가정]` 목록은 `docs/auto-dev-log.md` 2026-12-25(다듬기) 행. 사람이 확인할 항목의 원본은 `docs/handoff.md` 8.15절(131~138).
- 머지·승인은 사람이 한다. 이 PR은 push와 PR 생성까지만 한다.

## 인수 조건 대응
| 조건 ID | 구현 | 테스트 |
|---|---|---|
| F-55 (US-54) 간격띄우기, AC-461~472 | `OffsetGeometry`(거리·통과점), `IntersectUnbounded`, 자기교차·뒤집힘 거부, 원본 속성 상속(`Inherit`, `DerivedSources`) | `docs/test-plan.md` 1.17절 AC-461~472 매핑 |
| F-56 (US-55) 자르기, AC-473~478, 483~487 | `TrimGeometry`, 경계 수집(`SceneIndex`), `HasWidth` 거절, 원→호·폴리선 정점 수 변경 저장 | 1.17절 AC-473~478, 483~487 매핑. AC-487 성능은 기준 PC 미측정 |
| F-57 (US-56) 연장, AC-479~482 | `ExtendGeometry`, Shift 전환 | 1.17절 AC-479~482 매핑 |
| F-58 (US-57) 대칭, AC-488~495 | `MirrorGeometry`(문자 읽는 방향 유지, 폴리선 bulge 부호 반전), 원본 지우기 선택 | 1.17절 AC-488~495 매핑 |
| 공통 AC-496~499 | 편집 도구 막대 수정 묶음 8단추(19→23), 편집 메뉴, 키 V·F·X·E, 문구 `Strings*`(한국어·English) | 1.17절 AC-496~499 매핑 |
| 저장 왕복 (AC-472·486·495) | `ChangeApplier`·`EntityWriter` 수정, 리뷰 B1·R1 결함 수정 | `ModifyRoundTripTests`, `ModifyRoundTripEdgeTests` |

시험 추적과 AC별 매핑은 `docs/test-plan.md` 1.17절을 따른다. 설계는 `docs/architecture.md` 5.19절, 화면은 `docs/ui-guide.md` S-4 다듬기 절, 가정은 `docs/requirements.md` Q-43·Q-44.

## 테스트 결과
팀장이 Mac에서 직접 실행한 자동 시험 결과다(리뷰 r2 이후).
- Core 740개 통과
- Dwg 219개 통과
- Desktop 840개 통과
- 건너뜀 0. 합계 1799개 통과(Mac). Windows와 CI 서버에서는 아직 실행하지 않았다(`docs/handoff.md` 8.15절).

미실행·미확인:
- `docs/test-plan.md`의 1.17절은 리뷰 수정 전 결과(1789, 건너뜀 2 = D-1.17-1·2)이고, 수정 후 결과(1799, 건너뜀 0)는 실행 기록에 적었다.
- AC-487 성능(객체 10만 개, 자르기·연장 100ms 이내)은 기준 PC(4코어·8GB·내장 그래픽)에서 측정하지 않았다.
- 지운 2D·폭 폴리선을 저장 → 실행 취소 → 저장하는 경로의 자동 시험이 없다(리뷰 r2 참고).
- Windows 실제 창(V·F·X·E 키, Shift 전환, 미리보기 모양, 1024×680 막대 스크롤), ZWCAD 2024 열기, 연관 해치·치수 갱신은 사람이 확인하지 않았다.

## 화면 스크린샷
- `docs/screenshots/S-4-offset-preview.png`: 간격띄우기 미리보기(커서 쪽 결과 점선).
- `docs/screenshots/S-4-trim-preview.png`: 자르기 미리보기(없어질 부분은 3px 점선과 X 표식으로 구분).
- 대칭 미리보기와 수정 묶음 8단추 배치의 캡처는 이 PR에 없다. 실제 창 확인은 `docs/handoff.md` 8.15절 137번.

## 리뷰 의견
리뷰 본문: `docs/reviews/feature-modify-tools-r1.md`(r1, 재리뷰 r2 포함)
- 차단: 0 (r1 차단 1 해결, r2 차단 0)
  - B1. 저장 전 간격띄우기 결과를 다시 편집하면 원본을 복제해 2D·폭 폴리선 저장이 실패하거나 사본에 폭이 남던 문제. 수정(커밋 b9ec2dd).
- 권장: 2 (수정함)
  - R1. 저장에서 지운 객체를 Undo 뒤 되살릴 때 Z·선종류 축척을 잃던 문제(D-1.17-1). 원래 핸들로 보관해 해결.
  - R2. architecture 5.19.2의 Clone·Inherit 사슬 규칙 설명 정정.
- 참고: 2 (수정함) + 1 (미반영)
  - N1. 끝 정점이 겹치고 bulge가 있으면 연장 검색 영역이 NaN. 수정함.
  - Q1. `PartPath.Sub`가 빈 목록을 돌려줄 가능성. 방어 추가함.
  - 미반영: 지운 2D·폭·XData 폴리선의 저장→실행 취소→저장 시험 공백(r2 참고 1). `docs/handoff.md` 8.15절 132번에서 사람 확인으로 넘김.

## 의존성 변경
없음. `VERSION`을 0.11.0으로 올렸다(`scripts/bump-version.sh 0.11.0`). CHANGELOG `[0.11.0]`에 항목을 추가했다.

## 사내 정보 미포함 확인
- [x] 비밀값, 사내 스키마·시스템명·URL 없음
- [x] 사내 경로·계정 없음

🤖 Generated with [Claude Code](https://claude.com/claude-code)
