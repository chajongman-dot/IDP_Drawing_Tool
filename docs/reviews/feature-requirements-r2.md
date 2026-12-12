# 코드 리뷰: feature/requirements (r2, 재리뷰)

- 대상: main...feature/requirements / 재리뷰 범위 커밋 bc4311e..1b2bfe3 (14개 파일, +448/-24)
- 일시: 2026-12-13
- 리뷰어: code-reviewer (auto dev)
- 직전 리뷰: `docs/reviews/feature-requirements-r1.md`
- 변경 요약: r1 차단 B1(저장 중 Core 상태를 백그라운드에서 변경)과 R1·R2·R3·N2 수정. 파일 쓰기만 백그라운드, 모델·선택·Undo 변경은 호출 스레드(UI). 저장 중 입력 차단(`IsSaving`), 재읽기 엔티티 수 비교, 로그에서 예외 메시지 제거, `Selection.Remap`은 바뀐 경우에만 `Changed`.
- 보안 점검: 미수행(팀 보안 담당 없음). R1(로그 예외 메시지)만 코드 읽기로 확인.

## 실행 결과
| 명령 | 결과 | 비고 |
|---|---|---|
| `./scripts/lint.sh` | 통과 | 취약 패키지 0 |
| `./scripts/build.sh` | 통과 | 경고 0, 오류 0 |
| `./scripts/test.sh` | 통과 | Core 254, Dwg 101, Desktop 185 = 540, 실패 0, 건너뜀 0 |

## 차단
없음.

## 이전 리뷰 항목 상태
| 항목 | 상태 | 근거 |
|---|---|---|
| B1 저장 중 백그라운드 스레드가 Core 상태 변경 | 해결됨 | `AcadDrawingFileService.cs:99` 전체 `Task.Run` 래핑 제거, `ConfigureAwait(true)`로 호출 문맥에서 시작. `ChangeApplier.Apply`와 `MarkSaved`·`SetSourceVersion`·`Source` 갱신은 호출 스레드, 백그라운드는 `SafeFileSaver.Save`(쓰기·재읽기)뿐(`:210~213`). `DrawingViewModel.IsSaving`이 편집·Undo·Redo·선택·두 번 클릭·Esc를 막고 열기·비교·닫기·창 닫기 경로도 덮음. `IsSaving`은 try/finally에서 해제. |
| R1 비교 크래시 로그 `ex.Message` | 해결됨 | `.Compare.cs:279`, `GlobalErrorHandler.cs:29` 메시지 제거, `src` 전체 grep으로 추가 사례 없음 |
| R2 재읽기가 객체 수 미확인 | 해결됨 | `AcadDrawingFileService.cs:251~266` 모델 공간 엔티티 수 비교(`UnknownEntity` 양쪽 제외), 시험 있음 |
| R3 저장 실패 뒤 재저장·중복 없음 시험 | 해결됨 | `SaveThreadingTests.AC79_R3_...`(엔티티 수 37), Desktop `S7_B1_R3_...` |
| N2 Remap이 변경 없이 `Changed` | 해결됨 | `SelectionSet.cs:56~59` |
| R4 보류(저장 진행 대화상자 등) | 유지(보류) | 이번 변경 밖 |
| N1 `.bak` 정책 AC-80 명시 | 유지 | |
| N3 architecture 미반영 ErrorCode 6개 | 유지 | PR 전 architect 반영 필요 |

## 수정이 만든 새 문제 점검
- (a) 호출 문맥에서 이어지는 구조: 정확함. UI 스레드 동기화 문맥으로 복귀, 취소·예외 때 복구도 UI 스레드. 문맥 없는 호출자는 풀 스레드에서 이어지므로 호출자가 단일 스레드를 보장해야 함(현재 호출자는 모두 Desktop VM).
- (b) `IsSaving` 차단과 해제: 빠짐 없음. 읽기 전용·저장 불가와 간섭 없음. 모달 대화상자는 `finally` 뒤에 떠서 영향 없음.
- (c) 재읽기 수 비교 오탐: 코드상 정상 저장이 `SaveFailed`가 되는 경로는 찾지 못함. ACadSharp 3.8.67로 Line+Wipeout 쓰기→`Failsafe=false` 재읽기 시 기대 2, 재읽기 2로 일치(일회성 확인, 저장소 변경 없음).
- (d) 시험: Dwg `AC91_B1_...`는 옛 구조(전체 `Task.Run`)면 실패하는 의미 있는 시험. Desktop `S7_B1_SaveResultIsAppliedOnTheUiThread_...`는 가짜 서비스 특성상 VM의 `OnSaved` 위치만 확인(N6).

## 권장
없음.

## 참고
- **N5.** `AcadDrawingFileService.cs:99` 주석에 "동기화 문맥이 있는 호출자(UI) 전제"를 명시하면 좋다.
- **N6.** Desktop `S7_B1_SaveResultIsAppliedOnTheUiThread_...`는 이름이 말하는 것보다 약한 검증이다. 이름이나 주석에 "VM 쪽 반영 위치만 확인, 어댑터는 Dwg 시험 담당"을 적을 것.
- **N7.** `OnSaved`가 `try` 안에 있어(`.Save.cs:124~127`) 파일은 저장됐는데 `OnSaved`에서 예외가 나면 "저장 실패" 대화상자가 뜬다. 예외 가능성은 낮지만 `OnSaved`는 try 밖에 두거나 자체 예외 처리를 두는 편이 정확하다.
- **N8.** UI 스레드 동기 구간(`ChangeApplier.Apply`, `CountReadable` O(n), 대상 파일 속성 I/O)은 대량 복사 뒤 저장에서 UI 멈춤 가능성이 있다. 기준 PC 성능 측정(M-5)에 포함할 것.
- **N9.** 저장 중 창 닫기 시도는 사용자에게 알리는 표시가 없다(`.Save.cs:276`). 저장 진행 표시(R4)와 함께 다룰 것.
- 보류: N1, N3, R4.

## 확인 필요
- **Q4.** 재읽기 수 비교는 ACadSharp가 "읽을 수는 있지만 쓰지는 못하는" 객체(예: OLE·프록시)가 있는 도면의 모든 저장을 `SaveFailed`로 만들 수 있다. Wipeout는 왕복 확인. 실제 도면 표본에서 "정상 저장이 SaveFailed" 사례가 없는지 확인 권장. 기존 Q1(비교 성능), Q2(비교 VM 해제 누수), Q3(Trait 대조)도 유효.

## 실행하지 못한 항목
Windows 실제 창·`.ps1`·GitHub Actions windows 러너, ZWCAD 2024 열림(AC-84), 대량 복사 후 저장의 UI 멈춤 측정, 기준 PC 성능, 전체 보안 점검.

---
차단 0 / 권장 0 / 참고 5 (N5~N9; 기존 보류 N1·N3·R4 유지, 확인 필요 Q1~Q4) | lint 통과, build 통과(경고 0), test 통과(540, 실패 0)
