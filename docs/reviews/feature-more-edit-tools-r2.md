# 코드 리뷰: feature/more-edit-tools (r2)

- 대상: 수정분 `5fb09e4..c56eb99 -- src tests docs/architecture.md`(8개 파일) + r1이 읽지 못한 영역(구역 확대·EditController 새 도구·S-12·막대 XAML·시험 표본)
- 관련 ID: F-25·27·28·33·38·39, AC-90·91·121~176, S-4·S-6·S-12
- 보안 점검: 미수행(팀에 담당 없음)
- **총평: 읽은 범위에서 차단 없음.** B1은 해결됐고, 새 시험(N-D19)은 수정 전 코드에서 실제로 실패함을 리뷰어가 직접 확인했다. 같은 계열의 미처리 경로가 하나 있다(저장 전 복사본을 다시 복사, P1). 권장 3건, 참고 5건, 확인 필요 2건.

## 실행 결과
| 명령 | 결과 | 비고 |
|---|---|---|
| `LOCKED_MODE=1 ./scripts/lint.sh && ./scripts/build.sh && ./scripts/test.sh` | 통과 | 경고 0. Core 370 / Dwg 138 / Desktop 340 = 848, 실패 0 |
| 변이 확인(수정 전 `ChangeApplier.cs`·`EntityWriter.cs` 스크래치 사본에서 `Plan=N-D19`) | 8개 중 4개 실패 | `save-twice-after-move`·`move-then-undo-after-save`·`rotate-after-save`·`move-after-save` 실패, `move-before-save`는 수정 전에도 통과(예상대로). 새 시험이 위양성이 아니고 B1이 실제로 있었다는 증거 |
| 추가 탐침(HEAD 사본, 저장소 밖) | P1 참고 | `rotate → 저장 → 복사 → 저장 → 이동` 통과, 저장 전 복사본의 복사는 실패 |

## r1 항목별 상태
| 항목 | 상태 | 비고 |
|---|---|---|
| B1 복사한 해치·스플라인 재편집 이중 변환 | 해결됨 | 복사본 새 핸들 키로 원본 Original 등록. Original은 읽기 전용으로만 쓰여 공유 안전. 시험은 독립 계산한 기대값(`Rig`)으로 값을 실제 단언 |
| R1 `UpdateBlock()` 예외 주석 | 해결됨 | N-D20이 블록 없는 치수 분기를 덮음 |
| R2 S-12 `SaveFailed` 표시 | 해결됨 | S-12는 `Stack.Execute` 결과만 받아 `SaveFailed`가 닿을 경로 없음 |
| R3 `Originals` 비우는 시점 | 해결됨(문서화) | 개별 삭제 없음, 새 세션에서 비워짐 |
| R4 문서 정정 잔여 | 부분 해결 | 오류 코드 표기 정정됨. S-12 시안 대조는 handoff에 S-12 전용 항목 없음 → 추가 |
| R5 추적표·AC 태그 | 해결됨 | |

## 차단
없음(읽은 범위에서).

## 권장
- **R6.** 회전각 입력 검증이 ui-guide 입력 검증 표(`docs/ui-guide.md:899`)와 다르다. `EditController.cs:566, 578-586, 624-633`: 정규식이 끝의 `°`(`90°`)를 거절하고, 절댓값 1e12 상한과 "숫자가 너무 큽니다."(`prompt.error.tooLarge`)가 없어 15자리 이상 값이 조용히 허용된다(`RotationMath.CosSin`은 약 1e18에서 캐스트 오버플로, r1 N2). 시험도 `°`·1e12 경계를 다루지 않는다. 수정: `TryParseNumber` 앞에서 끝의 `°` 하나 허용, `|값| > 1e12`면 `tooLarge`, `S4_AC126_…`에 `"90°"`·`1e12`·`1e12+1` 케이스 추가. (frontend-dev + qa-tester)
- **R7.** `EditBarNewButtonsTests.cs:~393`의 `S4_AC175_StringDictionary_…` 제외 필터가 `/obj/`·`/bin/`만 써서 Windows 경로(`\obj\`)에서 생성 파일을 훑어 가짜 실패가 날 수 있다. `Path.DirectorySeparatorChar` 기준으로 세그먼트 검사.
- **R8.** `ZoomWindowTests.cs:254-260`의 `AC162_ZoomToWindow_ChangesViewExactlyOnce_AndIsConstantTime`: 1000회 평균 1ms 미만 벽시계 단언이라 부하 큰 PC에서 흔들릴 수 있다. 시간 단언을 빼고 "한 번만 Changed"만 남긴다(AC-172는 사람 확인 M-5).

## 참고
- N5. `NewEditCommandTests` 일부에 `Assert.NotEqual(...)`처럼 "변했다"만 보는 단언(다른 시험이 값을 확인하므로 위양성은 아님).
- N6. `AC174_NewCommands_NoCoordinatesInNamesOrErrors…`의 오류 이름 검사는 열거형 이름이라 항상 참(공허한 단언). 네트워크 참조 검사는 실질 검사.
- N7. `AC167_ZoomToWindow_AboveMaxScale…`의 `Assert.True(changed <= 1)`는 주석("변화 없음")에 비해 느슨함.
- N8. 회전각·반지름에 `+30` 입력은 거절됨(문서에 `+` 명시 없음).
- N9. `StyleDialog.axaml:106`의 `TextSearch.TextBinding="{ReflectionBinding Name}"`는 컴파일된 바인딩 규칙 안에서 유일한 리플렉션 바인딩(트리밍·AOT 때 문제 가능).

## 기존 문제
- **P1.** 저장 전 복사본을 다시 복사하면(같은 `Apply`에서 C1 복사 후 C1을 복사) 복사본이 원본 속성(해치 무늬선·시드, 스플라인 접선)을 잃는다. 회전 여부와 무관. 위치: `ChangeApplier.cs:133-145`(`FindCopySource`가 임시 핸들 원본에서 null), `ChangeApplier.cs:56`(`Create`가 모든 `Add` 이전에 실행). 스크래치 재현: `복사(d1) → 복사(d1) → 저장`에서 `SPLINE V[0] expected (1,1) actual (0,0)`, 해치 무늬선·시드 불일치(회전 없이도 실패). `copy-of-copy-after-save`(C1을 저장한 뒤 다시 복사)는 통과. `FindCopySource`는 이 브랜치 이전(`c7e476a`)부터 있던 한계라 차단이 아닌 기존 문제로 분류. 영향은 B1과 같은 "파일이 조용히 달라짐". 제안: `Create`를 `Add`·`Record`와 교차 실행하거나 한계를 문서화.

## 확인 필요
- **Q1.** S-12 창 높이: `StyleDialog.axaml:6`(`SizeToContent="Height" MaxHeight="580"`, ScrollViewer 없음). 트루컬러·치수·선종류 안내와 오류가 모두 보이고 안내가 두 줄로 접히면 내용 높이가 580을 넘어 [적용]이 잘릴 수 있다(리뷰어 추정치 600 초과, 실화면 측정 못 함, Headless 시험은 너비만 확인). 사람이 최악 조합에서 확인.
- **Q2.** 구역 확대 상태 기계는 코드 읽기로 결함을 찾지 못했다(상태 전이, 끌기·두 번 클릭, TooSmall 재시작, Esc, 편집 명령과 상호 배제, 비교 화면 동기, 이벤트 구독·해제, 가드 3가지). 비교 화면에서 일시 메시지 길이(초)는 무시되나 현재 값과 같아 영향 없음.

## 읽은 범위와 읽지 못한 범위
- **읽음:** 수정분 8개 파일 전체, `EntityWriter`·`ChangeApplier`·`WriteContext`, `ZoomWindowTool`·`MainWindowViewModel.Zoom`·`CompareCanvas`(85-200, 255-298)·`DrawingCanvas`(95-225)·`Viewport.ZoomToWindow`, `EditController`(85-200, 228-774), `StyleDialogViewModel`·`StyleDialog.axaml(.cs)` 전체, `MainWindow.axaml`(395-547), 시험 표본(Core 약 27/33, Dwg N-D01·02·19·20과 `Rig`·`Sig`, Desktop 줌 10/28·도구 8/21·S-12 4/14·막대 7/14).
- **읽지 못함(미검토):** `CompareCanvas.cs` 렌더 레이어 앞부분과 `SyncedViewport` 복사 구현, `DialogService`·`StyleDialog`의 실제 키보드 포커스 흐름(Headless 시험 외 사람 확인), `MainWindow.axaml` 395행 이전, `EditController` 1-85·200-228행, 시험 본문 다수(파일별 최소 8개 기준은 `StyleDialogTests`·`NewToolsTests`에서 못 채움), 수동·시각 확인, Windows 실환경, ZWCAD H4 항목, 호환성 전수 점검.
- 실행으로 확인: 전체 lint·빌드·시험, N-D19 변이 실행, 탐침 5개(저장소 밖, 저장소 파일 수정 없음).

## 재리뷰 필요 여부
필요 없음(차단 없음). R6~R8과 P1은 팀장 판단. PR 본문과 `docs/handoff.md` 8절에 Q1(S-12 최악 높이), S-12 시안 대조, P1을 넣을 것을 권한다. R6만 코드·시험을 고치므로 그 변경분만 재확인하면 된다.
