# 테스트 계획

상태: 완료(Mac 자동 시험 기준, 수동 항목 대기). 2026-12-13 QA 실행·검증 단계 반영(실행 결과 9절, AC 커버리지 1.6절, 결함 9.1절, 수동 확인 10.1절). 이전 계획 상태: 개발 전 계획 작성 2026-12-12.

> 기본 모드로 작성했다. 입력: `docs/requirements.md`(승인됨), `docs/architecture.md`(승인됨, 2026-12-12 승인 후 보완 커밋 41203fb 반영), `docs/spikes/spike-plan.md`(승인됨, 6cecf11 반영), `docs/ui-guide.md`(승인됨, 승인 후 보완 커밋 fbf65e6 반영: `confirm.closeViewForCompare*`, `inline.*`), 스킬 `cad-acadsharp`, `stack-avalonia`.
> 2026-12-12 갱신: 요구 변경 2건(저장 버전 AC1021 이상 제한 / HANDSEED 비정상 파일 읽기 전용)과 `docs/spikes/SP-1-result.md`·`SP-2-result.md`의 확인된 사실을 반영했다(변경 이력 11절). architecture는 3.3 임시 ID·핸들 정책, 3.4 읽기 전용, 5.2 `ErrorCode`, 5.3 `SaveVersionPolicy`, 13절 시험 행, ui-guide는 S-3 c-1, S-4 읽기 전용 상태, S-7 b·e·f, 12절 AutomationId 기준이다. 두 문서 상태는 재승인 대상이다.
> 서비스 유형이 **데스크톱 독립 앱**이라 `docs/api/openapi.yaml`, `docs/db-design.md`가 없다. API 계약 테스트 대신 **Core 계약·아키텍처 테스트**(3절), DB 방언 위험 대신 **플랫폼·라이브러리 위험**(7절)을 둔다.
> 판단이 필요한 기대값은 `[가정]`과 근거를 적었고, 12절에 열린 질문으로 모았다. `[스파이크 의존]`은 SP-n 결과에 따라 기대값이 바뀔 수 있는 테스트다.

## 0. 대상과 규칙

### 0.1 대상 인수 조건
- 유효 AC **104개**: AC-1~AC-91, AC-93, AC-97, AC-99, AC-105~AC-114. (AC-78은 2026-12-12 수정, AC-107~AC-114는 같은 날 추가. 이전 96개 + 8개)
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
- Category 값: `Regression`(5절, 매번), `RoundTrip`, `Compat`(호환성 세트), `WindowsOnly`, `Perf`(CI 기본 제외), `Fuzz`(야간), `SpikeDependent`, `Security`, `ReadOnly`(읽기 전용·저장 차단, 5절 회귀 포함).
- 표의 테스트 이름은 계획 단계 이름이다. 구현 때 같은 접두어(`AC{n}_`)를 유지하면 뒤 부분은 바꿀 수 있다.

## 1. 인수 조건 ↔ 테스트 매핑
상태 값: 미작성 / 작성 / 통과 / 실패 / 미검증 / 폐기 / 수동 대기 / 미커버. **2026-12-13 실행 후 값**이며 시험 개수는 코드의 `Trait("AC", …)`를 스크립트로 수집해 센 값이다(1.6절). 표의 "테스트 이름"은 계획 단계 이름이라 실제 메서드 이름과 다를 수 있다(실제 이름은 코드에서 `--filter "AC=AC-n"`으로 조회).
"수동" 열의 M-n은 10절 수동 확인 목록 번호다.

### 1.1 보기 (F-1~F-12)
| 인수 조건 ID | 화면 ID | 테스트 이름 | 종류 | 프로젝트 | 수동 | 상태 |
|---|---|---|---|---|---|---|
| AC-1 | S-1, S-4 | `AC1_Open_FxBasic_AllModelSpaceEntitiesLoaded`<br>`S1_AC1_CtrlO_SelectFile_OpensAndZoomsExtents` | 통합, UI | Dwg, Desktop | - | 통과(자동 5개: Desktop/Dwg) |
| AC-2 | S-1, S-4 | `S1_AC2_DropSingleDwg_SameResultAsOpen`<br>`S4_AC2_DropMultipleFiles_OpensFirst_ShowsMultiDropNotice`<br>`S4_AC2_DropNonDwg_Ignored_ShowsNotice` | UI | Desktop | M-4 (탐색기 끌기) | 통과(자동 1개: Desktop) / 수동 대기 |
| AC-3 | S-2 | `S2_AC3_OpenInProgress_ShowsStagesAndCancel`<br>`S2_AC3_OpenInProgress_UiThreadProcessesInputWithin100ms` (가짜 서비스로 열기를 멈춰 둠) | UI | Desktop | M-4 (창 이동) | 통과(자동 2개: Desktop/Dwg) / 수동 대기 |
| AC-4 | S-2, S-1, S-4 | `AC4_OpenAsync_Cancelled_ReturnsCancelled_NoDocument`<br>`S2_AC4_CancelOpen_FromStart_ReturnsToS1`<br>`S2_AC4_CancelOpen_WithPreviousDrawing_KeepsPrevious` | 통합, UI | Dwg, Desktop | - | 통과(자동 4개: Desktop/Dwg) |
| AC-5 | - | `AC5_OpenAndClose_SourceSha256AndLastWriteUnchanged` (호환성 세트 전 파일) | 통합 | Dwg | - | 통과(자동 1개: Dwg) |
| AC-6 | S-3 | `AC6_Open_OtherProcessHoldsReadWriteShare_Succeeds`<br>`AC6_Open_ExclusiveLock_ReturnsFileLocked` `[WindowsOnly]`<br>`S3_AC6_FileLocked_ShowsLockedMessage_AppStillUsable` | 통합, UI | Dwg, Desktop | M-4 (ZWCAD가 연 파일) | 통과(자동 2개: Dwg) / 수동 대기 |
| AC-7 | S-4, S-7 | `S4_AC7_OpenAnother_NoChanges_ReplacesDrawing`<br>`S4_AC7_OpenAnother_WithChanges_ShowsUnsavedConfirm` | UI | Desktop | - | 통과(자동 1개: Desktop) |
| AC-8 | S-4 | `AC8_Read_FxBasic_TwelveKinds_CoordinatesMatchExpectedJson`<br>`AC8_DisplayList_EachKind_ScreenTransformMatchesWorld`<br>`AC8_Spline_ApproximationWithinScreenTolerance`<br>`AC8_Hatch_BoundaryOutline_SolidFilled`<br>`AC8_Dimension_DrawsAnonymousBlock` / `AC8_Dimension_MissingBlock_DrawsDefinitionLines`<br>`S4_AC8_FxBasic_ScreenshotMatchesBaseline` | 통합, 단위, UI | Dwg, Core, Desktop | M-6 (ZWCAD 화면과 눈 비교) | 통과(자동 12개: Desktop/Dwg) / 수동 대기 |
| AC-9 | S-4 | `AC9_NestedInsert_ThreeLevels_CumulativeTransform` (축척·회전·음수 축척)<br>`AC9_Read_FxNested_InsertTransformsMatchExpected`<br>`AC9_BlockCycle_Broken_NoStackOverflow` / `AC9_NestingDepthOver32_Stopped` | 단위, 통합 | Core, Dwg | M-6 | 통과(자동 4개: Core) / 수동 대기 |
| AC-10 | S-4 | `AC10_ColorResolver_ByLayer_UsesLayerColor`<br>`AC10_ColorResolver_ByBlock_UsesInsertColor`<br>`AC10_ColorResolver_Aci1To255_MatchesStandardTable`<br>`AC10_ColorResolver_TrueColor` / `AC10_ColorResolver_ByBlockAtTopLevel_AsAci7` `[가정]` | 단위 | Core | - | 통과(자동 1개: Desktop) |
| AC-11 | S-4 | `AC11_VisibilityFilter_OffOrFrozenLayer_NotInDisplayList`<br>`AC11_BlockContentOnFrozenLayer_Hidden` | 단위 | Core | - | 통과(자동 3개: Core/Desktop) |
| AC-12 | S-4 | `AC12_Read_FxKorean_TextEqualsSource` (AC1015·AC1018·AC1032, 코드 페이지. **AC1015·AC1018 판 입력은 ZWCAD가 저장한 FX-KOREAN-LEGACY 필요**: ACadSharp는 이 두 형식에 한글을 쓰지 못해 `?`가 되므로(SP-1 2b) 생성기 파일은 읽기 시험 입력이 될 수 없다)<br>`S4_AC12_BundledFont_ContainsAllHangulGlyphsInFixture` | 통합, UI | Dwg, Desktop | M-6 | 부분 통과(자동 2개: Desktop/Dwg; 구형 한글 입력 파일(FX-KOREAN-LEGACY) 없음) / 수동 대기 `[스파이크 의존 SP-4]` |
| AC-13 | S-4 | `AC13_Viewport_FarCoordinates_MaxZoom_ScreenErrorBelowHalfPixel`<br>`AC13_Read_FxFar_CoordinatesExact`<br>`S4_AC13_FxFar_MaxZoom_Pan1px_NoJitterInScreenshot` | 단위(뷰포트), 통합, UI | Core/Desktop, Dwg, Desktop | M-6 | 통과(자동 2개: Core/Desktop) / 수동 대기 |
| AC-14 | S-4, S-11 | `AC14_DisplayList_DashedLinetype_DrawnSolid`<br>`S11_AC14_HelpDisplayLimits_ShowsSolidSubstitution` | 단위, UI | Core, Desktop | - | 통과(자동 3개: Desktop) |
| AC-15 | S-4 | `AC15_ZoomAt_CursorWorldPointStaysFixed` (1.2배 단계, 확대 한계 1e-6~1e6)<br>`S4_AC15_Wheel_ZoomsAtCursor` | 단위(뷰포트), UI | Core/Desktop, Desktop | - | 통과(자동 1개: Desktop) |
| AC-16 | S-4 | `AC16_Pan_MovesInDragDirection`<br>`S4_AC16_MiddleDrag_Pans` / `S4_AC16_SpaceLeftDrag_Pans` | 단위(뷰포트), UI | Core/Desktop, Desktop | - | 통과(자동 2개: Desktop) |
| AC-17 | S-4 | `AC17_ZoomExtents_AllVisibleEntitiesInView`<br>`AC17_ZoomExtents_EmptyDrawing_NoNaN`<br>`S4_AC17_Home_MiddleDoubleClick_ToolbarButton_ZoomExtents` | 단위(뷰포트), UI | Core/Desktop, Desktop | - | 통과(자동 2개: Desktop) |
| AC-18 | S-4 | `S4_AC18_PointerMove_StatusBarShowsWorldXY_WithDrawingPrecision` (LUPREC 0·3·8)<br>`S4_AC18_PointerLeavesCanvas_ShowsDash` | UI | Desktop | - | 통과(자동 2개: Desktop) |
| AC-19 | S-4 | `AC19_FxPerf_ZoomPan_FrameTimeP95` (8절 측정) | 성능 | Perf | M-5 (기준 PC) | 미커버(기준 PC 측정 대기, M-5) `[스파이크 의존 SP-3]` |
| AC-20 | S-4 | `S4_AC20_LayerPanel_ListsAllLayers_NameColorOnFrozenLocked` (자연 정렬 포함) | UI | Desktop | - | 통과(자동 1개: Desktop) |
| AC-21 | S-4 | `S4_AC21_ToggleLayerVisibility_HidesAndShowsImmediately` (표시 목록 항목 수 + 스크린샷) | UI | Desktop | - | 통과(자동 1개: Desktop) |
| AC-22 | S-4 | `AC22_ViewVisibility_NotPartOfModel`<br>`S4_AC22_HideLayer_SaveReopen_LayerOnStateUnchanged` | 단위, UI+왕복 | Core, Desktop | - | 통과(자동 1개: Desktop) |
| AC-23 | S-4 | `AC23_Pick_Within5px_Selects` / `AC23_Pick_At5_01px_NotSelected`<br>`AC23_Pick_Overlapping_SelectsTopmostByDrawOrder`<br>`S4_AC23_Click_HighlightsSelection`<br>`S4_AC23_Scaling150_TolIs7_5PhysicalPx` | 단위, UI | Core, Desktop | M-4 (배율 150%) | 통과(자동 6개: Core/Desktop) / 수동 대기 |
| AC-24 | S-4 | `AC24_Window_LeftToRight_OnlyFullyInside` (경계 위는 포함 `[가정]`)<br>`AC24_Window_InsertUsesBlockInnerGeometry` | 단위 | Core | - | 통과(자동 4개: Core/Desktop) |
| AC-25 | S-4 | `AC25_Crossing_RightToLeft_IntersectingOrInside`<br>`AC25_Crossing_LineThroughWindowEndpointsOutside_Selected`<br>`AC25_Crossing_WindowInsideCircleNotTouching_NotSelected` `[가정]` | 단위 | Core | - | 통과(자동 5개: Core/Desktop) |
| AC-26 | S-4 | `AC26_SelectionSet_Remove_ShiftClick`<br>`S4_AC26_Esc_Idle_ClearsSelection`<br>`S4_AC26_Esc_DuringCommand_CancelsCommand_KeepsSelection` | 단위, UI | Core, Desktop | - | 통과(자동 3개: Core/Desktop) |
| AC-27 | S-4 | `AC27_LockedLayer_NotSelectedByClickWindowCrossing`<br>`AC27_OffFrozenPanelHidden_NotSelectable`<br>`AC27_EditCommand_LockedHandles_ExcludedByCore`(UI 우회 호출)<br>`S4_AC27_ClickLocked_ShowsLockedPickStatus` | 단위, UI | Core, Desktop | - | 통과(자동 5개: Core/Desktop) |
| AC-28 | S-4 | `S4_AC28_SingleSelection_ShowsCommonAndKindProperties` (Theory: 선·원·호·폴리선·문자·블록 참조·치수)<br>`AC28_PolylineLength_WithBulge` | UI, 단위 | Desktop, Core | - | 통과(자동 1개: Desktop) |
| AC-29 | S-4 | `S4_AC29_MultiSelection_ShowsCountAndPerKindCounts` | UI | Desktop | - | 통과(자동 2개: Desktop) |
| AC-30 | S-4 | `S4_AC30_PropertyPanel_ReadOnly_ModelUnchanged_NotDirty` | UI | Desktop | - | 통과(자동 1개: Core) |
| AC-31 | S-3 | `AC31_Probe_AC1014_AC1012_AC1009_UnsupportedVersion`<br>`AC31_Probe_UnknownHeader_UnsupportedVersionUnknown`<br>`AC31_Probe_ReadsHeaderOnly` (헤더 뒤 무작위 바이트여도 UnsupportedVersion)<br>`S3_AC31_ShowsFileVersionAndSupportedRange_AppContinues` | 통합, UI | Dwg, Desktop | - | 통과(자동 3개: Desktop/Dwg) |
| AC-32 | S-3 | `AC32_Open_FxBad_ReturnsCorruptFile` (Theory: 50%·90% 자름, 텍스트 파일, 0바이트, 헤더만 AC1032)<br>`AC32_Open_MutatedFiles_NoProcessCrash` `[Fuzz]`<br>`S3_AC32_CorruptFile_ShowsMessage_NextOpenSucceeds` | 통합, UI | Dwg, Desktop | - | 통과(자동 7개: Dwg) `[스파이크 의존 SP-5]` |
| AC-33 | S-3, S-4 | `AC33_Open_FxUnsupported_SkippedEntitiesCountedByKind_OthersLoaded`<br>`S4_AC33_NoticeBar_ShowsSkippedKindsAndCounts` | 통합, UI | Dwg, Desktop | - | 통과(자동 2개: Desktop/Dwg) |
| AC-34 | S-3, S-5 | `AC34_Probe_Exactly200MB_NoWarning` / `AC34_Probe_200MBPlus1Byte_FileTooLarge` (희소 파일)<br>`S3_AC34_LargeFile_Continue_Opens` / `S3_AC34_LargeFile_Cancel_ReturnsPrevious` / `S3_AC34_DefaultButtonIsCancel`<br>`S5_AC34_LargeFile_InlineWarning_CompareEnabled_OpensWithAccepted` | 통합, UI | Dwg, Desktop | - | 통과(자동 3개: Desktop/Dwg) |
| AC-35 | S-3 | `AC35_OpenOptions_DefaultTimeout_120s`<br>`AC35_Open_TimeoutExceeded_ReturnsOpenTimeout_PreviousKept` (시간 제한 200ms 주입 + 느린 가짜 읽기)<br>`S3_AC35_Timeout_ShowsMessage_AppContinues` | 단위, 통합, UI | Core, Dwg, Desktop | - | 통과(자동 2개: Dwg) `[스파이크 의존 SP-5]` |
| AC-36 | S-3 | `S3_AC36_ErrorDialog_NoExceptionMessageStackOrFullPath` (모든 ErrorCode)<br>`AC36_ErrorLog_HasCodeAndStack_FileNameOnly_NoTextContent` | UI, 통합 | Desktop, Dwg | - | 통과(자동 4개: Desktop) |
| AC-37 | S-4 | `AC37_Open_FxXref_ExternalReferencesFileNamesOnly_NotDrawn`<br>`S4_AC37_NoticeBar_ShowsXrefCountAndNames` | 통합, UI | Dwg, Desktop | - | 통과(자동 2개: Desktop/Dwg) |
| AC-38 | S-4 | `AC38_Read_FxLayout_LayoutsWithPaperSpaceEntities`<br>`S4_AC38_LayoutTab_ShowsPaperSpace_EditingDisabled_NoticeShown` | 통합, UI | Dwg, Desktop | - | 통과(자동 1개: Dwg) |
| AC-39 | S-4 | `AC39_Distance_ReturnsDistanceDxDy` (3-4-5, 음수 Δ, 같은 점=0, 원거리 좌표)<br>`S4_AC39_MeasureDistance_FormatsWithDrawingPrecision` | 단위, UI | Core, Desktop | - | 통과(자동 3개: Core/Desktop) |
| AC-40 | S-4 | `AC40_Angle_VertexTwoPoints` (0·45·90·180°, 범위 0~180)<br>`AC40_Angle_TwoLines` (평행=0)<br>`AC40_Angle_CoincidentPoints_ReturnsUndefined` `[가정]`<br>`S4_AC40_MeasureAngle_ByLinesButton` | 단위, UI | Core, Desktop | - | 통과(자동 5개: Core/Desktop) |
| AC-41 | S-4 | `AC41_Area_ClosedPolyline_AreaPerimeter` (사각형, 벌지 반원)<br>`AC41_Area_Circle_PiR2`<br>`AC41_Area_OpenPolylineOrLine_NotClosed`<br>`S4_AC41_NotClosed_ShowsPromptError` | 단위, UI | Core, Desktop | - | 통과(자동 6개: Core/Desktop) |
| AC-42 | S-1 | `AC42_RecentFiles_AddMovesToTop_Max10`<br>`AC42_RecentFiles_DuplicateCaseInsensitive_MovedNotDuplicated`<br>`S1_AC42_RecentList_PersistsAfterRestart` (임시 설정 폴더) | 단위, UI | Desktop | - | 통과(자동 2개: Desktop) |
| AC-43 | S-1 | `S1_AC43_RecentMissingFile_ShowsNotFoundRecent_RemovesItem` | UI | Desktop | - | 통과(자동 1개: Desktop) |
| AC-44 | S-4 | `AC44_FontResolver_UnmappedShx_UsesDefaultFont`<br>`AC44_FontResolver_MappedShx_UsesMapping`<br>`AC44_FontResolver_TrueTypeNotInstalled_UsesDefault` `[가정]` | 단위 | Core | - | 통과(자동 1개: Desktop) `[스파이크 의존 SP-4]` |
| AC-45 | S-9 | `AC45_FontResolver_Report_ListsFontsAndResult`<br>`S9_AC45_FontReport_SortedDefaultMappedTrueType`<br>`S9_AC45_NoTextStyles_ShowsEmpty` | 단위, UI | Core, Desktop | - | 통과(자동 2개: Desktop) |
| AC-46 | S-8, S-9 | `S8_AC46_AddMapping_ReopenDrawing_Applied`<br>`S8_AC46_Mapping_PersistsAfterRestart`<br>`S9_AC46_AddSelectedMapping_OpensS8WithName` | UI | Desktop | - | 통과(자동 3개: Desktop) |
| AC-47 | S-4, S-8 | `AC47_ColorResolver_Aci7_InvertsWithBackground`<br>`S4_AC47_CtrlB_TogglesImmediately_PersistsAfterRestart` | 단위, UI | Core, Desktop | - | 통과(자동 4개: Desktop) |

### 1.2 비교 (F-13~F-18)
| 인수 조건 ID | 화면 ID | 테스트 이름 | 종류 | 프로젝트 | 수동 | 상태 |
|---|---|---|---|---|---|---|
| AC-48 | S-5, S-6 | `S5_AC48_SelectAAndB_Compare_OpensResultWorkspace` | UI | Desktop | - | 통과(자동 10개: Desktop) |
| AC-49 | S-5 | `S5_AC49_SwapAB_SwapsPaths_KeepsOptions_ReprobesBoth`<br>`AC49_CompareSwapped_AddedDeletedInverted_ChangedSame` | UI, 단위 | Desktop, Core | - | 통과(자동 1개: Desktop) |
| AC-50 | S-5 | `S5_AC50_SamePath_ShowsSameFile_CompareDisabled` (대소문자 차이, `..`, 상대 경로)<br>`AC50_PathNormalization_EquivalentPathsEqual` | UI, 단위 | Desktop | - | 통과(자동 1개: Desktop) |
| AC-51 | S-3, S-5 | `S5_AC51_BCorrupt_ShowsTargetBAndReason_ReturnsToS5_FieldErrorBorder`<br>`S5_AC51_AUnsupportedVersionAtOpenTime_ShowsTargetA` (Probe 뒤 파일이 바뀐 경우) | UI | Desktop | - | 통과(자동 2개: Desktop) |
| AC-52 | S-2, S-5 | `S2_AC52_CompareCancel_ReturnsToS5_StatusCancelled`<br>`AC52_CompareAsync_CancellationHonored` | UI, 단위 | Desktop, Core | - | 통과(자동 3개: Core/Desktop) |
| AC-53 | - | `AC53_Compare_SourcesSha256AndLastWriteUnchanged` | 통합 | Dwg | - | 통과(자동 2개: Core) |
| AC-54 | S-6 | `AC54_Compare50kPlus50k_Under30s` (8절) | 성능 | Perf | M-5 | 통과(Mac smoke, 참고) / 기준 PC 측정 대기(M-5) |
| AC-55 | S-6 | `AC55_Classify_AddedDeletedChangedUnchanged` | 단위 | Core | - | 통과(자동 2개: Core) |
| AC-56 | S-6 | `AC56_SameHandleSameKind_Matched`<br>`AC56_SameHandleDifferentKind_NotMatched_DeletedAndAdded`<br>`AC56_HandleChangedIdenticalCopy_GeometryFallbackUnchanged`<br>`AC56_GeometryFallback_NeverProducesChanged`<br>`AC56_GeometryFallback_DifferentLayer_NotMatched`<br>`AC56_GeometryFallback_Duplicates_OneToOneByHandleOrder` | 단위 | Core | M-2 (ZWCAD 핸들 유지) | 통과(자동 8개: Core) / 수동 대기 `[스파이크 의존 SP-2]` |
| AC-57 | S-6 | `AC57_EachProperty_ChangeRecordedWithKey` (Theory: 기하, 반지름, 레이어, 색, 선종류, 문자 내용, 문자 높이, 블록 이름, 삽입점, 축척, 회전, 속성값)<br>`AC57_MultipleChanges_AllRecorded` | 단위 | Core | - | 통과(자동 3개: Core) |
| AC-58 | S-6 | `AC58_DiffBelowTolerance_Same` (0.0009)<br>`AC58_DiffEqualTolerance_Same` (0.001, `[가정]` 상대 오차 1e-12 허용)<br>`AC58_DiffAboveTolerance_Changed` (0.0011)<br>`AC58_ArcAngle_ComparedViaEndpoints` `[가정]` | 단위 | Core | - | 통과(자동 3개: Core) |
| AC-59 | S-6 | `AC59_DrawOrderOnly_ZeroDiffs`<br>`AC59_FxCmpOrder_StorageOrderOnly_ZeroDiffs` | 단위, 통합 | Core, Dwg | - | 통과(자동 1개: Core) |
| AC-60 | S-6 | `AC60_PaperSpaceEntities_NotCompared_FlagSet`<br>`S6_AC60_ShowsPaperSpaceIgnoredLabel` | 단위, UI | Core, Desktop | - | 통과(자동 1개: Core) |
| AC-61 | S-6 | `AC61_BlockDefinitionChanged_InsertChanged_WithBlockDefinitionKey`<br>`AC61_NestedBlockChanged_PropagatesToOuterInsert`<br>`AC61_AnonymousDimensionBlock_NotPropagated` | 단위 | Core | - | 통과(자동 4개: Core) |
| AC-62 | S-6 | `AC62_GoldenPairs_ResultEqualsExpectedJson` (FX-CMP-GOLD 전 쌍, 누락 0·오탐 0)<br>`AC62_FxRev_ResultEqualsHumanAnswerList` (ZWCAD 개정본) | 통합 | Dwg (+Core) | M-3 (FX-REV 제작) | 통과(자동 3개: Core) / 수동 대기 |
| AC-63 | S-6 | `AC63_DiffStyleMap_StatusToColorPerCanvas`<br>`S6_AC63_SideBySide_HeadersAndLegends`<br>`S6_AC63_Screenshot_MatchesBaseline` | 단위, UI | Core/Desktop, Desktop | - | 통과(자동 2개: Desktop) |
| AC-64 | S-6 | `S6_AC64_CountsEqualDiffListPerKind_AfterExcludedLayers` | UI | Desktop | - | 통과(자동 1개: Desktop) |
| AC-65 | S-6 | `S6_AC65_ToggleKind_HidesInBothCanvases` (체크 상자, Ctrl+1~4)<br>`S6_AC65_ToggledOffKind_HiddenInList` `[가정]` | UI | Desktop | - | 통과(자동 1개: Desktop) |
| AC-66 | S-6 | `S6_AC66_ClickChangedOnA_HighlightsBothAndSelectsRow`<br>`S6_AC66_ClickUnchanged_NoAction` | UI | Desktop | - | 통과(자동 1개: Desktop) |
| AC-67 | S-6 | `AC67_SyncedViewport_SharedCenterAndScale`<br>`S6_AC67_ZoomPanExtentsOnEitherSide_RangeDiffWithin1Px` (배율 100%·150%, 홀수 폭) | 단위(뷰포트), UI | Core/Desktop, Desktop | M-4 (실제 Windows 배율) | 통과(자동 1개: Desktop) / 수동 대기 |
| AC-68 | S-6 | `S6_AC68_NoDiffs_ShowsNoDifferences`<br>`S6_AC68_OnlyLayerDiffs_ShowsLayerOnlyMessage` | UI | Desktop | - | 통과(자동 1개: Desktop) |
| AC-69 | S-6 | `AC69_ChangeSummary_Format` (반지름, 레이어, 문자 20자 생략, 위치 이동, 블록 정의 변경, "외 N개")<br>`S6_AC69_DiffList_ColumnsPerRow` | 단위, UI | Core, Desktop | - | 통과(자동 2개: Core/Desktop) |
| AC-70 | S-6 | `S6_AC70_SelectRow_BothViewsFitObject_HighlightPerKind` (삭제=A, 추가=B, 변경=양쪽, 최소 표시 크기) | UI | Desktop | - | 통과(자동 1개: Desktop) |
| AC-71 | S-6 | `S6_AC71_FilterByKindAndLayer_OnlyMatchingRows`<br>`S6_AC71_FilterNoMatch_ShowsEmptyFilter` | UI | Desktop | - | 통과(자동 3개: Core/Desktop) |
| AC-72 | S-6 | `S6_AC72_F8_ShiftF8_FollowFilteredOrder`<br>`S6_AC72_WrapAround_ShowsWrapStatus` | UI | Desktop | - | 통과(자동 1개: Desktop) |
| AC-73 | S-5, S-6 | `AC73_Moved0_01_Tolerance0_001_Changed`<br>`AC73_Moved0_01_Tolerance0_1_Unchanged`<br>`S5_AC73_ChangeTolerance_Rerun_NewResult` | 단위, UI | Core, Desktop | - | 통과(자동 4개: Core/Desktop) |
| AC-74 | S-5, S-6 | `AC74_ExcludedLayer_RemovedFromResultsAndCounts`<br>`AC74_ExcludedOnEitherSide_Removed` `[가정]`<br>`AC74_ExcludedLayer_CaseInsensitive` | 단위 | Core | - | 통과(자동 4개: Core/Desktop) |
| AC-75 | S-5 | `AC75_GeometryOnly_ColorLinetypeDiff_Unchanged`<br>`AC75_GeometryOnly_LayerDiff_StillChanged` `[가정]` | 단위 | Core | - | 통과(자동 2개: Core) |
| AC-76 | S-6 | `AC76_Csv_HeaderColumns_Utf8Bom_KoreanReadBack`<br>`AC76_Csv_QuotesCommasNewlines_Escaped`<br>`AC76_Csv_FormulaInjection_Prefixed` (`= + - @`)<br>`S6_AC76_Export_FullListRegardlessOfFilter` `[가정]` / `S6_AC76_ExportReadOnlyTarget_ShowsExportError` | 단위, UI | Core, Desktop | M-4 (엑셀에서 열기) | 통과(자동 7개: Core/Desktop) / 수동 대기 |
| AC-105 | S-6 | `AC105_LayerDiffs_AddDeleteColorLinetypeOnFrozenLocked`<br>`AC105_HeaderSettingsChanged_NotReported`<br>`S6_AC105_LayerDiffTab_RowsAndEmptyMessage` | 단위, UI | Core, Desktop | - | 통과(자동 5개: Core/Desktop) |
| AC-106 | S-6 | `S6_AC106_PointerMoveOnA_SyncCursorOnBAtSameWorldPoint`<br>`S6_AC106_PointerLeavesBoth_SyncCursorRemoved` | UI | Desktop | - | 통과(자동 1개: Desktop) |

### 1.3 편집 공통 (F-19~F-21)
| 인수 조건 ID | 화면 ID | 테스트 이름 | 종류 | 프로젝트 | 수동 | 상태 |
|---|---|---|---|---|---|---|
| AC-77 | S-4, S-7 | `S4_AC77_FirstEdit_TitleAsterisk`<br>`S4_AC77_UndoToSavedPoint_AsteriskCleared`<br>`S7_AC77_CloseOrOpenWithChanges_SaveDontSaveCancel` (각 버튼 결과, 기본 버튼=저장, Esc=취소)<br>`S7_AC77_SaveFails_OriginalActionAborted` | UI | Desktop | - | 통과(자동 7개: Desktop) |
| AC-78 | S-7 | `AC78_WritableVersions_Equals_AC1021_AC1024_AC1027_AC1032` (AC1015·AC1018 없음)<br>`AC78_SaveVersionPolicy_SourceWritable_Theory` (원본 AC1021·1024·1027·1032 → 선택 창 없음, 초기 버전 = 원본 버전, 저장·다른 이름으로 저장 모두)<br>`AC78_DefaultSaveVersion_IsAC1032` `[가정, ZWCAD 열림 확인 대기]`<br>`AC78_Save_SourceWritable_SavedInSameVersion` (Theory 4개 버전, 다시 읽어 `Probe` 버전 확인)<br>`AC78_SaveAsync_RequestVersionAc1015OrAc1018_UnsupportedSaveVersion_NoTempFile_OriginalUnchanged` (방어용 거절, 원본 해시 불변, 임시 파일 없음)<br>`AC78_VersionList_SameForAnsiAndKoreanDrawings` (비ANSI 문자 유무와 무관)<br>`S7_AC78_VersionDialog_ListsOnlyFour_NoItemAc1015Ac1018` (AutomationId `S7.SaveVersion.Item.AC1015`·`.AC1018` **없음**, `.AC1032`·`.AC1027`·`.AC1024`·`.AC1021` 순서, 사유 한 줄 `S7.SaveVersion.LegacyNote` 보임)<br>`S7_AC78_VersionDialog_DefaultSelected_AC1032`<br>`S7_AC78_SourceAc1032_CtrlS_NoDialog_SavesDirectly` | 단위, 왕복, UI | Core, Dwg, Desktop | M-1 | 통과(자동 8개: Core/Desktop/Dwg) / 수동 대기 `[ZWCAD 열림은 M-1 대기]` |
| AC-79 | S-7 | `AC79_SafeFileSaver_FailAtWrite/Flush/Verify/Replace_OriginalSha256Unchanged_TempRemoved` (Theory, 실패 주입)<br>`S7_AC79_SaveFailed_ShowsMessage` | 단위, UI | Core, Desktop | - | 통과(자동 11개: Desktop/Dwg) |
| AC-80 | S-7 | `AC80_FirstOverwrite_CreatesBakWithOriginalContent`<br>`AC80_SecondSaveSameSession_BakUnchanged`<br>`AC80_ExistingBak_Overwritten` `[가정]`<br>`AC80_SaveAs_NoBak` | 단위 | Core | - | 통과(자동 1개: Dwg) |
| AC-81 | S-7 | `AC81_Overwrite_UnreadInfo_NeedsConfirmation`<br>`S7_AC81_LossWarning_SaveAsDefault_SaveAnyway_Cancel`<br>`S7_AC81_SaveAs_NoLossWarning`<br>`S7_AC81_AfterSaveAnyway_NotAskedAgainSameCount` `[가정]` | 통합, UI | Dwg, Desktop | - | 통과(자동 5개: Desktop/Dwg) `[스파이크 의존 SP-1]` |
| AC-82 | S-7 | `AC82_SaveAs_NewFileCreated_OriginalUnchanged`<br>`S7_AC82_SaveAs_TitleRecentAndEditTargetBecomeNewPath`<br>`S7_AC82_SaveAs_NoExtension_AppendsDwg` | 통합, UI | Dwg, Desktop | - | 통과(자동 4개: Desktop/Dwg) |
| AC-83 | - | `AC83_RoundTrip_NoEdit_CountKindCoordsLayersHandlesEqual` (호환성 세트 × WritableVersions = AC1021·1024·1027·1032. AC1015·AC1018은 저장 대상이 아니므로 이 시험에서 뺀다. SP-1: ACadSharp 재읽기 기준 불일치 0)<br>`AC83_RoundTrip_AfterEachCommand_ReopensAsEdited` (6개 명령)<br>`AC83_RoundTrip_UntouchedEntities_CoordinatesBitIdentical` | 왕복 | Dwg | M-1 | 통과(자동 4개: Dwg) / 수동 대기 `[ZWCAD 열림은 M-1 대기]` |
| AC-84 | - | (자동 없음) | 수동 | - | **M-1** | 수동 대기(M-1) |
| AC-85 | S-4 | `AC85_EachCommand_Undo_RestoresModel_Redo_Reapplies` (Theory: 삭제·이동·복사·선·문자·레이어 변경)<br>`S4_AC85_CtrlZ_CtrlY_CtrlShiftZ` | 단위, UI | Core, Desktop | - | 통과(자동 4개: Core/Desktop) |
| AC-86 | S-4 | `AC86_Undo50Steps_AllRestored`<br>`AC86_Capacity100_OldestDropped`<br>`AC86_UndoAfterSave_Works_BecomesDirty` | 단위 | Core | - | 통과(자동 9개: Core/Dwg) |
| AC-87 | S-4 | `AC87_Snap_EndpointMidpoint_Within10px`<br>`AC87_Snap_Beyond10px_None`<br>`AC87_Snap_MultipleCandidates_NearestWins`<br>`AC87_Snap_InsideBlock_TransformedPoints`<br>`AC87_Snap_CircleAndFullEllipse_NoCandidates`<br>`AC87_Snap_ArcAndBulgeSegment_EndAndMid`<br>`AC87_Snap_MidpointDisabled_OnlyEndpoint`<br>`S4_AC87_Marker_ShowsKind_ClickUsesExactCoordinate` | 단위, UI | Core, Desktop | - | 통과(자동 11개: Core/Desktop) |
| AC-88 | S-4 | `S4_AC88_F3_TogglesSnapImmediately_ButtonAndStatusBar`<br>`S4_AC88_ToolbarSnapChange_NotWrittenToSettings` (세션 한정, architecture 5.8) | UI | Desktop | - | 통과(자동 3개: Core/Desktop) |

### 1.4 편집 1차 범위 (F-22~F-32 중 유효)
| 인수 조건 ID | 화면 ID | 테스트 이름 | 종류 | 프로젝트 | 수동 | 상태 |
|---|---|---|---|---|---|---|
| AC-89 | S-4 | `AC89_Delete_RemovesEntities`<br>`AC89_DeleteSaveReopen_Absent`<br>`S4_AC89_DeleteKey_ShowsDeletedStatus` | 단위, 왕복, UI | Core, Dwg, Desktop | - | 통과(자동 7개: Core/Desktop/Dwg) |
| AC-90 | S-4 | `AC90_Move_EachKind_GeometryDisplaced_OtherPropertiesSame` (Theory: 12종)<br>`AC90_MoveSaveReopen_Displaced`<br>`S4_AC90_Move_BaseTarget_And_AtDxDy`<br>`S4_AC90_NonMovableKinds_ExcludedWithWarning` `[스파이크 의존 SP-6]` | 단위, 왕복, UI | Core, Dwg, Desktop | M-1 (편집 반영 파일) | 통과(자동 15개: Core/Desktop/Dwg) / 수동 대기 |
| AC-91 | S-4 | `AC91_Copy_NewTempIds_SameProperties_OriginalUnchanged` (복사본은 `Handle.IsTemporary`, 원본 핸들·속성 불변)<br>`AC91_Copy_InsertWithAttributes_AttribNewHandles`<br>`AC91_CopySaveReopen_NoHandleCollision_HandleSeedAboveMaxHandle` (저장 뒤 다시 읽은 도면의 핸들 중복 0, 파일 HANDSEED > 최대 핸들, 복사본 핸들 = 대응표 값)<br>`S4_AC91_Copy_SelectsNewCopies`<br>`S4_AC91_PropertyHandle_PendingText_ThenRealHandleAfterSave` (1.5절 d) | 단위, 왕복, UI | Core, Dwg, Desktop | M-1 | 통과(자동 28개: Core/Desktop/Dwg) / 수동 대기 `[스파이크 의존 SP-6]` (SP-2 핸들 정책은 1.5절 d에서 시험) |
| AC-93 | S-4 | `AC93_AddLine_OnCurrentLayer`<br>`S4_AC93_LineTool_ContinuousSegments_OneUndoEach`<br>`S4_AC93_ZeroLength_ShowsZeroLineError` | 단위, UI | Core, Desktop | - | 통과(자동 7개: Core/Desktop/Dwg) |
| AC-97 | S-10 | `AC97_EditText_OnlyContentChanges` (TEXT, 서식 없는 MTEXT, 서식 있는 MTEXT 원문)<br>`AC97_EditTextKorean_SaveReopen_Intact`<br>`S10_AC97_DoubleClickOrF2_OpensEditor`<br>`S10_AC97_UnchangedContent_NoCommand` | 단위, 왕복, UI | Core, Dwg, Desktop | M-4 (한글 IME) | 통과(자동 7개: Core/Desktop/Dwg) / 수동 대기 |
| AC-99 | S-4 | `AC99_ChangeLayer_OnlyLayerChanges`<br>`AC99_SetCurrentLayer_NewLinesGoThere_NotUndoable`<br>`AC99_ChangeLayer_ToLockedLayer_Allowed` `[가정]`<br>`AC99_CurrentLayer_SavedAsClayer` `[가정]`<br>`S4_AC99_CtrlL_PickerPopup_StatusMessage` | 단위, 왕복, UI | Core, Dwg, Desktop | - | 통과(자동 7개: Core/Desktop/Dwg) |

### 1.4-1 저장 버전·읽기 전용 (AC-107~AC-114, 2026-12-12 추가)
입력 파일(6.1절): AC1015·AC1018 판은 FX-VERSIONS, 한글이 든 구형 판은 FX-KOREAN-LEGACY(ZWCAD 제작), 비정상 HANDSEED 파일은 FX-HANDSEED-BAD(FixtureGen이 FX-BASIC에서 파생). 화면 문구는 키(`save.*`, `notice.readOnly.*`, `dialog.readOnly.*`, `error.*`)가 문구 사전과 같은지로 확인한다.

| 인수 조건 ID | 화면 ID | 테스트 이름 | 종류 | 프로젝트 | 수동 | 상태 |
|---|---|---|---|---|---|---|
| AC-107 | S-7 | `AC107_SaveVersionPolicy_SourceAc1015Ac1018_NeedsVersionChoice_ShowDowngradeNotice_InitialAc1032` (Theory: 두 형식 × 저장·다른 이름으로 저장)<br>`AC107_SaveVersionPolicy_SourceAc1021Plus_SaveAs_NoChoice_OriginalFormatProposed` (Q-19, architecture 5.3 주석)<br>`S7_AC107_CtrlS_Ac1015Source_ShowsNoticeAndVersionDialog` (안내 = `save.versionUpgradeNotice`, `S7.SaveVersion.Notice`·`.OriginalFormat`·`.BackupNote`, 버튼 `.Overwrite`(기본)·`.SaveAs`·`.Cancel`)<br>`S7_AC107_SaveAs_Ac1018Source_B2Dialog_NoOverwriteButton_NoBackupNote`<br>`S7_AC107_Cancel_NothingWritten_DirtyUnchanged_FileHashUnchanged`<br>`S7_AC107_FromCloseConfirm_SaveThenVersionCancel_AbortsOriginalAction` (ui-guide S-7 흐름)<br>`S7_AC107_OrderIs_VersionDialog_Then_LossWarning` (b → c)<br>`S7_AC107_Ac1021Source_CtrlS_NoVersionDialog` | 단위, UI | Core, Desktop | M-9 | 통과(자동 5개: Core/Desktop) / 수동 대기 |
| AC-108 | S-7, S-4 | `AC108_Overwrite_Ac1015Source_BakHoldsOriginalBytes_SavedAtChosenVersion` (`.bak` SHA-256 = 열기 전 원본, 새 파일 `Probe` 버전 = 선택 버전, Theory 4개 선택 버전)<br>`AC108_SaveAs_Ac1018Source_OriginalHashAndMtimeUnchanged_NoBak`<br>`AC108_AfterSave_SourceVersionAndHeaderSourceVersionUpdated_SecondCtrlS_NoDialog`<br>`AC108_SaveFails_SourceVersionUnchanged`<br>`S4_AC108_StatusBarVersion_UpdatedAfterSave` (`S4.Status.Version`, `status.savedUpgraded`)<br>`S4_AC108_SaveAs_TitleRecentEditTargetFollowNewPath` | 통합, UI | Dwg, Desktop | M-9 | 통과(자동 3개: Core/Desktop) / 수동 대기 |
| AC-109 | - | `AC109_RoundTrip_KoreanAc1015Ac1018_To_Ac1021Plus_TextEqualsSource` (Theory: 원본 AC1015·AC1018 × 저장 AC1021·1024·1027·1032, TEXT·MTEXT·문자 스타일·레이어 이름·블록 이름의 한글, 입력 FX-KOREAN-LEGACY)<br>`AC109_Save_NoQuestionMarkSubstitution_AllStringFields` (저장 파일 전체 문자열에 `?` 없음, 원본에 `?`가 없을 때)<br>`AC109_Overwrite_BakKeepsOriginalKoreanBytes`<br>`S4_AC109_Ac1015Korean_SaveReopen_DisplayedTextEqualsBefore` | 왕복, UI | Dwg, Desktop | M-10 | 부분 통과(자동 1개: Dwg; 구형 한글 왕복은 ACadSharp가 AC1015·AC1018에 한글을 쓰지 못해 자동 불가, M-10) / 수동 대기 `[스파이크 의존 SP-4: 열 때 한글 정상 디코딩]`, 입력 파일 제작 필요 |
| AC-110 | S-1, S-4 | `AC110_Open_HandleSeedBelowMax_Succeeds_IsReadOnly_ReasonHandleSeedInvalid` (FX-HANDSEED-BAD 변형: 낮춤 / 최대와 같음 / 비그래픽 객체가 최대)<br>`AC110_HandleSeedCheck_Boundary_SeedEqualsMax_Invalid_SeedMaxPlus1_Valid` (메모리 문서, Theory)<br>`AC110_HandleSeedCheck_MaxHandleCoversNonGraphicalObjectsAndTables`<br>`AC110_HandleSeedCheck_Throws_ReasonHandleCheckFailed_OpensReadOnly` `[가정]`<br>`AC110_Open_NormalFixtures_NotReadOnly` (호환성 세트 전부. 오탐 0, ZWCAD 제작 파일은 출처별로 따로 보고)<br>`AC110_ViewTools_ReadOnlyDoc_SameResultsAsNormalCopy` (표시 목록 항목 수·확대·레이어 켜고 끄기·선택·속성·측정 값이 HANDSEED만 고친 같은 도면과 같음)<br>`AC110_OpenForCompare_RetainForSaveFalse_NoHandleCheck`<br>`S4_AC110_OpenReadOnly_NoErrorDialog_ViewToolsEnabled` | 통합, 단위, UI | Dwg, Core, Desktop | M-11 | 통과(자동 7개: Core/Desktop/Dwg) / 수동 대기 `[스파이크 의존 SP-3: 점검 시간]` |
| AC-111 | S-3, S-4 | `S4_AC111_TitleHasReadOnlySuffix_NoAsterisk` (`Shell.Window`, `title.readOnlySuffix`)<br>`S4_AC111_StatusBadge_ReadOnly_SymbolAndText` (`S4.Status.ReadOnly`, 글자 + 🔒)<br>`S3_AC111_NoticeBar_OnceAfterOpen_TextPerReason` (`S4.Notice.ReadOnly`, `HandleSeedInvalid`·`HandleCheckFailed`·generic 문구가 사전과 같음)<br>`S3_AC111_NoticeClosed_BadgeRemains_NoticeNotReshown`<br>`S3_AC111_BadgeClickOrEnter_OpensReasonDialog` (`S3.ReadOnlyReason`, `.Ok` 하나)<br>`S3_AC111_NoticeDetails_OpensSameReasonDialog`<br>`S3_AC111_CompareRoundTrip_NoticeNotReshown`<br>`S3_AC111_CloseAndReopenSameFile_NoticeShownAgain` `[가정]`<br>`S3_AC111_ReasonDialog_NoFullPathNoExceptionText` `[Security]` | UI | Desktop | M-9 | 통과(자동 3개: Desktop) / 수동 대기 |
| AC-112 | S-4, S-10 | `AC112_CommandStack_Execute_ReadOnly_RejectedDocumentReadOnly` (Theory: 삭제·이동·복사·선·문자 수정·레이어 변경 + `SetCurrentLayer`. 모델·`PendingSaveHandles`·스택 불변)<br>`AC112_UndoRedo_ReadOnly_NoOp_CanUndoFalse`<br>`S4_AC112_EditToolbarMenuAndCurrentLayer_Disabled` (`S4.EditBar.Delete`·`.Move`·`.Copy`·`.Line`·`.EditText`·`.ChangeLayer`·`.Undo`·`.Redo`와 `S4.Toolbar.CurrentLayer`, 메뉴, 레이어 우클릭 `S4.Layers.Menu.SetCurrent`·`.MoveSelection`)<br>`S4_AC112_DisabledControls_HaveTooltipTipReadOnly` (`ToolTip.ShowOnDisabled`)<br>`S4_AC112_Shortcuts_Delete_M_C_L_F2_CtrlL_CtrlZ_ShowReadOnlyBlockedStatus_ModelUnchanged`<br>`S4_AC112_LayerDoubleClick_ShowsBlockedStatus_CurrentLayerUnchanged`<br>`S4_AC112_PropertyPanel_HasNoEditControls`<br>`S10_AC112_DoubleClickText_F2_EditorNotOpened`<br>`S4_AC112_LayerVisibilityToggle_StillWorks_NotDirty` (보기 상태는 허용)<br>`S3_AC112_UiBypass_CoreReturnsDocumentReadOnly_ShowsErrorDialog` (`S3.Error.DocumentReadOnly`) | 단위, UI | Core, Desktop | M-9 | 통과(자동 8개: Core/Desktop/Dwg) / 수동 대기 |
| AC-113 | S-4, S-7 | `AC113_SaveAsync_ReadOnly_FailureDocumentReadOnly_NoTempFile` (원본 SHA-256·수정 일시·폴더 파일 목록 불변)<br>`AC113_FormatSessionApplyChanges_ReadOnly_Throws`<br>`AC113_ReadOnlySession_EditAndSaveAttempts_CadDocumentUnchanged` (아래 1.5절 e)<br>`AC113_IsDirty_AlwaysFalse_ReadOnly`<br>`S4_AC113_SaveAndSaveAs_Disabled_ToolbarMenuAndCtrlS` (`S4.Toolbar.Save`, `S4.Menu.File.Save`·`.SaveAs`, 단축키 → `status.readOnlySaveBlocked`)<br>`S7_AC113_Close_OpenAnother_NoSaveConfirm_ReadOnlyDoc` (`S7.Unsaved.*` 안 뜸) | 단위, 통합, UI | Core, Dwg, Desktop | M-9 | 통과(자동 5개: Core/Desktop/Dwg) / 수동 대기 |
| AC-114 | S-5, S-6 | `S5_AC114_ReadOnlyDoc_AsA_AsB_SelectableWithoutNotice_CompareEnabled`<br>`AC114_Compare_HandleSeedBadVsFixedPair_ResultEqualsExpected` (HANDSEED만 다른 쌍 → 차이 0, FX-HANDSEED-BAD 쌍)<br>`AC114_CompareAsync_ReadOnlyFile_OpensWithRetainForSaveFalse`<br>`AC114_Compare_ReadOnlySources_Sha256AndLastWriteUnchanged` (AC-53)<br>`S6_AC114_ResultScreen_NoReadOnlyBadge`<br>`S6_AC114_CloseCompare_BackToS4_StillReadOnly_NoticeNotReshown`<br>`S4_AC114_ReadOnlyViewDrawing_PrefillsA_OpensS5` | 통합, UI | Dwg, Desktop | - | 통과(자동 2개: Desktop/Dwg) |

- **매핑되지 않은 인수 조건: 없음.** 유효 AC 104개 모두 매핑했다(스크립트로 1절 표의 AC 행을 세어 확인: 104행, 중복·누락 0).
- 자동 테스트가 있는 AC: **103개**. 수동으로만 확인하는 AC: **1개(AC-84)**.
- 자동 테스트 + 수동 보완이 필요한 AC(1절 표 수동 열에 M-n이 있는 행): **26개** — AC-2, AC-3, AC-6, AC-8, AC-9, AC-12, AC-13, AC-19, AC-23, AC-54, AC-56, AC-62, AC-67, AC-76, AC-78, AC-83, AC-90, AC-91, AC-97, AC-107, AC-108, AC-109, AC-110, AC-111, AC-112, AC-113. (이전 계획 19개 + 이번 추가 7개. AC-78·83·90·91은 M-1에서 ZWCAD 열림을 함께 확인, AC-107~AC-113은 M-9~M-11에서 실제 표시·실제 파일 확인.)
- 입력 파일 제작이 있어야 시험을 쓸 수 있는 AC(새 항목): AC-109(FX-KOREAN-LEGACY, 사람 ZWCAD), AC-110~AC-114(FX-HANDSEED-BAD, FixtureGen).
- 기준 PC에서 측정해야 판정할 수 있는 AC: AC-19, AC-54(Mac·CI 값은 참고).

### 1.6 AC 커버리지 현황 (코드 대조, 2026-12-13)
방법: `tests/` 아래 `*.cs`에서 `[Trait("AC", "AC-n")]`을 메서드 단위로 수집(Theory는 1개로 셈, 스크립트는 QA 작업 임시 폴더). 유효 AC 104개 기준, 폐기 AC는 제외했다.

| 구분 | 건수 | AC |
|---|---|---|
| (a) 자동 시험이 있음 | **102** | 아래 표 |
| (b) 자동 시험이 없음 | **2** | AC-19(성능 p95 100ms, `PerfTests`는 콘솔 앱이라 Mac 기준 값 없음, 기준 PC 필요 M-5), AC-84(ZWCAD 2024 열림, 사람 M-1) |
| (c) 계획에는 있는데 코드에 없는 항목 | 개별 시험 이름 단위로 다수 | 계획 표의 시험 이름은 후보였고 구현 때 합치거나 이름이 달라졌다. AC 단위로는 (b) 2개를 뺀 모두 1개 이상 자동 시험이 있다. 개별 미구현 항목은 아래 "미구현 계획 항목" 참고 |
| 수동 확인이 함께 필요 | 24 | AC-2·3·6·8·9·12·13·23·56·62·67·76·78·83·90·91·97·107~113 (1절 표 "수동" 열, 사람이 할 일은 10.1절) |
| 부분 통과 | 2 | AC-12(구형 한글 입력 파일 없음), AC-109(ACadSharp가 AC1015·AC1018에 한글을 쓰지 못해 구형 한글 왕복 자동 불가, M-10) |

**미구현 계획 항목(자동화 가능하지만 이번 단계에서 하지 않은 것 또는 불가)**
- 불가(Mac·Headless 한계): `WindowsOnly` 배타 잠금(AC-6 Windows), 쓰기 권한 없는 폴더 ACL, 실제 창 이동·끌어다 놓기·배율 150%·IME(M-4), 스크린샷 기준선 비교(`S4_AC8_FxBasic_ScreenshotMatchesBaseline` 등: Headless 캡처가 "비어 있지 않음" 수준만 확인).
- 보류: 호환성 세트 전 파일(`FX-*`) 대상 시험 중 ZWCAD가 만들어야 하는 파일(FX-BASIC-ZW, FX-NESTED-ZW, FX-KOREAN, FX-KOREAN-LEGACY, FX-VERSIONS, FX-REV, FX-UNSUP) — `tests/fixtures/zwcad/`에 파일이 없어 해당 시험은 생성기·`sample.dxf` 변환으로 대신했다(M-3).
- 구현 보류(auto-dev-log 단위 5): S-7 저장 진행 대화상자, 매핑 추가 버튼 연결, 현재 레이어 표시, 실행 취소 툴팁 명령 이름 → 해당 UI 시험도 없음.
- `OutOfMemoryGuard`의 3GB 작업 집합 감시 동작 시험(Dwg는 코드에 있으나 시험 없음, Desktop은 오류 문구 표시만 시험), `Geom_CurveApproximation_PointCountCapped`, 야간 `Fuzz` 확장은 계획에만 있고 코드 없음(Dwg의 `AC32_*never_throw` 무작위 3종은 있음). 감시 값 주입 시임이 `src/`에 필요해 QA가 추가하지 못했다(구현 담당 요청: 작업 집합 측정 함수 주입).

AC별 자동 시험 수:

| AC | Core | Dwg | Desktop | 합계 |
|---|---|---|---|---|
| AC-1 | 0 | 3 | 2 | 5 |
| AC-2 | 0 | 0 | 1 | 1 |
| AC-3 | 0 | 1 | 1 | 2 |
| AC-4 | 0 | 2 | 2 | 4 |
| AC-5 | 0 | 1 | 0 | 1 |
| AC-6 | 0 | 2 | 0 | 2 |
| AC-7 | 0 | 0 | 1 | 1 |
| AC-8 | 0 | 7 | 5 | 12 |
| AC-9 | 4 | 0 | 0 | 4 |
| AC-10 | 0 | 0 | 1 | 1 |
| AC-11 | 2 | 0 | 1 | 3 |
| AC-12 | 0 | 1 | 1 | 2 |
| AC-13 | 1 | 0 | 1 | 2 |
| AC-14 | 0 | 0 | 3 | 3 |
| AC-15 | 0 | 0 | 1 | 1 |
| AC-16 | 0 | 0 | 2 | 2 |
| AC-17 | 0 | 0 | 2 | 2 |
| AC-18 | 0 | 0 | 2 | 2 |
| AC-19 | 0 | 0 | 0 | 0 |
| AC-20 | 0 | 0 | 1 | 1 |
| AC-21 | 0 | 0 | 1 | 1 |
| AC-22 | 0 | 0 | 1 | 1 |
| AC-23 | 5 | 0 | 1 | 6 |
| AC-24 | 3 | 0 | 1 | 4 |
| AC-25 | 4 | 0 | 1 | 5 |
| AC-26 | 1 | 0 | 2 | 3 |
| AC-27 | 4 | 0 | 1 | 5 |
| AC-28 | 0 | 0 | 1 | 1 |
| AC-29 | 0 | 0 | 2 | 2 |
| AC-30 | 1 | 0 | 0 | 1 |
| AC-31 | 0 | 2 | 1 | 3 |
| AC-32 | 0 | 7 | 0 | 7 |
| AC-33 | 0 | 1 | 1 | 2 |
| AC-34 | 0 | 1 | 2 | 3 |
| AC-35 | 0 | 2 | 0 | 2 |
| AC-36 | 0 | 0 | 4 | 4 |
| AC-37 | 0 | 1 | 1 | 2 |
| AC-38 | 0 | 1 | 0 | 1 |
| AC-39 | 2 | 0 | 1 | 3 |
| AC-40 | 3 | 0 | 2 | 5 |
| AC-41 | 5 | 0 | 1 | 6 |
| AC-42 | 0 | 0 | 2 | 2 |
| AC-43 | 0 | 0 | 1 | 1 |
| AC-44 | 0 | 0 | 1 | 1 |
| AC-45 | 0 | 0 | 2 | 2 |
| AC-46 | 0 | 0 | 3 | 3 |
| AC-47 | 0 | 0 | 4 | 4 |
| AC-48 | 0 | 0 | 10 | 10 |
| AC-49 | 0 | 0 | 1 | 1 |
| AC-50 | 0 | 0 | 1 | 1 |
| AC-51 | 0 | 0 | 2 | 2 |
| AC-52 | 2 | 0 | 1 | 3 |
| AC-53 | 2 | 0 | 0 | 2 |
| AC-54 | 2 | 0 | 0 | 2 |
| AC-55 | 2 | 0 | 0 | 2 |
| AC-56 | 8 | 0 | 0 | 8 |
| AC-57 | 3 | 0 | 0 | 3 |
| AC-58 | 3 | 0 | 0 | 3 |
| AC-59 | 1 | 0 | 0 | 1 |
| AC-60 | 1 | 0 | 0 | 1 |
| AC-61 | 4 | 0 | 0 | 4 |
| AC-62 | 3 | 0 | 0 | 3 |
| AC-63 | 0 | 0 | 2 | 2 |
| AC-64 | 0 | 0 | 1 | 1 |
| AC-65 | 0 | 0 | 1 | 1 |
| AC-66 | 0 | 0 | 1 | 1 |
| AC-67 | 0 | 0 | 1 | 1 |
| AC-68 | 0 | 0 | 1 | 1 |
| AC-69 | 1 | 0 | 1 | 2 |
| AC-70 | 0 | 0 | 1 | 1 |
| AC-71 | 2 | 0 | 1 | 3 |
| AC-72 | 0 | 0 | 1 | 1 |
| AC-73 | 2 | 0 | 2 | 4 |
| AC-74 | 3 | 0 | 1 | 4 |
| AC-75 | 2 | 0 | 0 | 2 |
| AC-76 | 6 | 0 | 1 | 7 |
| AC-77 | 0 | 0 | 7 | 7 |
| AC-78 | 5 | 1 | 2 | 8 |
| AC-79 | 0 | 6 | 5 | 11 |
| AC-80 | 0 | 1 | 0 | 1 |
| AC-81 | 0 | 3 | 2 | 5 |
| AC-82 | 0 | 2 | 2 | 4 |
| AC-83 | 0 | 4 | 0 | 4 |
| AC-84 | 0 | 0 | 0 | 0 |
| AC-85 | 3 | 0 | 1 | 4 |
| AC-86 | 6 | 3 | 0 | 9 |
| AC-87 | 10 | 0 | 1 | 11 |
| AC-88 | 2 | 0 | 1 | 3 |
| AC-89 | 4 | 1 | 2 | 7 |
| AC-90 | 5 | 2 | 8 | 15 |
| AC-91 | 17 | 8 | 3 | 28 |
| AC-93 | 3 | 1 | 3 | 7 |
| AC-97 | 3 | 1 | 3 | 7 |
| AC-99 | 4 | 1 | 2 | 7 |
| AC-105 | 3 | 0 | 2 | 5 |
| AC-106 | 0 | 0 | 1 | 1 |
| AC-107 | 1 | 0 | 4 | 5 |
| AC-108 | 2 | 0 | 1 | 3 |
| AC-109 | 0 | 1 | 0 | 1 |
| AC-110 | 1 | 4 | 2 | 7 |
| AC-111 | 0 | 0 | 3 | 3 |
| AC-112 | 4 | 1 | 3 | 8 |
| AC-113 | 2 | 1 | 2 | 5 |
| AC-114 | 0 | 1 | 1 | 2 |


### 1.4-2 편집 도구 막대 (F-38, AC-115~AC-120, 2026-12-13 추가)
Desktop Headless 자동 시험(`EditBarTests`, 17개). 실제 창 확인은 수동 대기.

| AC | 화면 | 시험 | 유형 | 대상 | 상태 |
|---|---|---|---|---|---|
| AC-115 | S-4 | `S4_AC115_Bar_IsBetweenCanvasAndPropertyPanel_Width40_ButtonsInDesignOrder`<br>`S4_AC115_Bar_HiddenOnStartScreen_AndInCompareS6_ShownAgainAfterClose`<br>`S4_AC115_Bar_StaysWhenWidthBelow1280_PropertyPanelAutoCollapses` | UI | Desktop | 통과(자동 3개) / 수동 대기 |
| AC-116 | S-4 | `S4_AC116_Buttons_ShareTheSameCommandObjectsAsMenuAndShortcuts`<br>`S4_AC116_MouseClick_Move_StartsSameCommandAsShortcut_AndFocusReturnsToCanvas`<br>`S4_AC116_MouseClick_Delete_UndoRedo_RunOnce_ThenSnapMatchesState`<br>`S4_AC116_EditText_OpensDialogOnce_ForSingleTextSelection` | UI | Desktop | 통과(자동 4개) / 수동 대기 |
| AC-117 | S-4 | `S4_AC117_SelectionConditions_DeleteAndEditText_WithReasonTooltips`<br>`S4_AC117_ReadOnly_DisablesEditButtons_KeepsSelectAndSnap_TooltipShowsReason`<br>`S4_AC117_SaveBlocked_And_Saving_DisableEditButtons_WithMatchingReason`<br>`S4_AC117_UndoRedo_FollowStack_NoReasonLineWhenEmpty` (배치 탭 비활성은 배치 탭 편집 불가 구조가 앱에 없어 미시험) | UI | Desktop | 통과(자동 4개) / 수동 대기 |
| AC-118 | S-4 | `S4_AC118_Pressed_SelectWhenIdle_FollowsActiveCommand_AndEscReleases`<br>`S4_AC118_SelectButton_CancelsCommand_KeepsSelection_IdleClickDoesNothing`<br>`S4_AC118_Snap_PressedMirrorsSnapState_IndependentOfCommand` | UI | Desktop | 통과(자동 3개) / 수동 대기 |
| AC-119 | S-4 | `S4_AC119_Tooltips_NameWithShortcut_AutomationNamesAndIds`<br>`S4_AC119_Keyboard_TabEntersBarOnce_AllButtonsFocusable` (위·아래 방향키 이동 포함, 실제 창 확인은 수동) | UI | Desktop | 통과(자동 2개) / 수동 대기 |
| AC-120 | S-4 | `S4_AC120_TopToolbar_HasNoEditButtons_KeepsOthers_MenuAndShortcutsStillWork` (+ 기존 AC-85·AC-90·AC-112 시험이 새 ID로 정정되어 계속 통과) | UI | Desktop | 통과(자동 1개) / 수동 대기 |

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

**(d) 임시 ID·핸들 대응표 (architecture 3.3, SP-2)** — AC-86·AC-89~AC-91과 관련. 새 객체는 Core 안에서 임시 ID, 어댑터가 `Add` 직후 읽은 실제 핸들로 `ApplyHandleRemap`.
| 테스트 이름 | 종류 | 기대 |
|---|---|---|
| `Handle_IsTemporary_TopBitOnly` | 단위 | 최상위 비트 1인 값만 `IsTemporary`. 16진 문자열 표시는 실제 핸들만 |
| `EditSession_NewTempId_UniqueIncreasing_AllTemporary` | 단위 | 세션 안에서 중복 없이 증가, 전부 `IsTemporary` |
| `TempIdRange_DoesNotOverlapRealHandles_AllFixtures` | 통합 | 호환성 세트 전 파일의 모든 `CadObject` 핸들(블록 레코드·테이블·사전·엔티티)이 `IsTemporary=false`. 임시 ID와 실제 핸들이 겹치지 않음 `[구현에서 테스트로 확인]`(architecture 3.3). 최상위 비트가 1인 실제 핸들이 있는 파일은 T-21 |
| `TempIdRange_RealHandleCeiling_DocumentedAndChecked` | 단위 | 최상위 비트 1인 실제 핸들을 가진 메모리 문서를 어댑터가 읽을 때의 처리(T-21 결정에 따름) |
| `ApplyHandleRemap_UpdatesModelEntities_UndoStack_RedoStack_SelectionSet_PendingSaveHandles` | 단위 | 대응표 하나로 모델·Undo·Redo 명령(`RemapHandles`)·선택 집합·`PendingSaveHandles`의 ID가 모두 바뀌고 임시 ID가 어디에도 남지 않음 |
| `Copy_Save_Undo_Redo_UsesRealHandlesAfterRemap` | 단위+통합 | 복사 → 저장(`Add` 직후 대응표) → Undo → Redo가 같은 실제 핸들 객체를 가리킴(AC-85, AC-91) |
| `Copy_Save_SelectionKept_AfterRemap` | 단위 | 복사본이 선택된 채 저장하면 선택은 유지되고 ID만 실제 핸들로 바뀜 |
| `Delete_SavedCopy_Save_UndoDelete_ObjectReappearsWithTempId_NextSaveRemaps` | 통합 | 저장 후 삭제 Undo로 되살린 객체는 임시 ID, 다음 저장 때 실제 핸들(핸들 바뀜 한계 수용, architecture 3.3) |
| `Remap_CopyInsertWithAttributes_AttribHandlesInMap` | 통합 | 속성 있는 INSERT 복사본의 INSERT·ATTRIB 모두 대응표에 포함, `RemappedHandleCount` 일치(SP-2: 하위 객체 핸들 개수 예측 불가) |
| `Remap_DimensionCopy_AnonymousBlockNameInMap` | 통합 | 복사한 치수의 `*D` 블록 이름이 `Add` 때 정해져 대응표에 포함(architecture 5.4, SP-6 입력) |
| `Remap_ApplyFailsAfterAdd_Retry_DoesNotAddAgain` | 통합 | `Add` 후 파일 쓰기 전 실패를 주입하고 재시도하면 `CadDocument` 객체 수가 늘지 않음, 같은 대응표 사용 |
| `S4_AC91_PropertyHandle_PendingText_ThenRealHandleAfterSave` | UI | 복사본 1개 선택: `S4.Props.Handle` 텍스트 `(저장 전)`(`label.handle.pending`), 저장 뒤 선택 유지한 채 16진 핸들로 갱신. 여러 개 선택은 핸들 줄 없음 |
| `Log_And_Ui_NeverShowTempIdNumber` `[Security]` | 통합+UI | 로그·속성 패널·복사 문자열에 임시 ID 숫자 없음 |
| `Arch_NoRestoreHandlesNoHandleSetterReflection` `[Security]` | 단위 | `src/` 어셈블리에 `RestoreHandles` 호출, 핸들·`HandleSeed` setter 리플렉션, `Header.HandleSeed` 직접 수정 0건 (IL·소스 검색. 시험 코드와 FixtureGen은 제외) |

**(e) 어댑터 읽기 매핑 순서 (architecture 5.2)**
| 테스트 이름 | 종류 | 기대 |
|---|---|---|
| `Map_ArcBeforeCircle_ArcStaysArc_CircleStaysCircle` | 통합 | FX-BASIC에서 ARC 3·CIRCLE 3이 각각 `ArcEntity` 3·`CircleEntity` 3 (AC-8, SP-1 `Arc`는 `Circle`의 하위 클래스) |
| `Map_InheritanceOrder_ConcreteBeforeBase` | 단위 | 매퍼 목록에서 서로 상속 관계인 모든 쌍은 구체 형식이 앞 (리플렉션으로 순서 고정) |
| `Map_DimensionAnonymousBlock_SeparatedFromTopLevel` | 통합 | 모형 공간 최상위 엔티티는 DIMENSION 3개뿐. `*D…` 안 LINE·POINT·SOLID·MTEXT가 최상위로 새지 않고 `BlockDefinition(IsAnonymous)`로 감 |
| `Map_PaperSpaceViewport_NotTopLevelNotDrawnNotCountedAsSkipped` | 통합 | 종이 공간 VIEWPORT는 `Layout`으로 분리, 그리지 않고 건너뜀 집계(AC-33)에도 넣지 않음 `[가정]` |
| `Map_AttdefInBlock_NotTopLevel` | 통합 | 블록 안 ATTDEF가 모형 공간 객체로 보이지 않음 |
| `Map_FxBasic_TopLevelCountEquals36_PerKindThree` | 통합 | 12종 × 3 = 36 (SP-1 1단계 값) |

**(f) 읽기 전용 불변 검증 (architecture 3.4, AC-112·AC-113)** — 읽기 전용 세션에서 시도 가능한 모든 편집·저장 호출 뒤:
| 테스트 이름 | 종류 | 기대 |
|---|---|---|
| `AC113_ReadOnlySession_EditAndSaveAttempts_CadDocumentUnchanged` | 통합 | 편집 6종 `Execute`, `SetCurrentLayer`, `Undo`/`Redo`, `SaveAsync`(덮어쓰기·다른 이름으로), `FormatSession.ApplyChanges` 직접 호출을 각각 시도. 열기 직후 대비 **`CadDocument` 전체 객체 수·핸들 집합·`Header.HandleSeed`가 같음**, 원본 파일 SHA-256·수정 일시 같음, 폴더에 임시·`.bak` 파일 없음, 반환은 모두 `DocumentReadOnly`(또는 `ApplyChanges` 예외), `IsDirty=false` |
| `AC113_ReadOnlySession_NoAddOrRemoveOnDocument` | 통합 | `CadDocument` 컬렉션 호출 횟수를 세는 대리(test double 어댑터 반영기)로 `Add`/`Remove` 0회 확인 (시임 요청 4-1절 #6) |
| `AC112_ReadOnly_ReopenAfterCompare_StateKept` | UI | 비교에 다녀와도(메모리 예산 유지 분기) 읽기 전용·비활성 상태 그대로 |

**(g) 세션 오염 — 저장 중 `Add` 예외 (architecture 3.3, `ErrorCode.SessionCorrupted`)**
시험 방법 `[가정]`: 정상 파일(FX-BASIC 복사본)을 열어 편집 가능 상태로 만든 뒤, **테스트 코드만** 어댑터 세션의 `Header.HandleSeed`를 최대 핸들 이하로 낮춰(SP-2 2단계와 같은 방법, 리플렉션은 `Dwg.Tests`에서만, 제품 코드에는 쓰지 않음) 복사 1개를 저장하게 하면 `Add`가 `ArgumentException`을 낸다. 리플렉션이 취약하면 `InternalsVisibleTo`로 반영기를 가짜로 바꿔 `Add` 예외를 던지게 한다(4-1절 테스트 가능성 요청 #6). UI 시험은 가짜 `IDrawingFileService`가 `SessionCorrupted`를 반환하게 한다.
| 테스트 이름 | 종류 | 기대 |
|---|---|---|
| `AC79_SaveAsync_AddThrows_ReturnsSessionCorrupted_NotSaveFailed_OriginalUnchanged` | 통합 | `Failure(SessionCorrupted)`(일반 `SaveFailed` 아님), 원본 SHA-256 불변, 임시 파일 제거 |
| `SessionCorrupted_SecondSaveAndSaveAs_RejectedWithoutTouchingFile` | 통합 | 오염 뒤 모든 저장·다른 이름으로 저장이 `SessionCorrupted`로 거부, 새 파일·`.bak` 안 만듦 |
| `SessionCorrupted_ViewAndSelectionStillWork_NotMarkedReadOnlyReason` | 통합 | 보기·선택은 계속 가능. `ReadOnlyReason`은 그대로(읽기 전용과 다른 상태) `[가정]` |
| `S7_SessionCorrupted_Dialog_FirstTimeAndBadgeClick_OtherAttemptsStatusMessageOnly` | UI | `S7.SessionCorrupted` 첫 한 번과 배지 클릭 때만, 이후 단축키는 `status.corruptedSaveBlocked`만(반복 모달 없음) |
| `S7_SessionCorrupted_KeepViewing_BadgeSaveBlocked_TitleSuffix_AsteriskKept_EditsDisabled` | UI | `S7.SessionCorrupted.KeepViewing`(기본 버튼) → `S4.Status.SaveBlocked`, 제목 `[저장 불가]`와 `*` 유지, 읽기 전용과 같은 비활성 |
| `S7_SessionCorrupted_CloseAndReopen_ReopensSamePath_NoSaveConfirm` | UI | `.CloseAndReopen` → 확인 없이 닫고 같은 경로 다시 열기, 열기 실패 시 S-3 후 S-1 |
| `S7_DiscardCorrupted_CloseOpenCompare_ConfirmWithoutSaveButton` | UI | 저장 불가 도면을 닫기·열기·비교 시작 하면 `S7.DiscardCorrupted`(`.Discard`·`.Cancel`, 저장 버튼 없음) |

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
| S-7 저장 형식 | `S7_AC78_VersionChoice_AlwaysSelected_ListOutsideValueNotConstructible` | 목록은 AC1021·1024·1027·1032뿐, 항상 하나가 선택된 상태(빈 선택 불가), 목록 밖 값은 UI에서 만들 수 없고 Core 호출만 `UnsupportedSaveVersion`(AC-78 방어 시험) |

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
| `S4_ReadOnlyDoc_EditSaveUndoCurrentLayerDisabled_ViewMeasureCompareEnabled` | 읽기 전용 도면(ui-guide 7절): 편집 6종·현재 레이어·실행 취소/다시 실행·저장·다른 이름으로 저장 비활성, 보기·측정·비교·화면 표시 토글 가능 (AC-110~AC-113) |
| `S4_SaveBlockedDoc_SameDisablesAsReadOnly_BadgeSaveBlocked` | 저장 불가 도면(세션 오염): 읽기 전용과 같은 비활성, 배지 `S4.Status.SaveBlocked` |
| `AC112_CoreRechecksReadOnly_EvenIfUiBypassed` `[Security]` | UI 비활성을 우회해 명령·저장을 호출해도 Core·`SaveAsync`·어댑터 3중 검사가 막음(AC-27과 같은 방식) |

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
| `S7_SaveInProgress_SessionCorruptedResult_DoubleCtrlS_NoSecondDialog` | 저장 중 오염 실패 직후 Ctrl+S 연타에도 오염 창은 첫 한 번만 |
| `AC110_OpenReadOnlyWhileOtherOpenCancelled_OnlyLatestResultApplied` | 읽기 전용 파일 열기를 취소한 뒤 다시 열면 이전 열기의 읽기 전용 알림이 새 도면에 붙지 않음 |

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

> **[구현 반영 2026-12-13]** 구현은 `Shell.` 접두어를 쓰지 않고 `S4.*`·`S1.*`·`S6.*` 이름을 유지한다(ui-guide 12절). 아래 `Shell.*` 표기는 제안안이며 실제 AutomationId는 ui-guide 12절과 `src/IdpDrawingTool.Desktop` 코드를 따른다. 시험 코드는 실제 ID를 사용한다.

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
| S-4 | 도구 모음 | `S4.Toolbar.Open`, `.Save`, `.CurrentLayer`, `.Snap`, `.SnapModes`, `.SnapModes.Endpoint`, `.SnapModes.Midpoint`, `.Measure`, `.ZoomExtents`, `.Background` (모두 `S4.Toolbar.` 접두) | Windows |
| S-4 | 편집 도구 막대(2026-12-13, F-38) | `S4.EditBar`, `S4.EditBar.Select`, `.Line`, `.Move`, `.Copy`, `.Delete`, `.EditText`, `.ChangeLayer`, `.Undo`, `.Redo`, `.Snap` (기존 `S4.Toolbar.Delete/Move/Copy/Line/EditText/ChangeLayer/Undo/Redo`는 이 ID로 대체됨) | Windows |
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
| S-7 | 저장 형식 선택(ui-guide 12절 확정 이름. 이전 요청 `S7.Version.*`는 폐기) | `S7.SaveVersion`, `S7.SaveVersion.Notice`, `.OriginalFormat`, `.List`, `.Item.AC1032`, `.Item.AC1027`, `.Item.AC1024`, `.Item.AC1021`, `.LegacyNote`, `.BackupNote`, `.Overwrite`, `.SaveAs`, `.Cancel`. **`.Item.AC1015`·`.Item.AC1018`은 없어야 한다**(부재 확인용) | Windows |
| S-7 | 세션 오염(저장 불가) 창과 버리기 확인 | `S7.SessionCorrupted`, `S7.SessionCorrupted.KeepViewing`, `S7.SessionCorrupted.CloseAndReopen`, `S7.DiscardCorrupted`, `S7.DiscardCorrupted.Discard`, `S7.DiscardCorrupted.Cancel` | Windows |
| S-3·S-4 | 읽기 전용: 상태 표시줄 배지, 알림 띠, 사유 대화상자, 오류 | `S4.Status.ReadOnly`, `S4.Status.SaveBlocked`, `S4.Status.Version`, `S4.Notice.ReadOnly`(+`.Details`, `.Close`), `S3.ReadOnlyReason`(+`.Ok`), `S3.Error.DocumentReadOnly` | Windows |
| S-4 | 읽기 전용 비활성 확인 대상(메뉴·레이어 우클릭), 속성 핸들 값 | `S4.Menu.File.Save`, `S4.Menu.File.SaveAs`, `S4.Layers.Menu.SetCurrent`, `S4.Layers.Menu.MoveSelection`, `S4.Props.Handle`(저장 전이면 텍스트 `(저장 전)`) | Windows |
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
6. **Dwg 어댑터 테스트 시임**: (가) 어댑터 반영기(`Writing/`)를 테스트에서 가짜로 바꿀 수 있어야 한다(`InternalsVisibleTo` 로 `IdpDrawingTool.Dwg.Tests`에 공개 + 문서 `Add`/`Remove` 호출을 가로채는 내부 인터페이스). 읽기 전용 세션에서 호출 0회 확인(1.5절 f)과 `Add` 예외 주입(1.5절 g)에 쓴다. (나) 열린 세션의 `CadDocument`에 읽기 접근(객체 수·핸들 집합·`HandleSeed`)을 내부로 노출. (다) `HandleSeedCheck`를 메모리 `CadDocument`로 단독 호출할 수 있어야 한다.
7. 읽기 전용·저장 불가 상태에서 각 컨트롤의 활성 여부와 툴팁 문자열을 AutomationId로 읽을 수 있어야 한다(비활성이라도 툴팁이 설정되어 있는지 확인).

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
| 읽기 전용 차단 (F-7, F-19, F-20) | `AC113_ReadOnlySession_EditAndSaveAttempts_CadDocumentUnchanged`, `AC112_CommandStack_Execute_ReadOnly_…`, `AC110_Open_NormalFixtures_NotReadOnly` (`Category=ReadOnly`) | 문서 오염·정상 파일 오탐은 되돌릴 수 없는 피해 |
| 저장 버전 정책 (F-19) | `AC78_WritableVersions_Equals_…`, `AC107_SaveVersionPolicy_…`, `AC109_RoundTrip_KoreanAc1015Ac1018_…` | 한글 `?` 치환(SP-1) 재발 방지 |
| 핸들 대응표 (F-19, F-20) | `ApplyHandleRemap_UpdatesModelEntities_UndoStack_…`, `Map_ArcBeforeCircle_…` | 핸들 정책(SP-2)·매핑 순서 회귀 |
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
| FX-KOREAN | 한글 TEXT·MTEXT, TrueType 스타일 1, SHX 스타일 2(가상 `sample_kr.shx`, `txt.shx`), AC1032 판(+ ZWCAD 기본 형식 판). **AC1015·AC1018 판은 아래 FX-KOREAN-LEGACY로 분리** | AC-12, 44~46, 97 | 제작 필요 | **사람 ZWCAD(가상 내용)** 권장, 보조로 FixtureGen(AC1021 이상만) | `korean/`, `zwcad/` |
| **FX-KOREAN-LEGACY** (신규) | FX-KOREAN과 같은 가상 한글 내용(TEXT·MTEXT, 한글 레이어 이름 1·블록 이름 1·문자 스타일 이름 포함)을 **AC1015(R2000)판과 AC1018(R2004)판** 두 파일로. 코드 페이지 ANSI_949 | AC-12(구형 읽기), **AC-109**, AC-107·AC-108(한글 도면 판) | **제작 필요** | **사람 ZWCAD 2024**: 새 도면에 가상 한글 작성 → 다른 이름으로 저장(2000, 2004 형식). **FixtureGen으로는 만들 수 없다**: ACadSharp가 이 두 형식에 한글을 쓰면 `?`로 치환됨(SP-1 2b), 코드 페이지를 바꿔도 깨짐. 만든 뒤 저장소에 넣기 전에 팀장이 이름 목록 확인 | `zwcad/` |
| **FX-HANDSEED-BAD** (신규) | FX-BASIC에서 파생, 헤더 HANDSEED만 바꾼 변형: (a) 최대 핸들보다 훨씬 낮음(0x10) (b) 최대 핸들과 같음(경계, 비정상) (c) 최대 핸들 + 1(경계, **정상** 대조) (d) 최대 핸들이 사전·테이블 같은 비그래픽 객체이고 엔티티 최대보다 낮은 HANDSEED (e) 점검 실패 유도(구조가 깨져 최대 핸들 계산이 예외, `HandleCheckFailed`용, 가능할 때) + HANDSEED만 고친 정상 짝 `*-fixed.dwg` | AC-110~AC-114(AC-114 비교 쌍 포함), 1.5절 f | **제작 필요** | **[정정 2026-12-13]** FixtureGen으로 파일을 만들 수 없음이 확인됐다(ACadSharp 쓰기가 HANDSEED를 올려 씀). 파일 변형(a)~(d)는 `AfterRead` 시뮬레이션(메모리 문서의 `HandleSeed` 변경)으로 시험하고, 파일 자체는 만들지 않는다. 실제 비정상 파일은 M-11에서 사람이 확인 | `generated/readonly/` (커밋 안 함) |
| 세션 오염용 입력 | 파일 없음. 정상 FX-BASIC 복사본을 열고 **테스트 코드가** 런타임에 HANDSEED를 낮추거나 반영기 가짜로 `Add` 예외 주입(1.5절 g) | 1.5절 g, AC-79 | 파일 불필요 | 테스트 코드 | - |
| FX-VERSIONS | 같은 내용을 AC1015~AC1032 6개 형식으로 (읽기 시험은 6개 전부, **저장 시험 대상은 AC1021 이상 4개**, AC1015·AC1018 판은 "원본이 구형일 때 저장" 시험 AC-107·AC-108의 입력) | AC-1, 31, 78, 83, 107, 108 (호환성 세트) | 제작 필요 | **사람 ZWCAD "다른 이름으로 저장"** | `versions/` |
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
| 구형(AC1015·AC1018) 한글 파일을 ACadSharp로 만들 수 없어 AC-109·AC-12 구형 읽기가 사람 제작 파일에 달림. 파일이 늦으면 해당 시험은 "미검증" | SP-1 2b, 6.1 FX-KOREAN-LEGACY | M-3·M-10에 제작 추가. 그 사이 AC-109 중 `?` 치환 방지는 AC1021 이상 한글 도면 왕복(`AC83`)으로만 간접 확인 |
| 비정상 HANDSEED 파일은 인위적으로 만든 상태에서만 시험됨. 실제 파일에서 얼마나 흔한지, ZWCAD 재저장이 고치는지 모름 | SP-2 남은 위험, ui-guide Q-23 | M-11(회사 PC에서 건수만 기록). 해결 힌트 문구는 확인 전이라 단정하지 않음 |
| **[확인됨 2026-12-12, 단위 2]** ACadSharp 쓰기는 HANDSEED를 항상 최대 핸들보다 크게 다시 계산한다. 따라서 FixtureGen으로 HANDSEED가 낮은 파일을 **만들 수 없다**. | 6.1 FX-HANDSEED-BAD | 파일 수준 시험은 `DwgReaderOptions.AfterRead`로 읽은 직후 `Header.HandleSeed`를 낮추는 **시뮬레이션**으로 대체했다(`SafetyTests.AC110_*`, 경계 최대−5·같음·+1 포함). 실제 파일(ZWCAD 등이 만든 비정상 HANDSEED)은 사람 확인(M-11). `AC110_ACadSharp_writer_always_stores_a_seed_above_the_maximum_handle…` 시험이 이 사실이 바뀌면(ACadSharp 업그레이드) 실패해 알려 준다 |
| 열 때 점검이 ACadSharp가 읽지 않고 버린 객체(`KeepUnknown*=false`)의 핸들을 세지 못하면 오탐(정상 판정) → 저장 때 `Add` 예외 가능 | architecture 3.4, SP-1 `KeepUnknownEntities` | 점검 누락을 안전장치(`SessionCorrupted`, 1.5절 g)가 받는지 시험. 점검 범위 질문 T-22 |
| `Add` 예외 주입을 리플렉션에 의존하면 ACadSharp 판 올림 때 깨질 수 있음 | 1.5절 g | 반영기 가짜 시임(테스트 가능성 요청 #6)을 우선, 리플렉션은 보조 |
| 비활성 컨트롤 툴팁·실제 배지 색은 Headless에서 눈으로 확인 불가 | ui-guide S-4 읽기 전용 | 속성·텍스트는 자동, 실제 표시는 M-9 |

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
| 2026-12-13 (기준 실행) | 단위 Core | `./scripts/test.sh` (Release, Mac) | 250 | 0 | 0 | 실행 전 기준값 |
| 2026-12-13 (기준 실행) | 통합·왕복 Dwg | 같음 | 97 | 0 | 0 | |
| 2026-12-13 (기준 실행) | UI Headless Desktop | 같음 | 163 | 0 | 0 | |
| **2026-12-13 (QA 보강 후 최종)** | 단위 Core | `./scripts/test.sh` (Release, Mac, .NET 10) | **253** | 0 | 0 | +3: AC-62 정답 쌍 시험 |
| 2026-12-13 | 통합·왕복 Dwg | 같음 | **97** | 0 | 0 | 변경 없음(AC 라벨 1건 정정) |
| 2026-12-13 | UI Headless Desktop | 같음 | **182** | 0 | 0 | +19: AC-16·18·28·29 시험 16, 보안·아키텍처 3. 잘못 붙은 AC 라벨 약 50건 정정(9.2절) |
| 2026-12-13 | **합계** | | **532** | **0** | **0** | 환경: Mac mini(Darwin 25.6), Avalonia Headless. Windows 실제 창·ZWCAD·기준 PC 성능은 실행하지 못함(10절). PerfTests는 콘솔 앱이라 이 명령에서 제외 |
| 2026-12-13 | 커버리지 | (측정 못 함) | - | - | - | `coverlet`이 `Directory.Packages.props`·시험 프로젝트에 없고 `src/`·빌드 파일 소유 밖이라 추가하지 않았다. 측정하려면 `coverlet.collector` 패키지(+lock) 추가가 필요하다(팀장 결정) |

### 9.1 발견한 결함
| 번호 | 내용 | 심각도 | 재현 | 관련 AC·파일 | 담당 |
|---|---|---|---|---|---|
| (이번 실행에서 구현 결함 없음) | 모든 자동 시험 통과. 시험 코드의 AC 라벨 오류는 9.2절 | - | - | - | - |

### 9.2 시험 코드 추적성 정정(QA, 2026-12-13)
구현 단계에서 Desktop 시험에 붙은 `Trait("AC")`·메서드 이름 접두어가 requirements의 AC 번호와 어긋나 있었다(예: 폐기 AC-92·94~96·100~103을 라벨로 사용, 레이어 켜기·끄기가 AC-10, 측정이 AC-21, 최근 파일이 AC-102, 읽기 전용 편집 비활성이 AC-110 등). 이 상태로는 AC 커버리지가 실제보다 높게 보인다. 약 50개 시험의 Trait·메서드 이름을 requirements 기준으로 바로잡았다(시험 내용은 그대로). 창 배치·손상 설정 복구·설정 값 보정처럼 AC가 없는 시험은 `Trait("Spec", "settings-and-window")`로 분리했다. 구현 문서(auto-dev-log)에 AC 번호 기준을 requirements로 통일하도록 알릴 것.

## 10. 미검증 항목
| 항목 | 사유 | 실행 위치(CI Windows 러너, 회사 PC 등) |
|---|---|---|
| Windows에서의 자동 테스트 전체 실행 | 이번 실행은 Mac만(결과 9절). Windows 러너 결과 없음 | CI Windows 러너 (scripts/test.ps1) |
| 코드 줄 커버리지 | coverlet 미도입 | 팀장이 패키지 추가 결정 후 Mac·CI |
| 실제 창 확인 항목(auto-dev-log 단위 4·5 행): 마우스 휠·가운데 버튼 이동, 끌어다 놓기, 한글 글꼴 대체 모양, 고DPI·다중 모니터 창 복원, 최근 파일 메뉴, 시안과 시각 비교, 큰 도면 렌더링 속도, ACI 색 원표 일치, 한글 IME 조합 중 Enter, 창 닫기 미저장 확인, 저장 대화상자, 배율 125~200% 레이아웃, 두 캔버스 동기 체감, 실제 DWG 저장(AC1015·AC1018 원본 버전 선택·.bak·읽기 전용 파일) | Headless로 못 봄 | Windows PC (M-4, M-9) |
| 회사 PC ZWCAD 2024 구간 A~D(SP-1·SP-2 확인: 저장 DWG 열림, 개정본 핸들 유지, FX-KOREAN-LEGACY 등 tests/fixtures/zwcad/ 도면 제작) | 앱 밖 프로그램, 사람 확인 | 회사 PC (M-1, M-2, M-3, M-10, M-11) |
| AC-84 ZWCAD 2024에서 열림 | 앱 밖 프로그램, 사람 확인 | 회사 PC (M-1) |
| AC-56 전제: ZWCAD 개정본 핸들 유지 | 사람 확인 | 회사 PC (M-2) |
| AC-19, AC-54, 열기 10초, 메모리 1.5GB | 기준 PC 측정 필요 | 기준 사양 Windows PC (M-5) |
| AC-6 배타 잠금, 2.2의 `WindowsOnly` | Mac에서 의미 다름 | CI Windows 러너 |
| AC-2 탐색기 끌기, AC-3 창 이동, AC-23·AC-67 실제 배율, AC-97 한글 IME, AC-76 엑셀 | Headless 한계 | Windows PC (M-4) |
| AC-8·9·12·13 화면이 ZWCAD와 같아 보이는지 | 눈 비교 | 회사 PC (M-6) |
| AC-78·AC-83·AC-107~AC-109: 저장 파일(AC1032 기본)이 ZWCAD 2024에서 열리고 한글이 보임 | 사람 확인(SP-1 4단계 대기) | 회사 PC (M-1, M-10) |
| AC-107~AC-113 안내 문구·툴팁·배지·비활성의 실제 모양 | Headless로 못 보는 실제 표시, 문구 눈 확인 | Windows PC (M-9) |
| AC-109·AC-12 구형(AC1015·AC1018) 한글 입력 파일 | 사람 ZWCAD로 제작 필요(FX-KOREAN-LEGACY) | 회사 PC (M-3) |
| AC-110 실제 파일에서 읽기 전용 오탐·발생 빈도, ZWCAD 재저장 효과 | 실제 ZWCAD 파일 필요 | 회사 PC (M-11, M-8) |

### 10.1 수동 확인 목록 (사람이 **가상 내용으로** 수행)
공통: 회사 실제 도면을 앱 저장소·로그·문서로 옮기지 않는다. 결과는 통과/실패 건수와 가상 파일 이름만 적는다. 결과 기록 위치: 이 절 아래 표(사람 또는 팀장이 갱신).

| ID | 항목 | 관련 | 절차 | 통과 기준 | 위치·담당 |
|---|---|---|---|---|---|
| M-1 | 이 앱이 저장한 도면이 ZWCAD 2024에서 열림 | AC-84, AC-78, AC-83, AC-90, AC-91, AC-107, SP-1·SP-6 | ① 앱(또는 SP-1 스파이크)으로 FX-SAMPLE·FX-BASIC·FX-NESTED·FX-KOREAN·FX-FAR를 WritableVersions 각 형식으로 저장 ② 편집 반영본(삭제·이동·복사·선·문자·레이어 변경 각 1개 이상, 치수·해치·속성 블록 이동·복사 포함) 저장 (저장 대상은 AC1021 이상 4개 형식뿐, AC1015·AC1018은 M-10) ③ 회사 PC ZWCAD 2024에서 각 파일 열기 → 오류·복구 메시지 확인 → `AUDIT` → 대표점 5개 좌표를 `ID` 명령으로 읽어 기대 좌표표와 비교 → 다시 저장 | 열기 오류 0, AUDIT 오류 0(자동 복구 경고만 허용), 대표점 좌표 일치(0.001 이하), 다시 저장 가능. 파일별 결과 표 | 회사 PC, 사람 |
| M-2 | ZWCAD 개정본에서 핸들 유지 | AC-56, SP-2 | ① FX-BASIC-ZW를 ZWCAD에서 열어 이동 1·레이어 변경 1·문자 변경 1·추가 1·삭제 1 후 저장(FX-REV) ② 손대지 않은 객체 몇 개의 핸들을 `LIST`로 저장 전후 기록 ③ 앱이 저장한 파일을 ZWCAD에서 열어 저장한 뒤 앱으로 다시 읽기(앱→ZWCAD→앱) | 손대지 않은 객체·이동·속성 변경 객체 핸들 유지 100% | 회사 PC, 사람 (+스파이크 결과 계산) |
| M-3 | ZWCAD 픽스처 제작 | FX-BASIC-ZW, FX-NESTED-ZW, FX-KOREAN, **FX-KOREAN-LEGACY(AC1015·AC1018)**, FX-VERSIONS, FX-REV, FX-UNSUP | 6.1 사람 제작 규칙대로 새 도면에서 가상 내용 작성. FX-REV는 정답 목록을 함께 작성: 번호, 종류(추가·삭제·변경), 객체 종류, 레이어, 바꾼 내용, 핸들(`LIST`) | 팀장이 이름 목록 확인 후 커밋 | 회사 PC, 사람 |
| M-4 | Windows exe 스모크 | AC-2, 3, 6, 23, 67, 76, 97, 9.6 | ① zip 풀기 → 관리자 권한 없이, .NET 설치 없는 PC에서 실행 ② 탐색기에서 끌어다 놓기 ③ 열기 중 창 이동·취소 ④ ZWCAD가 연 파일 열기 ⑤ 배율 150%에서 선택·S-6 동기화 ⑥ S-10에서 한글 IME 입력(조합 중 Enter) ⑦ CSV를 엑셀에서 열기 ⑧ 정보 화면 버전 ⑨ SmartScreen·백신 경고 여부 기록 | 각 항목 기대 동작 | Windows PC / 회사 PC |
| M-5 | 기준 PC 성능 측정 | AC-19, AC-54, 9.2, 9.1 | 8.1 표 절차, PerfTests + 성능 기록 | 8.1 기준 | 기준 사양 Windows PC |
| M-6 | ZWCAD 화면과 눈 비교 | AC-8, 9, 12, 13, SP-4 | FX-BASIC-ZW·FX-NESTED-ZW·FX-KOREAN·FX-FAR를 ZWCAD와 앱에 같은 범위로 띄워 캡처 비교(가상 도면이라 캡처 저장 가능) | 위치·색 일치, 한글 □·? 없음, 문자 삽입점·높이 차이 문자 높이 10% 이내, 최대 확대 떨림 없음 | 회사 PC |
| M-7 | 다른 프로그램에서 열림(보조) | cad-acadsharp 스킬 | M-1 파일을 ODA File Converter·LibreCAD로 열기(앱으로 열기만, 코드 연결 없음) | 열림 여부 기록(판정 보조) | 개발 PC |
| M-8 | 회사 도면 열기 성공률(지표 1) | 요구 10절 지표 1 | 회사 PC에서 실제 도면을 앱으로 열기만 한다. 파일·이름·캡처를 밖으로 옮기지 않고 **형식별 시도 수·성공 수·실패 ErrorCode 수, 읽기 전용으로 열린 수(사유 코드별)만** 기록 | 지원 형식 성공률 95% 이상 | 회사 PC, 사람 |
| M-9 | 읽기 전용·저장 형식·세션 오염 안내와 비활성의 실제 표시 | AC-107, 108, 111, 112, 113, S-3 c-1, S-4, S-7 b·e·f | 가상 도면으로 (가) FX-HANDSEED-BAD(a)를 열어 제목 `[읽기 전용]`, 상태 표시줄 `🔒 읽기 전용`(경고색, 기호+문자), 열린 직후 알림 띠 1회, `[자세히]`·배지 클릭·Enter 사유 대화상자(문구가 ui-guide `notice.readOnly.*`·`dialog.readOnly.*`와 같고 "원본 파일은 바뀌지 않았습니다." 포함) (나) 비활성 도구 모음·메뉴에 마우스를 올려 툴팁 `tip.readOnly`가 **실제로 뜨는지**(비활성 컨트롤 툴팁), 단축키 Delete·M·C·L·F2·Ctrl+Z·Ctrl+S 시 상태 표시줄 메시지 (다) FX-VERSIONS의 AC1015·AC1018 판에서 Ctrl+S → 저장 형식 창 안내 문구·4개 항목·"DWG 2000·2004 형식은 …" 한 줄·`.bak` 안내 줄, 다른 이름으로 저장의 (b-2) 창, 저장 뒤 상태 표시줄 형식 갱신 (라) 세션 오염 창(가짜 주입 빌드가 필요하면 생략하고 Headless 결과로 대신, 사유 기록) | 문구 오타·잘림 없음, 비활성 툴팁 표시, 색만으로 구분하지 않음, 목록에 AC1015·AC1018 없음 | Windows PC / 회사 PC, 사람 |
| M-10 | 구형(AC1015·AC1018) 한글 도면 왕복과 ZWCAD 열림 | AC-109, AC-12, AC-84 보완, SP-1 4단계 | ① FX-KOREAN-LEGACY 두 파일을 ZWCAD에서 만들어 한글이 보이는지 확인(제작, M-3) ② 앱에서 열어 한글이 □·?·깨짐 없이 보이는지(AC-12, SP-4) ③ 앱에서 Ctrl+S → AC1032(기본)로 저장(`.bak` 생성) ④ 저장 파일을 ZWCAD 2024에서 열어 한글 문자열이 ②와 같은지, AUDIT 오류 0 ⑤ 다른 이름으로 저장도 한 번 | 한글 보존, 열기 오류 0, `.bak`이 원본과 같음, 앱 표시 형식이 AC1032로 바뀜 | 회사 PC, 사람 |
| M-11 | 비정상 HANDSEED 실제 사례와 ZWCAD 재저장 효과 | AC-110, AC-111, ui-guide Q-23 해결 힌트, SP-2 남은 위험 | ① 회사 PC에서 평소 쓰는 도면 형식 몇 종을 앱으로 열어 읽기 전용으로 열린 건수(사유 코드별)만 기록(M-8과 같은 방식, 파일·이름 반출 금지) ② FX-HANDSEED-BAD(a)를 ZWCAD 2024에서 열고 `AUDIT` → 다른 이름으로 저장 → 앱으로 다시 열어 읽기 전용이 풀리는지 ③ 반대로 정상 가상 도면이 읽기 전용으로 잘못 열리지 않는지(오탐) | 오탐 0. ②의 결과를 기록해 사유 대화상자의 해결 힌트 문구를 유지·삭제할지 팀장이 결정 | 회사 PC, 사람 |

### 10.2 사람이 할 일 요약 (2026-12-13 최신)

> **원본은 `docs/handoff.md` 8절.** 이 문서에는 요약과 링크만 둔다(토큰 절약·중복 방지, CLAUDE.md '토큰 절약 규칙' 7).

| 순서 | 할 일 | 목록 | 위치 |
|---|---|---|---|
| 1 | ZWCAD 2024에서 SP-1·SP-2 구간 A~B(필수): 앱이 저장한 DWG가 열리는지, 개정본 핸들이 유지되는지. 실패하면 설계 일부(기본 저장 AC1032, 핸들 대응) 재결정 | M-1, M-2 | 회사 PC |
| 2 | ZWCAD로 tests/fixtures/zwcad/ 도면 제작(FX-KOREAN-LEGACY 등 6.1절). 이후 QA에 알려 AC-12·AC-109 시험 추가 | M-3, M-10 | 회사 PC |
| 3 | 구간 C~D: 한글 도면 화면 비교, FX-REV 정답 목록 대조(AC-62 실제 파일 판), HANDSEED 비정상 실제 사례 | M-6, M-10, M-11 | 회사 PC |
| 4 | Windows exe 실제 창 확인(10절 실제 창 목록: 배율·IME·끌어다 놓기·저장 대화상자·읽기 전용 표시) | M-4, M-9 | Windows PC |
| 5 | 기준 PC(4코어·8GB·내장 그래픽)에서 성능 측정: AC-19(p95 100ms), AC-54(30초), 열기 10초, 메모리 1.5GB. **기준 PC 필요, Mac 값은 참고만** | M-5 | 기준 사양 Windows PC |
| 6 | CI Windows 러너에서 test.ps1 실행(WindowsOnly 포함) | - | CI |
| 7 | auto-dev-log의 가정 ①~⑧과 비교 결정(색·선종류만 바뀐 객체를 변경으로 볼지 등) 검토 | - | 사람 |

## 11. 변경 이력
| 날짜 | 변경 내용 | 사유 |
|---|---|---|
| 2026-12-13 | **QA 실행·검증 단계.** 전체 시험 실행(Core 250·Dwg 97·Desktop 163 기준값, 보강 후 253·97·182 전부 통과), AC와 시험 코드 대조(1.6절), Desktop 시험의 잘못된 AC 라벨 정정(9.2절), AC-16·18·28·29·62 시험과 보안·아키텍처 시험 3개 추가, FX-HANDSEED-BAD를 AfterRead 시뮬레이션 방식으로 정정(6.1·7절), 실행 결과·결함·수동 항목 최신화(9·10절), 상태를 완료(Mac 자동 시험 기준, 수동 항목 대기)로 변경 | 팀장 지시(auto dev) |
| 2026-12-12 | 최초 작성: 유효 AC 96개 매핑(폐기 AC 제외, AC-105·106 포함), 실패 경로·경계값, Core 계약 테스트, Headless 흐름, 테스트 ID 요청, 회귀 세트, 픽스처 목록(제작 필요 포함), 성능 측정 방법, 수동 확인 목록 M-1~M-8 | 개발 전 테스트 계획 |
| 2026-12-12 | architecture 승인 후 보완 반영: 1.5절 설정 복원 검증(화면 밖 창 위치, 패널 너비 자르기, 잘못된 필드만 기본값), 스냅 끝점·중점 기본값, S-5 Probe 인라인 오류·[비교] 활성 조건, 메모리 예산 분기(유지 / 닫기 확인 / 저장 확인 선행) | 팀장 지시, architecture 5.2·5.8·9.1 |
| 2026-12-12 | ui-guide 승인 후 보완(fbf65e6) 반영: S-5 `inline.*` 문구별 시험, 메모리 예산 분기를 `confirm.closeViewForCompare` / `…Unsaved`(저장 확인 합친 대화상자, 저장 실패 시 S-5) 기준으로 재작성, AutomationId 요청 추가, 열린 질문 T-17~T-19 | ui-guide 보완, 팀장 재지시 |
| 2026-12-12 | 저장소 루트 `dwg/`의 파일을 `tests/fixtures/sample/`, `tests/fixtures/generators/make-sample/`로 이동, 출처를 `tests/fixtures/README.md`에 기록 | 팀장 지시(사람 승인된 진행) |
| 2026-12-12 | **요구 변경 2건·스파이크 SP-1·SP-2 결과 반영.** (1) AC-78 수정: 이전 "원본 버전으로 저장·WritableVersions 전부"(AC1015·AC1018 저장을 가정) 케이스를 AC1021 이상 4개 기준으로 교체(`AC78_Save_SourceVersionWritable_SavedInSameVersion` 등을 새 이름으로 대체, 이전 이름 `AC78_Save_SourceNotWritable_NeedsVersionChoice`·`S7_AC78_VersionDialog_DefaultIsDefaultSaveVersion`은 AC-107·AC-78 새 시험으로 흡수). AC-83 왕복의 저장 대상에서 AC1015·AC1018 제외. (2) 신규 AC-107~AC-114 시험(1.4-1절), 유효 AC 96 → 104개. (3) 1.5절 d(임시 ID·핸들 대응표), e(어댑터 매핑 순서·`*D`·VIEWPORT 분리), f(읽기 전용 불변: `CadDocument` 객체 수·핸들·HandleSeed·원본 해시·수정 일시), g(세션 오염 `SessionCorrupted`와 `Add` 예외 주입 방법) 추가. AC-91 시험을 임시 ID 기준으로 수정. (4) 2.1·2.2·2.4 추가(저장 형식 목록, 읽기 전용 비활성, 오염 연타), 4-1 AutomationId를 ui-guide 12절 이름으로 교체·추가(`S7.Version.*` → `S7.SaveVersion.*` 등)와 테스트 가능성 요청 #6·#7, 5절 회귀 3행, 6.1 픽스처(FX-KOREAN-LEGACY·FX-HANDSEED-BAD, 제작 필요)·FX-KOREAN·FX-VERSIONS 설명 수정, 7절 위험 6행, 수동 M-9~M-11, M-1·M-3·M-8 보강. (5) SP-1·SP-2 사실 반영: 구형 한글 파일은 ACadSharp로 못 만듦(사람 ZWCAD), 핸들은 `Add`로만 부여되어 Core가 지정 못 함(AC-91 시험), 읽기는 AC1015~AC1032 전부 확인됨, 저장 대상 AC1021 이상, ZWCAD 열림은 사람 확인 대기 | 요구 변경(requirements 2026-12-12), architecture 3.3·3.4·5.2·5.3·13절, ui-guide 12절, SP-1·SP-2 결과 |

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
| T-20 | 구형(AC1015·AC1018) 한글 도면은 사람 ZWCAD로만 만들 수 있다(ACadSharp는 `?`로 치환, SP-1). ACadSharp `DxfWriter`로 AC1015 DXF에 한글을 쓰고 읽는 방법이 되는지 SP-4에서 확인해 대용으로 쓸 수 있나 | 사람 ZWCAD 제작을 기본으로 하고, 대용은 확인된 뒤에만 | 사람, frontend-dev(SP-4) |
| T-21 | 실제 DWG 핸들은 8바이트라 최상위 비트가 1인 값이 이론상 가능하다. 임시 ID(`Handle.IsTemporary`)와 겹칠 때 열 때 점검(3.4)이 그 파일을 어떻게 다루나 | `HandleCheckFailed`로 읽기 전용(점검 못 한 파일은 편집하지 않는다는 3.4 원칙과 같게) | architect |
| T-22 | 열 때 HANDSEED 점검의 "최대 핸들"이 ACadSharp가 읽지 않고 버린 객체(`KeepUnknown*=false`)의 핸들을 포함하나(포함하지 못하면 정상 판정 후 저장 때 `Add` 예외 가능) | 포함하지 못함을 전제로 `SessionCorrupted` 안전장치 시험(1.5절 g)을 유지. 점검 정확도는 SP-5의 `KeepUnknownEntities` 확인 결과에 따름 | architect |
| T-23 | `Add` 예외 주입 시임(어댑터 반영기 가짜 + 내부 접근, 4-1절 요청 #6)을 구현에 넣어도 되나. 안 되면 리플렉션으로 HANDSEED를 낮추는 방법만 쓴다 | 시임 허용(제품 동작 불변, `InternalsVisibleTo`만) | architect, frontend-dev |
| T-24 | AC-111 "열린 직후 한 번": 같은 파일을 닫았다가 다시 열면 알림 띠를 다시 보이나 | 다시 보임(새로 연 도면마다 한 번, ui-guide S-3 c-1은 "그 도면을 연 직후 한 번"). 비교에 다녀온 경우는 다시 안 보임 | ui-designer |
| T-25 | 세션 오염 후 도면의 `ReadOnlyReason`·`IsReadOnly` 값과 UI "저장 불가" 상태의 관계(3.3은 `SessionCorrupted`만, ui-guide는 읽기 전용과 같은 비활성) | `IsReadOnly`는 그대로 false, UI가 `SaveBlocked` 상태를 따로 가짐. 시험은 비활성 동작만 확인 | architect, ui-designer |
