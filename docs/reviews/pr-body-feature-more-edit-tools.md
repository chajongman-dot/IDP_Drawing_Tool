# PR 제목: feat: 새 편집 기능 — 회전·원·호·색선종류·구역 확대, 편집 도구 막대 15단추 (v0.2.0)

**auto dev로 진행됨.** 브랜치: `feature/more-edit-tools`. **머지와 승인(approve)은 사람이 한다.**

> **머지 순서 경고**: 이 브랜치는 PR #1(`feature/requirements`, 0.1.0)과 `feature/edit-toolbar`(편집 도구 막대) 위에 쌓여 있다. 앞 둘이 머지되기 전에 이 PR을 `main` 기준으로 만들면 앞 변경이 함께 보인다. 쌓인 PR 방식이면 기준 브랜치를 **`feature/edit-toolbar`**로 한다. 순서: PR #1 → `feature/edit-toolbar` → 이 PR.

## 요약
- 새 편집 기능 5종과 막대: **회전(R, F-25)**, **원 그리기(O, F-27)**, **호 그리기(A, 3점, F-28)**, **색·선종류 변경(Ctrl+Shift+L, 창 S-12, F-33)**, **구역 확대(Z, F-39, 비교 화면에서는 두 화면 동시)**. 편집 도구 막대는 10단추에서 **15단추**(스크롤)로 늘었다(F-38).
- 기존 결함 수정: 치수 이동·복사 때 `*D` 내부 도형이 잘못 만들어지던 문제(반지름·각도 치수). PR #1에 포함된 기능의 결함이며 이 PR에서 고쳤다. 회전한 치수 그리기도 수정.
- 버전 `VERSION` 0.1.0 → **0.2.0**(`[가정]` 호환되는 기능 추가의 minor). 릴리스·태그 아님. `CHANGELOG.md`의 `[0.2.0]` 참고.
- 진행 모드: **auto dev**. 근거와 `[가정]`은 `docs/auto-dev-log.md`. 설계 문서 `상태`는 `자동 진행(auto dev)`이며 `승인됨`이 아니다.

## 인수 조건 대응
AC-121~AC-176 56개(`docs/test-results-more-edit-tools.md`가 AC별 표):
| 구분 | 건수 | 내용 |
|---|---|---|
| 통과 | 54 | 연결된 자동 시험이 1개 이상이고 전부 통과 |
| 실패 | 0 | |
| 사람 확인 필요 | 2 | AC-172·AC-174: 합격 기준이 기준 PC 100ms 이내라 자동 시험만으로 판정 불가(`docs/handoff.md` 8.3절 16번) |

## 테스트 결과
Mac(.NET 10, Avalonia Headless). 팀장이 마지막 커밋 직전 직접 재실행해 확인한 값: **852개 통과**(Core 370, Dwg 138, Desktop 344), 실패 0, 경고 0. QA 결과 문서(`docs/test-results-more-edit-tools.md`)는 코드 리뷰 반영 전 848개 시점이며, 이후 r2 반영으로 4개가 늘었다(Desktop 340 → 344). 0.1.0은 540개, 편집 도구 막대 브랜치는 570개.
- 이 문서 갱신 단계에서는 버전만 올린 뒤 `./scripts/build.sh`로 빌드 통과를 확인했고 전체 시험은 다시 돌리지 않았다.
- **기존 결함 시험이 수정 전 코드에서 실패함을 확인**: N-D10(치수 이동·복사 `*D` 도형)은 수정 전 방식으로 되돌린 스크래치 사본에서 실패했다(QA, `docs/test-results-more-edit-tools.md` 6절). N-D19(복사한 해치·스플라인·치수의 재편집)는 수정 전 코드에서 8개 중 4개가 실패하고 수정 뒤 통과함을 코드 리뷰어가 직접 확인했다(`docs/reviews/feature-more-edit-tools-r2.md`).
- 스파이크 SP-7~10 결과: `docs/spikes/SP-7-result.md`, `SP-8-result.md`, `SP-9-result.md`, `SP-10-result.md`(호는 통과, 색선종류·회전·줌은 조건부 통과였고 설계에 반영). ZWCAD 확인용 파일은 `spikes/out/human/H4-new-tools/`, 시험용 도면은 `tests/fixtures/newtools/`.

## 화면 스크린샷
이 PR에 새로 만든 스크린샷은 없다. S-12 창의 시안(`docs/ui-mockups/S-12-style-dialog.html`)과의 시각 대조는 하지 못했다(미확인).

## 리뷰 의견
리뷰 기록: `docs/reviews/feature-more-edit-tools-r1.md`, `docs/reviews/feature-more-edit-tools-r2.md`.

### 1회차 (r1)
- 차단
  - **B1** 회전한 해치·스플라인을 복사한 뒤 복사본을 다시 편집하면 변환이 이중 적용됨 → **수정 완료**(r2에서 해결 확인, 새 시험 N-D19가 수정 전 코드에서 실패)
- 권장 (R1~R5)
  - R1 `UpdateBlock()` 예외 주석, R2 S-12의 `SaveFailed` 표시, R3 `Originals` 비우는 시점, R4 문서 정정 잔여, R5 추적표·AC 태그 → r2에서 해결 또는 문서화(R4는 부분 해결, S-12 시안 대조는 사람 확인 9c로 이관)

### 2회차 (r2)
- 총평: **읽은 범위에서 차단 없음.**
- 차단: 없음
- 권장 (R6~R8): R6 회전각 입력 검증이 ui-guide와 달랐음(`90°` 거절, 1e12 상한 없음), R7 Windows 경로에서 시험 필터 가짜 실패 가능, R8 시간(벽시계) 단언 → **모두 수정 완료**(마지막 커밋 `f4ddddf`, 852개 통과)
- 참고: N5~N9 — 일부 시험의 약한 단언(`NotEqual`, 공허한 단언, 느슨한 `<= 1`), `+30` 입력 거절, `StyleDialog.axaml`의 리플렉션 바인딩 1곳(트리밍·AOT 때 문제 가능)
- 기존 문제 **P1**: 해치·스플라인을 복사하고 저장 전에 그 복사본을 다시 복사하면 두 번째 복사본이 무늬선·시드점·접선을 잃을 수 있음(이 브랜치 이전부터, 회전 여부와 무관, 저장 뒤 복사는 안전). 차단이 아닌 알려진 한계로 둠(`docs/handoff.md` 9d)
- 확인 필요: **Q1** S-12 창 최악 조합 높이(580 제한·스크롤 없음)에서 [적용]이 잘리는지 실화면 확인, **Q2** 구역 확대 상태 기계(코드 읽기로는 결함 못 찾음)
- **읽지 못한 범위(미검토)**: `CompareCanvas.cs` 렌더 앞부분과 `SyncedViewport` 복사 구현, `DialogService`·`StyleDialog` 키보드 포커스 흐름, `MainWindow.axaml` 395행 이전, `EditController` 1-85·200-228행, 시험 본문 다수, 수동·시각 확인, Windows 실환경, ZWCAD H4 항목, 호환성 전수 점검. 보안 점검도 하지 않았다.

## 사람이 확인할 항목 (`docs/auto-dev-log.md`)
원본은 `docs/handoff.md` 8절 한 곳이다. 이 PR에 해당하는 것만 요약(9a~9d):
1. **ZWCAD 2024**: 3점 호·270° 호, 전 종류 회전 모양과 치수 문자, 색·선종류·해치, 연관 해치 회전, 치수 `*D` 따름 표시(9a), 원 그리기 저장 파일(9b)
2. **S-12 색·선종류 창 실화면**: 시안 대조, 최악 조합에서 [적용] 단추 잘림, 팔레트 방향키, 포커스 순서(9c)
3. **알려진 한계 P1**: 저장 전 복사본을 다시 복사하는 경우(9d)
4. 기준 PC 100ms(AC-172·174, 16번), Windows 실제 창, 0.1.0 PR의 기존 확인 항목(8.1~8.4절)

## 의존성 변경
제품 코드의 패키지 변경 없음(`git diff d1ddc37..HEAD`에서 `*.csproj`·`Directory.Packages.props` 변경은 스파이크 프로젝트 `spikes/SP-7-10-newtools/SpikeNewTools.csproj` 추가뿐, ACadSharp 3.8.67 기존 버전). `THIRD-PARTY-NOTICES.md` 변경 없음.

## 확인하지 못한 것
- Windows 실제 창(끌어다 놓기, 한글 입력기, 고배율), ZWCAD 2024 열림·표시, 기준 PC 성능(100ms), S-12 시안 대조.
- 이 PR에서도 `.ps1` 스크립트와 GitHub Actions·Jenkins는 실행하지 않았다(Mac에서 `.sh`만).

## 사내 정보 미포함 확인
- [x] 비밀값, 사내 스키마·시스템명·URL 없음 (문서 갱신 단계에서 새로 쓴 문서에 사내 값 없음. 패턴 전수 검색은 하지 않았다)
- [x] 도면은 모두 가상 데이터(`tests/fixtures/newtools/`, `spikes/out/human/H4-new-tools/`)

**머지(승인 ②)는 사람이 한다.** 머지 후 태그 `v0.2.0`은 사람이 지시할 때만 만든다.

🤖 Generated with [Claude Code](https://claude.com/claude-code)
