# 새 기능 시험 결과: AC별 표 (F-25 회전·F-27 원·F-28 호·F-33 색선종류·F-39 구역 확대·F-38 막대 15단추)

상태: 완료(Mac 자동 시험 기준). 실행 2026-12-13, 브랜치 `feature/more-edit-tools`, auto dev. 이 문서는 AC-121~AC-176 56개의 **실제 실행 결과**만 적는다(계획은 `docs/test-plan.md` 1.7절). 사람 확인 항목의 원본은 `docs/handoff.md` 8절 한 곳이고 여기에는 번호 링크만 둔다(절차: `docs/spikes/human-check-sp7-sp10.md`의 H4-n).

## 1. 실행 요약
- 명령: `LOCKED_MODE=1 ./scripts/lint.sh && ./scripts/build.sh && ./scripts/test.sh`(Release, Mac mini, .NET 10). 종료 코드 0, 경고·오류 0. 근거 TRX: `artifacts/test-results/*_12_59_*_net10.0*.trx`(3개). 아래 AC 표는 이 TRX와 시험 코드의 `[Trait("AC")]`·`[Trait("Plan")]`을 스크립트로 대조해 만들었다(추측 없음).

| 프로젝트 | 통과 | 실패 | 건너뜀 | 합계 |
|---|---|---|---|---|
| IdpDrawingTool.Core.Tests | 370 | 0 | 0 | 370 |
| IdpDrawingTool.Dwg.Tests | 138 | 0 | 0 | 138 |
| IdpDrawingTool.Desktop.Tests | 344 | 0 | 0 | 344 |
| **합계** | **852** | **0** | **0** | **852** |

- 이번 QA에서 시험 1개를 더했다(N-U18, Desktop). 실행 전(구현 ⑤ 커밋 시점)은 838개였다.
- 코드 리뷰 r2 반영(2026-12-13, 커밋 `f4ddddf`)에서 Desktop 시험 4건(회전각 `°`·1e12 경계 Theory)이 늘어 848 → **852**(Core 370·Dwg 138·Desktop 344, 팀장이 문서 갱신 뒤 직접 재실행해 확인). 아래 AC 표의 시험 이름은 r2 반영 전 기준이며 R8로 `AC162_…AndIsConstantTime`는 `AC162_ZoomToWindow_ChangesViewExactlyOnce`로 바뀌었다.
- 코드 리뷰 r1 처리(2026-12-13)에서 Dwg 시험 9개 실행을 더했다: N-D19 해치·스플라인 복사본 재편집 5건(`AC129_N_D19_copy_of_a_rotated_hatch_or_spline_…`)·치수 복사본 3건(`…_dimension_…`), N-D20 블록 없는 치수 이동 1건. 839 → 848(Core 370·Dwg 138·Desktop 340, 실패 0). 새 시험은 수정 전 코드에서 4건(해치·스플라인, 저장 뒤 편집 시나리오)이 실패해 B1을 재현했고 수정 뒤 통과한다. S-12 `SaveFailed` 매핑 제거에 맞춰 기존 `S12_AC153_RejectionCodes_…`의 InlineData 기대값 1개를 바꿨다(개수 불변).
- AC-121~AC-176 `Trait`이 붙은 시험: 메서드 129개(Theory 케이스 포함 실행 273건), 전부 통과. `Plan` 태그 메서드 127개 = 시험 ID 100개(+ 리뷰 r1에서 추가한 N-D19·N-D20 중 AC-121~176 태그가 있는 N-D19 메서드 2개)(자동 계획 100개 전부, 4절 참고).
- 커버리지(줄 수)는 측정하지 않았다(coverlet 미도입, 기존 결정과 같음).

## 2. 집계 (AC 56개)
| 결과 | 개수 | 뜻 |
|---|---|---|
| 통과 | 54 | 연결된 자동 시험이 1개 이상이고 전부 통과. (이 중 ZWCAD·Windows 눈 확인이 **병행**으로 남은 AC는 표 마지막 열에 링크) |
| 실패 | 0 | |
| 자동 시험 없음 | 0 | AC 태그가 붙은 자동 시험이 없는 AC는 없다 |
| 사람 확인 필요 | 2 | AC-172·AC-174: 합격 기준이 "기준 PC 100ms 이내"라서 자동 시험만으로는 판정할 수 없다(자동 시험은 논리·부수 조건만 확인). 5절 참고 |

판정 규칙: 결과 열은 시험 메서드의 TRX 결과로 정한다. "사람 확인 필요"는 AC 합격 기준 자체가 이 Mac의 자동 시험으로 판정 불가능한 경우로 한정했다. ZWCAD·Windows 확인은 AC의 일부(예: "ZWCAD에서 열림")일 뿐이고 나머지가 자동 시험으로 통과한 AC는 "통과"로 두고 마지막 열에 사람 확인 링크를 붙였다 `[가정]`(근거: 요청이 4가지 값 중 하나만 쓰라고 했고, 일부만 사람 확인인 AC를 "사람 확인 필요"로 몰면 자동 시험이 확인한 사실이 가려진다).

## 3. AC별 결과표
열: 계획 ID = test-plan 1.7.9 추적표. 코드 Plan 태그 = 그 AC 태그가 붙은 시험 메서드의 `Plan` 값(실제). 메서드 이름 뒤 `(n)` = Theory 케이스 수. 통과 수 = TRX에서 통과/실행. 사람 확인: N-M = 수동 시험 ID(괄호는 `docs/spikes/human-check-sp7-sp10.md`의 H4-n 또는 `docs/handoff.md` 8절 번호), N-P = 성능(8.3절 #16, 기준 PC). 클래스 위치는 3.1절.

| AC | F | 요약 | 계획 ID(1.7.9) | 코드 Plan 태그 | 실제 시험 메서드 | 통과 수 | 결과 | 사람 확인(링크) |
|---|---|---|---|---|---|---|---|---|
| AC-121 | F-25 | 회전 시작(막대·메뉴·R)과 단계별 안내 | N-T01, N-U03, N-U07, N-U08 | N-T01, N-U03, N-U07, N-U08 | `InteractiveToolTests.S4_AC121_Rotate_SkipsSelectionWhenSelected_OtherwiseAsksFirst_PromptsPerStage`<br>`InteractiveToolTests.S4_AC121_HotKeys_UsePhysicalKey_IgnoreModifiers_ImeKoreanWorks`(3)<br>`InteractiveToolTests.S4_AC121_Menu_HasRotateCircleArc_WithGestures_AndSameStartCommand`<br>`InteractiveToolTests.S11_AC121_ShortcutTable_Has31Rows_NewRowsAt10_20_23_NoGaps`<br>`EditBarNewButtonsTests.S4_AC173_NewButtons_ShareCommands_WithMenu_AndStartRightCommand` | 7/7 | 통과 | - |
| AC-122 | F-25 | 회전각 숫자 입력(도, 반시계 +)으로 기준점 중심 회전 | N-C01, N-C03, N-D08, N-T02 | N-C01, N-C03, N-D08, N-T02 | `NewToolsTests.AC125_N_D08_far_coordinates_keep_translation_error_below_1e6`<br>`NewEditCommandTests.AC122_Rotate_LineEndpoint_90Deg_ExactZeroOne_OtherPropsSame`<br>`NewEditCommandTests.AC122_Rotate_KindsByAngle_Equals450Is90_NoNegativeZero`(44)<br>`NewEditCommandTests.AC122_Rotate_MultiplesOf90_ExactCosSin_NoNegativeZero`<br>`InteractiveToolTests.S4_AC123_Rotate_TypedAngleAndMouseAngle_PreviewDoesNotChangeModel_UndoOneStep`<br>`InteractiveToolTests.S4_AC122_Rotate_TypedNumbers_CounterClockwisePositive_NegativeClockwise_Decimal` | 49/49 | 통과 | - |
| AC-123 | F-25 | 마우스로 회전각 지정(시작·끝 방향)과 미리보기 | N-T02 | N-T02 | `InteractiveToolTests.S4_AC123_Rotate_TypedAngleAndMouseAngle_PreviewDoesNotChangeModel_UndoOneStep` | 1/1 | 통과 | - |
| AC-124 | F-25 | 방향 점이 기준점과 같으면 안내·단계 유지 | N-T03 | N-T03 | `InteractiveToolTests.S4_AC124_Rotate_DirectionPointTooCloseToPivot_Rejected_StageStays`(2) | 2/2 | 통과 | - |
| AC-125 | F-25 | 12종별 회전 규칙(점·중심·시작/끝각·장축 등) | N-C02, N-C03, N-D01, N-D02, N-D06, N-D07, N-D08, N-D17 | N-C02, N-D01, N-D02, N-D06, N-D07, N-D08 | `NewToolsTests.AC125_N_D01_every_kind_rotates_and_reopens_within_1e9`(8)<br>`NewToolsTests.AC125_N_D02_chained_rotations_moves_undo_and_repeated_saves_match_the_composed_transform`<br>`NewToolsTests.AC125_N_D06_spline_tangents_mtext_direction_and_ellipse_axis_rotate`<br>`NewToolsTests.AC125_N_D07_arc_end_below_start_is_kept_and_no_negative_zero_is_written`<br>`NewToolsTests.AC125_N_D08_far_coordinates_keep_translation_error_below_1e6`<br>`NewEditCommandTests.AC125_Rotate_EachKind_FollowsModelRule`(11) | 23/23 | 통과 | N-M02(H4-2) |
| AC-126 | F-25 | 각도 경계(0·360 거부, 450=90, 비정상 값 거부) | N-C03, N-C04, N-C05, N-T04 | N-C04, N-C05, N-T04 | `NewEditCommandTests.AC126_Rotate_NoChangeBoundary`(6)<br>`NewEditCommandTests.AC126_Rotate_NonFinite_InvalidArgument`(5)<br>`InteractiveToolTests.S4_AC126_Rotate_ZeroAndFullTurn_NoChange_450Is90_BadTextRejected`<br>`InteractiveToolTests.S4_AC126_Rotate_MouseDirectionsGivingZeroAngle_NoChange_StaysAtEndStage` | 13/13 | 통과 | - |
| AC-127 | F-25 | 잠긴 레이어 객체 제외·개수 안내, 전부 잠기면 거부 | N-C06, N-T05 | N-C06, N-T05 | `NewEditCommandTests.AC127_Rotate_LockedLayerObjects_Skipped_AllLockedEmptyTarget`<br>`InteractiveToolTests.S4_AC127_Rotate_SkipsLockedAndUnsupported_ReportsCounts_AllExcludedRefused` | 2/2 | 통과 | - |
| AC-128 | F-25 | 미지원(UNSUPPORTED) 객체 제외·안내 | N-C07, N-T05 | N-C07, N-T05 | `NewEditCommandTests.AC128_Rotate_Unsupported_SkippedWithKindCounts_AllUnsupportedInvalidTarget`<br>`InteractiveToolTests.S4_AC127_Rotate_SkipsLockedAndUnsupported_ReportsCounts_AllExcludedRefused` | 2/2 | 통과 | - |
| AC-129 | F-25 | 치수 *D·해치 패턴·속성 블록 함께 회전, 저장 뒤 유지 | N-C08, N-D01, N-D03, N-D04, N-D05, N-D19, N-M02, N-M03 | N-C08, N-D01, N-D03, N-D04, N-D05, N-D19 | `NewToolsTests.AC125_N_D01_every_kind_rotates_and_reopens_within_1e9`(8)<br>`NewToolsTests.AC129_N_D03_dimension_star_D_shapes_follow_the_definition_points`<br>`NewToolsTests.AC129_N_D04_hatch_pattern_rotates_and_association_is_cut_only_when_the_boundary_stays`<br>`NewToolsTests.AC129_N_D05_attribute_blocks_rotate_with_scale_and_definition_unchanged`<br>`NewEditCommandTests.AC129_Rotate_Dimension_BlockRotationOffsetAccumulate_MatchesRigid_HatchLoop_InsertAttribHandles`<br>`NewToolsTests.AC129_N_D19_copy_of_a_rotated_hatch_or_spline_is_not_transformed_twice_when_edited_again`(5)<br>`NewToolsTests.AC129_N_D19_copy_of_a_rotated_dimension_is_not_transformed_twice_when_edited_again`(3) | 20/20 | 통과 | N-M02(H4-2), N-M03(H4-5) |
| AC-130 | F-25 | 읽기 전용·저장 불가·저장 중에는 회전 비활성 | N-C10, N-D18, N-T07, N-U04 | N-C10, N-D18, N-T07 | `NewToolsTests.AC130_N_D18_read_only_session_rejects_new_commands_and_never_touches_the_document`<br>`NewEditCommandTests.AC130_ReadOnlySession_AllNewCommands_DocumentReadOnly`<br>`InteractiveToolTests.S4_AC130_Rotate_ReadOnlyBlocked_SavingMidCommandIgnored` | 3/3 | 통과 | - |
| AC-131 | F-25 | 회전 1회 = 실행 취소 1단계, 핸들 유지, 변경 표시 | N-C09, N-D01, N-D02, N-D09 | N-C09, N-D01, N-D02, N-D09 | `NewToolsTests.AC125_N_D01_every_kind_rotates_and_reopens_within_1e9`(8)<br>`NewToolsTests.AC125_N_D02_chained_rotations_moves_undo_and_repeated_saves_match_the_composed_transform`<br>`NewToolsTests.AC131_N_D09_handles_stay_and_handseed_stays_above_the_maximum`<br>`NewEditCommandTests.AC131_Rotate_UndoRedo_OneStep_BitExact_HandlesUnchanged` | 11/11 | 통과 | N-M02(H4-2) |
| AC-132 | F-25 | 회전 중 Esc 취소 | N-T06 | N-T06 | `InteractiveToolTests.S4_AC132_EscAtAnyStage_CancelsCommand_KeepsSelectionAndStack`(3) | 3/3 | 통과 | - |
| AC-133 | F-27 | 원 그리기(중심+반지름 숫자 입력), BYLAYER, 임시 핸들 | N-C11, N-D17, N-T08, N-U03, N-U07, N-U08 | N-C11, N-T08 | `NewEditCommandTests.AC133_AddCircle_CurrentLayer_TempId_ByLayer_LockedAndMissingLayer`<br>`InteractiveToolTests.S4_AC133_Circle_CenterThenRadiusPoint_PreviewThenDraws_ReturnsToSelectMode` | 2/2 | 통과 | N-M06(#1(M-1 확장)) |
| AC-134 | F-27 | 마우스로 중심·반지름 점 지정과 미리보기 | N-T08 | N-T08 | `InteractiveToolTests.S4_AC133_Circle_CenterThenRadiusPoint_PreviewThenDraws_ReturnsToSelectMode`<br>`InteractiveToolTests.S4_AC134_Circle_TypedRadius_AndTypedPoint_ProduceSameCircle_PreviewWhileTyping` | 2/2 | 통과 | - |
| AC-135 | F-27 | 원 저장 뒤 재열기 동일, 실제 핸들(ZWCAD 열림은 수동) | N-D11 | N-D11 | `NewToolsTests.AC135_N_D11_added_circles_and_arcs_round_trip_with_real_handles` | 1/1 | 통과 | N-M06(#1(M-1 확장)) |
| AC-136 | F-27 | 반지름 0 이하·비정상·1e9 초과 거부 | N-C12, N-C19, N-T09 | N-C12, N-C19, N-T09 | `NewEditCommandTests.AC136_AddCircle_RadiusBounds`(8)<br>`NewEditCommandTests.AC136_AddArc_NonFinite_InvalidArgument_NegativeZeroOk`<br>`InteractiveToolTests.S4_AC136_Circle_InvalidRadius_Rejected_StaysAtRadiusStage` | 10/10 | 통과 | - |
| AC-137 | F-27 | 잠긴 레이어 거부, 꺼짐·동결 레이어는 그려지고 안내 | N-C11, N-T10 | N-C11, N-T10 | `NewEditCommandTests.AC133_AddCircle_CurrentLayer_TempId_ByLayer_LockedAndMissingLayer`<br>`InteractiveToolTests.S4_AC137_CircleAndArc_LockedCurrentLayer_Refused_HiddenCurrentLayer_DrawnWithNotice` | 2/2 | 통과 | - |
| AC-138 | F-27 | 읽기 전용 등에서 원 그리기 비활성 | N-C10, N-D18, N-T11, N-U04 | N-C10, N-D18, N-T11 | `NewToolsTests.AC130_N_D18_read_only_session_rejects_new_commands_and_never_touches_the_document`<br>`NewEditCommandTests.AC130_ReadOnlySession_AllNewCommands_DocumentReadOnly`<br>`InteractiveToolTests.S4_AC138_DrawTools_BlockedWhenReadOnlySavingOrUnsavable`(2) | 4/4 | 통과 | - |
| AC-139 | F-27 | 원 1개 = 실행 취소 1단계, Esc 취소, 선택 모드 복귀 | N-C13, N-T12 | N-C13, N-T12 | `NewEditCommandTests.AC139_AddCircle_UndoRedo_SameHandleAndCoords_TwoStepsForTwoCircles`<br>`InteractiveToolTests.S4_AC139_CircleAndArc_OneObject_ThenSelectMode_UndoRedoKeepsHandleAndGeometry` | 2/2 | 통과 | - |
| AC-140 | F-28 | 3점 호(시작·경유·끝) 생성 (10,0),(0,10),(-10,0) | N-C14, N-C18, N-D17, N-T13, N-U03, N-U07, N-U08 | N-C14, N-C18, N-T13 | `NewEditCommandTests.AC140_ArcGeometry_Semicircle`<br>`NewEditCommandTests.AC140_ArcGeometry_LargeCoordinates_Stable`(2)<br>`InteractiveToolTests.S4_AC140_Arc_ThreePoints_StagePromptsPreviews_SemicircleClockwiseAnd270` | 4/4 | 통과 | - |
| AC-141 | F-28 | 시계 방향 입력도 같은 호(시작·끝각 교환) | N-C15, N-T13 | N-C15, N-T13 | `NewEditCommandTests.AC141_ArcGeometry_ClockwiseInput_SameArc_ReverseOrderSameArc`<br>`InteractiveToolTests.S4_AC140_Arc_ThreePoints_StagePromptsPreviews_SemicircleClockwiseAnd270` | 2/2 | 통과 | N-M01(H4-1) |
| AC-142 | F-28 | 180° 초과(270°) 호 | N-C16, N-T13 | N-C16, N-T13 | `NewEditCommandTests.AC142_ArcGeometry_BigArc_270Deg_And350Deg`<br>`InteractiveToolTests.S4_AC140_Arc_ThreePoints_StagePromptsPreviews_SemicircleClockwiseAnd270` | 2/2 | 통과 | N-M01(H4-1) |
| AC-143 | F-28 | 일직선·중복 점·반지름 초과 시 거부, 마지막 점 재요청 | N-C17, N-C18, N-C19, N-T14 | N-C17, N-C18, N-C19, N-T14 | `NewEditCommandTests.AC143_ArcGeometry_Boundaries`<br>`NewEditCommandTests.AC140_ArcGeometry_LargeCoordinates_Stable`(2)<br>`NewEditCommandTests.AC136_AddArc_NonFinite_InvalidArgument_NegativeZeroOk`<br>`InteractiveToolTests.S4_AC143_Arc_ImpossiblePositions_HidePreviewAndWarn_ConfirmRefused_StaysAtEnd` | 5/5 | 통과 | - |
| AC-144 | F-28 | 경유·끝점 단계 미리보기, 불가 위치 안내 | N-T13, N-T14 | N-T13, N-T14 | `InteractiveToolTests.S4_AC140_Arc_ThreePoints_StagePromptsPreviews_SemicircleClockwiseAnd270`<br>`InteractiveToolTests.S4_AC143_Arc_ImpossiblePositions_HidePreviewAndWarn_ConfirmRefused_StaysAtEnd` | 2/2 | 통과 | - |
| AC-145 | F-28 | 호 저장 뒤 재열기 동일, 실제 핸들(ZWCAD 열림은 수동) | N-C20, N-D11 | N-C20, N-D11 | `NewToolsTests.AC135_N_D11_added_circles_and_arcs_round_trip_with_real_handles`<br>`NewEditCommandTests.AC145_AddArc_TempId_CurrentLayer_Locked_UndoRedo_TwoSteps` | 2/2 | 통과 | N-M01(H4-1) |
| AC-146 | F-28 | 읽기 전용 등에서 호 그리기 비활성 | N-C10, N-D18, N-T11, N-U04 | N-C10, N-D18, N-T11 | `NewToolsTests.AC130_N_D18_read_only_session_rejects_new_commands_and_never_touches_the_document`<br>`NewEditCommandTests.AC130_ReadOnlySession_AllNewCommands_DocumentReadOnly`<br>`InteractiveToolTests.S4_AC138_DrawTools_BlockedWhenReadOnlySavingOrUnsavable`(2) | 4/4 | 통과 | - |
| AC-147 | F-28 | 호 1개 = 실행 취소 1단계, Esc 취소 | N-C20, N-T12 | N-C20, N-T12 | `NewEditCommandTests.AC145_AddArc_TempId_CurrentLayer_Locked_UndoRedo_TwoSteps`<br>`InteractiveToolTests.S4_AC139_CircleAndArc_OneObject_ThenSelectMode_UndoRedoKeepsHandleAndGeometry` | 2/2 | 통과 | - |
| AC-148 | F-33 | 색·선종류 창 열기, 현재 값·여러 값 표시, 선택 없으면 불가 | N-D17, N-U03, N-U07, N-U08, N-U09, N-U17 | N-U08, N-U09, N-U17 | `InteractiveToolTests.S11_AC121_ShortcutTable_Has31Rows_NewRowsAt10_20_23_NoGaps`<br>`StyleDialogTests.S12_AC148_NotOpenedWithoutSelection_StatusHint_MenuDisabled`<br>`StyleDialogTests.S12_AC148_ShortcutCtrlShiftL_OpensWindow_DistinctFromCtrlL`<br>`StyleDialogTests.S12_AC148_SelectionSummary_CurrentValues_SameAndMixed_InputsEmpty`<br>`StyleDialogTests.S12_AC148_Window_FocusAciOnOpen_AllAutomationIdsExist_Width560` | 5/5 | 통과 | N-M08(#10·#11·#12) |
| AC-149 | F-33 | ACI 색 지정(1~255, BYLAYER, BYBLOCK), 패널 갱신 | N-C21, N-D14, N-U10 | N-C21, N-D14, N-U10 | `NewToolsTests.AC154_N_D14_color_values_round_trip_and_true_color_becomes_aci`(4)<br>`NewEditCommandTests.AC149_ChangeColor_ValidIndices_Succeed_RoundTrip_OtherPropsSame`(4)<br>`NewEditCommandTests.AC150_ChangeColor_OutOfRangeAndBothNull_InvalidArgument_TrueColorToIndexNull`<br>`StyleDialogTests.S12_AC149_ColorInput_UpdatesSwatch_Buttons_Palette_ApplyRefreshesPropertyPanel` | 10/10 | 통과 | N-M04(H4-4) |
| AC-150 | F-33 | 색 번호 경계(0·1·255·256 허용, -1·257·소수 거부) | N-C21, N-U10 | N-C21, N-U10 | `NewEditCommandTests.AC149_ChangeColor_ValidIndices_Succeed_RoundTrip_OtherPropsSame`(4)<br>`NewEditCommandTests.AC150_ChangeColor_OutOfRangeAndBothNull_InvalidArgument_TrueColorToIndexNull`<br>`StyleDialogTests.S12_AC149_ColorInput_UpdatesSwatch_Buttons_Palette_ApplyRefreshesPropertyPanel`<br>`StyleDialogTests.S12_AC150_AciValidation_InlineError_WindowStaysOpen`(10) | 16/16 | 통과 | - |
| AC-151 | F-33 | 선종류 목록(도면 정의+BYLAYER·BYBLOCK·Continuous), 직접 입력 불가 | N-C22, N-U12 | N-C22, N-U12 | `NewEditCommandTests.AC151_AvailableLinetypes_AlwaysThreeDefaults_MergedCaseInsensitive_NothingCreated`<br>`StyleDialogTests.S12_AC151_LinetypeList_TopThreeThenModelDefinedNaturalSorted_CoreNames_RequiredWhenSet` | 2/2 | 통과 | - |
| AC-152 | F-33 | 선종류 변경은 모양 불변, 실선 안내 문구 상시·상태 표시줄 | N-C23, N-U13 | N-C23, N-U13 | `NewEditCommandTests.AC152_ChangeLinetype_UnknownRejected_CaseInsensitiveCanonical`<br>`StyleDialogTests.S12_AC152_LinetypeNote_AlwaysVisibleInWindow_StatusEightSecondsForLinetype_FiveForColor` | 2/2 | 통과 | N-M04(H4-4), N-M08(#10·#11·#12) |
| AC-153 | F-33 | 저장 뒤 유지, 없는 선종류 정의를 새로 만들지 않음 | N-C23, N-D12, N-D13, N-D14, N-D16, N-U15 | N-C23, N-D12, N-D13, N-D16, N-U15 | `NewToolsTests.AC153_N_D12_saving_a_linetype_change_does_not_add_linetype_definitions`<br>`NewToolsTests.AC153_N_D13_an_undefined_linetype_name_fails_the_save_before_touching_the_document`<br>`NewToolsTests.AC160_N_D16_color_only_and_linetype_only_changes_compare_as_changed_unless_geometry_only`<br>`NewEditCommandTests.AC152_ChangeLinetype_UnknownRejected_CaseInsensitiveCanonical`<br>`StyleDialogTests.S12_AC156_ApplyErrors_StayInlineInOpenWindow_ClearOnChange_NoStackChange`<br>`StyleDialogTests.S12_AC153_RejectionCodes_MapToUserMessages_WindowStaysOpen`(6) | 11/11 | 통과 | N-M04(H4-4) |
| AC-154 | F-33 | 여러 객체 일괄 적용, 1회 Undo, 색만/선종류만 | N-C24, N-D14, N-U11 | N-C24, N-D14, N-U11 | `NewToolsTests.AC154_N_D14_color_values_round_trip_and_true_color_becomes_aci`(4)<br>`NewEditCommandTests.AC154_ChangeColorLinetype_MultiObject_OneStep_UndoRestoresEachPrevious_PartialNull`<br>`StyleDialogTests.S12_AC154_NoChangeSet_ApplyDisabledUntilTouched_NoChangeRadioIgnoresInput_OnlyOneSide` | 6/6 | 통과 | - |
| AC-155 | F-33 | 잠긴 레이어 객체 제외·개수 안내, 전부 잠기면 거부 | N-C25, N-U15 | N-C25, N-U15 | `NewEditCommandTests.AC155_ChangeColor_LockedSkipped_AllLockedEmptyTarget`<br>`StyleDialogTests.S12_AC156_ApplyErrors_StayInlineInOpenWindow_ClearOnChange_NoStackChange` | 2/2 | 통과 | - |
| AC-156 | F-33 | 같은 값이면 "이미 같은 값입니다", 일부만 같으면 나머지만 변경 | N-C26, N-U11, N-U15 | N-C26, N-U15 | `NewEditCommandTests.AC156_ChangeColor_AllSame_NoChange_PartialSame_OnlyDifferentTouched`<br>`StyleDialogTests.S12_AC156_ApplyErrors_StayInlineInOpenWindow_ClearOnChange_NoStackChange` | 2/2 | 통과 | - |
| AC-157 | F-33 | INSERT는 참조만 변경, 트루컬러 표시, 치수·해치·문자 포함 | N-C27, N-D15, N-U14 | N-C27, N-D15, N-U14 | `NewToolsTests.AC157_N_D15_style_change_scope_insert_dimension_and_hatch`<br>`NewEditCommandTests.AC157_ChangeColor_EachKind_WithStyleOnly`(11)<br>`NewEditCommandTests.AC157_ChangeColor_TrueColorToAci_UnsupportedAndDimensionExcludedBySetting`<br>`StyleDialogTests.S12_AC157_TrueColorWarningAndDimensionNote_ShownOnlyWhenRelevant` | 14/14 | 통과 | N-M04(H4-4), N-M05(H4-6) |
| AC-158 | F-33 | 읽기 전용 등에서 색·선종류 비활성, 속성 패널 직접 수정 불가 | N-C10, N-D18, N-U04, N-U18 | N-C10, N-D18, N-U09, N-U15, N-U18 | `NewToolsTests.AC130_N_D18_read_only_session_rejects_new_commands_and_never_touches_the_document`<br>`NewEditCommandTests.AC130_ReadOnlySession_AllNewCommands_DocumentReadOnly`<br>`StyleDialogTests.S12_AC158_ReadOnlyOrSaving_DoesNotOpen_ShowsReason`<br>`StyleDialogTests.S12_AC153_RejectionCodes_MapToUserMessages_WindowStaysOpen`(6)<br>`EditBarNewButtonsTests.S4_AC158_ReadOnlyDocument_PropertyPanelHasNoEditableControls_ModelUntouched` | 10/10 | 통과 | - |
| AC-159 | F-33 | 적용 1회 = Undo 1단계, 취소(Esc) 시 불변 | N-C28, N-U16 | N-C28, N-U16 | `NewEditCommandTests.AC159_ChangeColor_UndoRedo_OneStep_HandlesUnchanged_ColorLookupFollows`<br>`StyleDialogTests.S12_AC159_CancelLeavesDrawing_ApplyIsOneUndoStep_UndoRedoRestoresColor` | 2/2 | 통과 | - |
| AC-160 | F-33 | 색·선종류만 바뀐 도면 비교 시 "변경"(기하만 비교면 동일) | N-C29, N-D16 | N-C29, N-D16 | `NewToolsTests.AC160_N_D16_color_only_and_linetype_only_changes_compare_as_changed_unless_geometry_only`<br>`NewEditCommandTests.AC160_Compare_ColorOnlyAndLinetypeOnly_ChangedUnlessGeometryOnly` | 2/2 | 통과 | - |
| AC-161 | F-39 | 구역 확대 시작(막대·메뉴·Z), 안내문·커서, 도면 없으면 불가 | N-V13, N-U03, N-U07, N-U08, N-U19 | N-U19, N-V13 | `ZoomWindowTests.AC169_CanStart_NoDocumentFalse_EditActiveFalse_BusyMessage_ZKeyIgnoredDuringEdit`<br>`ZoomWindowTests.AC161_ViewMenuItem_HasZGesture_AndStartsTool`<br>`EditBarNewButtonsTests.S4_AC161_ZoomWindow_PromptShownInCommandGuideLine` | 3/3 | 통과 | - |
| AC-162 | F-39 | 두 모서리 지정 구역을 캔버스 가득, 종횡비·순서 무관 | N-V01, N-V07, N-V08, N-V12 | N-V01, N-V07, N-V08, N-V12 | `ZoomWindowTests.AC162_ZoomToWindow_FourCornerOrders_SameCenterAndScale_FitsTightSide`<br>`ZoomWindowTests.AC162_ZoomToWindow_FarCoordinates_CornersLandWithinPointZeroOnePixel`(2)<br>`ZoomWindowTests.AC162_ZoomToWindow_ChangesViewExactlyOnce_AndIsConstantTime`<br>`ZoomWindowTests.AC162_ZoomToWindow_NegativeZero_CenterIsPlusZero`<br>`ZoomWindowTests.AC164_FirstCornerIsKeptInWorldCoordinates_WheelAndPanWhileWaiting` | 6/6 | 통과 | - |
| AC-163 | F-39 | 구역 미리보기 사각형 모양·색 구분, 커서 좌표 갱신 | N-V17, N-U19 | N-V17 | `ZoomWindowTests.AC163_RectLook_Values2px_Dash8x4_NoFill_Handles6x6_ColorDiffersFromWindowAndCrossing`(2)<br>`ZoomWindowTests.AC163_WhileSpecifying_PreviewRectIsExposed_CursorCoordinateKeepsUpdating` | 3/3 | 통과 | N-M08(#10·#11·#12) |
| AC-164 | F-39 | 구역 줌 뒤 선택 모드 복귀, 선택 집합 불변 | N-V09, N-V10, N-V12 | N-V09, N-V10, N-V12 | `ZoomWindowTests.AC164_Tool_DragAndTwoClicks_BothWork_ReturnToIdle`<br>`ZoomWindowTests.AC164_ZoomActive_ClickAndDrag_DoNotSelect_SelectionUnchanged_ThenDragSelectsAgain`<br>`ZoomWindowTests.AC164_FirstCornerIsKeptInWorldCoordinates_WheelAndPanWhileWaiting` | 3/3 | 통과 | - |
| AC-165 | F-39 | 구역 지정 중 Esc 취소, 보기 원복 | N-V09, N-V11 | N-V11 | `ZoomWindowTests.AC165_Escape_AtAnyStep_GoesIdle_ViewAndSelectionUnchanged`<br>`ZoomWindowTests.AC165_EscapeInDrawing_CancelsZoomOnly_KeepsSelection` | 2/2 | 통과 | - |
| AC-166 | F-39 | 4픽셀 미만·같은 점 거부, 객체 없는 구역·극단 종횡비 허용 | N-V02, N-V03, N-V04, N-U19 | N-V02, N-V03, N-V04, N-V09 | `ZoomWindowTests.AC166_ZoomToWindow_Boundary3999And4px_SamePoint_ExtremeAspect_EmptyArea`<br>`ZoomWindowTests.AC166_ZoomToWindow_Guard1_NoSize_TooSmall_ViewUnchanged`(5)<br>`ZoomWindowTests.AC166_ZoomToWindow_Guard2_NonFiniteCorner_TooSmall_NoNanInView`(16)<br>`ZoomWindowTests.AC166_Tool_TooSmall_ReturnsToFirstCorner_KeepsToolAndView_ShowsTooSmallThenFirst` | 23/23 | 통과 | - |
| AC-167 | F-39 | 확대 한계(MaxScale) 도달 시 안내, 오류 없음 | N-V05, N-V06, N-V07, N-U19 | N-V05, N-V06, N-V07 | `ZoomWindowTests.AC167_ZoomToWindow_Guard3_TooBigArea_AppliesMinScaleAtLimit`<br>`ZoomWindowTests.AC167_ZoomToWindow_AboveMaxScale_KeepsAreaCenter_AppliedAtLimit_EvenWhenAlreadyThere`<br>`ZoomWindowTests.AC162_ZoomToWindow_FarCoordinates_CornersLandWithinPointZeroOnePixel`(2) | 4/4 | 통과 | - |
| AC-168 | F-39 | 읽기 전용·저장 중에도 구역 줌 동작, 도면·Undo·변경 표시 불변 | N-V14 | N-V14 | `ZoomWindowTests.AC168_ReadOnlyDocument_ZoomWorks_NoDirty_NoUndoStep_ModelUntouched`<br>`ZoomWindowTests.AC168_WhileSaving_ZoomStartsAndFinishes_DocumentAndStacksUnchanged` | 2/2 | 통과 | - |
| AC-169 | F-39 | 편집 명령 진행 중 구역 줌 시작 불가, 구역 줌 중 편집 단추는 줌 취소 | N-V13 | N-V13 | `InteractiveToolTests.S4_AC169_NewDrawTools_CancelActiveZoomTool_ThenStart`<br>`ZoomWindowTests.AC169_CanStart_NoDocumentFalse_EditActiveFalse_BusyMessage_ZKeyIgnoredDuringEdit`<br>`ZoomWindowTests.AC169_EditCommandWhileZooming_CancelsZoomThenStartsCommand`(4)<br>`ZoomWindowTests.AC169_ZKeyStartsFromKoreanInput_CtrlZDoesNot_TextBoxIsNotHijacked` | 7/7 | 통과 | - |
| AC-170 | F-39 | 비교 화면(S-6) 두 화면 동기 구역 줌, 크기 다르면 일부만 표시 | N-V15, N-U20 | N-U20, N-V15 | `ZoomWindowTests.S6_AC170_SameSize_StartFromEitherSide_BothViewsSameCenterScale_RectOnlyOnSpecifiedSide`(2)<br>`ZoomWindowTests.S6_AC170_DifferentSizes_FitsSpecifiedView_SameScaleCenter_SmallerShowsPartial_SyncPartialMessage`<br>`ZoomWindowTests.S6_AC170_CanvasPointer_DoesNotPickDiff_ToolbarButtonAndZKeyStart`<br>`EditBarNewButtonsTests.S6_AC170_ZoomWindowButton_Exists_EditBarHidden` | 5/5 | 통과 | - |
| AC-171 | F-39 | 구역 줌 뒤 전체 보기로 복귀 | N-V16 | N-V16 | `ZoomWindowTests.AC171_ZoomExtentsAfterZoom_FitsAllObjects_NoPreviousViewCommand` | 1/1 | 통과 | - |
| AC-172 | F-39 | 구역 줌 화면 갱신 100ms 이내(기준 PC) | N-V08 | N-V08 | `ZoomWindowTests.AC162_ZoomToWindow_ChangesViewExactlyOnce_AndIsConstantTime` | 1/1 | 사람 확인 필요 | N-P02, N-M07(#16) |
| AC-173 | F-38 | 막대에 새 5단추, 메뉴·단축키와 같은 동작, 15단추 표시 조건 | N-U01, N-U02, N-U03, N-U21 | N-U01, N-U02, N-U03, N-U21 | `EditBarTests.S4_AC115_Bar_IsBetweenCanvasAndPropertyPanel_Width40_ButtonsInDesignOrder`<br>`EditBarNewButtonsTests.S4_AC115_Bar_HasFifteenButtonsInSixGroups_FiveSeparators_Size32Gap2`<br>`EditBarNewButtonsTests.S4_AC115_Bar_IsScrollViewer_NoScrollWhenTall_ScrollsWithThreeNotices_At1024x680`<br>`EditBarNewButtonsTests.S4_AC119_Bar_FocusOnHiddenButton_ScrollsItIntoView`<br>`EditBarNewButtonsTests.S4_AC173_NewButtons_ShareCommands_WithMenu_AndStartRightCommand`<br>`EditBarNewButtonsTests.S4_AC173_Bar_StaysBelow1280_VisibleAfterClose_HiddenOnStart` | 6/6 | 통과 | - |
| AC-174 | F-27 | 새 편집 명령 응답 100ms 이내(기준 PC), 네트워크·로그 좌표 없음 | N-C30 | N-C30 | `NewEditCommandTests.AC174_NewCommands_NoCoordinatesInNamesOrErrors_NoNetworkReference` | 1/1 | 사람 확인 필요 | N-P01, N-M07(#16) |
| AC-175 | F-38 | 새 단추의 비활성·눌림·툴팁·키보드 규칙 | N-U01, N-U04, N-U05, N-U06, N-U17 | N-U03, N-U04, N-U05, N-U06, N-U17 | `EditBarTests.S4_AC119_Tooltips_NameWithShortcut_AutomationNamesAndIds`<br>`StyleDialogTests.S12_AC148_Window_FocusAciOnOpen_AllAutomationIdsExist_Width560`<br>`EditBarNewButtonsTests.S4_AC173_NewButtons_ShareCommands_WithMenu_AndStartRightCommand`<br>`EditBarNewButtonsTests.S4_AC175_NewButtons_Disabled_ReadOnly_WithReason_ZoomWindowStaysEnabled`<br>`EditBarNewButtonsTests.S4_AC176_Saving_DisablesDrawingButtons_ZoomWindowStaysEnabled`<br>`EditBarNewButtonsTests.S4_AC175_Style_NeedsSelection_RotateDoesNot_ZoomBusyWhileEditing`<br>`EditBarNewButtonsTests.S4_AC118_Pressed_NewButtons_FollowCommand_ZoomWindowPressedDuringPick_StyleNeverPressed`<br>`EditBarNewButtonsTests.S4_AC119_Keyboard_ArrowsWalkAllFifteen_SkippingDisabled_EnterStartsCommand`<br>`EditBarNewButtonsTests.S4_AC175_StringDictionary_HasNoMissingKeys_ForToolsTipsErrorCodesAndLiteralKeys` | 9/9 | 통과 | N-M08(#10·#11·#12) |
| AC-176 | F-39 | 구역 줌 단추는 읽기 전용·저장 중에도 활성 | N-U04 | N-U04 | `EditBarNewButtonsTests.S4_AC175_NewButtons_Disabled_ReadOnly_WithReason_ZoomWindowStaysEnabled`<br>`EditBarNewButtonsTests.S4_AC176_Saving_DisablesDrawingButtons_ZoomWindowStaysEnabled` | 2/2 | 통과 | - |
### 3.1 시험 클래스 위치
| 클래스 | 파일 | 담당 계층 |
|---|---|---|
| `NewEditCommandTests` | `tests/IdpDrawingTool.Core.Tests/NewEditCommandTests.cs` | Core 명령(N-C01~N-C30) |
| `NewToolsTests` | `tests/IdpDrawingTool.Dwg.Tests/NewToolsTests.cs` | Dwg 반영·왕복(N-D01~N-D18) |
| `ZoomWindowTests` | `tests/IdpDrawingTool.Desktop.Tests/ZoomWindowTests.cs` | 구역 줌(N-V) |
| `InteractiveToolTests` | `tests/IdpDrawingTool.Desktop.Tests/InteractiveToolTests.cs` | 회전·원·호 도구, 단축키, 도움말(N-T, N-U07·08) |
| `StyleDialogTests` | `tests/IdpDrawingTool.Desktop.Tests/StyleDialogTests.cs` | S-12 색·선종류 창(N-U09~N-U17) |
| `EditBarTests`·`EditBarNewButtonsTests` | `tests/IdpDrawingTool.Desktop.Tests/` | 막대 15단추·구역 확대 단추·S-6(N-U01~N-U06, N-U18~N-U21) |

## 4. 계획(1.7절 110개)과 구현의 차이
시험 ID 110개 = 자동 100(Core 30·Dwg 18(+N-D19·N-D20 추가 2)·뷰 17·도구 14·막대 21) + 성능 2(N-P) + 수동 8(N-M).

| 항목 | 계획 | 실제(코드·실행) | 영향·조치 |
|---|---|---|---|
| 자동 시험 ID와 `Plan` 태그 | 100개 | 코드에 100개 전부 태그됨(Core 30·Dwg 18·뷰 17·도구 14·막대 21). **QA 실행 전에는 N-U07·N-U18이 없었다**: N-U07은 시험은 있었으나 `Plan` 태그만 빠져 있어 태그를 달았고(`InteractiveToolTests.S4_AC121_HotKeys_UsePhysicalKey_…`), N-U18은 시험이 없어 새로 만들었다(`EditBarNewButtonsTests.S4_AC158_ReadOnlyDocument_PropertyPanelHasNoEditableControls_ModelUntouched`) | 해결됨 |
| N-D10이 1.7.9 추적표에 없음 | AC 표에는 N-D10이 없고 1.7.2·회귀 목록에만 있음 | 코드는 `AC90_N_D10_…`(AC-90 태그, `Regression`). AC-121~176 56개 중 어느 AC에도 묶이지 않음 | **해결(리뷰 r1 R5)**: test-plan 1.7.9에 "AC-90·AC-91(기존)" 행을 더해 N-D10을 묶음 |
| 추적표와 `AC` 태그의 어긋남 | 1.7.9의 AC↔시험 ID | **17개 AC**에서 계획의 시험 ID 일부가 해당 AC 태그가 아닌 다른 AC 태그로 달려 있다(표 4.1). 56개 AC 모두 최소 1개 시험이 직접 태그돼 있어 AC 단위 공백은 없다 | AC별 표는 **코드의 AC 태그**를 따랐다. **해결(리뷰 r1 R5)**: test-plan 1.7.9를 코드 태그 기준으로 정정함(4.1절의 17개 AC) |
| 시험 ID↔메서드 매핑 | 한 ID = 시험 1개 이상 | `Plan` 값이 없는 시험 4개가 AC-121~176 태그를 갖고 있다: `S4_AC169_NewDrawTools_CancelActiveZoomTool_ThenStart`, `S4_AC121_Menu_HasRotateCircleArc_WithGestures_AndSameStartCommand`, `AC162_ZoomToWindow_NegativeZero_CenterIsPlusZero`, `S4_AC175_StringDictionary_HasNoMissingKeys_…`(계획에 없는 추가 시험, 문구 키 누락 검사 등) | 통과함. 계획 ID가 없는 추가 시험이라 Plan 태그는 달지 않음 |
| 배치(레이아웃) 탭 | N-V14·N-T07·N-T11·N-U04·N-U21 일부가 "배치 탭에서도 …"를 확인 | **앱에 배치 탭 UI가 아직 없다**(`src/IdpDrawingTool.Desktop/ViewModels/MainWindowViewModel.EditBar.cs` 75행 주석 "배치 탭은 아직 앱에 없어 해당 없음"). 시험은 읽기 전용·저장 불가·저장 중만 확인하고 배치 탭 부분은 **생략**(N-V14 일부 등) | AC-130·138·146·158·168·175·176의 "배치 탭" 조건은 **자동 시험으로 확인되지 않음**(6절). 배치 탭 기능이 생길 때 시험 추가 |
| 회귀 세트 이름(1.7.6·5절) | `AC83_RoundTrip_AfterEachCommand`, `AC85_EachCommand_…`, `AC86_Undo50Steps_…`, `S4_AC115~120_…`, `AC112/113_…` | 이 이름의 메서드는 **코드에 없다**. 실제 이름은 `AC85_UndoThenRedo_…`·`AC86_Undo_AtLeast50Steps_…`(Core `UndoRedoTests`), `AC83_open_save_open_…`(Dwg `RoundTripTests`), 새 명령 쪽은 `AC83_N_D17_round_trip_after_each_new_command`, N-C09·N-C13·N-C20·N-C28이 새 명령의 Undo·Redo를 확인 | AC85·AC86의 "명령 목록"이 따로 있는 시험이 repo에 없으므로 "목록에 새 명령 4개를 더한다"는 계획 항목은 적용 대상이 없었다. 5절 회귀 목록은 실제 이름으로 갱신함 |
| N-U01·N-U06·N-U08 기존 시험 갱신 | 10단추 → 15단추, 도움말 28 → 31행 | 갱신되어 통과(`S4_AC115_…`, `S4_AC119_…`, `S11_AC121_ShortcutTable_Has31Rows_…`) | 해결됨 |
| N-U18(속성 패널 직접 수정 불가) | 속성 패널에서 값을 고쳐도 도면 불변 | 속성 패널은 **표시 전용**(`PropertyRow` 레코드, 입력 컨트롤 없음)이라 "고친다"는 동작이 없다. 시험은 "읽기 전용에서 패널에 TextBox·ComboBox·CheckBox가 없고 모델·Undo·변경 표시 불변"으로 확인 | 이 대체 방식을 `[가정]`으로 둔다(근거: 패널에 편집 수단이 없는 구현). 패널 편집 기능이 생기면 값 수정 시험을 추가 |
| 수동 N-M06(원 그리기 ZWCAD 열림) | 기존 M-1 편집 반영본에 원 1개를 추가해 확인 | `docs/handoff.md` 8절 #1·#3에는 원 추가가 적혀 있지 않다(H4 파일에도 원 전용 파일 없음) | 사람이 M-1을 할 때 원 1개를 추가하도록 8절 #1에 한 줄 보완 필요(팀장) |
| 성능 N-P01·N-P02 | `PerfTests`에 시나리오 | 이전에는 자리표시 콘솔이었다. 이번에 시나리오 4개를 넣었다(7절). N-P02(구역 지정 후 그리기 포함 갱신)는 화면이 필요해 Mac에서도 측정하지 못했다 | 기준 PC(M-5, #16)에서 측정 |
| 수동 H4-3 | - | `human-check-sp7-sp10.md`에 H4-3이 없다(번호 건너뜀). 이 문서는 존재하는 H4-1·2·4·5·6만 링크 | 번호 정리는 팀장 |

### 4.1 추적표(1.7.9)와 코드 `AC` 태그가 어긋난 AC (17개)
"계획만" = 1.7.9에는 이 AC에 묶여 있으나, 그 시험 ID의 메서드에는 이 AC 태그가 없음(그 시험은 다른 AC 태그로 존재하고 통과). "코드만" = 코드 태그에는 있고 계획에는 없음.
| AC | 계획만 | 코드만 |
|---|---|---|
| AC-125 | N-C03, N-D17 | - |
| AC-126 | N-C03 | - |
| AC-130·AC-138·AC-146 | N-U04 | - |
| AC-133 | N-D17, N-U03, N-U07, N-U08 | - |
| AC-140 | N-D17, N-U03, N-U07, N-U08 | - |
| AC-148 | N-D17, N-U03, N-U07 | - |
| AC-153 | N-D14 | - |
| AC-156 | N-U11 | - |
| AC-158 | N-U04 | N-U09, N-U15 |
| AC-161 | N-U03, N-U07, N-U08 | - |
| AC-163 | N-U19 | - |
| AC-165 | N-V09 | - |
| AC-166 | N-U19 | N-V09 |
| AC-167 | N-U19 | - |
| AC-175 | N-U01 | N-U03 |
이 중 AC-130·138·146(읽기 전용에서 회전·원·호 단추·메뉴 비활성)은 UI 쪽 시험이 `S4_AC175_NewButtons_Disabled_ReadOnly_…`(AC-175·176 태그)이고 AC-130 등에는 Core(`AC130_ReadOnlySession_AllNewCommands_…`)와 Dwg(`AC130_N_D18_…`) 시험만 직접 태그돼 있다. UI 비활성은 통과로 확인됐으나 **AC 번호 태그로는 추적되지 않는다**(태그 보강 필요, 코드 동작 문제 아님).

## 5. 자동 시험으로는 확인되지 않는 것
사람 확인 목록의 원본은 `docs/handoff.md` 8절이다(여기는 번호 링크만).

| 내용 | 관련 AC | 링크 |
|---|---|---|
| ZWCAD 2024에서 3점 호·270° 호 모양, 원·호 저장 파일 열림 | AC-135, 141, 142, 145 | handoff 8.1 #9a(H4-1), 원은 #1 확장(N-M06) |
| ZWCAD에서 전 종류 회전 모양·치수 문자·속성 블록·해치 무늬, 연관 해치만 회전 | AC-125, 129, 131 | handoff 8.1 #9a(H4-2, H4-5) |
| ZWCAD에서 바뀐 색·선종류 표시, `LINETYPE`에 새 정의 없음, 치수 색(`*D` ByBlock) | AC-149, 152, 153, 157 | handoff 8.1 #9a(H4-4, H4-6) |
| Windows 실제 창: 막대 스크롤·아이콘 대비·구역 사각형·커서 모양·실제 IME에서 R·O·A·Z·고DPI·S-12 팝업·실선 안내 문구 | AC-148, 152, 163, 175 | handoff 8.2 #10~#12 |
| 기준 PC 성능 100ms: 구역 지정 후 그리기 포함 갱신, 새 편집 명령 응답(선택 1,000개) | AC-172, AC-174 | handoff 8.3 #16 |
| 배치 탭에서의 비활성·구역 줌 동작(앱에 배치 탭이 없음) | AC-130, 138, 146, 158, 168, 175, 176 | 배치 탭 구현 후 자동 시험 추가 |
| Windows에서 같은 자동 시험 852개 실행 | 전체 | handoff 8.4 #31(CI Windows 러너) |

AC-172·AC-174는 "사람 확인 필요"로 분류했다. 자동 시험이 확인한 범위: AC-172 = 구역 줌 한 번에 `SetView` 1회·계산 O(1)(`AC162_ZoomToWindow_ChangesViewExactlyOnce_AndIsConstantTime`), AC-174 = 새 명령 이름·오류에 좌표 없음·네트워크 참조 없음(`AC174_NewCommands_NoCoordinatesInNamesOrErrors_NoNetworkReference`). 100ms 응답 기준은 7절 Mac 참고 값만 있다.

## 6. 위험 영역 시험이 실제로 결함을 잡는지 확인 (N-D10 치수 이동·복사)
- 방법: 스크래치 디렉터리에 저장소 복사본을 만들어(원본 저장소는 건드리지 않음) `EntityWriter.Transforms.cs`의 `UpdateDimension`·`CloneDimension`을 수정 전(커밋 `586aab6`) 방식(`ApplyTranslation` + `UpdateBlock()`, 복사 때 `ApplyTranslation`)으로 되돌리고 `ChangeApplier`의 `FinishDimensionBlock` 호출을 뺀 뒤 `Dwg.Tests`를 빌드해 N-D10과 기존 AC-90·AC-91 시험을 실행했다. 복사본은 작업 후 삭제했다. `[가정]` 이전 커밋 파일 전체로 되돌리면 새 시험이 쓰는 `WriteContext` 등이 없어 컴파일이 안 되므로 해당 함수 본문만 되돌렸다.
- 결과: **`AC90_N_D10_all_dimension_kinds_move_and_copy_with_their_star_D_shapes`가 실패**했다. 메시지 요약: `Assert.Empty() Failure: Collection was not empty` — `DIMENSION 4C: P[4] expected (1037.5,987.75)`, `5B: P[4] expected (1137.5,987.75)`, `6A: P[1] expected (2847.72…,10…)`, `75: P[1] expected (1353.125,1007.75)`, `7E: P[1] expected (1552.5,1002.75)` 등 치수 5개에서 `*D` 내부 도형 위치가 정의점 이동량과 어긋남(`actual`은 잘림). 같은 실행에서 **기존 AC-90·AC-91 시험 11개는 모두 통과**했다. 즉 N-D10은 SP-7이 발견한 기존 결함을 실제로 잡지만, 기존 AC-90·91 시험은 이 결함을 잡지 못했다.
- 현재 저장소(수정 후)에서는 같은 시험이 통과한다(1절 실행).

## 7. 성능·메모리 회귀 (Mac 참고 값, 기준 PC 측정이 아님)
`tests/IdpDrawingTool.PerfTests`는 자리표시 콘솔이었다. 이번에 가상 5만 객체로 시나리오를 추가했다(`dotnet run -c Release --project tests/IdpDrawingTool.PerfTests -- --runs 7`). 새 기능 이전(커밋 `586aab6`의 부모)을 같은 코드로 따로 측정해 비교했다. 단위 ms, 7회, 중앙값(최소~최대).

| 시나리오 | 새 기능 이전 | 현재 | 비고 |
|---|---|---|---|
| 5만+5만 비교(약 1% 변경) | 32.4 (28.6~77.8) | 32.8 (25.6~70.1) | 변화 없음 |
| 5만 객체 `SceneIndex` 생성+첫 질의 | 90.3 (58.9~115.0) | 80.9 (57.2~118.3) | 변화 없음 |
| 편집 4번 뒤 `SceneIndex` 재생성(5만) | - | 70.9 (63.2~76.7) | 새 시나리오 |
| `RotateCommand` 1,000개(Core만) | - | 0.9 (0.4~6.0) | 화면 그리기 제외 |
| `ChangeColorLinetypeCommand` 1,000개(Core만) | - | 0.7 (0.4~13.4) | 화면 그리기 제외 |
| `AddCircleCommand`·`AddArcCommand`(Core만) | - | 0.03·약 0 | |
- 메모리: GC 총 메모리 37MB(이전)·62MB(현재, 새 시나리오 포함), 최대 작업 집합 값은 이 플랫폼에서 0으로 나와 기록하지 않음.
- 한계: Core 명령·인덱스 생성만 측정했다. **화면 그리기를 포함한 100ms(AC-172·AC-174)와 구역 줌 뒤 갱신(N-P02)은 측정하지 못했다**(창이 필요하고 실제 창 실행 금지). 기준 PC 값은 handoff 8.3 #16에서 사람이 측정한다. 이 Mac 수치는 판정 근거가 아니다.

## 8. 이번 QA에서 바꾼 시험 코드(제품 코드 변경 없음)
| 파일 | 변경 |
|---|---|
| `tests/IdpDrawingTool.Desktop.Tests/EditBarNewButtonsTests.cs` | 시험 1개 추가: `S4_AC158_ReadOnlyDocument_PropertyPanelHasNoEditableControls_ModelUntouched`(`AC-158`, `Plan N-U18`) |
| `tests/IdpDrawingTool.Desktop.Tests/InteractiveToolTests.cs` | `S4_AC121_HotKeys_UsePhysicalKey_…`에 `Plan N-U07` 태그 추가(시험 내용 변경 없음) |
| `tests/IdpDrawingTool.PerfTests/Program.cs` | 성능 시나리오 4개 추가(7절). `NEWCMD` 정의로 새 명령 시나리오를 켜고 끌 수 있다 |

발견한 제품 결함: **없음**(이번 실행에서 실패한 시험이 없고, N-D10을 수정 전 코드에 돌렸을 때만 실패 — 의도한 확인).

## 9. `[가정]`
- AC별 결과는 시험 메서드의 `AC` 태그 기준이다. 계획 추적표와 다르면 실제를 따랐고 4.1절에 차이를 적었다.
- "사람 확인 필요"는 합격 기준이 기준 PC 성능인 AC-172·AC-174로 한정했다(2절).
- N-U18은 속성 패널이 표시 전용인 구현에 맞춰 "편집 컨트롤 없음 + 모델 불변"으로 시험했다(4절).
- 수동 링크의 handoff 번호는 8절 표의 #번호(9a·10~12·16·31)로, H4-n은 `docs/spikes/human-check-sp7-sp10.md`의 번호다.
