# 코드 리뷰: feature/requirements (r1)

- 대상: main...feature/requirements / 커밋 main..7faa892 (280개 파일, +32,953/-25. src 127개 파일)
- 일시: 2026-12-13
- 리뷰어: code-reviewer (auto dev)
- 변경 요약: ZWCAD 없이 DWG를 열고 비교하고 간단히 편집해 저장하는 Avalonia 데스크톱 앱의 Core·Dwg·Desktop 전체 구현과 시험
- 관련 ID: F-7·F-19·F-20, AC-78·79·107~114 등(유효 AC 104개), S-4~S-9
- 보안 점검: 미수행(팀 보안 담당 없음). 요청받은 항목만 코드 읽기로 확인했고 정식 보안 점검이 아님.

## 실행 결과
| 명령 | 결과 | 비고 |
|---|---|---|
| `./scripts/lint.sh` | 통과 | 서식 검사 통과, 취약 패키지 0 |
| `./scripts/build.sh` | 통과 | Release, 경고 0, 오류 0 |
| `./scripts/test.sh` | 통과 | Core 253, Dwg 97, Desktop 182 = 532 통과, 실패 0, 건너뜀 0 |

## 차단

### B1. 저장이 백그라운드 스레드에서 도면 모델·선택·Undo 스택을 바꾼다 (UI 스레드 위반, 저장 중 편집 경합)
- 위치:
  - `src/IdpDrawingTool.Dwg/AcadDrawingFileService.cs:98` (`Task.Run(() => SaveCore…)`), `:217` (`doc.Edit.MarkSaved()`)
  - `src/IdpDrawingTool.Dwg/Writing/ChangeApplier.cs:24,103,108` (`PendingSaveHandles` 열거, `ApplyDimensionBlocks`, `ApplyHandleRemap`)
  - `src/IdpDrawingTool.Core/Editing/EditSession.cs:89~104`, `src/IdpDrawingTool.Core/Selection/SelectionSet.cs:54~60`
  - `src/IdpDrawingTool.Desktop/ViewModels/DrawingViewModel.cs:45~50` (`Selection.Changed` 핸들러)
- 문제: `SaveCore`는 thread-pool에서 돈다. `ChangeApplier.Apply`가 새 객체를 추가한 뒤 `doc.Edit.ApplyHandleRemap`을 불러 모델, Undo/Redo 스택, `PendingSaveHandles`, 선택을 UI 스레드 밖에서 수정한다. `SelectionSet.Remap`은 선택이 비어 있어도 `Changed`를 발생시키고, 구독자는 속성 패널·바인딩·`InvalidateVisual`로 이어진다. 저장 경로에 `Dispatcher.UIThread` 마샬링이 없다. 저장 중 편집을 막는 장치도 없다(`_saving`은 두 번째 저장만 막음, `MainWindowViewModel.Save.cs:24`).
  1. 저장 중 UI 스레드가 `_pending`/모델을 바꾸면 열거 중 `InvalidOperationException` → `SaveFailed`로 보임.
  2. 저장 중 편집이 있고 저장이 성공하면 `MarkSaved()`가 `_pending`을 비워 그 편집 기록이 사라지고, `_savedStateId`가 편집 이후 값이 되어 IsDirty=false → 닫을 때 확인이 안 나옴.
  3. 백그라운드 `Selection.Changed` 핸들러 예외로 `Apply` 중간에 중단되면 문서에는 새 객체가 Add됐는데 `SaveFailed`로 보고(원본 파일은 안전).
- 시험이 못 잡는 이유(추정): Headless 시험은 UI 스레드 검사가 없는 가짜 서비스·단일 스레드 흐름.
- 수정 방향(택1): (a) 저장 중 편집·Undo·Redo·선택 변경을 막는 `IsSaving` 상태, 어댑터는 "대응표를 돌려주고 Core 상태는 안 건드리는" 형태로 바꾸고 UI 스레드에서 `ApplyHandleRemap`·`MarkSaved`·`Source` 갱신. (b) 저장 호출부에서 완료까지 모달 진행 상태로 입력 차단 + Core 상태 변경을 UI 스레드로. 두 경우 모두 "저장 중 편집 시도"와 "저장 직후 갱신이 UI 스레드" 시험(스레드 ID 단언) 추가.
- 고칠 역할: frontend-dev(저장 흐름·상태), qa-tester(시험)

## 권장
- **R1.** `src/IdpDrawingTool.Desktop/ViewModels/MainWindowViewModel.Compare.cs:279` "Compare crashed" 로그에 `ex.Message`를 남김(전체 경로 포함 가능, architecture 8절 위반). 예외 형식만 남길 것.
- **R2.** `src/IdpDrawingTool.Dwg/AcadDrawingFileService.cs:246~258` 안전 저장의 "다시 읽어 검증"이 객체 수를 확인하지 않음(주석과 불일치, Wipeout처럼 쓴 뒤 사라지는 경우를 못 잡음). 모델 공간 엔티티 수를 비교하거나 주석·문서를 고칠 것.
- **R3.** 저장 실패 후 `PendingSaveHandles`·문서 상태가 바뀐 채 남는 경로(`File.Replace` 실패, `Apply` 후 취소)에서 "재저장 성공, 객체 중복 없음" 시험이 있는지 확인하지 못함. 없으면 추가.
- **R4.** 보류 항목(저장 진행 대화상자, 손실 경고 상세·S-9 매핑 추가 버튼, 레이어 목록의 현재 레이어, 실행 취소 툴팁 이름, coverlet, OutOfMemoryGuard 시험)은 정확성 결함이 아니므로 권장. B1 수정 때 저장 진행 표시와 함께 만들면 자연스럽다.

## 참고
- **N1.** `.bak` 정책: 다른 이름으로 저장한 새 파일 경로도 `BackedUpPaths`에 기록되어 이후 덮어쓸 때 `.bak`이 안 만들어짐(의도로 보이나 AC-80에 명시 권장).
- **N2.** `SelectionSet.Remap`이 변경이 없어도 `Changed`를 발생(실제로 바뀐 경우에만 발생하도록).
- **N3.** architecture에 반영되지 않은 ErrorCode 6개(EmptyTarget·LayerLocked·LayerNotFound·InvalidTarget·InvalidArgument·NoChange): PR 전 architect 반영.
- **N4.** 양호: 저장 흐름(임시 파일→플러시→재읽기→`.bak`→`File.Replace`, 실패 시 원본 보존), 읽기 전용 우회 방지(`SavePreconditions`, UI 비활성), 임시→실제 핸들 매핑 반영, 열기(크기 경고·시간 제한·취소·예외 변환), CSV 수식 주입 방지, 로그·소스·CI·시험 파일에 사내 정보·비밀값 없음, CI 권한 `contents: read`, 설정 손상 시 `.invalid` 보관.

## 확인 필요
- **Q1.** 비교 매칭·SceneIndex 재구성 성능은 알고리즘을 정독하지 않아 판단 보류(Windows 기준 PC 측정 M-5 필요).
- **Q2.** 비교 종료 시 두 도면 VM 해제·이벤트 구독 누수 확인 못 함(장시간 열기·닫기 반복 시 메모리 수동 확인 권장).
- **Q3.** 테스트 Trait를 requirements 번호와 표본 대조하지 않음.

## 실행하지 못한 항목
Windows(실제 창, `.ps1`, GitHub Actions windows 러너), ZWCAD 2024 열림(AC-84), 구형 한글 시험(AC-12·109 일부), 기준 PC 성능(AC-19·54), 전체 보안 점검, `spikes/` 상세.

---
차단 1 / 권장 4 / 참고 4 (확인 필요 3, 기존 문제 0) | lint 통과, build 통과(경고 0), test 통과(Core 253 · Dwg 97 · Desktop 182 = 532, 실패 0)
