# 테스트 계획

상태: 작성 중 (개발 전 계획 작성 완료 2026-12-12. 테스트 코드 작성·실행 후 결과를 채우면 완료)

> 기본 모드로 작성했다. 입력: `docs/requirements.md`(승인됨), `docs/architecture.md`(승인됨, 2026-12-12 승인 후 보완 커밋 41203fb 반영), `docs/spikes/spike-plan.md`(승인됨, 6cecf11 반영), `docs/ui-guide.md`(승인됨, 승인 후 보완 커밋 fbf65e6 반영: `confirm.closeViewForCompare*`, `inline.*`), 스킬 `cad-acadsharp`, `stack-avalonia`.
> 서비스 유형이 **데스크톱 독립 앱**이라 `docs/api/openapi.yaml`, `docs/db-design.md`가 없다. API 계약 테스트 대신 **Core 계약·아키텍처 테스트**(3절), DB 방언 위험 대신 **플랫폼·라이브러리 위험**(7절)을 둔다.
> 판단이 필요한 기대값은 `[가정]`과 근거를 적었고, 12절에 열린 질문으로 모았다. `[스파이크 의존]`은 SP-n 결과에 따라 기대값이 바뀔 수 있는 테스트다.

## 0. 대상과 규칙

### 0.1 대상 인수 조건
- 유효 AC **96개**: AC-1~AC-91, AC-93, AC-97, AC-99, AC-105, AC-106.
- 폐기 AC는 매핑하지 않는다: AC-92, AC-94~AC-96, AC-98, AC-100~AC-104(1차 제외, 다음 단계 후보).

### 0.2 테스트 종류와 프로젝트 (architecture 11·13절)
| 약어 | 종류 | 프로젝트 / 수단 | 실행 위치 |
|---|---|---|---|
| 단위 | Core 단위 | `tests/IdpDrawingTool.Core.Tests` (xUnit). 모델을 코드(빌더)로 만들어 파일 없이 | Mac, CI Mac·Windows |
| 통합 | 어댑터 통합 | `tests/IdpDrawingTool.Dwg.Tests` (xUnit + `tests/fixtures/`) | Mac, CI Mac·Windows |
| 왕복 | 읽기→저장→읽기 | `Dwg.Tests` 안 `RoundTrip` 범주 | Mac, CI Mac·Windows |
| UI | UI Headless | `tests/IdpDrawingTool.Desktop.Tests` (Avalonia.Headless.XUnit). 화면 흐름 = E2E 대체 | Mac, CI Mac·Windows |
| 성능 | 측정 | `tests/IdpDrawingTool.PerfTests` 콘솔 + FixtureGen | 기준 PC(Windows). Mac 값은 참고 |
| 수동 | 사람 확인 | 10절 수동 확인 목록(M-n) | 회사 PC, Windows PC |

- `Viewport`·`SyncedViewport`(architecture 5.7)가 Core에 있으면 Core.Tests, Desktop에 있으면 Desktop.Tests에서 순수 단위 테스트로 둔다(화면 띄우지 않음). 아래 표에서는 "단위(뷰포트)"로 적는다.

### 0.3 이름·추적 규칙
- 메서드 이름: `AC{n}_{대상}_{조건}_{기대}`. 화면 테스트는 앞에 화면 ID: `S4_AC21_ToggleLayerVisibility_HidesImmediately`.
- 특성(Trait): `[Trait("AC", "AC-21")]`, `[Trait("Screen", "S-4")]`, `[Trait("Category", …)]`.
- Category 값: `Regression`(5절, 매번), `RoundTrip`, `Compat`(호환성 세트), `WindowsOnly`, `Perf`(CI 기본 제외), `Fuzz`(야간), `SpikeDependent`, `Security`.
- 표의 테스트 이름은 계획 단계 이름이다. 구현 때 같은 접두어(`AC{n}_`)를 유지하면 뒤 부분은 바꿀 수 있다.

## 1. 인수 조건 ↔ 테스트 매핑
상태 값: 미작성 / 작성 / 통과 / 실패 / 미검증 / 폐기. 지금은 모두 **미작성**(테스트 코드 없음).
"수동" 열의 M-n은 10절 수동 확인 목록 번호다.

### 1.1 보기 (F-1~F-12)
| 인수 조건 ID | 화면 ID | 테스트 이름 | 종류 | 프로젝트 | 수동 | 상태 |
|---|---|---|---|---|---|---|
| AC-1 | S-1, S-4 | `AC1_Open_FxBasic_AllModelSpaceEntitiesLoaded`<br>`S1_AC1_CtrlO_SelectFile_OpensAndZoomsExtents` | 통합, UI | Dwg, Desktop | - | 미작성 |
| AC-2 | S-1, S-4 | `S1_AC2_DropSingleDwg_SameResultAsOpen`<br>`S4_AC2_DropMultipleFiles_OpensFirst_ShowsMultiDropNotice`<br>`S4_AC2_DropNonDwg_Ignored_ShowsNotice` | UI | Desktop | M-4 (탐색기 끌기) | 미작성 |
| AC-3 | S-2 | `S2_AC3_OpenInProgress_ShowsStagesAndCancel`<br>`S2_AC3_OpenInProgress_UiThreadProcessesInputWithin100ms` (가짜 서비스로 열기를 멈춰 둠) | UI | Desktop | M-4 (창 이동) | 미작성 |
| AC-4 | S-2, S-1, S-4 | `AC4_OpenAsync_Cancelled_ReturnsCancelled_NoDocument`<br>`S2_AC4_CancelOpen_FromStart_ReturnsToS1`<br>`S2_AC4_CancelOpen_WithPreviousDrawing_KeepsPrevious` | 통합, UI | Dwg, Desktop | - | 미작성 |
| AC-5 | - | `AC5_OpenAndClose_SourceSha256AndLastWriteUnchanged` (호환성 세트 전 파일) | 통합 | Dwg | - | 미작성 |
| AC-6 | S-3 | `AC6_Open_OtherProcessHoldsReadWriteShare_Succeeds`<br>`AC6_Open_ExclusiveLock_ReturnsFileLocked` `[WindowsOnly]`<br>`S3_AC6_FileLocked_ShowsLockedMessage_AppStillUsable` | 통합, UI | Dwg, Desktop | M-4 (ZWCAD가 연 파일) | 미작성 |
| AC-7 | S-4, S-7 | `S4_AC7_OpenAnother_NoChanges_ReplacesDrawing`<br>`S4_AC7_OpenAnother_WithChanges_ShowsUnsavedConfirm` | UI | Desktop | - | 미작성 |
| AC-8 | S-4 | `AC8_Read_FxBasic_TwelveKinds_CoordinatesMatchExpectedJson`<br>`AC8_DisplayList_EachKind_ScreenTransformMatchesWorld`<br>`AC8_Spline_ApproximationWithinScreenTolerance`<br>`AC8_Hatch_BoundaryOutline_SolidFilled`<br>`AC8_Dimension_DrawsAnonymousBlock` / `AC8_Dimension_MissingBlock_DrawsDefinitionLines`<br>`S4_AC8_FxBasic_ScreenshotMatchesBaseline` | 통합, 단위, UI | Dwg, Core, Desktop | M-6 (ZWCAD 화면과 눈 비교) | 미작성 |
| AC-9 | S-4 | `AC9_NestedInsert_ThreeLevels_CumulativeTransform` (축척·회전·음수 축척)<br>`AC9_Read_FxNested_InsertTransformsMatchExpected`<br>`AC9_BlockCycle_Broken_NoStackOverflow` / `AC9_NestingDepthOver32_Stopped` | 단위, 통합 | Core, Dwg | M-6 | 미작성 |
| AC-10 | S-4 | `AC10_ColorResolver_ByLayer_UsesLayerColor`<br>`AC10_ColorResolver_ByBlock_UsesInsertColor`<br>`AC10_ColorResolver_Aci1To255_MatchesStandardTable`<br>`AC10_ColorResolver_TrueColor` / `AC10_ColorResolver_ByBlockAtTopLevel_AsAci7` `[가정]` | 단위 | Core | - | 미작성 |
| AC-11 | S-4 | `AC11_VisibilityFilter_OffOrFrozenLayer_NotInDisplayList`<br>`AC11_BlockContentOnFrozenLayer_Hidden` | 단위 | Core | - | 미작성 |
| AC-12 | S-4 | `AC12_Read_FxKorean_TextEqualsSource` (AC1015·AC1018·AC1032, 코드 페이지)<br>`S4_AC12_BundledFont_ContainsAllHangulGlyphsInFixture` | 통합, UI | Dwg, Desktop | M-6 | 미작성 `[스파이크 의존 SP-4]` |
| AC-13 | S-4 | `AC13_Viewport_FarCoordinates_MaxZoom_ScreenErrorBelowHalfPixel`<br>`AC13_Read_FxFar_CoordinatesExact`<br>`S4_AC13_FxFar_MaxZoom_Pan1px_NoJitterInScreenshot` | 단위(뷰포트), 통합, UI | Core/Desktop, Dwg, Desktop | M-6 | 미작성 |
| AC-14 | S-4, S-11 | `AC14_DisplayList_DashedLinetype_DrawnSolid`<br>`S11_AC14_HelpDisplayLimits_ShowsSolidSubstitution` | 단위, UI | Core, Desktop | - | 미작성 |
| AC-15 | S-4 | `AC15_ZoomAt_CursorWorldPointStaysFixed` (1.2배 단계, 확대 한계 1e-6~1e6)<br>`S4_AC15_Wheel_ZoomsAtCursor` | 단위(뷰포트), UI | Core/Desktop, Desktop | - | 미작성 |
| AC-16 | S-4 | `AC16_Pan_MovesInDragDirection`<br>`S4_AC16_MiddleDrag_Pans` / `S4_AC16_SpaceLeftDrag_Pans` | 단위(뷰포트), UI | Core/Desktop, Desktop | - | 미작성 |
| AC-17 | S-4 | `AC17_ZoomExtents_AllVisibleEntitiesInView`<br>`AC17_ZoomExtents_EmptyDrawing_NoNaN`<br>`S4_AC17_Home_MiddleDoubleClick_ToolbarButton_ZoomExtents` | 단위(뷰포트), UI | Core/Desktop, Desktop | - | 미작성 |
| AC-18 | S-4 | `S4_AC18_PointerMove_StatusBarShowsWorldXY_WithDrawingPrecision` (LUPREC 0·3·8)<br>`S4_AC18_PointerLeavesCanvas_ShowsDash` | UI | Desktop | - | 미작성 |
| AC-19 | S-4 | `AC19_FxPerf_ZoomPan_FrameTimeP95` (8절 측정) | 성능 | Perf | M-5 (기준 PC) | 미작성 `[스파이크 의존 SP-3]` |
| AC-20 | S-4 | `S4_AC20_LayerPanel_ListsAllLayers_NameColorOnFrozenLocked` (자연 정렬 포함) | UI | Desktop | - | 미작성 |
| AC-21 | S-4 | `S4_AC21_ToggleLayerVisibility_HidesAndShowsImmediately` (표시 목록 항목 수 + 스크린샷) | UI | Desktop | - | 미작성 |
| AC-22 | S-4 | `AC22_ViewVisibility_NotPartOfModel`<br>`S4_AC22_HideLayer_SaveReopen_LayerOnStateUnchanged` | 단위, UI+왕복 | Core, Desktop | - | 미작성 |
| AC-23 | S-4 | `AC23_Pick_Within5px_Selects` / `AC23_Pick_At5_01px_NotSelected`<br>`AC23_Pick_Overlapping_SelectsTopmostByDrawOrder`<br>`S4_AC23_Click_HighlightsSelection`<br>`S4_AC23_Scaling150_TolIs7_5PhysicalPx` | 단위, UI | Core, Desktop | M-4 (배율 150%) | 미작성 |
| AC-24 | S-4 | `AC24_Window_LeftToRight_OnlyFullyInside` (경계 위는 포함 `[가정]`)<br>`AC24_Window_InsertUsesBlockInnerGeometry` | 단위 | Core | - | 미작성 |
| AC-25 | S-4 | `AC25_Crossing_RightToLeft_IntersectingOrInside`<br>`AC25_Crossing_LineThroughWindowEndpointsOutside_Selected`<br>`AC25_Crossing_WindowInsideCircleNotTouching_NotSelected` `[가정]` | 단위 | Core | - | 미작성 |
| AC-26 | S-4 | `AC26_SelectionSet_Remove_ShiftClick`<br>`S4_AC26_Esc_Idle_ClearsSelection`<br>`S4_AC26_Esc_DuringCommand_CancelsCommand_KeepsSelection` | 단위, UI | Core, Desktop | - | 미작성 |
| AC-27 | S-4 | `AC27_LockedLayer_NotSelectedByClickWindowCrossing`<br>`AC27_OffFrozenPanelHidden_NotSelectable`<br>`AC27_EditCommand_LockedHandles_ExcludedByCore`(UI 우회 호출)<br>`S4_AC27_ClickLocked_ShowsLockedPickStatus` | 단위, UI | Core, Desktop | - | 미작성 |
| AC-28 | S-4 | `S4_AC28_SingleSelection_ShowsCommonAndKindProperties` (Theory: 선·원·호·폴리선·문자·블록 참조·치수)<br>`AC28_PolylineLength_WithBulge` | UI, 단위 | Desktop, Core | - | 미작성 |
| AC-29 | S-4 | `S4_AC29_MultiSelection_ShowsCountAndPerKindCounts` | UI | Desktop | - | 미작성 |
| AC-30 | S-4 | `S4_AC30_PropertyPanel_ReadOnly_ModelUnchanged_NotDirty` | UI | Desktop | - | 미작성 |
| AC-31 | S-3 | `AC31_Probe_AC1014_AC1012_AC1009_UnsupportedVersion`<br>`AC31_Probe_UnknownHeader_UnsupportedVersionUnknown`<br>`AC31_Probe_ReadsHeaderOnly` (헤더 뒤 무작위 바이트여도 UnsupportedVersion)<br>`S3_AC31_ShowsFileVersionAndSupportedRange_AppContinues` | 통합, UI | Dwg, Desktop | - | 미작성 |
| AC-32 | S-3 | `AC32_Open_FxBad_ReturnsCorruptFile` (Theory: 50%·90% 자름, 텍스트 파일, 0바이트, 헤더만 AC1032)<br>`AC32_Open_MutatedFiles_NoProcessCrash` `[Fuzz]`<br>`S3_AC32_CorruptFile_ShowsMessage_NextOpenSucceeds` | 통합, UI | Dwg, Desktop | - | 미작성 `[스파이크 의존 SP-5]` |
| AC-33 | S-3, S-4 | `AC33_Open_FxUnsupported_SkippedEntitiesCountedByKind_OthersLoaded`<br>`S4_AC33_NoticeBar_ShowsSkippedKindsAndCounts` | 통합, UI | Dwg, Desktop | - | 미작성 |
| AC-34 | S-3, S-5 | `AC34_Probe_Exactly200MB_NoWarning` / `AC34_Probe_200MBPlus1Byte_FileTooLarge` (희소 파일)<br>`S3_AC34_LargeFile_Continue_Opens` / `S3_AC34_LargeFile_Cancel_ReturnsPrevious` / `S3_AC34_DefaultButtonIsCancel`<br>`S5_AC34_LargeFile_InlineWarning_CompareEnabled_OpensWithAccepted` | 통합, UI | Dwg, Desktop | - | 미작성 |
| AC-35 | S-3 | `AC35_OpenOptions_DefaultTimeout_120s`<br>`AC35_Open_TimeoutExceeded_ReturnsOpenTimeout_PreviousKept` (시간 제한 200ms 주입 + 느린 가짜 읽기)<br>`S3_AC35_Timeout_ShowsMessage_AppContinues` | 단위, 통합, UI | Core, Dwg, Desktop | - | 미작성 `[스파이크 의존 SP-5]` |
| AC-36 | S-3 | `S3_AC36_ErrorDialog_NoExceptionMessageStackOrFullPath` (모든 ErrorCode)<br>`AC36_ErrorLog_HasCodeAndStack_FileNameOnly_NoTextContent` | UI, 통합 | Desktop, Dwg | - | 미작성 |
| AC-37 | S-4 | `AC37_Open_FxXref_ExternalReferencesFileNamesOnly_NotDrawn`<br>`S4_AC37_NoticeBar_ShowsXrefCountAndNames` | 통합, UI | Dwg, Desktop | - | 미작성 |
| AC-38 | S-4 | `AC38_Read_FxLayout_LayoutsWithPaperSpaceEntities`<br>`S4_AC38_LayoutTab_ShowsPaperSpace_EditingDisabled_NoticeShown` | 통합, UI | Dwg, Desktop | - | 미작성 |
| AC-39 | S-4 | `AC39_Distance_ReturnsDistanceDxDy` (3-4-5, 음수 Δ, 같은 점=0, 원거리 좌표)<br>`S4_AC39_MeasureDistance_FormatsWithDrawingPrecision` | 단위, UI | Core, Desktop | - | 미작성 |
| AC-40 | S-4 | `AC40_Angle_VertexTwoPoints` (0·45·90·180°, 범위 0~180)<br>`AC40_Angle_TwoLines` (평행=0)<br>`AC40_Angle_CoincidentPoints_ReturnsUndefined` `[가정]`<br>`S4_AC40_MeasureAngle_ByLinesButton` | 단위, UI | Core, Desktop | - | 미작성 |
| AC-41 | S-4 | `AC41_Area_ClosedPolyline_AreaPerimeter` (사각형, 벌지 반원)<br>`AC41_Area_Circle_PiR2`<br>`AC41_Area_OpenPolylineOrLine_NotClosed`<br>`S4_AC41_NotClosed_ShowsPromptError` | 단위, UI | Core, Desktop | - | 미작성 |
| AC-42 | S-1 | `AC42_RecentFiles_AddMovesToTop_Max10`<br>`AC42_RecentFiles_DuplicateCaseInsensitive_MovedNotDuplicated`<br>`S1_AC42_RecentList_PersistsAfterRestart` (임시 설정 폴더) | 단위, UI | Desktop | - | 미작성 |
| AC-43 | S-1 | `S1_AC43_RecentMissingFile_ShowsNotFoundRecent_RemovesItem` | UI | Desktop | - | 미작성 |
| AC-44 | S-4 | `AC44_FontResolver_UnmappedShx_UsesDefaultFont`<br>`AC44_FontResolver_MappedShx_UsesMapping`<br>`AC44_FontResolver_TrueTypeNotInstalled_UsesDefault` `[가정]` | 단위 | Core | - | 미작성 `[스파이크 의존 SP-4]` |
| AC-45 | S-9 | `AC45_FontResolver_Report_ListsFontsAndResult`<br>`S9_AC45_FontReport_SortedDefaultMappedTrueType`<br>`S9_AC45_NoTextStyles_ShowsEmpty` | 단위, UI | Core, Desktop | - | 미작성 |
| AC-46 | S-8, S-9 | `S8_AC46_AddMapping_ReopenDrawing_Applied`<br>`S8_AC46_Mapping_PersistsAfterRestart`<br>`S9_AC46_AddSelectedMapping_OpensS8WithName` | UI | Desktop | - | 미작성 |
| AC-47 | S-4, S-8 | `AC47_ColorResolver_Aci7_InvertsWithBackground`<br>`S4_AC47_CtrlB_TogglesImmediately_PersistsAfterRestart` | 단위, UI | Core, Desktop | - | 미작성 |

### 1.2 비교 (F-13~F-18)
| 인수 조건 ID | 화면 ID | 테스트 이름 | 종류 | 프로젝트 | 수동 | 상태 |
|---|---|---|---|---|---|---|
| AC-48 | S-5, S-6 | `S5_AC48_SelectAAndB_Compare_OpensResultWorkspace` | UI | Desktop | - | 미작성 |
| AC-49 | S-5 | `S5_AC49_SwapAB_SwapsPaths_KeepsOptions_ReprobesBoth`<br>`AC49_CompareSwapped_AddedDeletedInverted_ChangedSame` | UI, 단위 | Desktop, Core | - | 미작성 |
| AC-50 | S-5 | `S5_AC50_SamePath_ShowsSameFile_CompareDisabled` (대소문자 차이, `..`, 상대 경로)<br>`AC50_PathNormalization_EquivalentPathsEqual` | UI, 단위 | Desktop | - | 미작성 |
| AC-51 | S-3, S-5 | `S5_AC51_BCorrupt_ShowsTargetBAndReason_ReturnsToS5_FieldErrorBorder`<br>`S5_AC51_AUnsupportedVersionAtOpenTime_ShowsTargetA` (Probe 뒤 파일이 바뀐 경우) | UI | Desktop | - | 미작성 |
| AC-52 | S-2, S-5 | `S2_AC52_CompareCancel_ReturnsToS5_StatusCancelled`<br>`AC52_CompareAsync_CancellationHonored` | UI, 단위 | Desktop, Core | - | 미작성 |
| AC-53 | - | `AC53_Compare_SourcesSha256AndLastWriteUnchanged` | 통합 | Dwg | - | 미작성 |
| AC-54 | S-6 | `AC54_Compare50kPlus50k_Under30s` (8절) | 성능 | Perf | M-5 | 미작성 |
| AC-55 | S-6 | `AC55_Classify_AddedDeletedChangedUnchanged` | 단위 | Core | - | 미작성 |
| AC-56 | S-6 | `AC56_SameHandleSameKind_Matched`<br>`AC56_SameHandleDifferentKind_NotMatched_DeletedAndAdded`<br>`AC56_HandleChangedIdenticalCopy_GeometryFallbackUnchanged`<br>`AC56_GeometryFallback_NeverProducesChanged`<br>`AC56_GeometryFallback_DifferentLayer_NotMatched`<br>`AC56_GeometryFallback_Duplicates_OneToOneByHandleOrder` | 단위 | Core | M-2 (ZWCAD 핸들 유지) | 미작성 `[스파이크 의존 SP-2]` |
| AC-57 | S-6 | `AC57_EachProperty_ChangeRecordedWithKey` (Theory: 기하, 반지름, 레이어, 색, 선종류, 문자 내용, 문자 높이, 블록 이름, 삽입점, 축척, 회전, 속성값)<br>`AC57_MultipleChanges_AllRecorded` | 단위 | Core | - | 미작성 |
| AC-58 | S-6 | `AC58_DiffBelowTolerance_Same` (0.0009)<br>`AC58_DiffEqualTolerance_Same` (0.001, `[가정]` 상대 오차 1e-12 허용)<br>`AC58_DiffAboveTolerance_Changed` (0.0011)<br>`AC58_ArcAngle_ComparedViaEndpoints` `[가정]` | 단위 | Core | - | 미작성 |
| AC-59 | S-6 | `AC59_DrawOrderOnly_ZeroDiffs`<br>`AC59_FxCmpOrder_StorageOrderOnly_ZeroDiffs` | 단위, 통합 | Core, Dwg | - | 미작성 |
| AC-60 | S-6 | `AC60_PaperSpaceEntities_NotCompared_FlagSet`<br>`S6_AC60_ShowsPaperSpaceIgnoredLabel` | 단위, UI | Core, Desktop | - | 미작성 |
| AC-61 | S-6 | `AC61_BlockDefinitionChanged_InsertChanged_WithBlockDefinitionKey`<br>`AC61_NestedBlockChanged_PropagatesToOuterInsert`<br>`AC61_AnonymousDimensionBlock_NotPropagated` | 단위 | Core | - | 미작성 |
| AC-62 | S-6 | `AC62_GoldenPairs_ResultEqualsExpectedJson` (FX-CMP-GOLD 전 쌍, 누락 0·오탐 0)<br>`AC62_FxRev_ResultEqualsHumanAnswerList` (ZWCAD 개정본) | 통합 | Dwg (+Core) | M-3 (FX-REV 제작) | 미작성 |
| AC-63 | S-6 | `AC63_DiffStyleMap_StatusToColorPerCanvas`<br>`S6_AC63_SideBySide_HeadersAndLegends`<br>`S6_AC63_Screenshot_MatchesBaseline` | 단위, UI | Core/Desktop, Desktop | - | 미작성 |
| AC-64 | S-6 | `S6_AC64_CountsEqualDiffListPerKind_AfterExcludedLayers` | UI | Desktop | - | 미작성 |
| AC-65 | S-6 | `S6_AC65_ToggleKind_HidesInBothCanvases` (체크 상자, Ctrl+1~4)<br>`S6_AC65_ToggledOffKind_HiddenInList` `[가정]` | UI | Desktop | - | 미작성 |
| AC-66 | S-6 | `S6_AC66_ClickChangedOnA_HighlightsBothAndSelectsRow`<br>`S6_AC66_ClickUnchanged_NoAction` | UI | Desktop | - | 미작성 |
| AC-67 | S-6 | `AC67_SyncedViewport_SharedCenterAndScale`<br>`S6_AC67_ZoomPanExtentsOnEitherSide_RangeDiffWithin1Px` (배율 100%·150%, 홀수 폭) | 단위(뷰포트), UI | Core/Desktop, Desktop | M-4 (실제 Windows 배율) | 미작성 |
| AC-68 | S-6 | `S6_AC68_NoDiffs_ShowsNoDifferences`<br>`S6_AC68_OnlyLayerDiffs_ShowsLayerOnlyMessage` | UI | Desktop | - | 미작성 |
| AC-69 | S-6 | `AC69_ChangeSummary_Format` (반지름, 레이어, 문자 20자 생략, 위치 이동, 블록 정의 변경, "외 N개")<br>`S6_AC69_DiffList_ColumnsPerRow` | 단위, UI | Core, Desktop | - | 미작성 |
| AC-70 | S-6 | `S6_AC70_SelectRow_BothViewsFitObject_HighlightPerKind` (삭제=A, 추가=B, 변경=양쪽, 최소 표시 크기) | UI | Desktop | - | 미작성 |
| AC-71 | S-6 | `S6_AC71_FilterByKindAndLayer_OnlyMatchingRows`<br>`S6_AC71_FilterNoMatch_ShowsEmptyFilter` | UI | Desktop | - | 미작성 |
| AC-72 | S-6 | `S6_AC72_F8_ShiftF8_FollowFilteredOrder`<br>`S6_AC72_WrapAround_ShowsWrapStatus` | UI | Desktop | - | 미작성 |
| AC-73 | S-5, S-6 | `AC73_Moved0_01_Tolerance0_001_Changed`<br>`AC73_Moved0_01_Tolerance0_1_Unchanged`<br>`S5_AC73_ChangeTolerance_Rerun_NewResult` | 단위, UI | Core, Desktop | - | 미작성 |
| AC-74 | S-5, S-6 | `AC74_ExcludedLayer_RemovedFromResultsAndCounts`<br>`AC74_ExcludedOnEitherSide_Removed` `[가정]`<br>`AC74_ExcludedLayer_CaseInsensitive` | 단위 | Core | - | 미작성 |
| AC-75 | S-5 | `AC75_GeometryOnly_ColorLinetypeDiff_Unchanged`<br>`AC75_GeometryOnly_LayerDiff_StillChanged` `[가정]` | 단위 | Core | - | 미작성 |
| AC-76 | S-6 | `AC76_Csv_HeaderColumns_Utf8Bom_KoreanReadBack`<br>`AC76_Csv_QuotesCommasNewlines_Escaped`<br>`AC76_Csv_FormulaInjection_Prefixed` (`= + - @`)<br>`S6_AC76_Export_FullListRegardlessOfFilter` `[가정]` / `S6_AC76_ExportReadOnlyTarget_ShowsExportError` | 단위, UI | Core, Desktop | M-4 (엑셀에서 열기) | 미작성 |
| AC-105 | S-6 | `AC105_LayerDiffs_AddDeleteColorLinetypeOnFrozenLocked`<br>`AC105_HeaderSettingsChanged_NotReported`<br>`S6_AC105_LayerDiffTab_RowsAndEmptyMessage` | 단위, UI | Core, Desktop | - | 미작성 |
| AC-106 | S-6 | `S6_AC106_PointerMoveOnA_SyncCursorOnBAtSameWorldPoint`<br>`S6_AC106_PointerLeavesBoth_SyncCursorRemoved` | UI | Desktop | - | 미작성 |

### 1.3 편집 공통 (F-19~F-21)
| 인수 조건 ID | 화면 ID | 테스트 이름 | 종류 | 프로젝트 | 수동 | 상태 |
|---|---|---|---|---|---|---|
| AC-77 | S-4, S-7 | `S4_AC77_FirstEdit_TitleAsterisk`<br>`S4_AC77_UndoToSavedPoint_AsteriskCleared`<br>`S7_AC77_CloseOrOpenWithChanges_SaveDontSaveCancel` (각 버튼 결과, 기본 버튼=저장, Esc=취소)<br>`S7_AC77_SaveFails_OriginalActionAborted` | UI | Desktop | - | 미작성 |
| AC-78 | S-7 | `AC78_Save_SourceVersionWritable_SavedInSameVersion` (WritableVersions 전부)<br>`AC78_Save_SourceNotWritable_NeedsVersionChoice`<br>`S7_AC78_VersionDialog_DefaultIsDefaultSaveVersion` | 왕복, UI | Dwg, Desktop | M-1 | 미작성 `[스파이크 의존 SP-1]` |
| AC-79 | S-7 | `AC79_SafeFileSaver_FailAtWrite/Flush/Verify/Replace_OriginalSha256Unchanged_TempRemoved` (Theory, 실패 주입)<br>`S7_AC79_SaveFailed_ShowsMessage` | 단위, UI | Core, Desktop | - | 미작성 |
| AC-80 | S-7 | `AC80_FirstOverwrite_CreatesBakWithOriginalContent`<br>`AC80_SecondSaveSameSession_BakUnchanged`<br>`AC80_ExistingBak_Overwritten` `[가정]`<br>`AC80_SaveAs_NoBak` | 단위 | Core | - | 미작성 |
| AC-81 | S-7 | `AC81_Overwrite_UnreadInfo_NeedsConfirmation`<br>`S7_AC81_LossWarning_SaveAsDefault_SaveAnyway_Cancel`<br>`S7_AC81_SaveAs_NoLossWarning`<br>`S7_AC81_AfterSaveAnyway_NotAskedAgainSameCount` `[가정]` | 통합, UI | Dwg, Desktop | - | 미작성 `[스파이크 의존 SP-1]` |
| AC-82 | S-7 | `AC82_SaveAs_NewFileCreated_OriginalUnchanged`<br>`S7_AC82_SaveAs_TitleRecentAndEditTargetBecomeNewPath`<br>`S7_AC82_SaveAs_NoExtension_AppendsDwg` | 통합, UI | Dwg, Desktop | - | 미작성 |
| AC-83 | - | `AC83_RoundTrip_NoEdit_CountKindCoordsLayersHandlesEqual` (호환성 세트 × WritableVersions)<br>`AC83_RoundTrip_AfterEachCommand_ReopensAsEdited` (6개 명령)<br>`AC83_RoundTrip_UntouchedEntities_CoordinatesBitIdentical` | 왕복 | Dwg | M-1 | 미작성 `[스파이크 의존 SP-1]` |
| AC-84 | - | (자동 없음) | 수동 | - | **M-1** | 미작성 |
| AC-85 | S-4 | `AC85_EachCommand_Undo_RestoresModel_Redo_Reapplies` (Theory: 삭제·이동·복사·선·문자·레이어 변경)<br>`S4_AC85_CtrlZ_CtrlY_CtrlShiftZ` | 단위, UI | Core, Desktop | - | 미작성 |
| AC-86 | S-4 | `AC86_Undo50Steps_AllRestored`<br>`AC86_Capacity100_OldestDropped`<br>`AC86_UndoAfterSave_Works_BecomesDirty` | 단위 | Core | - | 미작성 |
| AC-87 | S-4 | `AC87_Snap_EndpointMidpoint_Within10px`<br>`AC87_Snap_Beyond10px_None`<br>`AC87_Snap_MultipleCandidates_NearestWins`<br>`AC87_Snap_InsideBlock_TransformedPoints`<br>`AC87_Snap_CircleAndFullEllipse_NoCandidates`<br>`AC87_Snap_ArcAndBulgeSegment_EndAndMid`<br>`AC87_Snap_MidpointDisabled_OnlyEndpoint`<br>`S4_AC87_Marker_ShowsKind_ClickUsesExactCoordinate` | 단위, UI | Core, Desktop | - | 미작성 |
| AC-88 | S-4 | `S4_AC88_F3_TogglesSnapImmediately_ButtonAndStatusBar`<br>`S4_AC88_ToolbarSnapChange_NotWrittenToSettings` (세션 한정, architecture 5.8) | UI | Desktop | - | 미작성 |

### 1.4 편집 1차 범위 (F-22~F-32 중 유효)
| 인수 조건 ID | 화면 ID | 테스트 이름 | 종류 | 프로젝트 | 수동 | 상태 |
|---|---|---|---|---|---|---|
| AC-89 | S-4 | `AC89_Delete_RemovesEntities`<br>`AC89_DeleteSaveReopen_Absent`<br>`S4_AC89_DeleteKey_ShowsDeletedStatus` | 단위, 왕복, UI | Core, Dwg, Desktop | - | 미작성 |
| AC-90 | S-4 | `AC90_Move_EachKind_GeometryDisplaced_OtherPropertiesSame` (Theory: 12종)<br>`AC90_MoveSaveReopen_Displaced`<br>`S4_AC90_Move_BaseTarget_And_AtDxDy`<br>`S4_AC90_NonMovableKinds_ExcludedWithWarning` `[스파이크 의존 SP-6]` | 단위, 왕복, UI | Core, Dwg, Desktop | M-1 (편집 반영 파일) | 미작성 |
| AC-91 | S-4 | `AC91_Copy_NewUniqueHandles_SameProperties_OriginalUnchanged`<br>`AC91_Copy_InsertWithAttributes_AttribNewHandles`<br>`AC91_CopySaveReopen_NoHandleCollision_HandSeedUpdated`<br>`S4_AC91_Copy_SelectsNewCopies` | 단위, 왕복, UI | Core, Dwg, Desktop | M-1 | 미작성 `[스파이크 의존 SP-2, SP-6]` |
| AC-93 | S-4 | `AC93_AddLine_OnCurrentLayer`<br>`S4_AC93_LineTool_ContinuousSegments_OneUndoEach`<br>`S4_AC93_ZeroLength_ShowsZeroLineError` | 단위, UI | Core, Desktop | - | 미작성 |
| AC-97 | S-10 | `AC97_EditText_OnlyContentChanges` (TEXT, 서식 없는 MTEXT, 서식 있는 MTEXT 원문)<br>`AC97_EditTextKorean_SaveReopen_Intact`<br>`S10_AC97_DoubleClickOrF2_OpensEditor`<br>`S10_AC97_UnchangedContent_NoCommand` | 단위, 왕복, UI | Core, Dwg, Desktop | M-4 (한글 IME) | 미작성 |
| AC-99 | S-4 | `AC99_ChangeLayer_OnlyLayerChanges`<br>`AC99_SetCurrentLayer_NewLinesGoThere_NotUndoable`<br>`AC99_ChangeLayer_ToLockedLayer_Allowed` `[가정]`<br>`AC99_CurrentLayer_SavedAsClayer` `[가정]`<br>`S4_AC99_CtrlL_PickerPopup_StatusMessage` | 단위, 왕복, UI | Core, Dwg, Desktop | - | 미작성 |

- **매핑되지 않은 인수 조건: 없음.** 유효 AC 96개 모두 매핑했다.
- 자동 테스트가 있는 AC: **95개**. 수동으로만 확인하는 AC: **1개(AC-84)**.
- 자동 테스트 + 수동 보완이 필요한 AC: **15개** — AC-2, AC-3, AC-6, AC-8, AC-9, AC-12, AC-13, AC-19, AC-23, AC-54, AC-56, AC-62, AC-67, AC-76, AC-97 (+ AC-78·AC-83·AC-90·AC-91은 M-1에서 ZWCAD 열림을 함께 확인).
- 기준 PC에서 측정해야 판정할 수 있는 AC: AC-19, AC-54(Mac·CI 값은 참고).

### 1.5 AC 밖 설계 항목 시험 (architecture 승인 후 보완, 2026-12-12)
AC에 직접 없지만 architecture 5.2·5.8·9.1이 정한 동작이다. 관련 AC를 이름에 붙인다.

**(a) 설정 저장·복원 (architecture 5.8)**
| 테스트 이름 | 종류 | 기대 |
|---|---|---|
| `AC46_SettingsStore_Roundtrip_AllFields` | 단위 | 모든 `AppSettings` 필드가 저장 후 같은 값으로 읽힘 |
| `AC46_Settings_MissingFile_DefaultsUsed` | 단위 | 기본값: 배경 Black, 허용 오차 0.001, GeometryOnly false, Snap Enabled·Endpoint·Midpoint 모두 true, LayerPanel 240, PropertyPanel 280, DiffListPanel 380, LogLevel Information |
| `AC87_SnapDefaults_EndpointAndMidpointOnByDefault` | 단위 | 처음 실행 시 스냅 켜짐, 끝점·중점 둘 다 켜짐 |
| `AC87_SnapDefaults_MidpointOffInSettings_SessionStartsEndpointOnly` | UI | 설정에서 중점을 끄면 다음 시작 때 중점 후보가 나오지 않음 |
| `Settings_Restore_BoundsOffAllScreens_Discarded_FirstRunRule` | 단위 | 어느 화면 작업 영역과도 겹치지 않는 `Bounds`는 버리고 작업 영역 90%·가운데 |
| `Settings_Restore_BoundsPartlyOnScreen_Kept` | 단위 | 일부라도 겹치면 유지(경계: 1 DIP 겹침) |
| `Settings_Restore_SizeBelowMinimum_ClampedTo1024x680` | 단위 | 1000×600 → 1024×680 |
| `Settings_Restore_PanelWidthOutOfRange_Clamped` | 단위 | Layer 100→200, 500→400 / Property 200→240, 500→420 / DiffList 300→320, 600→560 |
| `Settings_Restore_InvalidFieldOnly_FieldDefaulted` | 단위 | 음수·NaN·범위 밖 값(예: Tolerance 0, 1000.5, -1, 패널 너비 NaN)이 있는 필드만 기본값, 나머지 필드는 파일 값 유지 |
| `Settings_Restore_BrokenJson_DefaultsAndInvalidBackup` | 단위 | JSON 파싱 실패·미래 SchemaVersion → 기본값 + `settings.json.invalid` 보관 + `notice.settingsReset` |
| `Settings_Exit_MaximizedKeepsLastNormalBounds` | 단위 | 최대화로 종료 시 `IsMaximized=true`, `Bounds`는 마지막 일반 상태 |
| `Settings_AutoCollapsedPropertyPanel_NotSaved` | UI | 폭 1280 미만 자동 접힘은 저장 안 함, 사용자가 접은 것만 저장 |
| `Settings_ExitSaveFails_NoUserMessage_WarningLogged` | UI | 종료 시 배치 저장 실패는 알리지 않고 Warning 로그 |
| `S8_SettingsOkSaveFails_ShowsSettingsSaveFailed` | UI | `error.settingsSaveFailed` |
| `AC47_BackgroundToggle_SavedImmediately` | UI | 도구 모음 배경 전환도 설정 파일에 즉시 저장 |
| `Settings_File_HasNoPathsOrDrawingContent` `[Security]` | 단위 | settings.json에 경로·도면 내용 없음(최근 파일은 recent.json) |

**(b) S-5 선택 즉시 Probe와 [비교] 활성 조건 (architecture 5.2)**
| 테스트 이름 | 종류 | 기대 |
|---|---|---|
| `S5_AC48_ProbePending_ShowsChecking_CompareDisabled` | UI | Probe가 끝나기 전 입력란 "확인 중…", `[비교]` 비활성 (가짜 서비스로 Probe 멈춤) |
| `S5_AC31_ProbeUnsupportedVersion_InlineError_CompareDisabled` | UI | 입력란 빨강 테두리 + 아래 `inline.UnsupportedVersion`({version} 자리표시 채움) |
| `S5_AC32_ProbeCorrupt_InlineError_CompareDisabled` | UI | `inline.CorruptFile` |
| `S5_AC43_ProbeFileNotFound_InlineError_CompareDisabled` | UI | `inline.FileNotFound` |
| `S5_AC6_ProbeFileLocked_InlineError_CompareDisabled` | UI | `inline.FileLocked` |
| `S5_AC34_ProbeOver200MB_InlineWarning_CompareEnabled` | UI | `inline.FileTooLarge`(⚠, {n}MB) 경고만, `[비교]` 활성, 누르면 `SizeWarningAccepted=true`로 `OpenAsync` 호출. S-5에서는 큰 파일 확인 대화상자(S-3 b)를 다시 띄우지 않음 |
| `S5_InlineMessages_NoFullPathOrExceptionText` `[Security]` | UI | 인라인 문구에 전체 경로·예외 메시지 없음(AC-36과 같은 기준) |
| `S5_FixPath_InlineErrorCleared_CompareReenabled` | UI | 문제 파일을 정상 파일로 바꾸면 오류·테두리 사라지고 조건 충족 시 `[비교]` 활성 |
| `S5_AC48_BothProbesOk_CompareEnabled` | UI | 두 파일 Probe 성공 + 같은 파일 아님 + 허용 오차 유효일 때만 활성 |
| `S5_AC48_PathChangedDuringProbe_PreviousResultDiscarded` | UI | 경로가 바뀌면 이전 Probe 취소, 마지막 경로 결과만 표시(늦게 끝난 이전 결과가 덮어쓰지 않음) |
| `S5_AC49_Swap_ProbeResultsFollowPaths` | UI | 바꾸기 후 인라인 오류·경고가 해당 경로를 따라감 |
| `S5_AC51_ProbeOkButOpenFails_TargetShown` | UI | Probe 뒤 파일이 바뀌거나 잠기면 `OpenAsync` 실패 → AC-51 흐름 |
| `S1_AC34_OpenFlow_ProbeThenConfirmThenOpen` | UI | S-1·S-4 일반 열기는 Probe → `confirm.FileTooLarge` → `OpenAsync` 순서 |

**(c) 보기 + 비교 메모리 예산 분기 (architecture 9.1)** — `MemoryBudget`의 작업 집합·배수 `k`를 가짜로 주입한다.
| 테스트 이름 | 종류 | 기대 |
|---|---|---|
| `MemoryBudget_Estimate_UsesWorkingSetPlusKTimesSizes` | 단위 | 예상 = 캐시 해제 후 작업 집합 + k × (A 크기 + B 크기) |
| `S6_AC48_BudgetWithin_KeepsViewDrawing_ReturnsToS4OnClose` | UI | 예상 ≤ 1.5GB → 보기 도면 유지, 비교 닫기 → S-4 그대로(편집·Undo·선택·뷰포트 유지) |
| `S6_AC48_BudgetBoundary_Exactly1_5GB_Keeps` | 단위 | 경계값 같음 → 유지 |
| `S5_AC48_BudgetOver_Clean_ShowsCloseViewForCompare` | UI | 예상 > 1.5GB, 보기 도면 `*` 없음 → `confirm.closeViewForCompare`({fileName}=이름만), 기본 버튼 = 비교 시작 |
| `S5_AC48_BudgetOver_Clean_StartCompare_ClosesView_CloseCompareGoesToS1` | UI | 비교 시작 → 보기 도면 닫고 비교, 비교 닫기 → S-1 |
| `S5_AC48_BudgetOver_Clean_CancelOrEsc_ReturnsToS5_ViewKept` | UI | 취소·Esc → S-5, 보기 도면 그대로 |
| `S5_AC77_BudgetOver_Dirty_ShowsCloseViewForCompareUnsaved` | UI | `*` 있음 → 저장 확인을 합친 대화상자 하나 `confirm.closeViewForCompareUnsaved`가 **먼저**(S-7 a를 따로 띄우지 않음), 기본 버튼 = 저장 후 비교 |
| `S5_AC77_BudgetOver_Dirty_SaveThenCompare` | UI | 저장 후 비교 → 저장 성공 → 보기 도면 닫고 비교(버전 선택·손실 경고는 S-7 규칙대로 끼어듦, T-18) |
| `S5_AC77_BudgetOver_Dirty_SaveFails_NoCompare_BackToS5_ViewKept` | UI | 저장 실패 → S-3 오류 → 비교 시작 안 함, S-5, 보기 도면·`*`·Undo 그대로, 원본 해시 불변 |
| `S5_AC77_BudgetOver_Dirty_CompareWithoutSave_DiscardsChanges` | UI | 저장 안 하고 비교 → 변경 버리고 닫은 뒤 비교, 원본 파일 불변 |
| `S5_AC77_BudgetOver_Dirty_CancelOrEsc_ReturnsToS5` | UI | 취소·Esc → S-5, 보기 도면·`*` 유지 |
| `S6_CompareOpen_ViewCachesReleased_ModelAndUndoKept` | UI | 비교 중 보기 도면의 표시 목록·공간 인덱스 해제, 모델·Undo 유지 |
| `S4_CompareClosed_DisplayListRebuilt_ShowsPreparing` | UI | 비교 닫으면 "표시 준비 중…" 후 다시 그림 |
| `S6_OutOfMemoryGuardDuringCompare_ViewDrawingRemains` | UI | 비교가 `OutOfMemoryGuard`로 중단돼도 보기 도면 남음 |
| `S1_CompareWithoutView_NoBudgetDialog` | UI | 보기 도면이 없으면 예산 확인 없음 |
| `MemoryBudget_ViewPlusCompare_PeakWorkingSet` | 성능 | SP-3 (c) 측정과 같은 시나리오를 기준 PC에서 기록(정보용, 판정 아님) |

## 2. 실패 경로·경계값
(입력 검증 규칙은 ui-guide 6절, 권한 차이는 ui-guide 7절에서 옮겼다)

### 2.1 입력 검증 (ui-guide 6절)
| 화면·필드 | 테스트 이름 | 입력 → 기대 |
|---|---|---|
| S-4 점 입력 | `S4_PointInput_Parse` (Theory) | `10,20` ✓ / ` 10 , 20 ` ✓ / `-1.5,.5` ✓ / `@5,0` ✓(직전 점 기준) / `@10<90` ✓ → (0,10) 변위 / `@10<-90` ✓ / `1e3,0` ✗ pointFormat / `1,000,20` ✗ / `10;20` ✗ / `10` ✗ / 빈 값 ✗ / `abc` ✗ |
| S-4 점 입력 경계 | `S4_PointInput_Magnitude` | `1000000000000,0`(1e12) ✓ / `1000000000001,0` ✗ "숫자가 너무 큽니다." |
| S-4 첫 점 `@` | `S4_PointInput_RelativeWithoutPrevious_ShowsNoPrevPoint` | 첫 점 단계 `@5,5` ✗ noPrevPoint, 명령은 같은 단계 유지 |
| S-4 이동·복사 변위 | `S4_AC90_BaseStepAtDxDy_AppliesAsDisplacement` | 기준점 단계 `@10,0` → 바로 변위 적용 |
| S-4 선 두 번째 점 | `S4_AC93_SecondPointEqualsFirst_ZeroLineError` | 같은 점(차 ≤ 1e-9) ✗, 1e-8 차이 ✓ |
| S-4 입력 오류 표시 | `S4_PointInput_Invalid_DangerBorderAndStaysInStep` | 테두리·오류 문구, 단계 유지 |
| S-4 단일 글자 단축키 | `S4_SingleLetterShortcuts_IgnoredWhenTextBoxFocused` | 입력 상자 포커스 중 M·C·L은 글자 입력 |
| S-10 TEXT | `S10_TextValidation` | 빈 값 → "내용을 입력하세요."·확인 비활성 / 256자 ✓ / 257자 ✗ / 붙여 넣은 줄바꿈 → 공백 / 앞뒤 공백 유지 |
| S-10 MTEXT | `S10_MTextValidation` | 10,000자 ✓ / 10,001자 ✗ / 서식 없는 MTEXT Enter=줄바꿈(`\P`), Ctrl+Enter=확인 |
| S-5 A·B | `S5_FileValidation` | A 빈 칸 → "기준 도면(A)을 고르세요." / B 빈 칸 / `.txt` ✗ "DWG 파일만…" / `.DWG` ✓ / 같은 파일 → error.SameFile |
| S-5·S-8 허용 오차 | `S5_ToleranceValidation` (Theory) | `0` ✗ / `-0.1` ✗ / `0.0000000001`(10자리) ✓ / `0.00000000001`(11자리) ✗ / `1000` ✓ / `1000.0001` ✗ / `abc` ✗ / 빈 값 ✗ |
| S-5 제외 레이어 | `S5_ExcludedLayersParse` | `치수, 문자` → 2개 / ` a , ,b ` → a,b / `A,a` → 1개 / `<`, `>`, `/`, `\`, `"`, `:`, `;`, `?`, `*`, `|`, `=`, `'` 각각 ✗ / 255자 ✓ / 256자 ✗ |
| S-8 원래 글꼴 이름 | `S8_FontNameValidation` | 빈 값 ✗ / `fonts\a.shx`, `a/b` ✗ 경로 / `sample_kr`와 `SAMPLE_KR.shx` → 중복 ✗ / 255자 ✓ / 256자 ✗ |
| S-8 대체 글꼴 | `S8_TargetFontRequired_DropdownOnly` | 미선택 ✗, 자유 입력 불가(경로 입력 수단 없음) |
| S-7 다른 이름 | `S7_AC82_SaveAs_SameAsOriginal_TreatedAsSave` | 원본과 같은 경로 → 일반 저장 흐름(.bak 규칙 포함) |
| S-6 CSV 경로 | `S6_AC76_ExportNoExtension_AppendsCsv` | 확장자 없으면 `.csv` |

### 2.2 권한(파일 시스템)·상태별 비활성 (ui-guide 7절)
| 테스트 이름 | 기대 |
|---|---|
| `S7_SaveToReadOnlyFile_SaveTargetReadOnly_OffersSaveAs` | 읽기 전용 파일 덮어쓰기 → `SaveTargetReadOnly`, 기본 버튼 다른 이름으로 저장, 원본 해시 불변 |
| `S7_SaveToReadOnlyFolder_SaveTargetReadOnly` `[WindowsOnly]`(ACL) / Mac은 chmod로 같은 시험 | 쓰기 권한 없는 폴더 |
| `S7_SaveWhileLockedByOther_FileLockedSave` `[WindowsOnly]` | `error.FileLocked.save`, 원본 불변 |
| `S1_OpenUnreadableFile_FileLockedOpen` | 읽기 거부 → FileLocked 문구 |
| `S4_NoDrawing_SaveEditMeasureDisabled` | 도면 없음 → 저장·편집·측정 비활성 |
| `S4_LayoutTab_EditToolsDisabled_MeasureEnabled` | 배치 탭 → 편집 비활성, 측정 활성 |
| `S6_CompareWorkspace_EditAndSaveMenusDisabled` | 비교 작업 공간 → 편집·저장 메뉴 비활성 |
| `AC27_CoreRechecksLock_EvenIfUiBypassed` `[Security]` | UI 비활성을 우회해 명령을 만들어도 Core가 잠긴 레이어 객체를 뺀다 |
| `S4_CurrentLayerOff_ShowsNotice` / `S4_FrozenLayer_NotSelectableAsCurrent` | ui-guide S-4 현재 레이어 규칙 |

### 2.3 빈 데이터
| 테스트 이름 | 기대 |
|---|---|
| `S4_EmptyDrawing_ShowsCanvasEmpty_ZoomExtentsSafe` (FX-EMPTY) | "표시할 객체가 없습니다.", 전체 보기 NaN·예외 없음 |
| `S4_AllLayersHidden_ShowsAllLayersHidden_ShowAllRestores` | `canvas.allLayersHidden` + [모두 표시] |
| `S4_NoSelection_PropertyPanelEmpty` | `empty.selection` |
| `S1_NoRecent_ShowsEmptyRecent` | `empty.recent` |
| `S8_NoMappings_ShowsEmptyFontMappings` | `empty.fontMappings` |
| `AC55_CompareTwoEmptyDrawings_ZeroDiffs` / `AC68_EmptyVsNonEmpty_AllAdded` | 빈 도면끼리 0건, 빈 A ↔ B → 전부 추가 |
| `AC76_Csv_ZeroDiffs_HeaderOnly` | 헤더만 있는 CSV |
| `AC4x_DeleteAll_SaveReopen_EmptyModelSpace` | 모든 객체 삭제 후 저장·다시 열기 가능 |
| `AC85_UndoWithEmptyStack_NoOp` / `AC85_RedoAfterNewCommand_Cleared` | 빈 스택 실행 취소 무동작, 새 명령 후 Redo 비움 |
| `AC89_DeleteWithEmptySelection_NoCommand` | 빈 대상이면 명령 없음(Undo 단계 생기지 않음) |

### 2.4 동시 요청·경합
| 테스트 이름 | 기대 |
|---|---|
| `S2_OpenInProgress_SecondOpenBlocked` | 열기 중 두 번째 열기(Ctrl+O, 끌어다 놓기, 최근 파일) 무시 또는 비활성 |
| `S2_CancelThenImmediateReopen_OnlyLatestResultApplied` | 취소된 작업이 늦게 끝나도 새 문서를 덮지 않음(SP-5 "결과 버리기" 방식) |
| `S4_SaveInProgress_InputBlocked_DoubleCtrlSSingleSave` | 저장 중 입력 막힘, Ctrl+S 연타에도 저장 1회 |
| `S2_CompareCancelThenRerun_ResultFromSecondRunOnly` | 취소 후 다시 비교 |
| `AC6_OpenWhileOtherProcessWriting_ReadShareSucceedsOrCorrupt` | 다른 프로세스가 쓰는 중이어도 앱이 멈추지 않음 |
| `AC79_OriginalChangedExternallyBeforeSave_ReplaceSafe` `[가정]` | 저장 직전 다른 프로그램이 원본을 바꿔도 임시 파일 교체 원자성 유지(외부 변경 감지는 요구에 없음 — 12절 질문) |
| `S4_ZoomDuringCommand_CommandStateUnchanged` | 편집 명령 중 휠·휠 버튼이 명령 단계를 바꾸지 않음 |

### 2.5 보안·견고성 (architecture 7절, AC 외)
| 테스트 이름 | 기대 |
|---|---|
| `Arch_CoreAndDesktop_NoAcadSharpReference` `[Security]` | Core·Desktop 어셈블리 참조·형식에 ACadSharp 없음(리플렉션, 추가 의존성 없이) |
| `Arch_DwgPublicTypes_NoAcadSharpExposure` | Dwg의 public 형식은 `AcadDrawingFileService`·DI 확장뿐, 시그니처에 ACadSharp 형식 없음 |
| `Arch_NoNetworkApis` `[Security]` | 모든 제품 어셈블리에서 `HttpClient`, `Socket`, `WebRequest` 사용 0건 |
| `Log_NoFullPathTextContentLayerNames` `[Security]` | 열기·저장·비교·오류 로그에 전체 경로·문자 내용·레이어·블록 이름 없음(FX-KOREAN 문자열로 검색) |
| `AC9_BlockNestingDepth32AndCycle_Terminates` | 깊이 상한·순환 차단 |
| `Geom_CurveApproximation_PointCountCapped` | 곡선 하나당 최대 점 수 상한 |
| `OutOfMemoryGuard_Over3GB_Stops` `[가정]` | 작업 집합 감시 주입 시 `OutOfMemoryGuard` |
| `ErrorCode_EveryCodeHasMessageKey` | 모든 `ErrorCode`에 문구 사전 키가 있음(리소스 누락 방지) |
| `SafeFileSaver_TempFileInSameFolder_RemovedOnSuccessAndFailure` | 임시 파일 정리 |

## 3. API 계약 테스트
- 해당 없음: 서버가 없는 데스크톱 독립 앱이라 `docs/api/openapi.yaml`이 없다(architecture 1절). Schemathesis를 쓰지 않는다.
- 대신 **Core 계약 테스트**를 둔다(architecture 5절이 기준).
  - 결과 형식: 실패 가능한 작업(`ProbeAsync`, `OpenAsync`, `SaveAsync`, `CompareAsync`)이 예상 실패에서 예외 대신 `Failure(ErrorCode)`를 돌려주는지(2.5, AC-31~AC-35, AC-79).
  - 취소·진행: `CancellationToken` 존중, `IProgress<ProgressInfo>`의 단계 순서(판별→읽기→변환→표시 준비 / 비교).
  - `IDrawingFileService` 가짜 구현과 실제 구현(`AcadDrawingFileService`)에 같은 계약 테스트 묶음을 돌린다(공용 추상 테스트 클래스). UI 테스트가 가짜에 의존하므로 가짜와 실제의 동작 차이를 막는다.
  - 아키텍처 경계 테스트(2.5 `Arch_*`).
- 도구·실행 명령: xUnit, `dotnet test --filter "Category=Contract|Category=Security"` (devops가 스크립트로 확정).

## 4. E2E 테스트
- 실제 exe 화면 조작 자동화(FlaUI)는 1차에 두지 않는다 `[가정]`. 근거: architecture 13절은 UI를 Avalonia.Headless로 정했고, Avalonia의 Windows UI 자동화 노출 범위를 따로 확인해야 한다. 핵심 흐름은 Headless 흐름 테스트로 자동화하고, 실제 exe는 M-4 스모크로 사람이 확인한다.

| 흐름 | 화면 ID | 클라이언트 | 도구 | 실행 위치 |
|---|---|---|---|---|
| E-1 열기 → 보기 → 선택 → 속성 (`E1_S1_S2_S4_OpenSelectProperties`) | S-1, S-2, S-4 | Windows(Avalonia) | Avalonia.Headless.XUnit | Mac, CI Mac·Windows |
| E-2 편집 6종 → 실행 취소·다시 실행 → 저장 → 다시 열기 (`E2_S4_S7_EditUndoSaveReopen`) | S-4, S-7, S-10 | 같음 | 같음 + 실제 어댑터·FX-BASIC | 같음 |
| E-3 비교 설정 → 진행 → 결과 → 목록 이동 → CSV (`E3_S5_S2_S6_CompareReviewExport`) | S-5, S-2, S-6 | 같음 | 같음 + FX-CMP-GOLD | 같음 |
| E-4 오류 흐름: 손상·미지원·잠금·큰 파일·시간 초과 (`E4_S3_ErrorFlows`) | S-1, S-3, S-5 | 같음 | 같음 + FX-BAD | 같음 |
| E-5 저장하지 않은 변경 + 다른 파일 열기·창 닫기 (`E5_S4_S7_UnsavedGuard`) | S-4, S-7 | 같음 | 같음 | 같음 |
| E-6 설정: 글꼴 매핑 추가 → 다시 열기 → 현황 (`E6_S8_S9_FontMapping`) | S-8, S-9, S-4 | 같음 | 같음 + FX-KOREAN | 같음 |
| E-7 실제 exe 스모크(압축 풀기 → 실행 → E-1·E-2·E-3 손으로) | 전체 | Windows exe | 수동 M-4 | CI Windows 러너(publish 산출물) + 회사 PC |

## 4-1. 테스트 ID 요청 (frontend-dev가 구현 시 붙인다)
규칙: ui-guide 12절 `<화면>.<영역>.<이름>`(`AutomationProperties.AutomationId`). 목록 행처럼 개수가 바뀌는 항목은 목록 컨테이너에 ID를 붙이고 행은 `AutomationProperties.Name`(레이어 이름, 번호 등)으로 찾는다. 주 창 공통 요소는 ui-guide에 화면 ID가 없어 `Shell.` 접두어를 제안한다 `[가정]`.

| 화면 ID | 요소 | 테스트 ID | 클라이언트 |
|---|---|---|---|
| 공통 | 제목 표시줄 문자열(창 Title) | `Shell.Window` | Windows |
| 공통 | 메뉴 항목 | `Shell.Menu.<메뉴>.<항목>` 예 `Shell.Menu.File.Open`, `Shell.Menu.File.Recent`, `Shell.Menu.Edit.Undo`, `Shell.Menu.View.FontReport`, `Shell.Menu.Tools.Measure.Distance`, `Shell.Menu.Help.About` | Windows |
| 공통 | 알림 띠 목록 / 각 항목의 자세히·닫기 | `Shell.NoticeBar`, `Shell.NoticeBar.Details`, `Shell.NoticeBar.Close` | Windows |
| 공통 | 상태 표시줄: 좌표, 스냅, 선택 수, 소수 자릿수, DWG 형식, 배경, 표시 제한, 일시 메시지 | `Shell.Status.Coords`, `Shell.Status.Snap`, `Shell.Status.Selection`, `Shell.Status.Precision`, `Shell.Status.DwgVersion`, `Shell.Status.Background`, `Shell.Status.Limits`, `Shell.Status.Message` | Windows |
| S-1 | 끌어다 놓기 영역, 도면 열기, 두 도면 비교 | `S1.DropZone`, `S1.Open`, `S1.Compare` | Windows |
| S-1 | 최근 파일 목록, 빈 상태 문구, 목록 지우기 | `S1.RecentList`, `S1.RecentList.Empty`, `S1.RecentList.Clear` | Windows |
| S-2 | 대화상자, 단계(판별·읽기·변환·표시 준비·차이 판정), 막대, 경과 시간, 취소 | `S2.Dialog`, `S2.Stage.Probe`, `S2.Stage.Read`, `S2.Stage.Convert`, `S2.Stage.Prepare`, `S2.Stage.Diff`, `S2.Progress`, `S2.Elapsed`, `S2.Cancel` | Windows |
| S-3 | 오류 대화상자 제목·본문·파일 이름·로그 폴더·확인 | `S3.Error.Title`, `S3.Error.Message`, `S3.Error.FileName`, `S3.Error.OpenLogFolder`, `S3.Error.Ok` | Windows |
| S-3 | 큰 파일 확인: 계속 열기·취소 | `S3.LargeFile.Continue`, `S3.LargeFile.Cancel` | Windows |
| S-4 | 도구 모음 | `S4.Toolbar.Open`, `.Save`, `.Undo`, `.Redo`, `.Delete`, `.Move`, `.Copy`, `.Line`, `.EditText`, `.ChangeLayer`, `.CurrentLayer`, `.Snap`, `.SnapModes`, `.SnapModes.Endpoint`, `.SnapModes.Midpoint`, `.Measure`, `.ZoomExtents`, `.Background` (모두 `S4.Toolbar.` 접두) | Windows |
| S-4 | 캔버스 | `Canvas.Main` (ui-guide 8절 지정값) | Windows |
| S-4 | 레이어 패널, 검색, 목록, 행 안 화면 표시 체크 상자, 접기 | `S4.LayerPanel`, `S4.LayerPanel.Search`, `S4.LayerPanel.List`, `S4.LayerPanel.Visible`, `S4.LayerPanel.Collapse` | Windows |
| S-4 | 모형/배치 탭, 배치 안내 | `S4.LayoutTabs`, `S4.LayoutTabs.Notice` | Windows |
| S-4 | 명령 안내줄 문구·입력 상자·오류·두 선으로 | `S4.Prompt.Text`, `S4.Prompt.Input`, `S4.Prompt.Error`, `S4.Prompt.ByLines` | Windows |
| S-4 | 속성 패널, 종류, 선택 수 요약, 속성 값(키별), 빈 상태 | `S4.Properties`, `S4.Properties.Kind`, `S4.Properties.Summary`, `S4.Properties.Value.<Key>` (Key: Layer, Color, Linetype, Handle, StartX, StartY, EndX, EndY, Length, CenterX, CenterY, Radius, StartAngle, EndAngle, VertexCount, IsClosed, Text, Height, InsertX, InsertY, BlockName, ScaleX, ScaleY, Rotation, Measurement), `S4.Properties.Empty` | Windows |
| S-4 | 측정 결과 값·복사 | `S4.Measure.Distance`, `S4.Measure.Dx`, `S4.Measure.Dy`, `S4.Measure.Angle`, `S4.Measure.Area`, `S4.Measure.Perimeter`, `S4.Measure.Copy` | Windows |
| S-4 | 레이어 변경 팝업 검색·목록 | `S4.LayerPicker.Search`, `S4.LayerPicker.List` | Windows |
| S-4 | 캔버스 빈 상태·준비 중 문구, 모두 표시 | `S4.Canvas.Message`, `S4.Canvas.ShowAllLayers` | Windows |
| S-5 | A·B 경로, 찾아보기, 인라인 상태(확인 중·`inline.*` 오류·경고, 문구와 별도로 상태 코드 노출 요청), 바꾸기 | `S5.FileA`, `S5.FileA.Browse`, `S5.FileA.Status`, `S5.FileB`, `S5.FileB.Browse`, `S5.FileB.Status`, `S5.Swap` | Windows |
| S-5 | 허용 오차·오류, 기하만 비교, 제외 레이어·오류·레이어 목록, 비교, 취소 | `S5.Tolerance`, `S5.Tolerance.Error`, `S5.GeometryOnly`, `S5.ExcludedLayers`, `S5.ExcludedLayers.Error`, `S5.LayerPicker`, `S5.Compare`, `S5.Cancel` | Windows |
| S-5 | 보기 도면 닫기 확인 `confirm.closeViewForCompare`: 비교 시작·취소 | `S5.CloseView.StartCompare`, `S5.CloseView.Cancel` | Windows |
| S-5 | 저장 합친 확인 `confirm.closeViewForCompareUnsaved`: 저장 후 비교·저장 안 하고 비교·취소 | `S5.CloseViewUnsaved.SaveThenCompare`, `S5.CloseViewUnsaved.CompareWithoutSave`, `S5.CloseViewUnsaved.Cancel` | Windows |
| S-6 | 도구 모음 | `S6.Toolbar.Setup`, `S6.Toolbar.Rerun`, `S6.Toolbar.PrevDiff`, `S6.Toolbar.NextDiff`, `S6.Toolbar.ZoomExtents`, `S6.Toolbar.Background`, `S6.Toolbar.Export`, `S6.Toolbar.Close` | Windows |
| S-6 | 종류별 표시 토글·건수, 레이어 차이 건수, 배치 안내, 차이 없음 문구 | `S6.Toggle.Deleted`, `S6.Toggle.Added`, `S6.Toggle.Changed`, `S6.Toggle.Unchanged`, `S6.Count.Deleted`, `S6.Count.Added`, `S6.Count.Changed`, `S6.Count.Unchanged`, `S6.Count.LayerDiffs`, `S6.PaperSpaceNotice`, `S6.NoDiffs` | Windows |
| S-6 | 머리글·범례 | `S6.HeaderA`, `S6.HeaderB`, `S6.LegendA`, `S6.LegendB` | Windows |
| S-6 | 두 캔버스 | `Canvas.CompareA`, `Canvas.CompareB` (ui-guide 8절 지정값) | Windows |
| S-6 | 차이 목록, 탭, 레이어 차이 목록, 필터, 필터 요약·지우기, 선택한 차이 상세 | `S6.DiffList`, `S6.Tab.Entities`, `S6.Tab.Layers`, `S6.LayerDiffList`, `S6.Filter.Kind`, `S6.Filter.Layer`, `S6.Filter.Summary`, `S6.Filter.Clear`, `S6.Detail` | Windows |
| S-7 | 저장 확인 | `S7.Unsaved.Save`, `S7.Unsaved.DontSave`, `S7.Unsaved.Cancel` | Windows |
| S-7 | 저장 버전 선택 | `S7.Version.List`, `S7.Version.Save`, `S7.Version.Cancel` | Windows |
| S-7 | 정보 손실 경고 | `S7.LossWarning.SaveAs`, `S7.LossWarning.SaveAnyway`, `S7.LossWarning.Cancel`, `S7.LossWarning.Details` | Windows |
| S-7 | 쓰기 권한 없음 | `S7.ReadOnly.SaveAs`, `S7.ReadOnly.Cancel` | Windows |
| S-8 | 범주 목록 | `S8.Category.Fonts`, `S8.Category.Display`, `S8.Category.Compare`, `S8.Category.Edit`, `S8.Category.Recent` | Windows |
| S-8 | 글꼴 매핑 표·추가·원래 이름·대체 글꼴·행 삭제·오류·빈 상태·기본 글꼴 | `S8.FontMap.List`, `S8.FontMap.Add`, `S8.FontMap.Source`, `S8.FontMap.Target`, `S8.FontMap.Remove`, `S8.FontMap.Error`, `S8.FontMap.Empty`, `S8.DefaultFont` | Windows |
| S-8 | 배경, 비교 기본값, 스냅 기본값, 최근 파일 지우기, 확인·취소 | `S8.Background.Black`, `S8.Background.White`, `S8.Compare.Tolerance`, `S8.Compare.Tolerance.Error`, `S8.Compare.GeometryOnly`, `S8.Snap.Enabled`, `S8.Snap.Endpoint`, `S8.Snap.Midpoint`, `S8.Recent.Clear`, `S8.Ok`, `S8.Cancel` | Windows |
| S-9 | 목록, 요약, 매핑 추가, 닫기, 빈 상태 | `S9.List`, `S9.Summary`, `S9.AddMapping`, `S9.Close`, `S9.Empty` | Windows |
| S-10 | 내용, 서식 경고, 오류, 확인·취소 | `S10.Text`, `S10.FormattedWarning`, `S10.Error`, `S10.Ok`, `S10.Cancel` | Windows |
| S-11 | 탭, 버전, 로그 폴더 | `S11.Tab.Limits`, `S11.Tab.Shortcuts`, `S11.Tab.About`, `S11.Version`, `S11.OpenLogFolder` | Windows |

**테스트 가능성 요청(ID 외, frontend-dev)**
1. Headless 앱 구성에서 서비스 교체가 가능해야 한다: `IDrawingFileService`(가짜: 지연·멈춤·실패 주입), 파일 대화상자 서비스(경로를 돌려주는 가짜), 로그 폴더 열기, `MemoryBudget`(작업 집합·`k` 주입), 화면 작업 영역 목록(설정 복원 테스트용), 시계(S-2 300ms 표시 지연·500ms 최소 표시).
2. 설정·최근 파일·로그 폴더 경로를 테스트에서 임시 폴더로 바꿀 수 있어야 한다(실제 `%APPDATA%`를 건드리지 않음).
3. 캔버스의 현재 표시 목록(레이어·차이 종류별 그려진 항목 수)과 `Viewport`(Center, PixelsPerUnit, 표시 범위)를 테스트에서 읽을 수 있게 노출(픽셀 비교 없이 AC-11·21·65·67 판정).
4. 오류 대화상자 ViewModel에 `ErrorCode`를 노출(문구 대신 코드로 1차 판정, AC-36은 문구도 확인).
5. 성능 측정용 기록: 환경변수 `IDP_PERF_LOG=1`(이름은 제안)일 때 입력 이벤트 시각 → 프레임 그리기 완료 시각, 열기 단계별 시간, 최대 작업 집합을 JSON 줄로 기록(AC-19, 9.2). 기본값 꺼짐, 도면 내용·경로 기록 금지.

## 5. 회귀 테스트 세트
신규 서비스라 기존 기능은 없다. 아래 최소 세트를 `Category=Regression`으로 표시해 **매번**(로컬 `test` 스크립트 기본, CI 모든 실행) 돌린다. 기능이 생길 때마다 이 표에 더한다.

| 기존 기능 | 테스트 | 포함 사유 |
|---|---|---|
| DWG 열기 (F-1) | `AC1_Open_FxBasic_AllModelSpaceEntitiesLoaded`, 호환성 세트 열기(`Compat_OpenAllFixtures_SuccessRate`) | 핵심 경로, ACadSharp 판 올림 시 깨지기 쉬움 |
| 원본 보존 (F-1, F-13) | `AC5_…`, `AC53_…` | 기밀 원본 손상은 되돌릴 수 없음 |
| 손상·미지원 파일 (F-7) | `AC31_…`, `AC32_Open_FxBad_ReturnsCorruptFile` | 앱 멈춤 방지 |
| 왕복 저장 (F-19) | `AC83_RoundTrip_NoEdit_…`, `AC83_RoundTrip_AfterEachCommand_…` | ZWCAD 호환의 자동 대리 지표(지표 2) |
| 원자적 저장 (F-19) | `AC79_SafeFileSaver_…`, `AC80_FirstOverwrite_CreatesBak…` | 원본 손실 방지 |
| 비교 정답 (F-14) | `AC62_GoldenPairs_ResultEqualsExpectedJson`, `AC56_*` | 지표 3(누락·오탐 0) |
| 실행 취소 (F-20) | `AC85_EachCommand_…`, `AC86_Undo50Steps_…` | 모든 편집의 안전망 |
| 아키텍처 경계·보안 | `Arch_*`, `Log_NoFullPath…` | 설계 규칙 회귀 |
| 핵심 화면 흐름 | E-1, E-2, E-3 | 화면 연결 회귀 |

- ACadSharp·Avalonia 판을 올릴 때는 회귀 세트 + `Compat` + `RoundTrip` 전체 + M-1 일부(FX-BASIC 1개 판)를 다시 한다(cad-acadsharp 스킬).

## 6. 테스트 데이터
- 원칙: **가상 데이터만**. 회사 실제 도면·레이어 규칙·글꼴 이름·시스템 이름을 쓰지 않는다. 출처는 `tests/fixtures/README.md`(MANIFEST 역할)에 한 줄씩 기록한다.
- 생성 방식(팩토리·픽스처)
  - **코드 빌더(파일 없음)**: Core 단위 테스트는 `DrawingModelBuilder`(테스트 프로젝트 안 팩토리)로 모델을 만든다. 예: `Model().Layer("외형선", aci:1).Line(0,0,10,0).Circle(5,5,r:2).Insert("B1", at:(10,10), rot:30)`. 비교 테스트는 `PairBuilder`로 A를 만들고 B에 편집을 적용해 정답을 함께 만든다.
  - **작은 파일 픽스처**: `tests/fixtures/`의 커밋된 가상 도면(아래 표). 테스트는 읽기만 하고, 저장 테스트는 **테스트마다 새 임시 폴더로 복사**해서 쓴다.
  - **생성 픽스처**: 큰 파일·손상 파일은 FixtureGen(`tools/IdpDrawingTool.FixtureGen/`, architecture 11절)이 테스트 전에 `tests/fixtures/generated/`(커밋 안 함)에 만든다. 시드 고정으로 매번 같은 파일.
  - **기대값 파일**: 각 FX 파일 옆에 `<이름>.expected.json`(객체 수·종류별 개수·대표 좌표·레이어·핸들·문자 내용). 비교 쌍은 `compare/<쌍>/expected-diffs.json`.
- 상태 독립 방식(DB 대신 파일 시스템): 테스트마다 `TempDirectory` 픽스처(고유 폴더 생성, 끝나면 삭제), 설정·로그 경로도 그 폴더로. 원본 픽스처 파일은 테스트 시작·끝에 SHA-256을 비교해 바뀌면 실패. 병렬 실행해도 공유 파일에 쓰지 않는다.

### 6.1 픽스처 목록과 제작 필요 항목
| FX ID | 내용 | 쓰는 AC | 상태 | 누가·어떻게 | 위치 |
|---|---|---|---|---|---|
| FX-SAMPLE | `sample/sample.dxf`(가상, R2018 DXF, 모형 공간 7개) + 생성기 초안 | SP-1 0단계, AC-1 스모크 | **부분 있음**: DXF·생성기 소스 있음, `sample.dwg` 없음 | frontend-dev가 SP-1에서 생성기를 `spikes/`로 복사·실행. 생성기가 DXF와 내용이 달라(ELLIPSE·TEXT 없음, 레이어 다름) 보완 필요 | `tests/fixtures/sample/`, `generators/make-sample/` |
| FX-BASIC | 12종 각 3개+, 레이어 5개(꺼짐·동결·잠금), ACI·BYLAYER·BYBLOCK 색, 선종류 점선 | AC-1, 8, 10, 11, 14, 20~30, 83, 89~99 | 제작 필요 | FixtureGen(ACadSharp) + **사람이 회사 PC ZWCAD에서 같은 내용을 가상으로 그린 판(FX-BASIC-ZW)** | `basic/`, `zwcad/` |
| FX-NESTED | 3단 중첩 블록, 축척·회전·음수 축척, ATTRIB | AC-9, 24, 61, 87, 91 | 제작 필요 | FixtureGen + 사람 ZWCAD 판 | `nested/`, `zwcad/` |
| FX-FAR | (5,000,000, 5,000,000) 근처 짧은 선·원(길이 0.01~1) | AC-13 | 제작 필요 | FixtureGen | `far/` |
| FX-KOREAN | 한글 TEXT·MTEXT, TrueType 스타일 1, SHX 스타일 2(가상 `sample_kr.shx`, `txt.shx`), AC1015·AC1018·AC1032 판 | AC-12, 44~46, 97 | 제작 필요 | **사람 ZWCAD(가상 내용)** 권장, 보조로 FixtureGen | `korean/`, `zwcad/` |
| FX-VERSIONS | 같은 내용을 AC1015~AC1032 6개 형식으로 | AC-1, 31, 78, 83 (호환성 세트) | 제작 필요 | **사람 ZWCAD "다른 이름으로 저장"** | `versions/` |
| FX-PERF | 객체 약 10만(블록 참조 20%, 문자 10%), 약 20MB | AC-19, 9.2 열기·메모리 | 제작 필요 | FixtureGen, 시드 고정, 커밋 안 함 | `generated/` |
| FX-PERF-CMP | 5만+5만 쌍(B는 A에 1% 편집) | AC-54, 9.1 메모리 | 제작 필요 | FixtureGen | `generated/` |
| FX-REV | FX-BASIC-ZW를 ZWCAD에서 이동·삭제·추가·레이어 변경·문자 변경·블록 정의 변경 후 저장 + **사람이 적은 정답 목록** | AC-56, 62, M-2 | 제작 필요 | **사람 ZWCAD** (정답 목록 양식은 10절 M-3) | `zwcad/`, `compare/fx-rev/` |
| FX-BAD | 50%·90% 자른 파일, 텍스트 파일 확장자 변경, 0바이트, 헤더만 AC1032인 무작위 바이트 + 변형 200개(Fuzz) | AC-32, 51 | 제작 필요 | FixtureGen(정상 FX-BASIC에서 파생) | `generated/` |
| FX-OLD | AC1014(R14) DWG + AC1012·AC1009 헤더만 있는 파일 + 알 수 없는 헤더(`AC1099`) | AC-31 | 제작 필요 | FixtureGen(AC1014는 ACadSharp 쓰기, 나머지는 앞 6바이트 합성) | `special/` |
| FX-UNSUP | 3D 솔리드·래스터 이미지·OLE 포함 + 일반 객체 | AC-33, 81 | 제작 필요 | **사람 ZWCAD(가상 내용, 래스터는 가상 이미지)**. ACadSharp로 만들 수 있는 종류는 FixtureGen 보조 | `zwcad/` |
| FX-XREF | 외부 참조 2개(가상 이름 `가상-배경.dwg`, `가상-표제.dwg`) | AC-37 | 제작 필요 | FixtureGen 또는 사람 ZWCAD | `special/` |
| FX-LAYOUT | 배치 2개, 종이 공간 객체 | AC-38, 60 | 제작 필요 | FixtureGen | `special/` |
| FX-UNITS | LUPREC 0·3·8 판 | AC-18, 39 | 제작 필요 | FixtureGen | `special/` |
| FX-EMPTY | 객체 0개 | 2.3 빈 상태 | 제작 필요 | FixtureGen | `special/` |
| FX-CMP-GOLD | 정답 JSON이 있는 비교 쌍 여러 개(추가·삭제·이동·반지름·레이어·문자·블록 참조 이동·블록 정의 변경·레이어 정의 변경·핸들만 바뀐 복사·색만 변경) | AC-55~62, 64, 69, 73~76, 105 | 제작 필요 | FixtureGen(A 생성 → 정해진 편집 → B + 정답) | `compare/` |
| FX-CMP-ORDER | 같은 객체, 저장 순서만 다름 | AC-59 | 제작 필요 | FixtureGen | `compare/` |
| FX-CMP-TOL | 0.01 이동 객체 1개 | AC-73 | 제작 필요 | FixtureGen | `compare/` |
| FX-BIG | 200MB 초과(경계 200MB, +1바이트) 희소 파일, 앞 6바이트 AC1032 | AC-34, S-5 Probe | 테스트 실행 중 임시 생성 | 테스트 코드(커밋 안 함) | 임시 폴더 |

- 사람 제작 공통 규칙: 회사 PC ZWCAD 2024에서 **새 도면에서 시작**해 가상 내용만 그린다(회사 도면을 열어 지우는 방식 금지 — 숨은 블록·레이어·XDATA가 남을 수 있음). 레이어·블록·문자 이름은 가상 이름(예: `외형선`, `B-가상볼트`, `샘플 도면`). 저장소에 넣기 전에 팀장이 레이어·블록·스타일 이름 목록을 확인한다.

## 7. 위험 (DB 방언 차이 대신 플랫폼·라이브러리 위험)
`db-design.md`가 없으므로 "방언·테스트 한계" 대신 아래를 위험으로 둔다.

| 위험 | 출처 | 대응 |
|---|---|---|
| 픽스처 대부분이 ACadSharp로 만든 파일이라 ACadSharp 읽기·쓰기가 서로 맞추기만 하는 자기 일관성 편향 | architecture 13·14절 | FX-*-ZW·FX-REV·FX-VERSIONS를 사람이 ZWCAD로 제작, 호환성 세트 결과를 출처별로 나눠 보고 |
| ZWCAD 2024 열림(AC-84)·ZWCAD 개정본 핸들 유지(SP-2)를 자동으로 확인할 수 없음 | requirements AC-84, spike-plan SP-2 | 수동 M-1·M-2, 결과 전까지 해당 AC "미검증" |
| Mac과 Windows의 파일 잠금 의미 차이(macOS의 .NET `FileShare`는 권고 잠금) | AC-6, AC-79 | 배타 잠금 테스트는 `WindowsOnly`, CI Windows 러너에서 실행 |
| `File.Replace`·원자적 이동, 경로 대소문자 구분, ACL이 OS마다 다름 | AC-50, AC-79, 2.2 | 두 OS에서 같은 테스트, 차이는 `WindowsOnly`로 분리 |
| Headless는 OS 끌어다 놓기·한글 IME·실제 파일 대화상자·고DPI 실제 픽셀을 재현하지 못함 | AC-2, AC-23, AC-67, AC-97 | 처리기 직접 호출로 자동화 + M-4 수동 |
| Headless 스크린샷과 실제 GPU 렌더링 차이, 글꼴 안티에일리어싱 차이 | AC-8, AC-13, AC-63 | 기준 이미지는 Mac Headless 기준·허용 오차 지정, 갱신은 사람 확인. 판정은 표시 목록 수치 우선 |
| 성능 수치는 하드웨어 의존. Mac·CI 러너 값은 기준 PC와 다름 | AC-19, AC-54, 9.2 | 판정은 기준 PC 측정(M-5)만, 그 전까지 "미검증" |
| 스파이크 결과로 기대값이 바뀜(저장 가능 형식, 핸들 재지정, SP-6 이동·복사 제외, 진행 비율, 손상 파일 처리) | spike-plan | `SpikeDependent` 표시, SP 결과 문서가 나오면 test-plan 갱신 |
| 부동소수점 경계(허용 오차 = 0.001 정확히) 판정이 구현마다 흔들림 | AC-58 | 경계값 테스트는 0.0009/0.0011로 판정하고, 정확히 같은 값은 `[가정]` 상대 오차 규칙으로 별도 테스트 |
| 시간 의존 테스트(진행 300ms 표시, 120초 제한, UI 응답) 불안정 | AC-3, AC-35 | 가짜 시계·게이트(TaskCompletionSource)로 대기, 실제 시간 대기 금지 |
| 큰 픽스처 생성 시간이 CI를 늦춤 | FX-PERF, FX-BAD | 생성물 캐시, Perf·Fuzz는 기본 실행에서 제외 |
| 테스트 데이터로 사내 정보 유입 | security-rules | 6.1 사람 제작 규칙, README 출처 기록, 팀장 확인 |
| 메모리 예산 임시값 `k=25`가 실제와 다를 수 있음 | architecture 9.1 | 분기 테스트는 `k` 주입, 실제 값은 SP-3 측정 후 성능 측정에서 확인 |

## 8. 실행 방법
devops가 만든 `scripts/test.sh`·`test.ps1`(솔루션의 xUnit 프로젝트 전체, PerfTests 제외, 추가 인자는 `dotnet test`로 전달, TRX는 `artifacts/test-results/`)을 쓴다. 필터 범주·픽스처 생성 단계는 계획값이며 devops 확정 후 맞춘다.

| 목적 | Mac (bash) | Windows (PowerShell) | 비고 |
|---|---|---|---|
| 기본(회귀 포함, Perf·Fuzz 제외) | `./scripts/test.sh` | `.\scripts\test.ps1` | 내부적으로 `dotnet test IdpDrawingTool.sln --filter "Category!=Perf&Category!=Fuzz"` |
| 회귀만 | `./scripts/test.sh --filter "Category=Regression"` | 같음 | |
| AC 하나 | `./scripts/test.sh --filter "AC=AC-31"` | 같음 | Trait 기준 |
| Windows 전용 포함 | (Mac에서는 `Category!=WindowsOnly`) | `.\scripts\test.ps1` (전부) | |
| 커버리지 | `--collect:"XPlat Code Coverage"` (coverlet) | 같음 | 결과는 9절에 기록 |
| 픽스처 생성 | `dotnet run --project tools/IdpDrawingTool.FixtureGen -- --out tests/fixtures/generated` | 같음 | Dwg.Tests 전에 |
| 성능 측정 | `dotnet run -c Release --project tests/IdpDrawingTool.PerfTests -- --fixture FX-PERF --runs 5` | 같음 | 판정은 기준 PC |
| Fuzz(야간) | `--filter "Category=Fuzz"` | 같음 | |

### 8.1 성능 기준과 측정 방법
| 항목 | 기준 | 픽스처 | 측정 방법 | 반복·판정 | 실행 위치 |
|---|---|---|---|---|---|
| 열기 | ≤ 10초 | FX-PERF | `OpenAsync` 시작 → 표시 목록 완성 → 첫 프레임 그리기 완료(성능 기록). 단계별(판별·읽기·변환·표시 준비) 시간 함께 | 새 프로세스로 5회, 각 값과 최댓값 보고. 최댓값 ≤ 10초 | 기준 PC |
| 화면 반응 (AC-19) | p95 ≤ 100ms | FX-PERF | 입력 이벤트 시각 → 다음 프레임 그리기 완료. 전체 보기·중간 확대·최대 확대 각 상태에서 휠 20회 + 휠 버튼 끌기 2초(SP-3과 같은 시나리오) | 상태별 p50·p95·최대 보고, 상태별 p95 ≤ 100ms | 기준 PC |
| 비교 (AC-54) | ≤ 30초 | FX-PERF-CMP | S-5 `[비교]` 클릭 → 결과 화면 표시(A·B 열기 + 판정 포함) `[가정]`. 판정 단계만의 시간도 따로 | 5회, 최댓값 ≤ 30초 | 기준 PC |
| 메모리(보기) | ≤ 1.5GB | FX-PERF | 열기 후 확대·이동 시나리오까지 최대 작업 집합(원본 문서 보관 포함) | 5회 최댓값 | 기준 PC |
| 메모리(비교) | ≤ 1.5GB | FX-PERF-CMP | 비교 단독 최대 작업 집합 | 5회 최댓값 | 기준 PC |
| 메모리(보기+비교) | 정보 기록 | FX-PERF + FX-PERF-CMP | architecture 9.1 / SP-3 (c) | 판정하지 않음 | 기준 PC |
| 상한 | 200MB 경고, 120초 중단 | FX-BIG, 시간 주입 | 기능 테스트(AC-34, AC-35) | 자동 | Mac·CI |
- 기준 PC: Windows 10/11 64비트, 4코어, 8GB, 내장 그래픽(요구 9.2). 측정 기록에 CPU·RAM·그래픽·OS·앱 버전·ACadSharp 버전을 함께 적는다. Mac 측정값은 "참고"로만 적는다.

## 9. 최근 실행 결과
| 일시 | 종류 | 명령 | 통과 | 실패 | 건너뜀 | 비고 |
|---|---|---|---|---|---|---|
| 2026-12-12 | - | (실행 없음) | - | - | - | 개발 전 계획 단계. 테스트 코드·테스트 프로젝트 없음. 픽스처 이동만 함(SHA-256 이동 전후 동일 확인) |

## 10. 미검증 항목
| 항목 | 사유 | 실행 위치(CI Windows 러너, 회사 PC 등) |
|---|---|---|
| 전체 자동 테스트 | 아직 구현 전 | Mac, CI |
| AC-84 ZWCAD 2024에서 열림 | 앱 밖 프로그램, 사람 확인 | 회사 PC (M-1) |
| AC-56 전제: ZWCAD 개정본 핸들 유지 | 사람 확인 | 회사 PC (M-2) |
| AC-19, AC-54, 열기 10초, 메모리 1.5GB | 기준 PC 측정 필요 | 기준 사양 Windows PC (M-5) |
| AC-6 배타 잠금, 2.2의 `WindowsOnly` | Mac에서 의미 다름 | CI Windows 러너 |
| AC-2 탐색기 끌기, AC-3 창 이동, AC-23·AC-67 실제 배율, AC-97 한글 IME, AC-76 엑셀 | Headless 한계 | Windows PC (M-4) |
| AC-8·9·12·13 화면이 ZWCAD와 같아 보이는지 | 눈 비교 | 회사 PC (M-6) |

### 10.1 수동 확인 목록 (사람이 **가상 내용으로** 수행)
공통: 회사 실제 도면을 앱 저장소·로그·문서로 옮기지 않는다. 결과는 통과/실패 건수와 가상 파일 이름만 적는다. 결과 기록 위치: 이 절 아래 표(사람 또는 팀장이 갱신).

| ID | 항목 | 관련 | 절차 | 통과 기준 | 위치·담당 |
|---|---|---|---|---|---|
| M-1 | 이 앱이 저장한 도면이 ZWCAD 2024에서 열림 | AC-84, AC-78, AC-83, AC-90, AC-91, SP-1·SP-6 | ① 앱(또는 SP-1 스파이크)으로 FX-SAMPLE·FX-BASIC·FX-NESTED·FX-KOREAN·FX-FAR를 WritableVersions 각 형식으로 저장 ② 편집 반영본(삭제·이동·복사·선·문자·레이어 변경 각 1개 이상, 치수·해치·속성 블록 이동·복사 포함) 저장 ③ 회사 PC ZWCAD 2024에서 각 파일 열기 → 오류·복구 메시지 확인 → `AUDIT` → 대표점 5개 좌표를 `ID` 명령으로 읽어 기대 좌표표와 비교 → 다시 저장 | 열기 오류 0, AUDIT 오류 0(자동 복구 경고만 허용), 대표점 좌표 일치(0.001 이하), 다시 저장 가능. 파일별 결과 표 | 회사 PC, 사람 |
| M-2 | ZWCAD 개정본에서 핸들 유지 | AC-56, SP-2 | ① FX-BASIC-ZW를 ZWCAD에서 열어 이동 1·레이어 변경 1·문자 변경 1·추가 1·삭제 1 후 저장(FX-REV) ② 손대지 않은 객체 몇 개의 핸들을 `LIST`로 저장 전후 기록 ③ 앱이 저장한 파일을 ZWCAD에서 열어 저장한 뒤 앱으로 다시 읽기(앱→ZWCAD→앱) | 손대지 않은 객체·이동·속성 변경 객체 핸들 유지 100% | 회사 PC, 사람 (+스파이크 결과 계산) |
| M-3 | ZWCAD 픽스처 제작 | FX-BASIC-ZW, FX-NESTED-ZW, FX-KOREAN, FX-VERSIONS, FX-REV, FX-UNSUP | 6.1 사람 제작 규칙대로 새 도면에서 가상 내용 작성. FX-REV는 정답 목록을 함께 작성: 번호, 종류(추가·삭제·변경), 객체 종류, 레이어, 바꾼 내용, 핸들(`LIST`) | 팀장이 이름 목록 확인 후 커밋 | 회사 PC, 사람 |
| M-4 | Windows exe 스모크 | AC-2, 3, 6, 23, 67, 76, 97, 9.6 | ① zip 풀기 → 관리자 권한 없이, .NET 설치 없는 PC에서 실행 ② 탐색기에서 끌어다 놓기 ③ 열기 중 창 이동·취소 ④ ZWCAD가 연 파일 열기 ⑤ 배율 150%에서 선택·S-6 동기화 ⑥ S-10에서 한글 IME 입력(조합 중 Enter) ⑦ CSV를 엑셀에서 열기 ⑧ 정보 화면 버전 ⑨ SmartScreen·백신 경고 여부 기록 | 각 항목 기대 동작 | Windows PC / 회사 PC |
| M-5 | 기준 PC 성능 측정 | AC-19, AC-54, 9.2, 9.1 | 8.1 표 절차, PerfTests + 성능 기록 | 8.1 기준 | 기준 사양 Windows PC |
| M-6 | ZWCAD 화면과 눈 비교 | AC-8, 9, 12, 13, SP-4 | FX-BASIC-ZW·FX-NESTED-ZW·FX-KOREAN·FX-FAR를 ZWCAD와 앱에 같은 범위로 띄워 캡처 비교(가상 도면이라 캡처 저장 가능) | 위치·색 일치, 한글 □·? 없음, 문자 삽입점·높이 차이 문자 높이 10% 이내, 최대 확대 떨림 없음 | 회사 PC |
| M-7 | 다른 프로그램에서 열림(보조) | cad-acadsharp 스킬 | M-1 파일을 ODA File Converter·LibreCAD로 열기(앱으로 열기만, 코드 연결 없음) | 열림 여부 기록(판정 보조) | 개발 PC |
| M-8 | 회사 도면 열기 성공률(지표 1) | 요구 10절 지표 1 | 회사 PC에서 실제 도면을 앱으로 열기만 한다. 파일·이름·캡처를 밖으로 옮기지 않고 **형식별 시도 수·성공 수·실패 ErrorCode 수만** 기록 | 지원 형식 성공률 95% 이상 | 회사 PC, 사람 |

## 11. 변경 이력
| 날짜 | 변경 내용 | 사유 |
|---|---|---|
| 2026-12-12 | 최초 작성: 유효 AC 96개 매핑(폐기 AC 제외, AC-105·106 포함), 실패 경로·경계값, Core 계약 테스트, Headless 흐름, 테스트 ID 요청, 회귀 세트, 픽스처 목록(제작 필요 포함), 성능 측정 방법, 수동 확인 목록 M-1~M-8 | 개발 전 테스트 계획 |
| 2026-12-12 | architecture 승인 후 보완 반영: 1.5절 설정 복원 검증(화면 밖 창 위치, 패널 너비 자르기, 잘못된 필드만 기본값), 스냅 끝점·중점 기본값, S-5 Probe 인라인 오류·[비교] 활성 조건, 메모리 예산 분기(유지 / 닫기 확인 / 저장 확인 선행) | 팀장 지시, architecture 5.2·5.8·9.1 |
| 2026-12-12 | ui-guide 승인 후 보완(fbf65e6) 반영: S-5 `inline.*` 문구별 시험, 메모리 예산 분기를 `confirm.closeViewForCompare` / `…Unsaved`(저장 확인 합친 대화상자, 저장 실패 시 S-5) 기준으로 재작성, AutomationId 요청 추가, 열린 질문 T-17~T-19 | ui-guide 보완, 팀장 재지시 |
| 2026-12-12 | 저장소 루트 `dwg/`의 파일을 `tests/fixtures/sample/`, `tests/fixtures/generators/make-sample/`로 이동, 출처를 `tests/fixtures/README.md`에 기록 | 팀장 지시(사람 승인된 진행) |

## 12. 열린 질문 (팀장 경유)
| 번호 | 질문 | 제안 `[가정]` | 담당 |
|---|---|---|---|
| T-1 | `sample.dxf` 실제 내용(모형 공간 7개: LINE 2·LWPOLYLINE 1·CIRCLE 1·ARC 1·ELLIPSE 1·TEXT 1)이 status·spike-plan의 "LINE 2·CIRCLE 1·ARC 1·LWPOLYLINE 3·TEXT 3"과 다르다 | 실제 확인값을 기대값으로 쓴다. 문서 표기 정정 | 팀장(status), architect(spike-plan) |
| T-2 | 생성기 초안이 sample.dxf와 다른 내용(5개, ELLIPSE·TEXT 없음, 레이어 0)을 만든다 | SP-1에서 DXF와 같은 내용으로 보완 | frontend-dev(SP-1) |
| T-3 | 200MB의 MB 정의 | 200 × 1024 × 1024 바이트, 초과(>)일 때 경고 | architect |
| T-4 | AC-54 30초의 측정 범위 | `[비교]` 클릭 → 결과 화면(두 파일 열기 포함) | architect·사람 |
| T-5 | AC-19 측정 정의 | 입력 이벤트 → 프레임 그리기 완료, p95 | architect |
| T-6 | 기준 PC(4코어·8GB·내장 그래픽)를 누가 언제 준비하나 | - | 사람 |
| T-7 | 측정 퇴화 입력: 각도에서 점이 겹침, 자기 교차 폴리선 면적 | 각도는 "점이 겹쳐 각도를 잴 수 없습니다" 류 안내(문구는 ui-designer), 면적은 부호 없는 신발끈 공식 값 | ui-designer, architect |
| T-8 | 허용 오차와 정확히 같은 차(0.001) | "이하"이므로 동일, 상대 오차 1e-12 허용 | architect |
| T-9 | 교차 선택 창이 원 안에 있고 원주에 닿지 않을 때 | 선택 안 됨(ZWCAD 동작과 같게) | architect |
| T-10 | 최상위 객체의 BYBLOCK 색 | ACI 7로 표시 | architect |
| T-11 | FX-UNSUP(3D 솔리드·래스터·OLE)를 사람이 ZWCAD에서 가상 내용으로 만들어도 되나(래스터는 가상 이미지 파일 필요) | 허용 | 사람 |
| T-12 | 지표 1(회사 도면 열기 성공률)을 회사 PC에서 건수만 기록하는 방식으로 해도 되나 | 건수·ErrorCode만 기록 | 사람 |
| T-13 | architecture 11절은 `tests/fixtures/MANIFEST.md`인데 팀장 지시로 `README.md`에 출처를 기록했다 | README.md로 통일(architecture 표기 정정) | architect |
| T-14 | 주 창 공통 요소 AutomationId 접두어 | `Shell.` | ui-designer |
| T-15 | 저장 직전 다른 프로그램이 원본을 바꾼 경우 감지·경고 여부(요구에 없음) | 1차는 감지하지 않음, 교체 원자성만 시험 | pm·architect |
| T-16 | 실제 exe UI 자동화(FlaUI) 도입 여부 | 1차 미도입, Headless + M-4 | architect·사람 |
| T-17 | 보기 도면 닫기 확인 대화상자 AutomationId(문구는 ui-guide fbf65e6의 `confirm.closeViewForCompare*`, ID는 미정) | `S5.CloseView.*`, `S5.CloseViewUnsaved.*` | ui-designer |
| T-18 | 합친 대화상자의 "저장 후 비교"에서 저장이 버전 선택·정보 손실 경고(S-7 b·c)를 만나면 이어서 띄우는지, 거기서 취소하면 어디로 가는지 | 이어서 띄움, 취소 = 저장 실패와 같게 S-5(보기 도면 유지) | ui-designer |
| T-19 | `scripts/test.sh` 주석의 필터 예 `FullyQualifiedName~AC-31`은 메서드 이름에 `-`를 쓸 수 없어 맞지 않는다 | `--filter "AC=AC-31"`(Trait) 또는 `FullyQualifiedName~AC31_` | devops |
