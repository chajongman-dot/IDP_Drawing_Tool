## 요약
- 그리기 확장 4종(F-48~F-51): **폴리선(P)**, **사각형(B)**, 원 **2점·3점**, 호 **중심·시작·끝**. 원·호는 명령 중 캔버스 왼쪽 위 방식 패널에서 고르거나 O·A를 다시 눌러 바꾼다.
- 편집 도구 막대 17단추 → 19단추(선 다음 폴리선·사각형). 1024×680에서는 아래쪽 단추가 스크롤로 닿는다.
- 버전 0.8.0 (`VERSION`, CHANGELOG `[0.8.0]`). 기준 브랜치 `main`.
- 선행 PR #11(레이어 필터, 0.7.0)은 머지되었고 이 브랜치는 그 뒤의 `main`에서 시작했다.
- 진행 모드: **auto dev로 진행됨.** 사람 대신 넘긴 판단과 근거는 `docs/auto-dev-log.md`의 그리기 확장 행(2026-12-24)에 있다. 사람 확인 항목의 원본은 `docs/handoff.md` 8.12절(113~118번). 요약:
  - ZWCAD 2024에서 새 폴리선·사각형·원·호가 맞게 열리는지
  - 800 높이에서 편집 막대 7 DIP 스크롤을 허용할지 (Q-41)
  - Q-39 가정 6개(Esc로 점 전부 버림, 끝내기·닫기·되돌리기 키, 호 반시계 고정, 방식 실행 중 기억, 닫힘 예고 구간, 직선 구간만)
  - P·B 키, 방식 패널 위치와 조작 (Q-41)
  - 실제 창 조작, Windows 실행
- 머지·승인은 사람이 한다.

## 인수 조건 대응
| 조건 ID | 구현 | 테스트 |
|---|---|---|
| AC-390~400 (F-48 폴리선, US-47) | 폴리선 Core 명령·Desktop 단계 (커밋 d63e9d2) | `docs/test-plan.md` 1.15절 |
| AC-401~404 (F-49 사각형, US-48) | 사각형 Core 명령·Desktop 단계 (커밋 1daf998) | `docs/test-plan.md` 1.15절 |
| AC-405~412 (F-50 원 2점·3점, US-49) | 원 방식 선택·2점·3점 (커밋 5def112) | `docs/test-plan.md` 1.15절 |
| AC-413~419 (F-51 호 중심·시작·끝, US-50) | 호 방식 선택·중심·시작·끝 (커밋 c4f8996) | `docs/test-plan.md` 1.15절 |
| AC-420~424 (공통: 임시 핸들·실행 취소·잠금 레이어·읽기 전용·한영 문구) | 공통 규칙, 시험 보강 (커밋 d508f4b) | `docs/test-plan.md` 1.15절 |
| 결함 D-1.15-1 | 작업 도면 창을 열 때 진행 중인 원·호 명령 취소 (커밋 abccfd1) | 시험 추가 |

- 설계 근거: `docs/requirements.md` F-48~F-51, `docs/architecture.md` 5.17, `docs/ui-guide.md` S-4 그리기 확장 절(Q-41), 가정 Q-39.

## 테스트 결과
- Mac(.NET 10, Avalonia Headless)에서 `LOCKED_MODE=1 ./scripts/lint.sh && ./scripts/build.sh && ./scripts/test.sh`를 리뷰어(r1)가 실행해 종료 0, 빌드 경고 0을 확인했다.
- 자동 시험: Core 657, Dwg 195, Desktop 770 통과, 실패 0.
- 마무리 문서·버전 반영 뒤 팀장이 같은 명령을 다시 실행해 종료 0, Core 657·Dwg 195·Desktop 770 통과를 확인했다.
- **Windows에서 `.ps1`과 실제 창 조작은 실행하지 않았다.** GitHub Actions도 이번 PR에서 확인하지 않았다.

## 추가 수정 (98c9d63, 사람 확인 요청 반영)
- **닫힌 폴리선의 마지막 변이 화면에 안 그려지던 결함 수정.** 사각형의 왼쪽 변이 대표 사례이며, 열어 본 DWG의 닫힌 폴리선도 해당했다(0.1.0부터, `main`에도 있음). 저장 데이터는 정상이었다.
- **사각형 끌어서 그리기 추가**(AC-425·426). 두 번 클릭 방식은 유지한다.
- 리뷰 r2: 차단 0·권장 2(R2 반영, R1 시험 보강 미반영)·참고 3 (`docs/reviews/feature-draw-tools-r2.md`).
- 확인 필요: 트랙패드 끌기, 실제 DWG의 닫힌 폴리선 표시(`docs/handoff.md` 8.12절 119·120번).

## 추가 변경: 그리기 도구 유지 (2a6c9f9, 455047e, 사람 지시)
- 선·폴리선·사각형·원·호를 완성해도 같은 도구가 켜진 채 다음 것을 그린다. Esc, 점 없는 Enter, 다른 도구 선택으로 끝낸다. **기존 선·원·호의 동작도 바뀐다**(AC-427~431, 기존 AC 일부 개정).
- 명령 중에도 단추·메뉴·단축키로 다른 도구로 바로 전환한다.
- 리뷰 r3: 차단 0·권장 2(반영)·참고 3(N3 반영, N1·N2 미수정) (`docs/reviews/feature-draw-tools-r3.md`).

## 화면 스크린샷
- `docs/screenshots/S-4-polyline.png`, `docs/screenshots/S-4-circle-mode.png` (Headless 캡처, 가상 도면). 사각형·호는 캡처가 없고 HTML 시안은 만들지 않았다.
- 미확인(리뷰 r1 "확인하지 못한 것"): Windows 실행, ZWCAD 2024 열림, 1024×680 막대 스크롤, 방식 패널 배치, 한글 IME에서 C·U·O·A 키.

## 리뷰 의견
리뷰 본문: `docs/reviews/feature-draw-tools-r1.md` (리뷰 기록 r1, 차단 0)
- 차단: 0
- 권장:
  - R1 사용자 문서·버전 미갱신(README 아직 없는 기능의 폴리선, VERSION, CHANGELOG, user-guide, handoff 8절의 ZWCAD 확인). **이 PR에서 처리했다**(VERSION 0.8.0, CHANGELOG, README, user-guide, PROJECT 2절, handoff 8.12절).
- 참고(미수정, PR에 남김):
  - N1 원·호 방식을 바꿔 찍은 점을 버려도 `@` 상대좌표 기준(마지막 입력)은 남는다.
  - N2 입력 상자에서 Backspace를 길게 누르면 폴리선 점까지 지워진다(AC-397대로, 결함 아님).
  - N3 도움말 단축키 행(shortcut.32~34)이 ui-guide 9.1보다 적다.
  - N4 `DrawModeMemory.Shared` 정적 기본값이 주입 없는 시험의 순서에 영향을 받을 수 있다.

## 의존성 변경
없음. 그리기 확장 커밋 범위(2aca850..f9ac05a)에서 제품 프로젝트의 패키지 참조와 `packages.lock.json`은 바뀌지 않았다. `spikes/SP-15-lwpolyline-new/` 스파이크 csproj 추가만 있다(제품 빌드 대상 아님).

## 사내 정보 미포함 확인
- [ ] 비밀값, 사내 스키마·시스템명·URL 없음 (사람이 PR 전에 한 번 더 확인)

🤖 Generated with [Claude Code](https://claude.com/claude-code)
