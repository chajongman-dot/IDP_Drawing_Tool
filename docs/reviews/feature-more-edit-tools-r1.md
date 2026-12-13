# 코드 리뷰: feature/more-edit-tools (r1)

- 대상: `d1ddc37..HEAD -- src tests` (편집 도구 막대 R3 이후 단위 ①~⑤ + QA 시험), 58개 파일 +8,074/-121 (fixture 바이너리 6개 포함)
- 변경 요약: 회전·원·호(3점)·색/선종류 변경·구역 확대 신규 편집 기능과, 치수 이동·복사 기존 결함 수정
- 관련 ID: F-25·27·28·33·38·39, AC-121~176, S-4·S-12
- 보안 점검: 미수행(팀에 담당 없음). diff 범위의 예외 문구·로그에서 사내 경로·정보 노출은 눈에 띄지 않음.
- **검토 깊이: 전수 정독이 아니다.** 읽은 곳: Dwg 쓰기 경로(`EntityWriter.Transforms.cs`, `WriteContext.cs`, `ChangeApplier.cs`, `AcadSession.cs`), Core `ArcGeometry`·`RotationMath`·`CadColor`, `DrawingCanvas` 키 처리, `MainWindowViewModel` 변경분, 문서의 선종류 오류 코드 기술. **읽지 않은 곳**: `StyleDialogViewModel`·`StyleDialog.axaml`, `ZoomWindowTool`, `EditController` 대부분, 막대 XAML, 시험 파일 본문.

## 실행 결과
| 명령 | 결과 | 비고 |
|---|---|---|
| `LOCKED_MODE=1 ./scripts/lint.sh` | 통과 | |
| `./scripts/build.sh` | 성공 | 경고 0, 오류 0 |
| `./scripts/test.sh` | 통과 | Core 370 / Dwg 129 / Desktop 340 = 839, 실패 0, 건너뜀 0 |

Core가 Avalonia·ACadSharp를 참조하지 않는다는 grep 결과: `src/IdpDrawingTool.Core`의 `.cs`에서 없음.

## 차단
### B1. 회전한 해치·스플라인을 복사한 뒤 그 복사본을 다시 편집하면 변환이 이중 적용된다 (코드 추적 기반, 실행 재현 못 함)
- 위치: `src/IdpDrawingTool.Dwg/Writing/EntityWriter.cs:360-374`(`CreateHatch`), `EntityWriter.Transforms.cs:53-71`(`UpdateHatch`), `EntityWriter.cs:499-501`(스플라인), `WriteContext.GetOrCapture`
- 문제:
  - `Originals`는 원본 핸들 키로만 캡처된다. 회전한 해치 H를 복사해 C를 만들면 `CreateHatch`가 C에 `h.Rotation`(θ, 복사본이 상속)을 이미 반영해 쓴다. 그러나 `Originals[C의 새 핸들]`은 등록하지 않는다. 치수 복사본은 `ApplyDimensionBlocks`가 `BlockRotation=0`으로 초기화해서 같은 문제가 없다. 해치와 스플라인에는 그런 초기화가 없다.
  - 그 뒤 C를 이동하거나 회전하면 `UpdateHatch`가 `h.Rotation = θ ≠ 0`이므로 C의 현재(이미 θ만큼 돈) 상태를 "처음 상태"로 캡처하고, `PlaceHatch`가 다시 θ를 적용한다. 경계·무늬 선·시드점이 θ만큼 더 돈 채 저장된다. 스플라인은 접선(`SplineOriginal`)이 같은 식으로 어긋난다.
- 영향: 저장된 DWG의 해치 경계와 Core 모델이 달라진다. 화면(Core 모델)은 맞게 보이고 파일만 틀려 사용자가 알기 어렵다.
- 수정 방향: (1) 복사 생성 직후 새 객체 핸들 키로 `Originals`에 "회전 전 상태"를 등록(원본의 Original 복제), 또는 (2) 저장 뒤 Core 쪽 `Rotation`을 치수처럼 0으로 되돌리는 경로, (3) `NewToolsTests`에 "회전 → 복사 → 복사본 이동 → 저장 → 좌표 단언" 시험(해치·스플라인 각각).
- 이 시험은 현재 없다. **시험을 먼저 써서 재현해 볼 것.** 재현되지 않으면 권장으로 내린다.

## 권장
- **R1.** `UpdateBlock()` 미사용 원칙의 예외가 문서·주석과 어긋난다. `EntityWriter.Transforms.cs:~170`(`dim.Block is null`이면 `UpdateBlock()` 호출), `ChangeApplier.cs:~83`(신규 치수는 `UpdateBlock()` 후 `FinishDimensionBlock`). 클래스 주석(14-18행)은 미사용이라고 함. 주석에 예외를 명시하고 블록 없는 치수 이동 시험이 있는지 확인.
- **R2.** S-12가 `SaveFailed`를 모두 "선종류가 없다" 문구로 표시(`StyleDialogViewModel.cs:364`). 저장 단계 `SaveFailed`는 디스크·잠금 등 다른 이유도 있음. 선종류 검증 실패만 구분(`ApplyException`에 코드)하거나 문구를 중립으로. (호출 경로는 읽지 않아 확인 필요)
- **R3.** `Originals`가 세션 동안 계속 커진다(`AcadSession.cs:43`). 항목 삭제 시점(삭제 확정·파일 다시 읽기)을 정하고 문서화. 규모 문제.
- **R4.** 문서 정정 잔여: `architecture.md` 5.4.1과 오류 코드 표(L344·446·447)의 `LinetypeNotFound`(명령 단계)와 `SaveFailed`(저장 단계) 표기 정리, `ui-guide` 새 문구 키 반영 여부 확인, 시안 S-12와 화면 대조 미수행(사람 확인 항목에 남길 것).
- **R5.** 추적표와 AC 태그가 17개 AC에서 어긋남(`docs/test-results-more-edit-tools.md` 4.1절). test-plan 1.7.9를 코드 태그로 갱신, N-D10(`AC90_N_D10_…`)을 AC-90·91 행으로 추가.

## 참고
- N1. `ArcGeometry.FromThreePoints`는 읽은 범위에서 정확성 문제 없음. 허용(0.001)이 절대 길이라 단위가 큰 도면에서 매우 납작한 호가 거절될 수 있음. 의도라면 주석에 단위.
- N2. `RotationMath.CosSin`: `angleRad` 약 1e18 이상이면 `(long)` 캐스트 오버플로. 실제로는 닿지 않음(정규화 후·도 입력). 방어 한 줄 가능.
- N3. 한 글자 키 판정(`DrawingCanvas.cs:318-334`): `PhysicalKey`, Ctrl/Alt/Meta·`TextBox` 소스 제외. 방향 맞음. IME 조합 중 동작은 읽지 않아 미확인.
- N4. `SetStatus(message, seconds)`의 `StatusAfterTransient()` 복귀와 UI 스레드 `Post`는 적절.

## 기존 문제
없음.

## 확인 필요
- Q1. 큰 좌표(1e9)·450°·-0.0 시험 단언의 허용 오차 타당성과 위양성(단언 없는 시험, 항상 참인 조건)은 시험 파일을 읽지 않아 판단 못 함.
- Q2. 치수 복사 경로의 `*D` 번호 산출(`BlockRecords` 최댓값+1) 충돌 가능성은 낮아 보이나 한 번의 `Apply`에서 여러 치수 복사 시 실행 확인 못 함.
- Q3. 구역 확대 상태 기계·비교 화면 동기·S-12 포커스/키보드·막대 ScrollViewer는 대부분 읽지 못함. 사람의 실화면 확인 필요.

## 실행하지 못한 항목
시험 단언 품질·위양성 점검, 단위 ④·⑤ UI 코드 상세 검토, 수동·시각 확인(S-4 막대·S-12·구역 확대), B1 실행 재현, Windows 환경 호환성 전수 점검.

## 재리뷰 필요 여부
필요. B1을 고치거나 재현으로 오탐임을 확인한 뒤 그 변경분과 R1·R2 처리분을 재리뷰한다. "차단 없음"이 아니라 "읽은 범위에서 B1 외 차단 없음"이다(UI 단위는 미검토).
