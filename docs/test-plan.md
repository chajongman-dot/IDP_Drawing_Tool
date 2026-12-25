# 테스트 계획

상태: 완료(Mac 자동 시험 기준, 수동 항목 대기). 2026-12-13 QA 실행·검증 단계 반영(실행 결과 9절, AC 커버리지 1.6절, 결함 9.1절, 수동 확인 10.1절). 이전 계획 상태: 개발 전 계획 작성 2026-12-12.

> 기본 모드로 작성했다. 입력: `docs/requirements.md`(승인됨), `docs/architecture.md`(승인됨, 2026-12-12 승인 후 보완 커밋 41203fb 반영), `docs/spikes/spike-plan.md`(승인됨, 6cecf11 반영), `docs/ui-guide.md`(승인됨, 승인 후 보완 커밋 fbf65e6 반영: `confirm.closeViewForCompare*`, `inline.*`), 스킬 `cad-acadsharp`, `stack-avalonia`.
> 2026-12-12 갱신: 요구 변경 2건(저장 버전 AC1021 이상 제한 / HANDSEED 비정상 파일 읽기 전용)과 `docs/spikes/SP-1-result.md`·`SP-2-result.md`의 확인된 사실을 반영했다(변경 이력 11절). architecture는 3.3 임시 ID·핸들 정책, 3.4 읽기 전용, 5.2 `ErrorCode`, 5.3 `SaveVersionPolicy`, 13절 시험 행, ui-guide는 S-3 c-1, S-4 읽기 전용 상태, S-7 b·e·f, 12절 AutomationId 기준이다. 두 문서 상태는 재승인 대상이다.
> 2026-12-13 추가(auto dev): 새 편집 기능(회전·원·호·색선종류, F-25·27·28·33)·구역 줌(F-39)·막대 15단추 확장(AC-121~AC-176) 시험 계획을 **1.7절**에 추가했다(계획만, 시험 코드·실행 결과 없음). 0.1절의 AC 개수·1.6절 커버리지 수치는 AC-1~AC-120 기준 그대로다.
> 2026-12-13 추가(auto dev): 화면 언어 선택(F-40, AC-177~AC-198) 시험 계획을 **1.8절**에 추가했다(계획만, 시험 코드·실행 결과 없음, 자동 51개·사람 8개). 한국어 문구를 단정하는 기존 AC는 한국어 고정으로 시험한다(1.8.5). 0.1절의 AC 개수·1.6절 커버리지는 AC-1~AC-120 기준 그대로다.
> 서비스 유형이 **데스크톱 독립 앱**이라 `docs/api/openapi.yaml`, `docs/db-design.md`가 없다. API 계약 테스트 대신 **Core 계약·아키텍처 테스트**(3절), DB 방언 위험 대신 **플랫폼·라이브러리 위험**(7절)을 둔다.
> 판단이 필요한 기대값은 `[가정]`과 근거를 적었고, 12절에 열린 질문으로 모았다. `[스파이크 의존]`은 SP-n 결과에 따라 기대값이 바뀔 수 있는 테스트다.

## 0. 대상과 규칙

### 0.1 대상 인수 조건
- 유효 AC **104개**: AC-1~AC-91, AC-93, AC-97, AC-99, AC-105~AC-114. (AC-78은 2026-12-12 수정, AC-107~AC-114는 같은 날 추가. 이전 96개 + 8개)
- **2026-12-13 추가 유효 AC 56개**: AC-121~AC-176(위 104개와 별도, 시험은 1.7절. AC-115~AC-120 줄은 위 개수에 이미 포함). 폐기였던 AC-92·94·95·100은 AC-121~AC-160으로 대체되어 1.7절에 매핑된다.
- **2026-12-13 추가 유효 AC 22개**: AC-177~AC-198(F-40 화면 언어, 시험은 1.8절, 위 개수와 별도).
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

### 1.7 새 편집 기능·구역 줌 시험 계획 (F-25·F-27·F-28·F-33·F-39, F-38 막대 확장, AC-121~AC-176, 2026-12-13 추가, auto dev)
상태: **시험 작성·실행 완료(Mac 자동 시험 100개 전부 통과, 전체 839개). AC별 결과는 `docs/test-results-more-edit-tools.md`**(수동 N-M 8개·성능 N-P 2개는 기준 PC·ZWCAD·Windows 대기). 아래 표의 계획 내용은 그대로 두고 어긋난 점은 그 문서 4절에 적었다. 기존 AC-1~AC-120 시험·표는 건드리지 않는다. 입력: requirements 6.4(AC-121~AC-176), architecture 5.4.1·5.7.1·15.1, ui-guide S-4 막대·S-4 구역 확대·S-12·9.1·11.3b·12절, 스파이크 `docs/spikes/SP-7~SP-10-result.md`.
- **시험 ID 체계**(이 절 한정): `N-C`(Core 단위) / `N-D`(Dwg 어댑터) / `N-V`(뷰 줌) / `N-T`(대화형 도구) / `N-U`(막대·창) / `N-P`(성능) / `N-M`(수동 링크). 실제 메서드 이름은 0.3절 규칙 `AC{n}_…`(화면은 `S4_AC{n}_…`, S-12는 `S12_AC{n}_…`)과 `[Trait("AC","AC-n")]`을 쓰고, 이 ID는 `[Trait("Plan","N-C01")]`로 단다 `[가정]`(근거: 한 시험이 여러 AC를 덮고, 기존 이름 규칙·`--filter "AC=AC-n"`은 그대로 쓰면서 이 표와 코드를 잇는다).
- **계층별 위치**: Core 단위 = `Core.Tests`, Dwg 어댑터 = `Dwg.Tests`(`Category=RoundTrip`·`Compat` 포함), Desktop 헤드리스 = `Desktop.Tests`(Avalonia.Headless). 새 시험은 모두 Mac·CI Mac/Windows에서 실행된다. 수동은 10.1절·`docs/spikes/human-check-sp7-sp10.md`.
- **Category**: 기본 시험은 `Regression` 아님(5절 회귀 세트에는 아래 "1.7.6 회귀 추가"만 올림). 읽기 전용 거절은 `ReadOnly`, 새 명령 로그·네트워크 시험(N-C30)은 `Security`, 성능은 `Perf`, 어댑터 시험은 `RoundTrip`.
- **허용 오차**: 좌표·각도 비교는 AC-58(0.001)이 아니라 스파이크 실측에 근거한 **1e-9**(회전 왕복 실측 ≤ 2.3e-13), 큰 좌표(1e6·1e9)는 `max(1e-9·r, 4·ulp(좌표))`(architecture 5.4.1 시험 기준 6, SP-8). `[가정]`

#### 1.7.1 Core 단위 (단위 ①, 30개)
| 시험 ID | 대상 AC | 단위 | 입력 → 기대 결과 | 자동화 |
|---|---|---|---|---|
| N-C01 | AC-122 | ① | `RotateCommand`: LINE 끝점 (10,0)을 원점 기준 +90° → (0,10) 정확히(cos·sin을 0·1로 둠), −90° → (0,−10). 소수 각도(12.5°)도 허용. 선 길이·레이어·색 등 다른 속성 불변(허용 오차 AC-58) | 자동 |
| N-C02 | AC-125 | ① | 종류별 모델 회전 규칙 Theory(12종): LINE·LWPOLYLINE·POLYLINE·SPLINE 점 회전(벌지·닫힘·매듭 불변), CIRCLE 중심만(반지름 불변), ARC 중심 + 시작각·끝각 += θ 후 [0,2π) 정규화(호 길이 불변), ELLIPSE 중심·`MajorAxis` 회전(비율·시작/끝 파라미터 불변), TEXT·MTEXT 삽입점 + `Rotation += θ`(높이·내용 불변), INSERT 삽입점·`Rotation`·속성 형상 회전(축척·블록 이름 불변) | 자동 |
| N-C03 | AC-122, AC-125, AC-126 | ① | 각도 4종 × 종류 Theory: +90°, +30°, −45°, 450°. 450° 결과 = 90° 결과(좌표 차 ≤ 1e-12). 90°의 배수는 cos·sin이 정확한 0·±1. **`-0.0` 정규화**: 회전 결과 좌표·ARC 시작각·끝각에 `-0.0`이 없다(`double.IsNegative(x)`로 확인) | 자동 |
| N-C04 | AC-126 | ① | NoChange 경계: 각도 0, 2π, −2π, 4π(1e-9 이내 오차 포함, 예 2π+1e-10) → `NoChange`, 도면·`CommandStack` 단계·`IsDirty` 불변. 2π+2e-9는 적용(`[가정]` 1e-9 임계, architecture 5.4.1) | 자동 |
| N-C05 | AC-126 | ① | 비유한 각도 NaN·+∞·−∞, 기준점 NaN·∞ → `InvalidArgument`, 도면 불변. (UI의 "숫자 아님" 거부는 N-T04) | 자동 |
| N-C06 | AC-127 | ① | 잠긴 레이어 객체가 섞인 선택: 잠기지 않은 것만 회전, 명령의 `SkippedLocked`가 제외 개수. 전부 잠김 → `EmptyTarget`, 도면 불변. 배치 공간 객체는 대상에서 제외 | 자동 |
| N-C07 | AC-128 | ① | UNSUPPORTED(3D·프록시) 혼합: 제외되고 `SkippedUnsupported`에 종류별 개수. 선택이 전부 UNSUPPORTED → `InvalidTarget`("회전할 수 없는 객체입니다"). **회전에서 제외되는 종류는 UNSUPPORTED뿐**(SP-7 확정, `IsRotatable` 시험) | 자동 |
| N-C08 | AC-129 | ① | DIMENSION 모델: `BlockRotation += θ`, `BlockOffset = R(θ)·(BlockOffset − pivot) + pivot`. 이동·회전 4단계 누적 뒤 강체 변환과 차 ≤ 1e-12. HATCH 경계 루프 회전, 속성 INSERT는 `AllHandles`(속성 핸들 포함)가 `TouchedHandles`에 들어감 | 자동 |
| N-C09 | AC-131 | ① | 회전 Undo/Redo: 여러 객체 회전이 `CommandStack` 한 단계. Ctrl+Z → 전 객체가 회전 전 레코드 그대로(비트 단위 동일, 누적 오차 없음), Redo → 회전 후. 핸들 불변(`RemapHandles`는 이동과 같음). 회전 직후 `IsDirty`, 저장 전 새 객체(임시 핸들)를 회전해도 같은 임시 핸들 | 자동 |
| N-C10 | AC-130, AC-138, AC-146, AC-158 | ① | 읽기 전용 세션에서 `RotateCommand`·`AddCircleCommand`·`AddArcCommand`·`ChangeColorLinetypeCommand` 실행 → `DocumentReadOnly`, 도면 불변, 스택 단계 0(`CommandStack` 거절, AC-112와 같은 방식). `Category=ReadOnly`, 회귀 포함 | 자동 |
| N-C11 | AC-133, AC-137 | ① | `AddCircleCommand`: 중심 (5,5), 반지름 10 → CIRCLE 1개, 중심·반지름 입력값과 같음, 현재 레이어, 색·선종류 `ByLayer`, `Handle.IsTemporary`. 현재 레이어 잠김 → `LayerLocked`, 레이어 없음 → `LayerNotFound`, 현재 레이어가 꺼짐·동결이어도 생성됨 | 자동 |
| N-C12 | AC-136 | ① | 원 반지름 경계: 0, −1, NaN, ±∞ → `InvalidArgument`, 도면 불변. 1e9 → 성공(상한 포함), 1e9 + 1 → `InvalidArgument`. 가장 작은 양수(1e-9)는 성공 | 자동 |
| N-C13 | AC-139 | ① | 원 Undo/Redo: Undo → 원 제거, Redo → 같은 핸들·좌표로 복원. 연속 2개 그리기는 단계 2개 | 자동 |
| N-C14 | AC-140 | ① | `ArcGeometry.FromThreePoints`: (10,0), (0,10), (−10,0) → 중심 (0,0), r=10, 시작각 0, 끝각 π. 세 점이 중심에서 거리 r ± max(1e-9·r, 4·ulp), B가 호 안 | 자동 |
| N-C15 | AC-141 | ① | 시계 방향 입력 (−10,0), (0,10), (10,0) → 위와 같은 호(시작 0, 끝 π). 같은 세 점의 입력 순서를 뒤집어도 같은 호(중심·반지름·각도 쌍 동일) | 자동 |
| N-C16 | AC-142 | ① | 큰 호: (10,0), (0,−10), (0,10) → 중심 (0,0), r=10, 시작 π/2, 끝 0(=2π), 호 길이 r·3π/2 ± 1e-9·r, B가 호 안. 350° 호도 안정(acos 미사용) | 자동 |
| N-C17 | AC-143 | ① | `ArcGeometry` 경계값: (a) C와 직선 AB의 거리 0.001 → null, 0.0011 → 성공 (b) 두 점 거리 0.001 → null, 0.0011 → 성공(A=B, B=C, A=C 각각) (c) 외접 반지름 1e9 → 성공, 1e9 초과 → null (d) 완전 일직선 → null. null은 `DegenerateGeometry`로 번역되고 도면 불변, 반지름 0 호는 생기지 않음 | 자동 |
| N-C18 | AC-140, AC-143 | ① | **큰 좌표**: 같은 세 점을 (1e6, 1e6), (1e9, 1e9)만큼 평행이동. 중심 평행이동 일치(상대 오차 ≤ 1e-6), 세 점에서 중심까지 거리 = r ± `max(1e-9·r, 4·ulp(좌표))`(좌표 1e9의 double 간격 1.19e-7, SP-8), 시계·반시계 입력 동일 호, 각도 불변 | 자동 |
| N-C19 | AC-136, AC-143 | ① | NaN·±Infinity 모서리: `ArcGeometry` 입력 각 성분이 NaN/∞ → `AddArcCommand`가 `InvalidArgument`(퇴화 아님), `-0.0` 좌표 입력도 정상 처리 | 자동 |
| N-C20 | AC-145, AC-147 | ① | `AddArcCommand`: 임시 핸들, 현재 레이어, 잠김 → `LayerLocked`. Undo → 제거, Redo → 같은 핸들·같은 각도. 연속 2개는 단계 2개 | 자동 |
| N-C21 | AC-149, AC-150 | ① | `ChangeColorLinetypeCommand` 색: 0(BYBLOCK), 1, 255, 256(BYLAYER) 성공. **−1, 257 → `InvalidArgument`**(어댑터에는 방어선이 없음, SP-9), 둘 다 null → `InvalidArgument`, 소수·NaN은 UI 단계에서 걸러짐(N-U10). `CadColor.FromIndex(0..256)`·`ToIndex`(트루컬러 → null) 왕복. 다른 속성(레이어·선종류) 불변 | 자동 |
| N-C22 | AC-151 | ① | `DrawingModel.AvailableLinetypes()`: 정의가 Continuous뿐인 도면·새 문서에서도 `ByLayer`, `ByBlock`, `Continuous` 3개가 항상 있음. 도면 정의(`Linetypes`)와 대소문자 무시 중복 없이 합쳐짐, 새 선종류는 만들어지지 않음 | 자동 |
| N-C23 | AC-152, AC-153 | ① | **선종류 이름이 목록에 없음 → `LinetypeNotFound`**, 모델·스택·`IsDirty` 불변(원본 보존). 대소문자만 다른 이름(`dashed`)은 허용되고 저장 표기는 도면 정의 표기(`DASHED`) | 자동 |
| N-C24 | AC-154 | ① | 여러 객체 일괄 적용 한 단계. Undo → 객체마다 다른 이전 값으로 복원, Redo → 다시 적용. 색만(선종류 null) / 선종류만(색 null) 적용 시 안 바꾼 쪽 그대로 | 자동 |
| N-C25 | AC-155 | ① | 잠긴 레이어 객체 제외(`SkippedLocked`), 전부 잠김 → `EmptyTarget`, 도면 불변 | 자동 |
| N-C26 | AC-156 | ① | 모든 대상의 현재 값과 같음 → `NoChange`(스택·`IsDirty` 불변). 일부만 같음 → 다른 객체만 바뀌고 같은 객체는 `TouchedHandles`·Undo 보관에서 제외 | 자동 |
| N-C27 | AC-157 | ① | INSERT는 참조 자신만 바뀌고 블록 정의·속성 형상 불변. 트루컬러 객체에 ACI 적용 → ACI. 12종 모두 `WithStyle` 대상(UNSUPPORTED 제외) | 자동 |
| N-C28 | AC-159 | ① | 색·선종류 Undo/Redo 한 단계, 핸들 불변, 화면용 색 조회가 Undo 즉시 이전 값을 반환 | 자동 |
| N-C29 | AC-160 | ① | `CompareEngine`: 색만 바꾼 쌍 → `Changed`, `PropertyKey.Color`가 요약에 기록. 선종류만 바꾼 쌍 → `Linetype`. `GeometryOnly` → `Unchanged`(AC-75). 비교 엔진 변경 없이 통과해야 함 | 자동 |
| N-C30 | AC-174 | ① | 새 4개 명령 실행 시 로그에 좌표·문자 값 없음(`Log_NoCoordinates` 확장), 네트워크 API 참조 없음(`Arch_*` 규칙 재사용). `Category=Security` | 자동 |

#### 1.7.2 Dwg 어댑터 (단위 ②, 18개)
| 시험 ID | 대상 AC | 단위 | 입력 → 기대 결과 | 자동화 |
|---|---|---|---|---|
| N-D01 | AC-125, AC-129, AC-131 | ② | **종류 × 각도 4종 회전 왕복**(AC1032·AC1021): LINE, CIRCLE, ARC, LWPOLYLINE, POLYLINE(2D), ELLIPSE(전체·호), SPLINE(제어점형·맞춤점형), TEXT, MTEXT, INSERT(속성 포함), HATCH(SOLID·패턴·연관), DIMENSION(선형·정렬·반지름·지름·각도 2선) × (+90°, +30°, −45°, 450°). 저장 → 다시 열기 → 기대 좌표·각도와 차 ≤ 1e-9(`[가정]`, 스파이크 실측 ≤ 1.4e-13). 회전에는 `ApplyTransform`·`UpdateBlock()` 미사용 | 자동 |
| N-D02 | AC-125, AC-131 | ② | **연속·이동 조합**: +30° 다음 +60°(= +90°와 같음), 회전 → 이동 → 회전, 이동 → 회전, 회전 → Undo → 다른 각도 회전. 저장 뒤 오차 ≤ 1e-9(스파이크 실측 ≤ 2.3e-13). 입력은 `H4-2f` 재사용 가능 | 자동 |
| N-D03 | AC-129 | ② | DIMENSION 회전: `*D` 블록 내부 도형(LINE·SOLID·MTEXT·POINT·ARC·TEXT)이 정의점과 같은 강체 변환을 받음(문자 위치·방향 포함), 측정값 변화 ≤ 1e-13, 선형 치수 `Rotation += θ` | 자동 |
| N-D04 | AC-129 | ② | HATCH 회전: 경계(폴리선·선·호 에지), 무늬 선, `PatternAngle`, `SeedPoints`가 함께 회전(`PatternAngle` 세터를 먼저 호출하고 무늬 선 값을 덮어씀). **연관 해치만 회전**(경계 객체 미선택) → `IsAssociative=false`·`Paths[].Entities` 비움. 경계도 함께 회전하면 연관 유지 | 자동 |
| N-D05 | AC-129 | ② | 속성 블록 회전: 삽입점·`Rotation`·ATTRIB의 `InsertPoint`·`AlignmentPoint`·`Rotation`이 함께 회전. X 반전(음수 축척) 블록도 배율·블록 정의 불변 | 자동 |
| N-D06 | AC-125 | ② | SPLINE 맞춤점형은 맞춤점 + `StartTangent`·`EndTangent`도 회전. MTEXT는 `InsertPoint`와 방향 벡터(`AlignmentPoint`) 회전. ELLIPSE는 `MajorAxisEndPoint` 회전 | 자동 |
| N-D07 | AC-125 | ② | ARC 회전 후 끝각 < 시작각인 저장도 ACadSharp가 그대로 저장·재읽음(SP-8). 재읽은 각도의 `-0.0` 없음 | 자동 |
| N-D08 | AC-122, AC-125 | ② | **큰 좌표 회전**: 도면 좌표 1e9 부근에서 기준점·각도를 어댑터에 직접 전달해도 평행이동 오차 ≤ 1e-6(점 쌍 복원 방식은 0.44, SP-7 — 이 시험이 그 회귀를 막음) | 자동 |
| N-D09 | AC-131 | ② | 회전 저장 뒤 핸들 집합이 회전 전과 같음, HANDSEED > 최대 핸들, 저장 뒤 다시 열어 회전된 상태. `.bak`·원본 보존은 기존 AC-79·AC-80 회귀 그대로 | 자동 |
| N-D10 | AC-90, AC-91 | ② | **치수 이동·복사 기존 결함 수정 검증**(SP-7 발견): 반지름 치수·각도(2선) 치수·선형·정렬·지름 치수를 (dx,dy)만큼 이동 → 저장 → 다시 열기. `*D` 내부 도형(문자·지시선·화살촉)이 정의점과 같은 (dx,dy)만큼 이동(차 ≤ 1e-9, 문자가 엉뚱한 위치로 재생성되지 않음, 각도 치수 `*D`가 따라옴). 복사: 복사본 `*D`가 이동량만큼 이동, **원본 `*D` 불변**, 원본·복사본 핸들 충돌 0. 관련 AC는 기존 AC-90·AC-91(+AC-83 왕복) | 자동 |
| N-D11 | AC-135, AC-145 | ② | 원·호 저장 왕복(AC1021·AC1032): 중심·반지름·(시작각·끝각)·레이어가 허용 오차 AC-58 안에서 같고 임시 핸들 → 실제 핸들(`HandleRemap`). 270° 호, 시계 방향 입력 호 포함. 저장 파일의 새 객체 수 = 추가한 수 | 자동 |
| N-D12 | AC-153 | ② | **저장 뒤 `LineTypes` 개수 불변**: 선종류를 바꿔 저장해도 `CadDocument.LineTypes` 항목 수가 저장 전과 같고 새 `LineType` 객체(빈 정의)가 없음. 변경 객체가 가리키는 선종류는 문서 소유 객체(`TryGetValue` 결과) | 자동 |
| N-D13 | AC-153 | ② | **없는 선종류 이름**(Core 검증을 우회해 `Entity`에 직접 주입): 저장 준비 단계에서 `ApplyException` → `Failure(SaveFailed)`, `CadDocument`·`LineTypes` 개수·원본 파일(SHA-256) 불변(AC-79와 같은 보장) | 자동 |
| N-D14 | AC-149, AC-153, AC-154 | ② | 색 값 0·1·255·256이 AC1021·AC1024·AC1027·AC1032 저장·재열기에서 ByBlock·Aci(1)·Aci(255)·ByLayer로 왕복. 트루컬러에 ACI 적용 → 재열기 값이 ACI이고 RGB 잔여 없음(`BookColor=null`). 이미 있던(Update) 객체에도 색·선종류가 쓰임(`ApplyStyle`을 `Update`에서도 호출) | 자동 |
| N-D15 | AC-157 | ② | INSERT는 참조만 변경·블록 정의 내부·ATTRIB 자체 색 불변. DIMENSION은 `*D` 내부 도형 10개가 모두 ByBlock으로 저장·재열기. HATCH는 해치 객체만 바뀌고 연관 경계 폴리선은 그대로 | 자동 |
| N-D16 | AC-153, AC-160 | ② | 색 또는 선종류만 바꿔 저장한 도면을 원본과 비교(앱 내 `CompareEngine`): 그 객체 `Changed`, 색·선종류 요약, `GeometryOnly`면 `Unchanged` | 자동 |
| N-D17 | AC-83, AC-125, AC-133, AC-140, AC-148 | ② | `AC83_RoundTrip_AfterEachCommand` 확장: 회전·원·호·색·선종류 각 명령 뒤 저장·재열기가 `Compat` 세트(객체 수·종류·핵심 좌표)를 통과. `Category=RoundTrip, Compat` | 자동 |
| N-D18 | AC-130, AC-138, AC-146, AC-158 | ② | 읽기 전용 세션에서 새 명령 시도 후 반영기 가짜의 `Update`·`Add` 호출 0회, `CadDocument` 객체 수·핸들·HANDSEED 불변(AC-113 확장) | 자동 |
| N-D19 | AC-129, AC-90, AC-91 | ② | `[2026-12-13 리뷰 r1 B1]` 회전한 해치·스플라인(제어점·맞춤점)·치수를 복사 → 저장 → 복사본 이동·회전·이동 뒤 Undo → 저장 → 다시 열어 좌표·무늬선·시드점·접선이 해석적 기대값(θ 회전 + d1 + d2)과 같음(이중 변환 없음) | 자동 |
| N-D20 | AC-90 | ② | `[r1 R1]` *D 블록이 없는 기존 치수 이동 뒤 저장·다시 열기에서 정의점 이동값과 블록 생성 | 자동 |

#### 1.7.3 Desktop 헤드리스: 뷰 줌 (단위 ③, 17개)
| 시험 ID | 대상 AC | 단위 | 입력 → 기대 결과 | 자동화 |
|---|---|---|---|---|
| N-V01 | AC-162 | ③ | `Viewport.ZoomToWindow`: 두 모서리 순서 4가지(좌상→우하, 우하→좌상, 좌하→우상, 우상→좌하)가 같은 중심·배율. 구역이 캔버스에 완전히 들어가고 더 빡빡한 쪽이 캔버스 폭·높이에 맞닿음(오차 ≤ 1픽셀). 종횡비 유지 | 자동 |
| N-V02 | AC-166 | ③ | 경계: 화면 거리 **3.999px → `TooSmall`, 4.0px → `Applied`**(폭·높이 각각), 같은 점 → `TooSmall`, 뷰 불변. 극단 종횡비(1000:1) 구역도 오류 없이 구역 전체가 보임. 객체 없는 구역·도면 범위 밖 구역도 이동 | 자동 |
| N-V03 | AC-166 | ③ | **가드 ①**: `Width ≤ 0` 또는 `Height ≤ 0`(창 최소화) → `TooSmall`, 뷰 불변(배율이 `MinScale`로 붕괴하지 않음) | 자동 |
| N-V04 | AC-166 | ③ | **가드 ② NaN/Infinity 모서리**: 한 모서리·두 모서리, x·y 각 성분이 NaN·+∞·−∞ → `TooSmall`, `Center`·`PixelsPerUnit`에 NaN이 들어가지 않음. `pNew`가 비유한이 되는 입력도 같음 | 자동 |
| N-V05 | AC-167 | ③ | **가드 ③**: 구역이 너무 커서 `pNew < MinScale`(예 폭 2e9 단위) → `MinScale`로 적용하고 `AppliedAtLimit`, 오류 없음 | 자동 |
| N-V06 | AC-167 | ③ | **한계 도달(AppliedAtLimit)**: `pNew > MaxScale(1e6)` → 구역 중심 유지·`MaxScale`까지만 확대, `AppliedAtLimit`. 이미 한계 배율에서 구역 줌해도 `AppliedAtLimit`(변화 없음 무시되어도 결과 반환), 휠 확대와 같은 `Clamp` | 자동 |
| N-V07 | AC-162, AC-167 | ③ | **큰 좌표 허용 오차**: 구역 중심이 1e6·1e9일 때 줌 뒤 구역 모서리의 화면 위치 오차 ≤ 0.01픽셀(`[가정]`, 스파이크 실측 ≤ 1e-13), 좌표 1e9·배율 1e6에서 프레임 간 떨림 < 0.5픽셀. 표시 목록 `LocalOrigin`·로컬 좌표는 바뀌지 않음 | 자동 |
| N-V08 | AC-162, AC-172 | ③ | `SetView`는 줌 한 번에 정확히 1회 호출(`Changed` 이벤트 1회 = 다시 그리기 1회). 계산 시간은 O(1)로 1ms 미만(참고, 판정은 N-P02) | 자동 |
| N-V09 | AC-164, AC-165 | ③ | `ZoomWindowTool` 상태기계: Idle → WaitFirstCorner → WaitSecondCorner → Idle. 끌기(4px 이상 끌고 놓음)와 두 번 클릭(4px 미만 클릭 후 둘째 클릭) 둘 다. `TooSmall` 결과는 `WaitFirstCorner`로 되돌려 상태 유지(안내 `zoom.tooSmall` 후 `zoom.first`). 성공·`AppliedAtLimit`은 Idle로 복귀(연속 줌 없음), 이후 끌기는 창·교차 선택 | 자동 |
| N-V10 | AC-164 | ③ | 구역 줌 중 클릭·끌기는 객체를 선택하지 않고 `SelectionSet` 줌 전후 동일(포인터 이벤트를 선택 도구보다 먼저 소비) | 자동 |
| N-V11 | AC-165 | ③ | Esc: 첫 모서리 지정 전, 끌기 중, 두 번 클릭의 첫 클릭 뒤 각각 → Idle, `Center`·`PixelsPerUnit` 시작 전과 같고 선택은 해제되지 않음 | 자동 |
| N-V12 | AC-162, AC-164 | ③ | 첫 모서리는 도면 좌표로 보관: 대기 중 휠 확대·이동을 해도 사각형이 도면에 붙어 있고 확정 결과가 도면 기준 구역과 일치 | 자동 |
| N-V13 | AC-161, AC-169 | ③ | `CanStart`: 도면 없음 → false, 도면 있음 → true, 편집 도구(이동·복사·회전·선·원·호·문자·레이어·색선종류 창) 활성 → false(편집 중 Z는 무반응, `zoom.busy` 3초, 휠 확대·이동은 가능). 구역 줌 중 편집 단추·키(M·C·L·R·O·A·Ctrl+L·Ctrl+Shift+L) → `Cancel()` 후 그 명령 시작, `zoom.cancelledByCommand` | 자동 |
| N-V14 | AC-168 | ③ | **읽기 전용·저장 불가·저장 중·배치 탭에서도 구역 줌 동작**: `CanStart` true, 실행 후 `IsDirty` false(변경 표시 `*` 없음), `CommandStack` 단계 0, `DrawingModel`·저장 파일 바이트(SHA-256) 불변. 저장 중(가짜 저장 서비스 지연)에도 동작 | 자동 |
| N-V15 | AC-170 | ③ | `SyncedViewport`: A·B 어느 쪽에서 지정해도 두 화면의 중심·배율이 같고 표시 범위 차이 ≤ 1픽셀(두 화면 크기 같음). **두 화면 크기가 다를 때**(1000×700 지정, 600×400 반대편): 지정한 화면 기준으로 맞추고 배율·중심은 같음, 작은 쪽은 구역 일부만 보임, 상태 표시줄 `zoom.syncPartial`. 사각형은 지정 화면에만. 줌 뒤 커서 동기(AC-106)·차이 선택·강조(AC-66) 유지 | 자동 |
| N-V16 | AC-171 | ③ | 구역 줌 뒤 전체 보기(`ZoomExtents`)로 모든 객체가 화면에 맞춰짐. 직전 보기 복귀 명령은 없음(범위 밖 확인) | 자동 |
| N-V17 | AC-163 | ③ | 미리보기 사각형 모양 값: 선 2px, 점선 8/4, 채우기 없음, 모서리 표식 6×6, 색 토큰이 창 선택(1px 실선 + 파랑 채움)·교차 선택(1px 점선 + 초록 채움)과 다름. 지정 중에도 커서 좌표 표시(AC-18) 갱신. 실제 모양 눈 확인은 수동 | 자동(값) / 수동(모양) |

#### 1.7.4 Desktop 헤드리스: 대화형 도구 (단위 ④, 14개)
| 시험 ID | 대상 AC | 단위 | 입력 → 기대 결과 | 자동화 |
|---|---|---|---|---|
| N-T01 | AC-121 | ④ | 회전 흐름: 선택이 있으면 객체 선택 단계를 건너뛰고 기준점부터, 없으면 객체 선택부터. 각 단계의 상태 표시줄 안내 문구(`rotate.*` 키) 확인 | 자동 |
| N-T02 | AC-122, AC-123 | ④ | 각도 지정: 숫자 입력(도, 반시계 +, 음수 시계, 소수)이 즉시 확정. 마우스: 기준점 (0,0), 시작 방향 (10,0), 끝 방향 (0,10) → +90°(끝각 − 시작각, atan2). 끝 방향 전 커서 이동 시 미리보기(`Entity.Rotate` 임시 적용, **모델은 바뀌지 않음**). 숫자 입력이 마우스 지정을 대체 | 자동 |
| N-T03 | AC-124 | ④ | 방향 점이 기준점과 거리 ≤ 0.001 → "방향을 정할 수 없습니다", 도면 불변, 그 단계 재요청, 명령은 취소되지 않음. 경계 0.001 → 거부, 0.0011 → 통과(시작·끝 방향 각각) | 자동 |
| N-T04 | AC-126 | ④ | 각도 0·360 입력 → "회전각이 0입니다", 스택·`*` 불변. 450 입력 = 90° 결과. 문자·NaN·∞ 입력 → 거부 안내(`err.InvalidArgument.angle`), 입력 단계 유지 | 자동 |
| N-T05 | AC-127, AC-128 | ④ | 제외 안내: 잠김 혼합 → `status.skippedLocked`, UNSUPPORTED 혼합 → `status.skippedUnsupported`(종류·개수), 전부 제외 → 도면 불변 + 거부 안내 | 자동 |
| N-T06 | AC-132 | ④ | Esc: 객체 선택·기준점·시작 방향·끝 방향 어느 단계에서든 명령 취소, 도면·선택·스택 단계 명령 전과 같음 | 자동 |
| N-T07 | AC-130 | ④ | 읽기 전용·저장 불가·저장 중·배치 탭에서 R 키·메뉴 비활성(읽기 전용이면 사유 안내), 저장 중(가짜 저장 지연)에 입력한 회전은 도면에 반영되지 않음 | 자동 |
| N-T08 | AC-133, AC-134 | ④ | 원 도구: 중심 클릭 → 반지름 점 클릭(스냅 적용) → 반지름 = 거리. 반지름 점 전 커서 이동 시 원 미리보기. 숫자 입력(중심 (5,5), 반지름 10)도 같은 CIRCLE | 자동 |
| N-T09 | AC-136 | ④ | 반지름 점 = 중심, 반지름 0·음수·문자·NaN·∞·1e9 초과 → "반지름이 올바르지 않습니다", 도면 불변, 반지름 단계 재요청 | 자동 |
| N-T10 | AC-137 | ④ | 현재 레이어 잠김 → "잠긴 레이어에는 그릴 수 없습니다"(원·호 모두). 현재 레이어가 꺼짐·동결 → 생성되고 화면에 안 보이며(AC-11) 그 사실 안내 | 자동 |
| N-T11 | AC-138, AC-146 | ④ | 읽기 전용·저장 불가·저장 중·배치 탭에서 O·A 키·메뉴 비활성, 도면 불변 | 자동 |
| N-T12 | AC-139, AC-147 | ④ | 원·호 한 번 그린 뒤 선택 모드로 복귀, 진행 중 Esc는 취소하고 도면 불변. Ctrl+Z → 사라짐, Ctrl+Y → 같은 핸들·좌표 | 자동 |
| N-T13 | AC-140, AC-141, AC-142, AC-144 | ④ | 호 도구: 시작 → 경유 → 끝(클릭·스냅·좌표 입력). 경유점 뒤 커서 이동 시 임시 직선, 끝점 후보마다 `ArcGeometry` 호출해 호 미리보기. 결과: (10,0),(0,10),(−10,0) 반원, 시계 방향 입력도 같은 호, 270° 호 | 자동 |
| N-T14 | AC-143, AC-144 | ④ | 한 직선·점 겹침·반지름 초과 위치: 미리보기 숨김 + "호를 만들 수 없습니다". 그 위치를 확정해도 도면 불변·마지막 점 재요청·명령 유지 | 자동 |

#### 1.7.5 Desktop 헤드리스: 막대·창·단축키·도움말 (단위 ⑤, 21개)
| 시험 ID | 대상 AC | 단위 | 입력 → 기대 결과 | 자동화 |
|---|---|---|---|---|
| N-U01 | AC-115, AC-173, AC-175 | ⑤ | 막대 AutomationId 15개가 위→아래 순서대로 존재: `S4.EditBar.Select`, `.Line`, `.Circle`, `.Arc`, `.Move`, `.Copy`, `.Rotate`, `.Delete`, `.EditText`, `.ChangeLayer`, `.Style`, `.Undo`, `.Redo`, `.ZoomWindow`, `.Snap`. **신규 5개 = Circle·Arc·Rotate·Style·ZoomWindow**. 그룹 6개, 구분선 5개. (기존 `S4_AC115_…ButtonsInDesignOrder`는 10단추 기준이라 15단추로 갱신 필요) | 자동 |
| N-U02 | AC-115, AC-173, AC-433 | ⑤ | **막대 높이(2026-12-25 두 칸 배치로 갱신)**: 창 1024×680, 알림 띠 0줄이면 스크롤 없이 19단추 모두 보임. 알림 6줄이면 `ScrollViewer`(세로만) 스크롤로 마지막(스냅)까지 도달, Tab 포커스는 자동 스크롤. 막대 폭 76·단추 32×32 (옛 값: 폭 40, 필요 높이 571) | 자동 |
| N-U03 | AC-173, AC-121, AC-133, AC-140, AC-148, AC-161 | ⑤ | 새 5단추를 눌러 시작: 회전 → 객체 선택 또는 기준점 단계, 원 → 중심 단계, 호 → 시작점 단계, 색·선종류 → S-12 열림(선택 있을 때), 구역 확대 → `zoom.first`. 막대·메뉴(`S4.Menu.Edit.Rotate/.Circle/.Arc/.Style`, `S4.Menu.View.ZoomWindow`)·단축키가 **같은 Command 객체**(`ReferenceEquals`) | 자동 |
| N-U04 | AC-175, AC-176, AC-130, AC-138, AC-146, AC-158 | ⑤ | 비활성 조건 표 시험: 읽기 전용·저장 불가·저장 중·배치 탭에서 회전·원·호·색·선종류 단추 비활성 + 이유 툴팁. 색·선종류는 선택 없음일 때도 비활성(`tip.editbar.needSelection`). 회전은 선택 없어도 활성. **구역 확대는 위 4가지 상태에서 모두 활성**, 편집 명령 진행 중에만 비활성(`tip.editbar.zoomBusy`), 도면 없으면 막대 숨김 | 자동 |
| N-U05 | AC-175 | ⑤ | 눌림 표시: 회전·원·호는 명령 진행 중 눌림, 완료·Esc에 해제. 구역 확대는 구역 지정 중(첫·둘째 모서리 대기) 눌림. 색·선종류는 눌림 없음. 선택 단추는 대기 상태에서만 눌림, 구역 확대 지정 중 선택 단추 클릭 → 구역 줌 취소 | 자동 |
| N-U06 | AC-175 | ⑤ | 새 5단추: 툴팁 "이름 (단축키)"(회전 (R), 원 (O), 호 (A), 색·선종류 (Ctrl+Shift+L), 구역 확대 (Z)), `AutomationProperties.Name`(`tool.*`), Tab으로 막대 진입, Enter·Space로 키보드 실행(구역 확대는 시작만, 지정은 마우스, 키보드 대안은 휠·Home) | 자동 |
| N-U07 | AC-121, AC-133, AC-140, AC-148, AC-161 | ⑤ | **새 단축키 R·O·A·Z·Ctrl+Shift+L 연결**: (가) 한 글자 키는 한글 입력 상태(IME 한글 모드, 문자 키 `ㄱ`·`ㅐ`·`ㅁ`·`ㅋ`로 들어오는 이벤트)에서도 `PhysicalKey`로 판정되어 동작 (나) Ctrl·Alt가 함께 눌리면 한 글자 단축키로 보지 않음(Ctrl+Z는 실행 취소이지 구역 확대가 아님, Ctrl+C 복사 충돌 없음, Ctrl+R·Alt+O 무반응) (다) 텍스트 입력 상자(좌표·각도 입력, S-10, S-12)에 포커스가 있으면 무반응 (라) Ctrl+Shift+L은 Ctrl+L(레이어 변경)과 구분, 선택 없으면 `tip.editbar.needSelection`, 읽기 전용이면 `status.readOnlyBlocked`, 저장 중이면 `status.saving` | 자동 |
| N-U08 | AC-121, AC-161, AC-133, AC-140, AC-148 | ⑤ | 도움말 S-11 단축키 탭이 **`shortcut.01`~`shortcut.31` 31행**: 새 행 10(보기 구역 확대 Z, S-4·S-6), 20(편집 회전/원/호 R/O/A), 23(편집 색·선종류 Ctrl+Shift+L). 행 순서·내용이 ui-guide 9.1 표와 같고 번호 누락·중복 없음, 기존 28행은 번호만 밀림 | 자동 |
| N-U09 | AC-148 | ⑤ | S-12 열기: 막대·메뉴 편집 ▸ 색·선종류…·Ctrl+Shift+L. 선택 없으면 열리지 않음. 요약 `S12.Style.Selection` "선택한 객체 12개 (선 7 · 원 4 · 치수 1)". 현재 값(`.Color.Current`·`.Linetype.Current`): 모두 같으면 그 값, 다르면 "여러 값"과 값별 개수(많은 순 3개, 나머지 "외 k종"), 입력란은 채우지 않음 | 자동 |
| N-U10 | AC-149, AC-150 | ⑤ | 색 입력: ACI 번호 입력 시 견본·이름 즉시 갱신, `[BYLAYER]`→256, `[BYBLOCK]`→0, 팔레트 칸 선택 → 번호 채움·팝업 닫힘(Esc는 팝업만 닫음), 7은 반 흰색·반 검정 견본. **오류**(인라인, 창 유지, `S12.Style.Color.Error`): 비어 있음 → `err.aciRequired`, −1·257·소수(1.5)·문자 → "색 번호는 0~256이어야 합니다". 0·1·255·256은 허용. 적용 뒤 속성 패널 색 항목·화면 색(ACI→RGB) 즉시 갱신 | 자동 |
| N-U11 | AC-154, AC-156 | ⑤ | "변경 안 함"/"지정": 기본 둘 다 변경 안 함, 이때 `S12.Style.Apply` 비활성 + `tip.style.needChange`. 입력·단추·목록을 건드리면 자동으로 "지정"으로 바뀜. "변경 안 함"으로 되돌리면 입력값이 남아 있어도 적용되지 않음. 색만·선종류만 적용 가능 | 자동 |
| N-U12 | AC-151 | ⑤ | 선종류 목록 `S12.Style.Linetype.List`: 맨 위 BYLAYER·BYBLOCK·Continuous(정의가 Continuous뿐인 도면에서도), 그 아래 도면 정의 이름 자연 정렬. 직접 입력 불가, type-ahead 이동. 저장되는 이름은 Core 표기(`ByLayer`·`ByBlock`). "지정"만 누르고 선택 안 함 → `err.linetypeRequired` | 자동 |
| N-U13 | AC-152 | ⑤ | **선종류 실선 안내**: `S12.Style.Linetype.Note`(`dlg.style.linetypeNote`)가 창이 열려 있는 동안 항상 보임(선종류 "변경 안 함"이어도). 선종류를 바꾼 직후 상태 표시줄 `status.styleChanged.linetype`/`.both` 한 번 8초, 색만 바꾸면 `.color` 5초. 화면 모양은 계속 실선 | 자동 |
| N-U14 | AC-157 | ⑤ | 트루컬러 객체가 선택에 있으면 현재 값에 "트루컬러", `S12.Style.Color.TrueColorNote` 항상 표시(색 "지정"이면 강조), 없으면 숨김. 치수 포함 시 `S12.Style.DimNote` 표시, 없으면 숨김. `StyleSupportsDimension=false`면 `dlg.style.dimExcluded`로 바뀌고 치수만 선택 시 [적용] 비활성(`err.styleNoTarget`) | 자동 |
| N-U15 | AC-155, AC-156, AC-153 | ⑤ | 적용 오류는 창이 열린 채 `S12.Style.Error`: `NoChange` → "이미 같은 값입니다."(스택·`*` 없음), 모두 잠김 → `err.EmptyTarget.locked`, `LinetypeNotFound`(가짜 서비스 주입) → `err.LinetypeNotFound`, `DocumentReadOnly` → `error.DocumentReadOnly`. 값을 바꾸면 오류 줄이 지워짐. 잠긴 레이어 제외는 `status.skippedLocked` 이어 붙임 | 자동 |
| N-U16 | AC-159 | ⑤ | [취소]·Esc: 도면 불변·창 닫힘·포커스가 캔버스로(팔레트 팝업이 열려 있으면 Esc는 팝업만). 적용 뒤 Ctrl+Z → 이전 색·선종류, 화면 색 즉시 복귀, 속성 패널 갱신, Ctrl+Y → 재적용 | 자동 |
| N-U17 | AC-148, AC-175 | ⑤ | **S-12 초점 순서·접근성**: 열릴 때 포커스 = ACI 번호 입력(`S12.Style.Color.Aci`), Tab 순서 = 색 라디오 → ACI → BYLAYER → BYBLOCK → 팔레트 ▾ → 선종류 라디오 → 목록 → [적용] → [취소], Enter = 적용(목록·팝업 안에서는 항목 선택 후 한 번 더). **AutomationId `S12.Style.*` 전수 존재**(창·Selection·Color.Current/NoChange/Set/Aci/Swatch/ByLayer/ByBlock/PaletteToggle/Palette/Palette.Item.<번호>/TrueColorNote/Error·Linetype.Current/NoChange/Set/List/Item.<이름>/Note/Error·DimNote·Error·Apply·Cancel). 오류·"이미 같은 값입니다."는 LiveRegion assertive, 현재 값 줄은 polite. 색 견본·팔레트 칸 `Name`("ACI 38") | 자동 |
| N-U18 | AC-158 | ⑤ | 읽기 전용 도면에서 속성 패널의 색·선종류 값을 직접 고쳐도 도면 불변(AC-30). 단추·메뉴 비활성 + 사유 안내 | 자동 |
| N-U19 | AC-161, AC-163, AC-166, AC-167 | ⑤ | 구역 줌 화면 문구·상태: 시작 시 `zoom.first`가 상태 표시줄 메시지 영역(지속)과 명령 안내줄에, 둘째 모서리 대기 `zoom.second`, 너무 작음 `zoom.tooSmall`(5초) 뒤 `zoom.first` 재표시, 한계 `status.zoomLimitIn`, 커서 모양 전환(값 확인). 좌표 입력 상자는 쓰지 않음. 메뉴 `S4.Menu.View.ZoomWindow`는 도면 없음에서 비활성 | 자동 |
| N-U20 | AC-170 | ⑤ | S-6: `S6.Toolbar.ZoomWindow`(전체 보기 오른쪽), 메뉴 보기 ▸ 구역 확대, 단축키 Z. 비교 결과 화면에서 눌림 규칙 동일, 편집 도구 막대는 없음(S-6에서 숨김 유지) | 자동 |
| N-U21 | AC-173 | ⑤ | 막대 새 단추가 늘어도 AC-115 표시 조건 유지: S-1·S-6에서 열(너비) 숨김, 창 폭 1280 미만이라 속성 패널이 접혀도 막대 남음, 배치 탭에서 막대 보임 | 자동 |

#### 1.7.6 성능·수동
성능은 판정을 기준 PC에서만 한다(8.1절, Mac 값은 참고). 수동 항목은 **링크만 둔다**. 절차·기록표 원본은 `docs/spikes/human-check-sp7-sp10.md`(체크 H4-1~H4-6)이고, 사람이 할 일 목록 원본은 `docs/handoff.md` 8절이다(중복 작성 금지, 10.2절 참고).

| 시험 ID | 대상 AC | 단위 | 입력 → 기대 결과 | 자동화 |
|---|---|---|---|---|
| N-P01 | AC-174 | (참고) | 새 편집 명령(회전·원·호·색선종류)을 선택 1,000개·FX-PERF 부분 집합에서 실행 → 화면 갱신까지 p95 ≤ 100ms. `PerfTests`에 시나리오 추가, Mac 값은 참고, 판정은 기준 PC(M-5) | 수동(M-5), 자동 시나리오는 참고 값 |
| N-P02 | AC-172 | (참고) | 구역 지정 완료 → 화면 갱신(그리기 포함) p95 ≤ 100ms: FX-PERF(10만 객체)·R-tree 컬링, SP-3 방식. 계산+`SetView`+`Follow`는 0.2µs(N-V08)이나 그리기 포함은 **미측정, M-5 항목** | 수동(M-5) |

| 시험 ID | 대상 AC | 단위 | 입력 → 기대 결과 | 자동화 |
|---|---|---|---|---|
| N-M01 | AC-145, AC-141, AC-142 | - | ZWCAD 2024 구간 A, 체크 **H4-1**: 3점 호 5개가 세 십자를 모두 지나고, 3/4 원(case 3)이 경유점 쪽, `LIST` 시작각 90°·끝각 0°, AC1021도 같음. 원본 절차는 `docs/spikes/human-check-sp7-sp10.md` | 수동 대기 |
| N-M02 | AC-125, AC-129, AC-131 | - | 구간 B, 체크 **H4-2**: 회전 +30·+90·−45·AC1021·연속 +30→+60이 ZWCAD에서 같은 모양, 치수 문자·선, 속성 블록, 해치 무늬 | 수동 대기 |
| N-M03 | AC-129 | - | 구간 C, 체크 **H4-5**: 연관 해치만 회전할 때 연관을 끊는 방식(5b)이 경고 없이 열리는지(5a와 비교) | 수동 대기 |
| N-M04 | AC-153, AC-149, AC-152, AC-157 | - | 구간 D, 체크 **H4-4**: 변경 후 색·선종류(점선·일점쇄선·은선)가 ZWCAD에서 보이고 `LINETYPE` 목록에 GHOST 같은 새 정의가 없음 | 수동 대기 |
| N-M05 | AC-157 | - | 체크 **H4-6**: 치수 색 바꾸기, 6b(`*D` 전부 ByBlock)에서 치수 전체가 새 색. 결과가 나쁘면 `StyleSupportsDimension=false`로 전환(N-U14) | 수동 대기 |
| N-M06 | AC-135, AC-133 | - | 원 그리기 후 저장한 도면이 ZWCAD 2024에서 열림: 기존 M-1 "편집 반영본"에 원 1개를 추가해 확인(전용 H4 파일 없음) | 수동 대기 |
| N-M07 | AC-172, AC-174 | - | 기준 PC 성능(기존 M-5): N-P01·N-P02. 8.1절 표에 행 추가 | 수동 대기 |
| N-M08 | AC-163, AC-175, AC-148, AC-152 | - | Windows 실제 창(기존 M-4·M-9 확장): 막대 스크롤 모양, 새 아이콘 대비, 구역 사각형·커서(돋보기) 실제 모양, 실제 IME에서 R·O·A·Z, 고DPI 125~200%, S-12 팔레트 팝업, 실선 안내 문구 눈 확인 | 수동 대기 |

**회귀 추가(5절에도 반영)**: 새 기능이 닿는 기존 기능을 지키는 최소 세트. `Category=Regression`으로 매번 실행한다: N-C10(읽기 전용 거절), N-C23(선종류 없음 원본 보존), N-D10(치수 이동·복사, 기존 결함 수정), N-D12·N-D13(저장 뒤 `LineTypes` 개수 불변·없는 선종류 방어), N-D17(왕복), N-V03·N-V04(구역 줌 가드), N-V14(읽기 전용에서도 구역 줌, 문서 불변), N-U01·N-U02(막대 15단추·높이). 기존 세트에서는 `AC83_RoundTrip_AfterEachCommand`, `AC85_EachCommand_…`, `AC86_Undo50Steps_…`, `AC112/113_…`, `S4_AC115~120_…`, `AC90/91 …`을 새 명령 추가 후에도 반드시 다시 돌린다.

**기존 시험 갱신 필요(구현 단위에서 고칠 것)**: ① `S4_AC115_Bar_…ButtonsInDesignOrder`·`S4_AC119_…AutomationNamesAndIds`·`S4_AC119_Keyboard_TabEntersBarOnce…`는 10단추 기준이라 15단추로 갱신(N-U01·N-U06이 대체). ② `AC85_EachCommand_…`·`AC86_Undo50Steps_…`는 새 명령 4개를 목록에 추가(N-C09·N-C13·N-C20·N-C28). ③ S-11 도움말 28행 시험은 31행으로 갱신(N-U08). ④ 기존 치수 이동 시험(AC-90)은 `UpdateBlock()` 이동 방식 의존이면 `*D` 직접 변환 기준으로 갱신(N-D10).

#### 1.7.7 구현 단위별 시험 배치
"통과해야 한다" = 그 단위가 끝났다고 보기 전에 자동 시험이 초록이어야 하는 것(앞 단위 시험은 계속 통과 유지). `[가정]` 단위 번호는 팀장 지시(①Core 명령, ②Dwg 반영, ③뷰 줌, ④대화형 도구, ⑤막대·창)를 따른다.

| 단위 | 범위 | 이 단위에서 통과해야 하는 시험 | 선행·참고 |
|---|---|---|---|
| ① Core 명령 | `RotateCommand`·`AddCircleCommand`·`AddArcCommand`·`ChangeColorLinetypeCommand`, `ArcGeometry`, `DegenerateGeometry`·`LinetypeNotFound`, `CadColor.FromIndex`, `DrawingModel.Linetypes`·`AvailableLinetypes`, `Entity.Rotate`·`WithStyle` | N-C01~N-C30 | `Core.Tests`만. 기존 Core 253개 유지 |
| ② Dwg 반영 | `EntityWriter.Update` 회전 직접 쓰기(종류별), 치수 이동·복사 `*D` 직접 변환(기존 결함 수정), `ApplyStyle`을 `Update`에도 호출, 선종류 준비 단계 검증, 새 객체 원·호 추가 | N-D01~N-D18. **N-D10은 회전과 무관하게 먼저 통과해야 함**(기존 AC-90·91 결함) | ①의 모델 필요. 어댑터는 `Core` 시험 대역으로 `DrawingModelBuilder` 사용. 기존 Dwg 97개 유지 |
| ③ 뷰 줌 | `Viewport.ZoomToWindow`, `ZoomWindowTool`, `SyncedViewport` 연동 | N-V01~N-V17(N-V17 값 부분) | ①②와 독립(Desktop만). N-V13·N-V14는 편집 도구 호스트 상태 필요 → ④ 시작 전 임시 가짜로 먼저 통과 |
| ④ 대화형 도구 | 회전·원·호 도구(상태기계·미리보기·안내), 도구 호스트의 "새 도구 시작 전 활성 보기 도구 취소" | N-T01~N-T14, 그리고 N-V13의 "편집 단추 → 줌 취소 후 명령 시작" 실제 연결 | ①③ 필요. 기존 Desktop 182개 유지 |
| ⑤ 막대·창 | 막대 15단추·`ScrollViewer`, 메뉴·단축키, 도움말 31행, S-12 창, S-6 줌 단추, 상태 표시줄 문구 | N-U01~N-U21, N-V17 화면 모양 값, N-V15의 S-6 연결 | ①~④ 필요. 마지막에 전체 `./scripts/test.sh`(Perf·Fuzz 제외) + 회귀 세트 |
| 전체 완료 후 | - | 수동 N-M01~N-M08(Mac 밖), 성능 N-P01·N-P02(기준 PC) | 결과는 9절·10절에 기록(실행하지 않은 것을 통과로 쓰지 않음) |

#### 1.7.8 새 픽스처 (`tests/fixtures/` 규칙, 가상 도면만)
위치: 새 폴더 `tests/fixtures/newtools/`(출처·SHA-256은 `tests/fixtures/README.md` 파일 목록에 한 줄씩). 읽기만 하고 저장 시험은 테스트마다 임시 폴더로 복사한다(6절 규칙). 사내 도면·ZWCAD로 만든 실제 파일은 쓰지 않는다.

| FX ID | 내용 | 쓰는 시험 | 만드는 방법 |
|---|---|---|---|
| FX-ROT | 회전 입력: LINE·CIRCLE·ARC 2·LWPOLYLINE·POLYLINE·ELLIPSE 2·SPLINE 2(제어점형·맞춤점형)·TEXT 2·MTEXT·속성 INSERT 2·치수 5종·해치 3종, 객체 30개, 기준점 PIVOT(50,−20) | N-D01~N-D07, N-D09, N-U 다수의 모델 입력 | **재사용**: `spikes/out/human/H4-new-tools/H4-2a_rotate-before_AC1032.dwg`를 복사(SHA-256 기록). 같은 내용 AC1021 판은 FixtureGen이 생성 |
| FX-ROT-EXPECT | 위 입력의 각도별 기대 모양(+90, +30, −45, 450, +30→+60) 참고 파일 | N-D01·N-D02 대조(좌표 비교는 해석 계산이 1차, 파일은 보조) | **재사용**: `H4-2b/2c/2d/2e/2f`. 참고용이며 판정은 코드로 계산한 기대값 |
| FX-DIMMOVE | 반지름·각도(2선)·선형·정렬·지름 치수를 좌표 1000 부근에 배치(SP-7이 `*D` 오배치를 재현한 조건) + 각각의 `*D` 내부 도형 목록 JSON | N-D10 | **FixtureGen 새 생성기**(ACadSharp, 시드 고정) |
| FX-STYLE | 색·선종류 입력: 선 5개(BYBLOCK·ACI 1·ACI 255·BYLAYER·트루컬러), 트루컬러 원, 속성 블록, 선형 치수, 연관 해치, TEXT·MTEXT, 선종류 DASHED·CENTER·HIDDEN 정의 | N-D12~N-D16, N-C21~N-C27 | **재사용**: `H4-4a_style-before_AC1032.dwg`(+ 기대 `H4-4b`는 참고) |
| FX-STYLE-DIM | 치수 색 비교 입력 | N-D15, N-M05 | **재사용**: `H4-6a`·`H4-6b` |
| FX-LT | 선종류 변형: (a) 정의가 Continuous뿐인 도면 (b) 선종류 정의가 없는 새 문서 (c) 이름 대소문자만 다른 요청용 도면 (d) 없는 이름을 가진 `Entity`를 주입할 입력 | N-C22, N-C23, N-D12, N-D13 | **FixtureGen**(ACadSharp) 또는 코드 빌더(Core는 파일 없음) |
| FX-ARC | 3점 호 사례 5종(반원, 시계 방향, 3/4 원, 거의 한 바퀴, 소형 r=0.5) + 같은 세 점의 (1e6,1e6)·(1e9,1e9) 평행이동판 | N-D11, N-D17, N-C18 | Core는 코드 빌더(파일 없음). 어댑터 왕복 입력은 **재사용** `H4-1_arc-3point_AC1021/AC1032.dwg`(객체 41개) |
| FX-FAR-ROT | 좌표 1e9 부근 짧은 선·원·호·치수(길이 0.01~10) | N-D08, N-V07 | **FixtureGen**(기존 FX-FAR 생성기 확장) |
| FX-LOCK-UNSUP | 잠긴 레이어 객체 + UNSUPPORTED(3D 솔리드·프록시) 혼합 | N-C06, N-C07, N-C25, N-T05 | Core는 코드 빌더. 파일 판은 기존 FX-UNSUP(사람 ZWCAD 가상 제작)을 재사용, 없으면 "미검증" |
| FX-CMP-STYLE | 색만 바꾼 쌍·선종류만 바꾼 쌍 + 정답 JSON | N-C29, N-D16 | **FixtureGen** `PairBuilder`(기존 FX-CMP-GOLD 확장) |
| FX-PERF 재사용 | 선택 1,000개 부분 집합 시나리오 | N-P01, N-P02 | 기존 FX-PERF(커밋 안 함, 생성) |
| (파일 없음) 구역 줌 | `Viewport`·`ZoomWindowTool` 입력은 숫자(좌표·크기)와 가짜 시계·가짜 저장 서비스 | N-V01~N-V17 | 테스트 코드 |

`spikes/out/human/H4-new-tools/`의 14개 파일은 사람이 ZWCAD에서 여는 용도이고 SHA-256이 `MANIFEST.md`에 있으므로, **자동 시험은 원본 폴더를 직접 읽지 않고 `tests/fixtures/newtools/`로 복사한 사본을 읽는다**(스파이크 폴더가 바뀌어도 시험이 깨지지 않게, 복사 때 SHA-256 일치 확인) `[가정]`.

#### 1.7.9 AC → 시험 ID 추적표 (AC-121~AC-176, 56개 전부 매핑 + 기존 AC-90·91 보완, 코드의 AC 태그 기준으로 정정 2026-12-13)
| 인수 조건 | 시험 ID |
|---|---|
| AC-121 | N-T01, N-U03, N-U07, N-U08 |
| AC-122 | N-C01, N-C03, N-D08, N-T02 |
| AC-123 | N-T02 |
| AC-124 | N-T03 |
| AC-125 | N-C02, N-D01, N-D02, N-D06, N-D07, N-D08, N-M02 |
| AC-126 | N-C04, N-C05, N-T04 |
| AC-127 | N-C06, N-T05 |
| AC-128 | N-C07, N-T05 |
| AC-129 | N-C08, N-D01, N-D03, N-D04, N-D05, N-M02, N-D19, N-M03 |
| AC-130 | N-C10, N-D18, N-T07 |
| AC-131 | N-C09, N-D01, N-D02, N-D09, N-M02 |
| AC-132 | N-T06 |
| AC-133 | N-C11, N-T08, N-M06 |
| AC-134 | N-T08 |
| AC-135 | N-D11, N-M06 |
| AC-136 | N-C12, N-C19, N-T09 |
| AC-137 | N-C11, N-T10 |
| AC-138 | N-C10, N-D18, N-T11 |
| AC-139 | N-C13, N-T12 |
| AC-140 | N-C14, N-C18, N-T13 |
| AC-141 | N-C15, N-T13, N-M01 |
| AC-142 | N-C16, N-T13, N-M01 |
| AC-143 | N-C17, N-C18, N-C19, N-T14 |
| AC-144 | N-T13, N-T14 |
| AC-145 | N-C20, N-D11, N-M01 |
| AC-146 | N-C10, N-D18, N-T11 |
| AC-147 | N-C20, N-T12 |
| AC-148 | N-U08, N-U09, N-U17, N-M08 |
| AC-149 | N-C21, N-D14, N-U10, N-M04 |
| AC-150 | N-C21, N-U10 |
| AC-151 | N-C22, N-U12 |
| AC-152 | N-C23, N-U13, N-M04, N-M08 |
| AC-153 | N-C23, N-D12, N-D13, N-D16, N-U15, N-M04 |
| AC-154 | N-C24, N-D14, N-U11 |
| AC-155 | N-C25, N-U15 |
| AC-156 | N-C26, N-U15 |
| AC-157 | N-C27, N-D15, N-U14, N-M04, N-M05 |
| AC-158 | N-C10, N-D18, N-U18, N-U09, N-U15 |
| AC-159 | N-C28, N-U16 |
| AC-160 | N-C29, N-D16 |
| AC-161 | N-V13, N-U19 |
| AC-162 | N-V01, N-V07, N-V08, N-V12 |
| AC-163 | N-V17, N-M08 |
| AC-164 | N-V09, N-V10, N-V12 |
| AC-165 | N-V11 |
| AC-166 | N-V02, N-V03, N-V04, N-V09 |
| AC-167 | N-V05, N-V06, N-V07 |
| AC-168 | N-V14 |
| AC-169 | N-V13 |
| AC-170 | N-V15, N-U20 |
| AC-171 | N-V16 |
| AC-172 | N-V08, N-P02, N-M07 |
| AC-173 | N-U01, N-U02, N-U03, N-U21 |
| AC-174 | N-C30, N-P01, N-M07 |
| AC-175 | N-U04, N-U05, N-U06, N-U17, N-M08, N-U03 |
| AC-176 | N-U04 |
| AC-90·AC-91 (기존, 치수·해치·속성 블록 이동·복사 결함 수정) | N-D10, N-D19, N-D20 |

누락 확인: 위 표에서 시험 ID 칸이 빈 AC는 **없다**(AC-121~AC-176 56개 모두 1개 이상, 스크립트로 확인). 시험 ID 합계: Core 30, Dwg 18, Desktop 헤드리스 52(뷰 17·도구 14·막대·창 21), 성능 2(참고), 수동 8 = **110개**(자동 계획 100개 + 성능·수동 10개). 폐기 AC(AC-92·94·95·100)는 AC-121~160으로 대체됐고 기존 시험이 없어 "폐기" 처리할 항목이 없다.

#### 1.7.10 이 절의 `[가정]`과 요구·설계와 어긋나는 점
- `[가정]` 허용 오차 1e-9(스파이크 실측 ≤ 2.3e-13의 여유), 구역 줌 큰 좌표 위치 오차 ≤ 0.01픽셀(실측 ≤ 1e-13, 프레임 떨림 0.5픽셀 기준은 SP-10).
- `[가정]` 시험 코드는 `tests/fixtures/newtools/`의 사본을 읽는다(스파이크 폴더 직접 참조 금지).
- `[가정]` AC-150의 "색 번호는 0~256이어야 합니다"와 ui-guide `err.InvalidArgument.aci`는 같은 문구이므로 시험은 문구가 아니라 `ErrorCode`·`ErrorKey`로 1차 판정하고 문구는 1건만 확인한다.
- **어긋남 ① AC-128·AC-129**: 요구는 "SP 결과로 회전 대상에서 빠진 종류"를 가정하지만 architecture 5.4.1은 **제외 종류가 없다**(UNSUPPORTED만 제외)고 확정했다. 시험은 architecture를 따른다(N-C07). 치수·해치·속성 블록 "거부" 시험은 두지 않는다.
- **어긋남 ② AC-170**: 요구는 "두 화면의 표시 범위 차이 1픽셀 이하"인데 architecture·ui-guide는 **두 화면 크기가 다르면 작은 쪽이 구역 일부만 보이는 것이 정상**(`zoom.syncPartial`)이라고 한다. 시험은 크기가 같으면 ≤ 1픽셀(AC-67 경로), 다르면 중심·배율 동일 + `zoom.syncPartial`로 나눠 확인한다(N-V15). 요구 문구에 "두 화면 크기가 같을 때" 단서를 붙이는 것을 pm에 제안한다.
- **어긋남 ③ AC-115**: requirements AC-115는 15단추로 갱신됐지만 기존 구현·시험은 10단추다. 구현 단위 ⑤에서 갱신해야 하며 기존 시험이 일시적으로 실패하는 것은 정상이다(위 "기존 시험 갱신 필요").
- **어긋남 ④ AC-136·AC-143 상한 표기**: AC는 "1,000,000,000 도면 단위"(상한 포함 여부 불명), architecture는 `radius > 1e9` 거절이다. 시험은 1e9 = 성공, 1e9 초과 = 거절로 쓴다(N-C12·N-C17).
- **확인 요청 ⑤ 수동 체크 H4-3 없음**: `human-check-sp7-sp10.md`는 H4-1·2·4·5·6만 있고 H4-3이 없다(번호 건너뜀). 시험 계획은 존재하는 번호만 링크한다. 또 `docs/handoff.md` 8절에는 아직 H4 항목이 없어(8.1은 SP-1·SP-2) 사람이 할 일 목록 원본에 H4-1·2·4·5·6을 더해야 한다(팀장, 이 절은 링크만 둠).
- **확인 요청 ⑥ 원 ZWCAD 확인(AC-135)**: H4 파일 세트에 원 그리기 확인 파일이 없다. N-M06은 기존 M-1 편집 반영본에 원 1개를 추가하는 방식으로 대체했다(새 H4 파일이 필요하면 스파이크 코드 재실행).

### 1.8 화면 언어 선택 시험 계획 (F-40, AC-177~AC-198, 2026-12-13 추가, auto dev)
상태: **계획만(시험 코드·실행 결과 없음). 상태 `자동 진행(auto dev)`.** 입력: requirements F-40·AC-177~AC-198·Q-31, architecture 5.10(5.10.2 지점 표 8곳, 5.10.5 길이 예산, 5.10.8 시험 설계, 5.10.9 구현 단위 ①②③), ui-guide 4.0.2·9.2·11.7·12절(`Main.Language`), `docs/spikes/results-sp11-sp12.md`. 기존 AC-1~AC-176 시험·표는 건드리지 않는다.
- **시험 ID 체계**(이 절 한정): `L-U`(단위, 창 없이) / `L-H`(Avalonia.Headless 화면) / `L-M`(사람 확인). 실제 메서드 이름은 0.3절 규칙(`AC{n}_…`, 화면은 `S4_AC{n}_…`) + `[Trait("AC","AC-n")]` + `[Trait("Plan","L-U01")]`(1.7절과 같은 방식). 새 Category `I18n`을 추가한다. 위치: 전부 `tests/IdpDrawingTool.Desktop.Tests`(문구 사전·`LocalizationService`가 Desktop 소속). Core·Dwg에는 새 시험을 두지 않는다(Core는 `Strings`를 참조하지 않는 것을 L-U21이 지킨다). 전부 Mac·CI Mac/Windows에서 실행된다(수동 L-M 제외).
- **구현 단위**(architecture 5.10.9): ① 전환 인프라·컨트롤·설정, ② 영어 사전·화면 이관, ③ 시험·레이아웃 보정. 아래 "단위" 열은 그 시험이 **처음 통과해야 하는 단위**다(앞 단위 시험은 이후에도 계속 통과). ①의 영어 사전은 골격+시험용 일부 키이므로 ① 시점에는 "영어에 있는 키만 영어, 없으면 한국어"를 확인하고, 전체 영어 시험(L-U01~L-U06 등)은 ② 끝에 통과해야 한다.

#### 1.8.1 AC → 시험 항목 (AC-177~AC-198, 22개 전부 매핑)
종류: 단위 = L-U, Headless = L-H, 사람 = L-M. 상세는 1.8.2~1.8.4.
| AC | 핵심 | 시험 ID (종류) | 단위 |
|---|---|---|---|
| AC-177 | 상단 오른쪽 컨트롤, 모든 화면, 1024×680 | L-H01 (Headless), L-H22 (Headless), L-M04 (사람) | ①, ③ |
| AC-178 | 즉시 전환, 1초, 10왕복 | L-H03·L-H04·L-H05 (Headless), L-M01·L-M02·L-M05 (사람) | ①, ③ |
| AC-179 | 대화상자 전부 선택 언어 | L-H06·L-H07 (Headless) | ①, ② |
| AC-180 | 표시 중 안내 즉시 갱신 | L-H08·L-H05 (Headless), L-U20·L-U08 (단위) | ①, ② |
| AC-181 | 설정 저장·복원·잘못된 값·쓰기 실패 | L-U12 (단위), L-H19 (Headless) | ① |
| AC-182 | 첫 실행 OS 언어 규칙 | L-U11 (단위), L-H19 (Headless), L-M07 (사람) | ① |
| AC-183 | 번역 범위, 도면 데이터 불변 | L-H07·L-H16 (Headless), L-U20 (단위), L-M06 (사람) | ② |
| AC-184 | 비교 결과 용어 언어 추종, 판정 불변 | L-U15·L-U16·L-U17 (단위), L-H15 (Headless) | ② |
| AC-185 | 작업·모달 중 전환, 상태 무영향 | L-H11·L-H12·L-H13·L-H18 (Headless) | ① |
| AC-186 | 상태·창·열린 파일 유지 | L-H11·L-H04 (Headless) | ① |
| AC-187 | 키 누락 0, 대체 동작, 자리표시자 | L-U01·L-U02·L-U03·L-U04·L-U09 (단위), L-M06 (사람) | ② |
| AC-188 | 코드·XAML 키 전부 존재, 키 이름 비노출 | L-U05·L-U06·L-U10 (단위) | ② |
| AC-189 | 접근성 이름·툴팁·키보드·`Alt+L` | L-H02 (Headless), L-U19·L-U23 (단위) | ① |
| AC-190 | AutomationName 변경·AutomationId 불변 | L-H09·L-H10·L-H27 (Headless) | ①, ② |
| AC-191 | 글꼴·글리프·줄 높이 | L-H23·L-H25 (Headless), L-M03 (사람) | ①, ③ |
| AC-192 | 1024×680 영어 레이아웃, 길이 예산 | L-H22·L-H24·L-H25 (Headless), L-U18 (단위), L-M04 (사람) | ②, ③ |
| AC-193 | 소수점 `.`, 날짜 형식, 문화권 불변 | L-U14 (단위), L-H20 (Headless) | ① |
| AC-194 | CSV 구조 불변, 머리글·종류 이름 선택 언어 | L-U15 (단위), L-H21 (Headless), L-M08 (사람) | ② |
| AC-195 | ErrorCode·로그·설정 키 불변, S-3 상세 원문 | L-U22 (단위), L-H26 (Headless) | ①, ② |
| AC-196 | 오프라인, 새 파일·도면 변경 없음 | L-U21 (단위), L-H17 (Headless) | ① |
| AC-197 | 읽기 전용·저장 불가·배치·S-6·S-1에서도 전환 | L-H14 (Headless) | ① |
| AC-198 | S-8 ↔ 상단 동기화, 같은 값 무동작 | L-U13 (단위), L-H18 (Headless) | ① |
매핑되지 않은 AC: 0개. 시험 수: 단위 23 + Headless 28 = **자동 51개**, 사람 확인 8개(L-M01~L-M08). 합계 59.

#### 1.8.2 단위 시험 (L-U, 창 없음, 23개)
| ID | 시험 | 기대 | AC | 단위 |
|---|---|---|---|---|
| L-U01 | 한국어·영어 사전 키 집합 일치(양방향: 한→영 누락, 영→한 고아) | 차이 0. 신규 키 5개(`lang.control`·`lang.tip`·`dlg.settings.language`·`dlg.settings.languageNote`·`compare.csvPrefix`)와 CSV 포매터 키(`csv.header.*`·`entity.kind.*`·`diff.summary.*`)도 포함 | 187 | ② |
| L-U02 | 영어 값이 비어 있지 않음(공백만 있는 값 포함) | 0개 | 187 | ② |
| L-U03 | `{name}` 자리표시자 이름 집합·개수가 두 언어에서 같음(순서는 달라도 됨) | 키마다 일치, 불일치 목록을 실패 메시지에 출력 | 187 | ② |
| L-U04 | 영어 값 = 한국어 값(복사 의심) 항목을 **목록으로 출력**(실패 아님) | 출력만. 허용 목록(번역하지 않는 고정 표기: `English`, 기호만 있는 문구, `DWG`·`CSV` 등)은 시험 파일에 주석과 함께 둔다 | 187 | ② |
| L-U05 | 소스의 `Strings.Get/Format/Count` 문자열 리터럴 키와 XAML `{DynamicResource …}` 키(문구 계열)가 모두 사전에 존재 | 누락 0(5.10.8 (4)). 정규식 추출 | 188 | ② |
| L-U06 | 문자열 연결로 만드는 키를 enum 전체·범위로 순회: `version.{v}`, `dlg.style.aciName.{0..256 해당 범위}`, `err.InvalidArgument.aci`, 모든 `ErrorCode`의 오류 문구, 차이 종류·객체 종류 enum의 `diff.kind.*`·`entity.kind.*` | 두 사전 모두 키 존재. 새 `ErrorCode`가 추가되면 시험이 실패해 번역을 요구 | 188, 183 | ② |
| L-U07 | XAML이 문구 키를 `StaticResource`로 참조하지 않음(색 토큰·아이콘 `StaticResource`는 제외) | 위반 0(5.10.8 (7)) | 188 | ② |
| L-U08 | XAML에 `ComboBoxItem` + `Content/Header={DynamicResource …}` 조합 금지(닫힌 선택 상자가 안 바뀜, 5.10.2 지점 7) | 위반 0 | 180 | ② |
| L-U09 | 대체 동작: 영어 사전에서 키를 하나 빼면 한국어 문구가 반환되고 예외 없음. 한국어·영어 모두에 없는 키는 키 이름을 돌려주되 L-U10이 실제 키에서는 일어나지 않음을 보장 | 한국어 문구 반환, 앱 계속 동작 | 187 | ① |
| L-U10 | 사전의 모든 키에 대해 `Strings.Get`이 키 이름 자체나 빈 문자열을 돌려주지 않음(두 언어) | 0건 | 188 | ② |
| L-U11 | `LocalizationService.Resolve(AppSettings, CultureInfo)`: 저장값 없음 + `ko`/`ko-KR` → Ko, `en-US`·`ja-JP`·`de-DE`·빈 문화권(Invariant) → En, 저장값 `ko`/`en`은 OS 문화권과 무관하게 우선 | 표 전체 일치(문화권을 인자로 주입하므로 프로세스 문화권을 바꾸지 않음) | 182 | ① |
| L-U12 | `AppSettings.Language`: 저장→복원(`ko`/`en`), 필드 없음·`null`·`"fr"`·`""`·대소문자 변형(`"KO"`는 인식 못 하는 값으로 취급 `[가정]`) → 오류 없이 OS 규칙, 다른 설정 필드는 보존, `SchemaVersion` 1 유지, 고르기 전에는 저장하지 않음, 설정 폴더가 읽기 전용이면 선택은 유지되고 `error.settingsSaveFailed` 알림 | 표 전체 일치 | 181, 182 | ① |
| L-U13 | `Set(같은 언어)`는 `LanguageChanged`·설정 저장·사전 교체를 일으키지 않음(호출 카운터) | 0회 | 198 | ① |
| L-U14 | 서식 고정: 두 언어에서 `Strings.Count`(천 단위 `,`), 좌표·길이·각도·배율 서식(소수점 `.`), 날짜 `yyyy-MM-dd HH:mm`이 같은 결과. `CurrentCulture`·`CurrentUICulture`를 `de-DE`·`tr-TR`·`ar-SA`로 바꾼 상태에서도 같은 결과(문화권 불변). `Set`이 두 문화권 값을 바꾸지 않음. 입력 파싱은 `.`을 소수점으로 받음(쉼표 규칙은 기존 AC 유지) | 전부 일치 | 193 | ① |
| L-U15 | CSV: 같은 비교 결과를 한국어·영어로 내보내 비교 — 열 수·순서·UTF-8 BOM·핸들·위치 값 동일, 머리글·차이 종류·객체 종류가 각 언어 문구(기본 선택 언어가 **영어일 때**와 **한국어일 때** 각각), 레이어 이름 등 도면 데이터는 원본 그대로 | 구조 동일, 문구는 사전 값 | 184, 194 | ② |
| L-U16 | 한국어 `LocalizedDiffTextFormatter` 출력 = Core `KoreanDiffTextFormatter` 출력(모든 종류·요약 문장) | 완전 일치(두 곳 어긋남 방지) | 184, 194 | ② |
| L-U17 | 같은 도면 쌍을 한국어·영어에서 비교: 차이 핸들 집합·좌표·개수·정렬 순서 동일 | 동일 | 184 | ② |
| L-U18 | 길이 예산(글자 수): 상단 도구 모음 단추 영어 ≤ 12자(별칭 키 포함), S-6 텍스트 단추 합계 ≤ 95자, S-4 합계 ≤ 80자, 최상위 메뉴 ≤ 10자, 상태 표시줄 안내 키 ≤ 44자(알림 띠·대화상자·툴팁 키는 제외하는 **대상 키 목록**을 시험 파일에 두고 ui-guide 11.7의 분류를 따름) | 위반 0. 위반하면 실패하고 키·글자 수 목록 출력 `[가정]`(근거: 5.10.9 ③은 "목록 출력"이고 번역 규칙이므로 ② 끝 기준으로 삼아 실패 처리. 사람이 목록 출력만 원하면 `Skip`이 아니라 경고 출력으로 바꾼다) | 192 | ② |
| L-U19 | 액세스 키: 같은 메뉴·단계 안에서 `_X` 중복 0(두 언어), 최상위 메뉴 영어 액세스 키 = 한국어와 같은 알파벳(`F E V C T H`), `L`은 어느 메뉴에도 없음, 예외 목록(사전 주석)에 없는 불일치 0 | 일치 | 189 | ② |
| L-U20 | `LocalizedText`(키+인자): `ToString()`이 현재 언어, 언어 변경 후 같은 객체가 새 언어를 돌려줌, 인자(레이어·파일 이름)는 번역되지 않음, 알림·상태 안내를 만드는 VM 경로가 문자열이 아니라 `LocalizedText`를 보관 | 일치 | 180, 183 | ① |
| L-U21 | 아키텍처: Core·Dwg 어셈블리가 `Strings`·`LocalizationService`를 참조하지 않음, Core에 영어 문구 하드코딩 없음, 언어 전환 경로(`LocalizationService`)에 네트워크 API(`HttpClient`·`Socket`)·`File.Create` 계열 사용 없음(설정 저장기 경유만) | 위반 0(기존 `SecurityArchTests`에 추가) | 196 | ① |
| L-U22 | `ErrorCode.ToString()`·로그 메시지 템플릿·설정 파일 키 이름이 두 언어에서 같음, 시작 로그에 언어 코드(`ko`/`en`) 한 필드만 있고 전환 중 도면 내용·문구가 로그에 없음 | 일치 | 195 | ① |
| L-U23 | 언어 컨트롤 칸 글자 `한국어`/`English`는 문구 사전 키가 아닌 상수이고 두 언어에서 같음, 신규 UI 키 5개 존재, 컨트롤의 `AutomationId` 상수 `Main.Language(.Ko/.En)`·`S8.Language(.Ko/.En/.Note)` | 일치 | 189 | ① |

#### 1.8.3 Headless 시험 (L-H, 28개)
공통: `Harness`에 언어 지정을 더한다(1.8.5). 전환은 컨트롤 조작(칸 클릭·키보드)과 `LocalizationService.Set` 두 경로를 모두 쓰되 AC 확인은 컨트롤 경로로 한다. 글자 비교는 literal이 아니라 `Strings.Get(키)`를 해당 언어로 읽어 비교한다(번역 문구 수정에 시험이 깨지지 않게). 예외로 AC-177·AC-189의 고정 표기 `한국어`/`English`는 literal.
| ID | 시험 | 기대 | AC | 단위 |
|---|---|---|---|---|
| L-H01 | S-1·S-4(도면 열림)·비교 설정·S-6에서 `Main.Language` 컨트롤의 위치(메뉴 줄 오른쪽 끝)·`Bounds`가 창 안·다른 컨트롤과 겹침 없음, 대화상자가 열린 상태에서도 주 창에 보임. 최소 창 1024×680 | 모든 화면에서 같은 위치·폭 132×24, 잘림·겹침 0 | 177 | ① |
| L-H02 | 컨트롤 접근성·키보드: `AutomationId` `Main.Language`·`.Ko`·`.En`, 접근성 이름 `lang.control`(두 언어), 툴팁 `lang.tip`, 선택 칸 `IsChecked`·선택 표시(`●`), Tab으로 진입, ←→·Space·Enter로 변경, `Alt+L`은 **포커스만** 이동(선택 불변), 캔버스에 포커스가 있어도 `Alt+L` 동작, 기존 메뉴 액세스 키(`Alt+F` 등) 동작 불변, 전환 후 포커스 유지 | 일치 | 189 | ① |
| L-H03 | 전환 범위: 한→영 후 메뉴 `Header`, 도구 모음, 편집 도구 막대 툴팁, 상태 표시줄, 안내줄, 알림 띠, 창 제목, 도움말 단축키 표(S-11), 정보 화면이 모두 영어(`Strings` 영어 값과 같음), 한국어 잔존 0(도면 데이터·파일 이름·고정 표기 제외). 전환 완료까지 시간(`Dispatcher` 처리 후 프레임) 기록, Mac 기준 p95 ≤ 1,000ms 판정 `[가정]`(실측 20~106ms라 여유 큼, Windows 값은 L-M01) | 일치, 시간 기록 | 178, 190 | ③ |
| L-H04 | 한↔영 10회 왕복: 오류·예외 없음, 마지막 화면이 첫 전환과 같은 문구, 창·`MainViewModel` 인스턴스 동일, 같은 줄 `Bounds.Height` 일정. 메모리는 Mac에서 판정하지 않고 증가 추세만 기록(`GC` 후 `GetTotalMemory`, 잡음 ±2~4MB라 1MB 판정 불가 — L-M02로 이관) | 오류 0, 결과 동일 | 178, 186 | ③ |
| L-H05 | 열린 상태 갱신(SP-11): 메뉴를 연 채·툴팁을 띄운 채·컨텍스트 메뉴를 연 채 전환 → 항목 `Header`·툴팁 본문이 새 언어. 닫힌 컨텍스트 메뉴는 열 때 새 언어 | 갱신됨(Headless에서 컨트롤을 직접 프로그램으로 열어 확인) | 178, 180 | ① |
| L-H06 | S-8을 연 채 전환: 본문 문구·**제목**(지점 표 4)·콤보 라벨(지점 표 3)이 새 언어, `[취소]`를 눌러도 언어는 되돌아가지 않음, 즉시 저장됨 | 일치 | 179, 198 | ① |
| L-H07 | **영어 상태에서 새로 여는 모든 대화상자** 문구 확인(지점 표 6 `MessageDialogModel` 포함): 열기 진행, 오류 S-3, 저장 버전 선택 S-7, 설정 S-8, 도움말·정보 S-11, 확인·경고(`confirm.*`·닫기·덮어쓰기), 이동·복사·회전·원·호 값 입력, 색·선종류 S-12, 글꼴 대체 현황, 비교 설정·내보내기. 제목·본문·단추·레이블·오류·안내가 영어 값, 한국어 잔존 0 | 일치. 같은 시험을 한국어로도 실행(영어 문구가 한국어 상태에 새지 않음) | 179, 183 | ② |
| L-H08 | 이미 표시 중인 알림 띠·상태 안내·오류 안내(`LocalizedText`)가 전환 즉시 새 언어로 다시 표시됨. **일회성 허용 목록**(handoff 8절에 적힐 "다음 표시부터 새 언어" 항목)만 예외이고, 예외도 "안내가 사라지거나 다음 안내가 뜨면 새 언어"를 확인. 한 화면에 두 언어가 사용자 조작 없이 영구히 섞이는 상태 0 | 일치 | 180 | ① |
| L-H09 | `AutomationId` 집합: 한국어 상태와 영어 상태에서 같음(창 전체 시각 트리 순회). **기준 98개**(SP-11 실측)는 하한이다 — 시험은 "한국어 집합 = 영어 집합"과 "98개 목록(스냅샷 파일)이 모두 포함됨"을 둘 다 확인하고, 구현에서 ID가 늘면 스냅샷은 늘어나는 방향만 허용 `[가정]` | 집합 동일, 98개 포함, `Main.Language*`·`S8.Language*` 포함 | 190 | ① |
| L-H10 | `AutomationProperties.Name`·툴팁은 언어에 따라 달라짐(`Strings` 키 기반 컨트롤에서 한↔영 값이 다름, 언어 컨트롤 칸 `한국어`·`English`와 도면 데이터 이름은 제외), 편집 도구 막대 15단추 `S4.EditBar.<이름>`의 이름·툴팁 `이름 (단축키)` 영어 | 일치 | 190 | ② |
| L-H11 | 상태 불변: 도면 연 상태(선택 3개, 레이어 패널 꺼짐·정렬·선택, 속성 패널 대상, 배율·중심, `*` 없음/있음 두 경우, Undo 5단계·Redo 1단계)에서 한→영→한 후 전부 동일. 창 위치·크기 동일, 열린 파일을 다시 읽지 않음(어댑터 읽기 호출 카운트 불변), 비교 결과의 선택된 차이·스크롤 위치(S-6) 유지, **진행 중 편집 명령의 단계 유지**(이동 명령 두 번째 점 대기 중 전환 → 같은 단계, 안내줄만 새 언어, 이어서 완료 가능) | 전부 동일 | 185, 186 | ① |
| L-H12 | 비모달 작업 중 전환: 저장 중(저장기에 지연 가짜 삽입), 열기·비교 진행 중, 편집 명령 점 지정 대기 중에도 컨트롤 활성이고 전환 가능, 작업의 진행·결과·저장된 도면·선택·Undo 기록이 전환 없는 경우와 같음, 결과 메시지가 **끝난 뒤 현재 언어**로 표시(작업 시작 때 문구를 쥐지 않음) | 일치 | 185 | ① |
| L-H13 | 모달(오류·확인·값 입력 대화상자) 중에는 주 창 컨트롤 입력이 막히고(활성 아님) 닫은 뒤 다시 활성, 닫은 직후의 후속 안내는 선택 언어. 모달 중 전환이 불가능해도 도면·상태 변화 없음 | 일치 | 185 | ① |
| L-H14 | 읽기 전용 도면(FX-HANDSEED-BAD 시뮬레이션), 저장 불가(세션 오염 시뮬레이션), 배치 탭, S-6, S-1에서 전환 가능하고, 읽기 전용 사유·저장 불가 사유 안내·`🔒` 배지 툴팁·알림 띠가 새 언어. 읽기 전용 상태 자체는 불변 | 일치 | 197 | ① |
| L-H15 | S-6: 차이 종류(추가·삭제·변경·동일)·객체 종류·변경 요약·건수 요약·범례·레이어 차이 목록·필터 콤보(닫힌 선택 상자 포함, 선택 유지)·글꼴 라벨이 전환 후 새 언어, 차이 1,000건 목록에서 보이는 행·스크롤로 새로 만든 행 모두 새 언어, 선택된 행·스크롤 위치 유지, 차이 개수·정렬 순서 불변(AC-184) | 일치 | 184, 186 | ② |
| L-H16 | 도면 안 데이터 불변: 한글 레이어 이름·문자 내용·블록 이름·선종류 이름·글꼴 이름·텍스트 스타일 이름이 한↔영 전환 전후 화면 값과 저장 파일에서 동일(한글 도면·영어 도면 두 가지), 파일 이름·경로 표시 불변 | 동일 | 183 | ② |
| L-H17 | 전환이 도면 파일(원본·저장본·`.bak`)을 바꾸지 않음(SHA-256 전후 동일), 설정 파일 외 새 파일을 만들지 않음(임시 폴더 파일 목록 스냅샷), 네트워크 연결을 만들지 않음(제품 코드는 사용 안 함, L-U21과 함께) | 동일 | 196 | ① |
| L-H18 | 상단 컨트롤 ↔ S-8 항목(`S8.Language`·`.Ko`·`.En`) 양방향 동기화: 한쪽을 바꾸면 다른 쪽 `IsChecked`가 즉시 같음, 같은 값 재선택은 무변화·저장 오류 없음, **S-8 모달이 열린 동안 바꾼 언어가 즉시 설정 파일에 저장**(파일을 읽어 확인, `[취소]` 후에도 유지), `dlg.settings.languageNote` 한 줄 표시 | 일치 | 185, 198 | ① |
| L-H19 | 저장·복원·첫 실행: (가) `en` 선택 → 같은 설정 폴더로 새 `Harness`(앱 재시작 시뮬레이션) → English로 시작, (나) 설정 없음 + UI 문화권 `ko-KR`/`en-US` 주입 → 각각 Ko/En로 시작하고 **고르기 전에는 설정 파일에 언어가 쓰이지 않음**, (다) 사용자가 고른 뒤 OS 문화권을 바꿔 재시작해도 선택 유지, (라) 설정 폴더 쓰기 불가 → 선택은 그 실행에서 유지·`error.settingsSaveFailed` 알림 띠 | 일치 | 181, 182 | ① |
| L-H20 | 화면 서식: 상태 표시줄 좌표 `X, Y`·속성 패널 길이/각도/배율·측정 결과·허용 오차 입력이 두 언어에서 소수점 `.`, 입력 `.` 소수점을 받음, 날짜(최근 파일·정보 화면의 시각 표시가 있으면) `yyyy-MM-dd HH:mm`. 프로세스 문화권을 `de-DE`로 둔 채로도 같음 | 일치 | 193 | ① |
| L-H21 | S-6 CSV 내보내기 화면 경로: 영어 선택 상태에서 내보낸 파일(UTF-8 BOM 바이트 확인, 열 구조 동일, 머리글·종류 열이 영어, 레이어 이름 한글 유지, 인코딩 깨짐 없음)과 한국어 상태에서 내보낸 파일의 비교. 기본 언어가 영어인 첫 실행(OS 영어)과 한국어인 첫 실행 각각에서 내보낸 머리글 확인 | 구조 동일, 머리글 언어 일치 | 194, 184 | ② |
| L-H22 | 레이아웃(스파이크 SP-12 `Audit` 방식 이식): 두 언어 × S-1, S-4(두 상태), S-5, S-6, S-8(4범주), S-3, S-11(3탭), S-7, S-12, S-10, S-9 × 1024×680에서 (가) 텍스트 자연 폭 > 할당 폭, (나) 조상 클립, (다) 컨트롤 겹침, (라) 가로·세로 스크롤, (마) 창 밖 → **영어에서 새로 생긴 위반 0**(한국어 기준선 위반은 기준선 파일에 고정: 편집 도구 막대 세로 스크롤 571>514~549, S-11 한국어 4건 등 5.10.9 표 마지막 줄·SP-12 결과). 도구 모음 자연 폭 합계 ≤ 가용 폭(S-6 단추 합 ≤ 95자·S-4 ≤ 80자 대응 폭), **상태 표시줄 안내 칸 `TextTrimming`+툴팁 존재**, ui-guide 9.2 13번 고정 폭(S-6 열 `36,56,80,*`, S-11 `90,*,160,90`, S-8 콤보 `Width`, S-1 드롭 안내)이 `MinWidth`/`Auto`로 바뀜, 텍스트 컨트롤 `Width` 금지 정적 검사(예외 `Main.Language`·아이콘 32×32 단추) | 새 위반 0, 위반은 항목 목록 출력 | 177, 192 | ③ |
| L-H23 | 줄 높이 일정(`FontUi`): 같은 `TextBlock`(메뉴 줄, 상태 표시줄, 속성 패널 행)의 `Bounds.Height`가 한↔영 전환 전후 같음(3px 점프 0). 영어 문구만·한글 포함 문구 모두 | 동일(Mac 대체 글꼴에서도 `FontUi` 목록 지정 시 일정) | 191 | ① |
| L-H24 | 스크린샷 생성(통과/실패 아님): 두 언어 × 화면 12종 × 1024×680을 `artifacts/i18n-screenshots/`에 PNG로 저장(가상 도면만, 기존 `ScreenshotTests`와 같은 방식) → 사람 확인 L-M04·L-M06이 눈으로 훑음 | 생성 성공(파일 24+개) | 191, 192 | ③ |
| L-H25 | 글꼴·막대: `FontUi` 토큰이 존재하고 목록 순서가 `Segoe UI`·`Malgun Gothic`·`Apple SD Gothic Neo`·`Noto Sans KR`(ui-guide 10.1b)이며 전역 스타일로 적용됨, 사전에 쓰인 비ASCII 기호 24종 중 아이콘화 대상(`→ ↔ ①~⑥ ⓘ ◆ ○ ◌ ⚠ ⛔ ✓ ❄ 🔒`, 10.1b 처리 규칙)이 기호 문자 대신 아이콘 자원으로 바뀜(남은 문자는 `° × … −` 등 지원 확인된 것뿐), 영어에서 편집 도구 막대 15단추 모두 보이거나 접근 가능(AC-115·173, 세로 스크롤은 기준선) | 일치 | 191, 192 | ③ |
| L-H26 | 오류 화면 S-3: 사용자 문구는 선택 언어, 기술 상세·`ErrorCode`·파일 경로는 원문 그대로(두 언어에서 같음). 시작 로그 한 필드(`ko`/`en`), 전환 후 로그에 도면 내용·영어 문구 없음 | 일치 | 195 | ② |
| L-H27 | 도구 모음 단추 별칭(11.7 B-2: `Setup…`·`Recompare`·`Previous`·`Next`·`Export CSV…`·`Close`): 영어에서 단추 글자는 별칭이고 **툴팁·접근성 이름은 정식 용어**(`Previous Difference (Shift+F8)` 등), 메뉴·오류는 정식 용어, AutomationId 불변 | 일치 | 190, 192 | ② |
| L-H28 | **한국어 회귀**: 언어를 한국어로 고정한 상태에서 기존 Desktop 시험 전체(1.8.5 방침)가 통과. 새 시험이 아니라 "기존 시험을 새 `Harness`로 그대로 실행" — 실행 결과 표에 별도 행으로 기록 | 기존 852개(Core 253·Dwg 97·Desktop 182 + 새 편집 시험 포함 전체) 전부 통과 | 177~198 전반(회귀) | ①②③ 매 단위 |

#### 1.8.4 사람 확인 (L-M, 8개) — 원본은 `docs/handoff.md` 8절
> **원본은 `docs/handoff.md` 8절**(CLAUDE.md 토큰 절약 규칙 7). 8절은 devops가 갱신하므로 이 작업에서 handoff.md는 수정하지 않았다. 여기에는 요약과 시험 연결만 둔다. 절차서는 architecture 5.10.9 ③이 만들 `docs/spikes/human-check-*` 형식 문서(Windows 5항목, 결과 기록은 사람).
| ID | 요약 | AC | 위치 |
|---|---|---|---|
| L-M01 | Windows에서 언어 전환 p95 ≤ 1초(S-4 선 2만 개, S-6 차이 1,000건) — Mac 실측 20~106ms는 참고 | 178 | Windows PC(기준 PC 있으면 더 좋음) |
| L-M02 | 10왕복 메모리 증가 ≤ 1MB(dotMemory 등 — Mac `GC` 잡음 ±2~4MB로 판정 불가) | 178 | Windows PC |
| L-M03 | 실제 글꼴(Segoe UI·맑은 고딕)에서 사전의 비ASCII 기호 24종 두부 글자·□·? 0, 한↔영 줄 높이 점프 없음 | 191 | Windows PC |
| L-M04 | 배율 100·150·200%와 최소 창 1024×680에서 두 언어의 모든 화면 잘림·겹침·스크롤 확인(L-H24 스크린샷과 대조) | 177, 192 | Windows PC |
| L-M05 | 열린 메뉴·툴팁 팝업의 전환 깜빡임·체감, 전환 직후 화면 읽기 프로그램(내레이터)의 이름 재낭독 정도 | 178, 180, 190 | Windows PC |
| L-M06 | 영어 번역 품질 훑기(용어표 11.7 일치·어색한 문구)와 영어 사용자 시나리오 1회(열기→편집→비교→CSV) | 183, 187 | 사람(영어 가능자) |
| L-M07 | OS 표시 언어가 한국어/영어인 Windows에서 첫 실행 언어 확인(설정 파일 삭제 후) | 182 | Windows PC 2대 또는 표시 언어 변경 |
| L-M08 | 영어로 내보낸 CSV를 엑셀에서 열어 한글 레이어 이름·머리글이 깨지지 않음(UTF-8 BOM) | 194 | Windows PC(엑셀) |
- 1.8.3·1.8.2의 자동 시험으로 못 닫는 사유: Windows 실제 글꼴·배율·팝업·메모리 분해능·엑셀·OS 언어 설정은 Mac Headless 밖이다. **실행하지 않은 것을 통과로 쓰지 않는다**(9절에는 "미검증"으로 기록).

#### 1.8.5 한국어 문구 단정 AC 영향 목록과 처리 방침
- **영향 범위**: requirements 6절에서 따옴표 안에 한글 문구가 들어 있는 AC가 **48개**이다(AC-6, 32, 37, 41, 43, 45, 49, 50, 55, 56, 60, 61, 68, 69, 72, 73, 75, 77, 81, 95·96·102(폐기), 105, 107, 110, 111, 113, 115, 119, 121, 124, 126, 128, 136, 137, 143, 144, 148, 150, 152, 156, 157, 160, 161, 166, 167, 175, 177 — 요구 문서에서 자동 추출, 폐기 AC 3개 포함). requirements 11절·변경 이력이 이미 "따옴표 안 문구는 원본(기본 한국어) 기준"이라고 정했다. 지금 시험은 이 문구를 `Strings.Get(키)`(약 189곳) 또는 한글 literal(Desktop.Tests 17개 파일, 한글 literal 줄 약 172)로 단정하므로 **현재 언어에 의존하게 된다**.
- **대표 항목**(사용자가 지목한 것과 대표): AC-18(상태 표시줄 좌표 숫자 서식 — 문구 단정 아님, 소수점은 AC-193이 규정해 영향 낮음), AC-115·AC-175(막대 단추 툴팁 "이름 (단축키)" → 한국어 이름은 한국어 상태 기준, 영어는 L-H10), AC-156("이미 같은 값입니다"), AC-161("확대할 구역의 첫 모서리를 지정하세요"), AC-166("구역이 너무 작습니다. 다시 지정하세요"), AC-167("더 이상 확대할 수 없습니다"), AC-107~AC-113(읽기 전용·저장 형식 안내), AC-121~AC-160(새 편집 명령 안내·오류), AC-177(`한국어`/`English` 고정 표기 — 언어와 무관). 나머지는 위 목록 전체가 같은 처리다.
- **처리 방침**: ① **한국어가 기준 언어**다. 기존 AC-1~AC-176 시험은 **한국어 상태로 고정**해 실행한다(기대 문구는 지금처럼 한국어). ② `Harness`(Desktop.Tests `Support.cs`)에 `AppLanguage language = AppLanguage.Ko`(기본값 한국어) 인자를 더하고, 생성 시 `LocalizationService`를 통해 그 언어로 시작(설정 폴더는 시험별 `TempDirectory`, OS 문화권 인자는 `ko-KR` 주입, 영어 사전은 로드하지 않음)하며 `Dispose`에서 한국어로 되돌려 정적 상태가 다음 시험에 새지 않게 한다. 이렇게 하면 기존 시험 코드는 그대로 두고 OS가 영어인 CI 러너에서도 통과한다(AC-182 첫 실행 규칙이 시험 환경을 영어로 만들지 않음). ③ 새 I18n 시험은 `Harness(language: AppLanguage.En)` 또는 시험 안에서 `Set`으로 영어를 쓰고, **영어 기대값은 literal이 아니라 영어 사전의 키 값**으로 읽는다(번역 다듬기에 시험이 깨지지 않게). ④ AC별 영어 문구 단정 시험은 새로 만들지 않는다 — 문구 일치는 L-U01~L-U10(키·자리표시자·대체)과 L-H07·L-H10(영어 상태 화면)로 덮고 번역 품질은 L-M06. ⑤ **정적 상태 격리** `[가정]`: `Strings`·`LocalizationService`는 프로세스 전역 상태이므로 언어를 바꾸는 시험(`L-H*`, `L-U09`·`L-U12`·`L-U13`·`L-U20`)은 xUnit `[Collection("Language")]`(병렬 금지)에 두고 끝에서 한국어로 복원한다. Avalonia.Headless.XUnit은 시험을 UI 스레드에서 직렬로 돌리므로 영향이 작다고 보지만, 순서 의존이 보이면 `StringTable` 재설정 API를 요청한다(4-1절 요청). ⑥ 기존 시험이 영어 상태에서 실패해도 **정상**이다(한국어 기준 시험이므로). 단 새 언어 시험이 한국어 상태를 요구하는 기존 시험을 깨뜨리면 격리 결함이다.
- Core·Dwg 시험은 `KoreanDiffTextFormatter`(Core, 한국어 고정)·`Strings`와 무관해 영향이 없다(L-U21이 경계를 지킨다).

#### 1.8.6 시험 데이터와 스파이크 코드 재사용
- **데이터**: 새 픽스처 파일은 만들지 않는다. 기존 `DrawingModelBuilder`·`PairBuilder`(코드 빌더), FX-BASIC·FX-KOREAN 사본, `compare/` 쌍, FX-HANDSEED-BAD 시뮬레이션을 쓴다. **한글 레이어·문자가 있는 도면 1개와 영문만 있는 도면 1개**를 빌더로 만들어 L-H16·L-U15 등에 쓴다. 차이 1,000건 쌍은 `PairBuilder`로 생성(5만 건은 Perf 범주 `L-P`가 필요하면 후속). 가상 데이터만, 설정·로그 폴더는 시험별 `TempDirectory`.
- **언어 지정**: `Harness(language, uiCulture, settingsDir)`; OS 규칙 시험은 `LocalizationService.Resolve(settings, new CultureInfo("en-US"))`처럼 **문화권을 인자로 주입**한다(프로세스 문화권은 L-U14에서만 바꾸고 `finally`로 복원).
- **스파이크 재사용 `[가정]`**: `spikes/SP-11-i18n-switch/`는 폐기 대상 스파이크이므로 **프로젝트 참조 금지**(1.7.10과 같은 규칙: 사본). 로직만 정리해 `tests/IdpDrawingTool.Desktop.Tests/I18n/`에 이식한다 — `Audit.cs`(자연 폭·클립·겹침·스크롤 판정 → L-H22), `Pseudo.cs`(의사 영어: 영어 사전이 비어 있는 ① 단계에서 전환 시험을 먼저 돌리는 용도로만, ② 이후 삭제), `Sp11a~h.cs`의 `AutomationId` 집합 수집·전환 시간 측정·열린 메뉴/툴팁 확인 루틴(→ L-H03·L-H05·L-H09). `RealEn.cs`의 임시 번역 119키는 **재사용하지 않는다**(정식 `Strings.en.axaml`을 쓴다). 스파이크의 `StringTable` 리플렉션 캐시 비우기는 제품 `LocalizationService`가 대체하므로 쓰지 않는다. 기준선 위반 목록(한국어에서도 있는 잘림)은 SP-12 결과 `spikes/reports/sp12-layout.md`에서 시험의 기준선 파일로 옮긴다.
- **회귀 세트 추가**(5절): L-U01·L-U03·L-U05·L-U08·L-U11·L-U14·L-H04·L-H09·L-H11·L-H28 — 번역 누락·`ComboBoxItem` 퇴행·상태 유실·AutomationId 변동은 언어가 늘수록 되돌리기 어렵다.

#### 1.8.7 구현 단위별 시험 배분
| 단위 | 통과해야 하는 시험 | 개수 | 비고 |
|---|---|---|---|
| ① 전환 인프라·컨트롤·설정 | L-U09·L-U11~L-U14·L-U20~L-U23, L-H01·L-H02·L-H05·L-H06·L-H08·L-H09·L-H11~L-H14·L-H17~L-H20·L-H23, L-H28 | 단위 9 + Headless 15 + 회귀 1 = 25 | 영어 사전은 골격이므로 문구 비교는 "영어에 있는 키만 영어, 없으면 한국어"(L-U09) + 의사 영어로 확인. 기존 한국어 시험 전부 통과(L-H28) |
| ② 영어 사전·화면 이관 | L-U01~L-U08·L-U10·L-U15~L-U19, L-H07·L-H10·L-H15·L-H16·L-H21·L-H26·L-H27, L-H28 | 단위 14 + Headless 7 + 회귀 1 = 22 | **영어 키 누락 0·자리표시자 일치·문구 키 노출 0·`ComboBoxItem` 금지·영어 새 모달**이 끝난 기준(5.10.9 ②) |
| ③ 시험·레이아웃 보정 | L-H03·L-H04(10왕복 최종), L-H22·L-H24·L-H25, L-H28, 사람 L-M01~L-M05(절차서·handoff 8절 정리까지) | Headless 5 + 사람 5 | 길이 예산 시험(L-U18)은 ②에서 통과, ③은 폭 기준 L-H22에서 재확인. L-M06~L-M08은 ③ 이후 사람이 수행 |
| 전체 완료 후 | L-M01~L-M08 | 사람 8 | 결과는 9절·10절에 "미검증"으로 시작해 사람이 갱신 |
- 합계 확인: 단위 23(① 9 + ② 14), Headless 28(① 15 + ② 7 + ③ 5 + L-H28 1; L-H28은 ①②③에 반복 실행되는 같은 시험이라 한 번만 센다), 사람 8.

#### 1.8.8 테스트 ID 요청 (frontend-dev)
ui-guide 12절 기존 ID에 더해 아래가 필요하다(없으면 시각 트리·`Name`으로 대체하지 않고 ID를 요청한다). 최종 값은 ui-guide 12절이 우선.
| 요소 | 요청 ID | 용도 |
|---|---|---|
| 언어 컨트롤·칸 | `Main.Language`, `Main.Language.Ko`, `Main.Language.En` (ui-guide 12절 확정) | L-H01·L-H02·L-H18 |
| S-8 언어 항목 | `S8.Language`, `.Ko`, `.En`, `S8.Language.Note` (확정) | L-H06·L-H18 |
| 상태 표시줄 안내 칸 | 안내 칸 `TextBlock`의 AutomationId(기존 값 있으면 그대로, 없으면 `Status.Message` `[가정]`) | L-H08·L-H22 |
| 알림 띠 본문 | 기존 `S4.Notice.*` 값 확인 | L-H08·L-H14 |
| 시험 이음새 | `LocalizationService` 생성자에 **설정 저장기·UI 문화권 주입**, 시험용 `Strings` 상태 초기화(`StringTable.ResetForTests` 같은 `internal`, `InternalsVisibleTo`), 어댑터 읽기 호출 카운터(가짜 `IDrawingReader`가 있으면 그것으로) | L-U11~L-U13·L-H11·L-H19 (제품 동작은 변하지 않음) |

### 1.9 끌어서 이동 시험 추적 (F-41, AC-243~AC-256, 14개 AC, auto dev)
- 자동 시험 파일: `tests/IdpDrawingTool.Desktop.Tests/DragMoveTests.cs` (Headless, 시험 메서드 22개). 시험 이름·주석에 AC 번호가 있으며 AC-243~256 14개 전부 태그가 있다.
- 리뷰 r3 권장 1~3(두 번 클릭 문자 수정 단정, 1000개 초과 상자와 100ms 단정, AC-251 비교 화면·저장 중 문구·AC-252 전부 잠김)은 반영했다(`docs/reviews/feature-add-text-r3.md`).
- 자동 시험이 덮지 못한 것(사람 확인, `docs/handoff.md` 8.6절 61~65번): 끌기 미리보기 화면과 커서 모양, Windows 마우스·고배율 화면, 성능(AC-255 10,000개 1초·미리보기 100ms, 미측정), 대형 도면 끌기 지연, Q-33 방식 결정.
- 자동 시험 합계는 `docs/status.md`와 README에 있다(1109개, Desktop 500).

### 1.10 손 도구 시험 추적 (F-42, AC-257~AC-282, 26개 AC, auto dev, 2026-12-14)
시험 파일 `tests/IdpDrawingTool.Desktop.Tests/HandToolTests.cs`(Headless 18개 시험 메서드, 마우스는 창 좌표로 시뮬레이션). 자동 태그(`[Trait("AC", ...)]`)가 붙은 AC는 21개다. 태그 없는 5개는 아래에서 "미시험" 또는 "사람 확인"으로 적었다. 사람 확인의 원본은 `docs/handoff.md` 8.7절.

| AC | 내용 요약 | 근거 시험(메서드 이름 앞부분) | 상태 |
|---|---|---|---|
| 257 | 진입점 단추·보기 메뉴·H가 같은 상태 | S4_AC257_BarButtonMenuAndHKey_ToggleSameState | 자동 |
| 258 | 막대 단추 수 15→16 | S4_AC257 (같은 시험에 태그) | 자동 |
| 259 | 읽기 전용·저장 중 활성, 시작 화면 비활성 | S4_AC259_EnabledWhenReadOnly… | 자동 |
| 260 | 켜짐 표시(눌림·체크·안내) | S4_AC260_On_PressedMark… | 자동 |
| 261 | 끌기로 화면 이동(커서 따라옴, 빈 영역 시작) | S4_AC261_Drag_PansFollowingCursor… | 자동 |
| 262 | 커서 모양(열린 손·쥔 손, 끌 때 SizeAll) | 태그 없음 | 사람 확인(커서 모양, handoff 8.7) |
| 263 | 끄는 방법(Esc·선택·H·다른 명령), 명령 불가 시 유지 | S4_AC263_EscSelectButtonCommandAndDelete…, S4_AC263_CommandsThatCannotStart…, S6_AC263_ClosingCompare… | 자동 |
| 264 | 클릭·두 번 클릭은 선택·문자 수정 창을 열지 않음 | S4_AC264_ClickAndDoubleClick… | 자동 |
| 265 | Shift 클릭·창 선택 차단(켜짐 동안) | S4_AC265_ShiftClickAndWindowSelect… | 자동 |
| 266 | 끌기 중 Esc·캡처 상실 처리 | S4_AC266_EscDuringDrag…, S4_AC266_CaptureLostDuringDrag… | 자동(캡처 상실 경로는 Headless 재현 한계로 일부만) |
| 267 | 휠 확대·휠 버튼 끌기·두 번 클릭 전체 보기 유지 | S4_AC267_WheelZoom… | 자동 |
| 268 | 배율 한계(영역 밖 무한 이동 방지) | 태그 없음 | 미시험 |
| 269 | 이동 중 선택·도면 불변 | S4_AC261_Drag… (같은 시험에 태그) | 자동 |
| 270 | 이동·켜고 끄기가 실행 취소 단계·변경 표시를 바꾸지 않음 | S4_AC270_PanAndToggle… | 자동 |
| 271 | 비교 화면에서 한쪽 끌기로 두 도면 함께 이동, 점 선택 없음 | S6_AC271_HandInCompare… | 자동 |
| 272·273 | 비교 화면 이동 세부(Esc·닫기 시 끔 포함) | S6_AC271_HandInCompare… (같은 시험에 태그) | 자동 |
| 274 | 언어 전환 중에도 켜짐 상태 유지, 문구만 바뀜 | S4_AC274_LanguageSwitch… | 자동 |
| 275 | Tab 포커스 뒤 Enter로도 켜짐 | S4_AC257 (같은 시험에 태그, 90행 주석) | 자동 |
| 276 | 명령 진행 중 H는 명령을 취소하고 켬 | S4_AC276_HandCancelsRunningCommand… | 자동 |
| 277 | 성능(5만 객체 끌기 지연 100ms) | 태그 없음 | 미측정(handoff 8.7) |
| 278 | 끈 뒤 선택 모드 복귀, 창 선택처럼 보여도 선택 안 바뀜 | S4_AC261_Drag…, S4_AC263_EscSelect… (태그) | 자동 |
| 279 | 이동한 화면 위치가 선택·명령 진행 중에도 유지 | 태그 없음(AC-282 시험이 끈 뒤 동작을 확인하나 위치 유지는 직접 단정하지 않음) | 미시험(확인 필요) |
| 280 | 다른 창 갔다 돌아오거나 대화상자 열었다 닫은 뒤 켜짐 유지 | 태그 없음 | 미시험 |
| 281 | 휠 줌 등 보기 조작 후에도 손 도구 상태 일관 | S4_AC267_WheelZoom… (태그) | 자동 |
| 282 | 끈 뒤 끌기 이동·창 선택이 기존과 같음 | S4_AC282_AfterToggle_DragMoveAndWindowSelection… | 자동 |

- 미시험 3개(268·279·280)와 사람 확인 2개(262·277)는 `docs/handoff.md` 8.7절과 CHANGELOG `[0.5.0]` 한계에 적었다. 자동 시험을 추가할지는 사람 판단(팀장 경유).
- 스크린샷으로 확인한 화면은 없다. 편집 막대 16단추의 최소 창(1024×680) 스크롤은 Windows에서 확인하지 않았다.

### 1.11 심볼 시험 추적 (F-43 단위 ①, AC-283~AC-308, auto dev, 2026-12-14)
| 범위 | 시험 파일 | 비고 |
|---|---|---|
| 내장 10종·입력 규칙·명령·핸들 재지정 (Core) | `tests/IdpDrawingTool.Core.Tests/SymbolTests.cs` | AddSymbolCommand·EditInsertCommand, 이름 충돌 `_2` |
| 저장→재열기 동일·정의 재사용·멱등 (Dwg) | `tests/IdpDrawingTool.Dwg.Tests/SymbolTests.cs` | AC-295~298·300·301·308 |
| 진입점·창·연속 배치·수정 모드·언어·접근성·막대 17단추 (Desktop Headless) | `tests/IdpDrawingTool.Desktop.Tests/SymbolTests.cs`, `EditBarNewButtonsTests.cs`, `ScreenshotTests.cs` | AC-284~307 |
| 단위 ②(F-44, AC-309~324) 규칙·선택에서 만들기·원본 교체 명령·파일 읽기 검증 (Core) | `tests/IdpDrawingTool.Core.Tests/UserSymbolTests.cs` | 30개. AC-311·312·313·314·315·316·320 |
| 단위 ② 라이브러리 파일(없음·빈·잘림·큰 버전·중복 Id·객체 한도·읽기 전용 폴더·잠금·동시 쓰기·성능) | `tests/IdpDrawingTool.Desktop.Tests/UserSymbolTests.cs` `UserSymbolStoreTests` | 임시 폴더만 사용. AC-320·321·323 |
| 단위 ② 만들기 창·S-14 관리·새로 그려서 만들기·접근성·문구 | 같은 파일 `UserSymbolUiTests` | AC-309~319·322·323 |
| 사람 확인 | ZWCAD에서 저장한 DWG 열기(H14-1·H14-2) | 미실행 |

### 1.12 앱 자체 파일 창 시험 추적 (F-45, S-15, AC-325~AC-341, 0.6.1, auto dev, 2026-12-23)
AC 17개 각각의 자동 시험 이름을 적었다. 시험 본문은 코드가 원본이다. 파일은 Core `tests/IdpDrawingTool.Core.Tests/FileBrowsingTests.cs`, Desktop `tests/IdpDrawingTool.Desktop.Tests/FileDialogTests.cs`이고, 이름 앞에 `S15_`가 붙은 시험도 있다. 시험 Trait `AC`/`AC2`는 한 시험에 두 AC가 붙을 수 있다(예: AC-325 시험에 AC-337 표기).

| AC | 자동 시험 (Core 또는 Desktop, 이름 일부) | 상태 |
|---|---|---|
| 325 열기 모드 기본·창 구성·기본 선택창 미호출 | Desktop `AC325_Window_OpenModeHasControls_FocusOnList_EnterOpens_EscCancels` | 자동 |
| 326 목록 정렬·확장자 필터·숨김 제외 | Core `AC326_Initialize_ListsFoldersAndDwgOnly`, `AC326_ReadAsync_HidesHiddenFolders`, `AC326_ReadAsync_ShowsFoldersFirstThenDwgOnly_CaseInsensitive_NaturalOrder` | 자동 (숨김 폴더 표시 여부는 8.9 #88) |
| 327 탐색·상위·드라이브 목록 | Core `AC327_ActivateFolder_EntersAndUpReturns_RootShowsDrives`, Desktop `AC327_Window_BackspaceGoesUp_AndDriveSelectionNavigates` | 자동 |
| 328 경로 입력·따옴표·잘못된 경로 | Core `AC328_Resolve_ExistingDwgIsFile_OthersAreInvalid`, `AC328_Resolve_FolderAndQuotedPaths`, Desktop `AC328_GoPath_FolderMoves_FileOpens_BadPathKeepsFolderAndShowsError` | 자동 |
| 329 무응답 경로 비차단·시한 | Core `AC329_ReadAsync_TimesOut_WhenTimeoutIsZero`, `AC329_ResolveAsync_HangingProbe_ReturnsTimedOutWithoutWaiting`, `AC329_SplitNewFileAsync_ExistingParent_ReturnsParentAndName`, Desktop `AC329_GoPath_HangingPath_DoesNotBlockUi_ThenShowsTimeout` | 자동 (Windows 실제 UNC는 8.9 #86) |
| 330 파일 선택·열기 단추 활성 | Desktop `AC330_Confirm_DisabledUntilFileSelected_ThenReturnsPath` | 자동 |
| 331 마지막 폴더 기억·폴백 | Desktop `AC331_LastFolderStore_SavesOnlyFolderPath_AndSurvivesBrokenFile`, `AC331_LastFolderStore_WritesViaTempFile_NoLeftover`, `AC331_Initialize_FallsBackSilentlyToNextCandidateThenDrives`, `AC331_Initialize_UserNavigationDuringInit_IsNotOverwritten` | 자동 |
| 332 저장 모드·CSV 목록 | Desktop `AC332_Save_ClickingListedFileFillsName_AndCsvListsOnlyCsv` | 자동 |
| 333 확장자 자동·예약 이름 | Core `AC333_Check`·`AC333_Check_RejectsReservedNamesAndExtensionOnly`·`AC333_Check_AllowsNamesThatOnlyLookReserved`·`AC333_WithExtension`, Desktop `AC333_Save_AddsExtension_RejectsInvalidName` | 자동 |
| 334 덮어쓰기 확인은 기존 저장 흐름 | 새 시험 이름 없음(기존 저장 흐름 시험 `SaveFlowTests`가 근거) | 간접. 사람 확인 권장 |
| 335 접근 불가 폴더·안내 유지 | Core `AC335_ReadAsync_MissingFolder_ReturnsNotFound`, `AC335_ReadAsync_DeniedFolder_ReturnsDeniedWithoutCrash`, Desktop `AC335_Navigate_Missing_ShowsReasonAndKeepsPreviousFolder` | 자동 (빈 이동식 드라이브는 8.9 #87) |
| 336 대량 목록·취소·이전 읽기 무효 | Core `AC336_ReadAsync_5000Files_FinishesQuickly_AndCancels`, `AC336_NewNavigationCancelsPreviousRead` | 자동 (성능 수치는 참고) |
| 337 키보드·Tab 순서·접근성 | Desktop 시작 포커스 등 `FileDialogTests.cs`의 Trait `AC-337` 일부. **Tab 순서 시험 없음** | 부분 (8.9 #91) |
| 338 마우스 회귀·개인 PC 10회 | 자동 시험 없음(수동) | 사람 확인 (8.9 #85) |
| 339 화면 언어 전환·키 집합 | Desktop `AC339_LanguageSwitch_UpdatesOpenWindowTextsAndTitle`, `AC339_Strings_BothLanguagesHaveAllKeys_AndTitleFollowsMode` | 자동 |
| 340 호출부·인터페이스 유지 | Desktop `AC340_AppComposition_UsesInAppDialog_NotStorageProvider` | 자동 |
| 341 정규화·UNC | Core `AC341_Resolve_NormalizesDotDot`, `AC341_Resolve_UncPath_IsNormalized_ByInjectedProbe` | 자동 (Windows에서만 전체 실행, 8.9 #89) |

- 리뷰 r2 시점 자동 시험 1362개 통과(Core 586, Dwg 161, Desktop 615).

### 1.13 POINT·SOLID 시험 추적 (F-46, AC-342~AC-366, AC-347a·AC-354a 보완, 0.6.2, auto dev, 2026-12-23)
AC 25개 각각의 자동 시험 이름을 적었다. 파일은 Core `tests/IdpDrawingTool.Core.Tests/PointSolidCoreTests.cs`, Dwg `tests/IdpDrawingTool.Dwg.Tests/PointSolidTests.cs`, Desktop `tests/IdpDrawingTool.Desktop.Tests/PointSolidTests.cs`이다. 이름 앞 `S4_`·`S0_`는 Desktop 시험 묶음 표시다. 시험 본문은 코드가 원본이다.

| AC | 자동 시험 (이름 일부) | 상태 |
|---|---|---|
| 342 지원 객체 14종·미지원 집계 제외 | Dwg `AC342_point_and_solid_are_read_as_supported_not_counted_as_skipped` | 자동 |
| 343 점 표식(PDMODE·PDSIZE, 알 수 없는 값 십자) | Core `AC343_point_style_unknown_values_fall_back_and_known_ones_are_kept`, Dwg `AC343_unknown_pdmode_falls_back_to_cross_marker`, Desktop `S4_AC343_point_markers_follow_pdmode_and_size_and_none_draws_nothing` | 자동 (모양 육안은 8.10 #100) |
| 344 솔리드 채움(DXF 순서 1-2-4-3, 삼각형) | Core `AC344_solid_outline_follows_dxf_order_1_2_4_3_and_triangle_has_three_points`, Desktop `S4_AC344_solid_is_filled_in_dxf_order_without_butterfly_and_triangle_and_degenerates_are_visible` | 자동 |
| 345 TRACE(DXF를 Solid로 읽음) | Dwg `AC345_dxf_trace_is_read_by_acadsharp_as_solid_and_supported` | 부분. DXF만 확인, 실제 DWG TRACE는 8.10 #98 |
| 346 색·표시 상태(숨김·잠금) | Core `AC346_hidden_layers_are_not_snapped_and_locked_layer_is_visible_but_not_editable` | 자동 |
| 347 선택(점 5px, 솔리드 면 안, 창·교차) | Core `AC347_pick_point_by_tolerance_and_solid_by_interior_butterfly_ordered_correctly`, `AC347_window_selects_fully_inside_and_crossing_picks_straddling` | 자동 |
| 347a 점 선택은 위치 5px(보완) | 위 `AC347_pick_point_by_tolerance…`에 포함 | 자동. 큰 표식에서 불편 여부는 8.10 #101 |
| 348 속성 창(종류·레이어·색·좌표) | Desktop `S4_AC348_property_panel_shows_kind_name_position_and_vertices_in_both_languages` | 자동 |
| 349 스냅(노드·꼭짓점, 중복 제외) | Core `AC349_snap_to_point_position_and_solid_vertices_without_duplicates` | 자동 |
| 350 삭제·실행 취소(같은 핸들) | Core `AC350_delete_then_undo_restores_same_handle_and_properties` | 자동 |
| 351 이동·복사 저장·재열기 | Dwg `AC351_move_copy_rotate_delete_are_saved_and_reopen_identically` | 자동 |
| 352 회전·이동(꼭짓점 순서 유지) | Core `AC352_translate_and_rotate_keep_vertex_order_and_count` | 자동 |
| 353 편집 없이 저장(두께·헤더 보존) | Dwg `AC353_save_without_edit_keeps_point_solid_thickness_and_header_style` | 자동 |
| 354 정보 보존·경고 없이 저장 | Dwg `AC354_drawing_with_only_point_and_solid_saves_without_loss_warning_and_keeps_unknown_properties` | 자동 |
| 354a 비정상 좌표는 미지원 집계(AC-81 경고 포함) | Dwg `AC359_non_finite_point_and_solid_are_skipped_and_counted_as_not_displayed`(집계 확인) | 자동 (8.10 #102) |
| 355 ZWCAD 2024 열림 | 자동 시험 없음 | **수동**(8.10 #97) |
| 356 비교(변경·추가·삭제·이름 "점"·"솔리드") | Core `AC356_compare_point_and_solid_changed_added_deleted_same_and_names_in_korean` | 자동 |
| 357 성능(점 5만·솔리드 2만) | Desktop `S4_AC357_fifty_thousand_points_and_twenty_thousand_solids_repaint_within_budget` | 자동 (기준 PC 수치는 8.10 #99) |
| 358 읽기 전용에서 편집 거부 | Core `AC358_read_only_session_rejects_every_edit_on_point_and_solid` | 자동 |
| 359 비정상 입력·겹친 점 다수 | Dwg `AC359_non_finite_point_and_solid_are_skipped_and_counted_as_not_displayed`, Desktop `S4_AC359_thousands_of_overlapping_points_build_and_draw_quickly` | 자동 |
| 360 PDMODE 1(점 없음)도 선택·스냅·삭제 | Core `AC360_pdmode_none_point_is_still_pickable_snappable_and_deletable` | 자동 |
| 361 문구 키 집합(한국어·English) | Desktop `S0_AC361_point_and_solid_strings_exist_in_both_languages_with_same_keys` | 자동 |
| 362 블록 안 점·솔리드(INSERT 변환) | Core `AC362_point_and_solid_inside_block_follow_insert_transform_and_are_not_picked_individually` | 자동 |
| 363 측정(꼭짓점 스냅, 면적은 점 입력) | Core `AC363_snap_to_solid_vertex_for_measurement_but_area_by_clicking_inside_is_not_supported` | 자동 |
| 364 레이어·색 변경 저장·재열기 | Dwg `AC364_layer_and_color_change_on_point_and_solid_survive_save_and_reopen` | 자동 |
| 365 점·솔리드 없는 도면 회귀 | Dwg `AC365_drawing_without_point_or_solid_is_unchanged` | 자동 |
| 366 표식 크기 일관성(윤곽 1픽셀, 반크기 최대 100픽셀) | Desktop `S4_AC366_marker_half_size_is_capped_at_100_pixels_and_negative_size_is_screen_percent` | 자동 |

- 자동 시험 25개 중 AC-355만 수동이다. 사람 확인은 `docs/handoff.md` 8.10절(97~104번)이 원본이다.
- 리뷰 r1 권장 반영(AC 시험 보강 R2) 후 시점 자동 시험 1391개 통과(Core 599, Dwg 170, Desktop 622, 팀장 직접 확인).

### 1.14 레이어 필터 시험 추적 (F-47, AC-367~AC-389, 23개, auto dev, 2026-12-24)
| 범위 | 시험 파일 | 비고 |
|---|---|---|
| 일괄 켜기·끄기 한 번 알림·원래 꺼짐·동결 제외 (Core) | `tests/IdpDrawingTool.Core.Tests/LayerVisibilityBatchTests.cs` | AC-373·374·377·381(모델 불변) |
| 검색·목록 규칙, 일괄 변경, 남기기, 선택 유지, 초기화, 비교·읽기 전용, 접근성·문구·패널 폭 (Desktop Headless) | `tests/IdpDrawingTool.Desktop.Tests/LayerFilterTests.cs` | 23개 AC 전부 태그 있음. AC-373·383은 두 번, 1,000개 레이어 시간 상한 포함 |
| 사람 확인 | 체감 속도(106), 선택 표시·남기기(107), 비교(108), 저장·재열기(109), 패널 폭·낭독(110), 영어 문구(111), 정책 3가지(112) | 원본은 `docs/handoff.md` 8.11절 |

- 검증 현황: Core 559, Dwg 161, Desktop 623 통과(Mac). Windows는 미실행.
- 공백: AC-381의 "저장 후 다시 열기" 시험은 없다(모델 불변·저장 필요 표시 없음으로 대체). AC-385(키보드)·AC-388(폭)·AC-387(영어)은 Headless 한계로 사람 확인을 같이 본다.

### 1.15 그리기 확장 시험 계획 (F-48~F-51, AC-390~AC-424, 35개, auto dev, 2026-12-24)
**2026-12-24 실행 완료(Mac): AC-390~424 35개 모두 자동 시험이 있고 통과(일부는 아래 1.15.4의 공백 있음).** 아래 표의 이름은 계획 단계 이름이며 실제 이름은 `--filter "AC=AC-n"`로 조회한다. 이름은 0.3 규칙(`AC{n}_…`, 화면은 `S4_`·`S14_` 접두어, `Trait("AC", …)`·`Trait("Screen", …)`)을 따른다. 판정 규칙은 architecture 5.17, 화면은 ui-guide "S-4 그리기 확장".

파일(새로 만듦): 약어 C = `tests/IdpDrawingTool.Core.Tests/DrawShapesCoreTests.cs`, D = `tests/IdpDrawingTool.Dwg.Tests/DrawShapesTests.cs`, U = `tests/IdpDrawingTool.Desktop.Tests/DrawShapesTests.cs`(Headless).

#### 1.15.1 AC → 시험
| AC | 층 | 시험 이름 | 확인할 것(실패 경로·경계값 포함) |
|---|---|---|---|
| 390 | U | `S4_AC390_Polyline_StartFromBarMenuKey_PromptsAndCoordinateInput` | 막대·메뉴·P, 클릭·스냅·`x,y`·`@dx,dy`·`@길이<각도`. 형식 오류는 선과 같은 안내이고 단계 유지 |
| 391 | C·U | `AC391_AddPolyline_Open_CreatesOneLwPolyline`, `S4_AC391_Enter_FinishesOpenPolyline` | 순서 A·B·C, LINE 0개, ByLayer, bulge·폭 0, 선택 모드. 점 1개 이하·비유한·이웃 겹침 입력은 명령이 거절 |
| 392 | U | `S4_AC392_DoubleClick_FinishesWithoutDuplicateVertex` | 새 위치·직전 점 위치 둘 다. 두 번째 누름이 몇 px 어긋나도 점 1개. 문자 수정 창 안 열림(문자 위 더블클릭 포함) |
| 393 | C·U | `AC393_AddPolyline_Closed_NoDuplicateStart`, `S4_AC393_CloseByC_NeedsThreePoints` | 캔버스 C(한글 입력 상태)·입력 `c`/`C`. 점 1·2개면 안내 후 계속. C가 복사를 시작하지 않음 |
| 394 | U | `S4_AC394_RepickFirstVertex_ClosesOrWarns` | 첫 점 거리 0.001(닫힘) / 0.0011(점 추가), 스냅·좌표 입력 경로, 점 2개면 안내 |
| 395 | U | `S4_AC395_SamePointRejected_CollinearAndCrossingAllowed` | 직전 점 거리 0·0.001 거절, 0.0011 허용. 일직선·자기 교차 허용 |
| 396 | U | `S4_AC396_TooFewPoints_NoEntityNoUndoNoDirty` | 0점 Enter(조용히 종료), 1점 Enter·더블클릭(`status.polylineNeedsTwo`) |
| 397 | U | `S4_AC397_UndoPoint_ByUBackspaceCtrlZButton_StackUntouched` | 캔버스 U·Backspace, 입력 `u`+Enter, 빈 상자 Backspace·Ctrl+Z, 실행 취소 단추. 첫 점까지 빼면 첫 점 단계, `@` 기준점 복원. 글자가 있으면 일반 편집. 기존 실행 취소 기록이 있어도 그대로, 다시 실행 비활성 `[가정]`. 상자 키는 실제 KeyPress로(터널 처리) |
| 398 | U | `S4_AC398_EscOtherCommandClose_DiscardPoints` | Esc(캔버스·입력 상자), 다른 명령 시작, 도면 닫기. 도면·선택·스택 동일 |
| 399 | U | `S4_AC399_Preview_PathRubberBandAndClosingSegment_NotInModel` | `PreviewPath` 내용, 닫힘 예고는 3점부터. 저장·선택·스냅 대상 아님 |
| 400 | C·U | `AC400_SnapFind_PendingPath_EndpointAndMidpoint`, `S4_AC400_SnapToPendingVertexAndSegmentMidpoint` | `pendingPath` null·빈·1점, 스냅 종류 꺼짐, 레이어 필터 무관, `Handle.None` |
| 401 | C·U | `AC401_RectangleFromCorners_VertexOrder`, `S4_AC401_TwoClicks_CreatesClosedPolyline` | (0,0)-(10,5) 순서, 닫힘, ByLayer, 선택 모드 |
| 402 | C·U | `AC402_RectangleFromCorners_AnyDirectionSameResult`, `S4_AC402_RelativeSecondCorner` | 4방향, `@-10,-5`, 스냅 |
| 403 | C·U | `AC403_RectangleDegenerate_ReturnsNull`, `S4_AC403_DegenerateStaysOnSecondCorner` | 같은 점, dx 또는 dy = 0.001(거절)/0.0011(허용). 도면·스택 불변 |
| 404 | U | `S4_AC404_Preview_HiddenWhenZeroSize_EscCancels` | 폭·높이 0 위치에서 `PreviewPath` 없음 |
| 405 | U | `S4_AC405_CircleMode_PanelKeysAndMemory` | 첫 값 중심·반지름, 패널 글자, O 순환 3단계, Ctrl/Alt+O 무시, Tab·방향키·Space, 막대 재클릭은 순환 안 함, 점 지정 뒤 변경 시 폐기, 같은 실행 유지(작업 창 공유) |
| 406 | U | 기존 AC-133~139 시험 **수정 없이 통과** + `S4_AC406_CenterRadius_DefaultUnchanged` | 회귀 |
| 407 | C·U | `AC407_CircleFromDiameter`, `S4_AC407_TwoPointCircle` | (0,0),(10,0) → (5,0) r5 |
| 408 | C·U | `AC408_CircleFromDiameter_Limits` | 거리 0.001/0.0011, 반지름 1e9(허용)/초과(null). 둘째 점 유지 |
| 409 | C·U | `AC409_CircleFromThreePoints_OrderIndependent`, `S4_AC409_ThreePointCircle` | 6가지 순서 |
| 410 | C·U | `AC410_CircleFromThreePoints_Degenerate`, `S4_AC410_RejectsAndKeepsStage` | 일직선 거리 0.001 경계, 1·3점과 2·3점 겹침, 반지름 상한(거의 일직선), 2점 겹침은 둘째 점 단계 |
| 411 | U | `S4_AC411_CirclePreview_ByStage` | 2점 지름 원, 3점 직선→원, 불가 위치에서 원 없음 |
| 412 | U | `S4_AC412_MultiPointCircle_RejectsBareNumber_RelativeFromPrevious` | 숫자만 입력 → `prompt.error.pointFormat` |
| 413 | U | `S4_AC413_ArcMode_DefaultAndMemory` + 기존 AC-140~147 **수정 없이 통과** | A 순환(2개), 원 방식 기억과 독립 |
| 414 | C·U | `AC414_ArcFromCenterStartEnd`, `S4_AC414_CenterStartEndArc` | 0°~90°, r10 |
| 415 | C | `AC415_AlwaysCounterClockwise` | 270° 사례, 시작·끝 교환, 0°를 넘는 각(350°→10°) |
| 416 | C | `AC416_EndPointOnlyGivesAngle` | (0,3) → r10, 90° |
| 417 | C·U | `AC417_ArcCenterStartEnd_Limits`, `S4_AC417_RejectsAndKeepsStage` | r 0.001/0.0011/1e9/초과, 끝점=중심, 같은 방향(호 길이 0, 2π 직전 포함) 거절, 360° 원 없음, `AddArcCommand` 새 생성자의 비유한 거절 |
| 418 | U | `S4_AC418_ArcPreview_RadiusGuideThenCcwArc` | 안내원·반지름 선, 반시계 호, 불가 위치에서 호 없음 |
| 419 | U | `S4_AC419_RelativeInputBase_CenterThenStart` | 시작점 `@`는 중심, 끝점 `@`는 시작점 기준 |
| 420 | D·U | `AC420_RoundTrip_PolylineRectangleCircleArc_PerVersion`, `AC420_RoundTrip_AfterMoveUndoRedo`, `S4_AC420_NewEntity_ShownInPropertyPanelWhenSelected` | AC1021·1024·1027·1032 저장, AC1015·1018 원본은 AC1032. 임시 핸들→실제 핸들, 꼭짓점·닫힘·레이어(허용 오차 AC-58). SP-15 항목 이식. 새 객체 자동 선택 없음 `[가정]`. ZWCAD는 사람 |
| 421 | C·U | `AC421_AddPolyline_SingleUndoStep_SameHandleOnRedo`, `S4_AC421_EachShape_OneUndo_DirtyAndSelectMode` | 5종(폴리선·사각형·2점·3점 원·중심 호) |
| 422 | C·U | `AC422_AddPolyline_LockedLayer_Rejected`, `S4_AC422_LockedHiddenFrozenLayer` | 잠금: 점 유지·마지막 단계. 꺼짐·동결: 생성 + 시작 안내 |
| 423 | U | `S4_AC423_Blocked_ReadOnlyUnsavableSavingLayout`, `S4_AC423_PendingPointsNotSaved` | 단추·메뉴·P/B/O/A·방식 선택. 점 찍는 중 저장 시작 시 점 폐기·파일 미포함 |
| 424 | U | `S4_AC424_StringsAndIds_BothLanguages`, `S14_AC424_WorkWindow_DrawsPolylineRectangleAndModes` | ui-guide 11.3d 키 전부, 툴팁·접근성 이름·AutomationId, 언어 전환 중 패널 갱신, 작업 창 U·Backspace·실행 취소 단추(Ctrl+Z 없음 `[가정]`), 결과를 심볼로 저장 |
| 425 | U | `S4_AC425_ClosedPolyline_DrawsClosingSide_OpenUnchanged`, `S4_AC425_ClosedPolyline_LastBulgeSegment_DrawnToStart`, `S4_AC425_ClosedPolylineInsideBlock_DrawsClosingSide` | 표시 목록의 점 확인 |
| 426 | U | `S4_AC426_…` 5건, `S14_AC426_Rectangle_DragInWorkWindow` | 끌기·흔들림·폭 0·캡처 상실·Esc·스냅·작업 창 |

- 동시 요청·빈 데이터: 빈 도면(객체 0개)에서 그리기, 저장 중 시작·저장 중 전환(423), 점 찍는 중 도면 닫기·새 도면 열기(398). 파일 시스템 권한은 읽기 전용(423)으로 덮는다.
- `DrawModeMemory.Shared`는 프로세스 전역이다. `Harness`가 시험마다 새 인스턴스를 주입해야 한다. 아니면 방식 시험 뒤 기존 원·호 시험이 순서에 따라 깨진다.

#### 1.15.2 기존 시험 영향 (구현 때 함께 고친다, 2026-12-24 코드 확인)
| 시험 | 현재 값 | 바꿀 값 |
|---|---|---|
| `UserSymbolTests` `S14_AC309_…BarStillHasSeventeenButtons`(319행) | 17 | 19 (이름도 정정) |
| `EditBarNewButtonsTests` `Order` 배열 | 17개 | 선 뒤에 `Polyline`, `Rectangle` |
| 같은 파일 그룹 크기(75행) | `[2,5,4,2,2,2]` | `[2,7,4,2,2,2]` |
| 같은 파일 `S4_AC115_Bar_IsScrollViewer_…`(99~102행) | 1024×680 `Extent` 625~660, 높이 800에서 스크롤 없음 | 약 707(ui-guide 추정, 실측으로 확정). 800 높이는 여유가 몇 DIP뿐일 수 있어 창 높이를 올려야 할 수 있음 |
| `EditBarTests` `Order`·툴팁 기대표 | 새 단추 없음(실패는 안 함) | `Polyline`(P)·`Rectangle`(B) 추가 |
| `InteractiveToolTests` `S11_AC121_ShortcutTable_Has31Rows…`(711행) | 31행 | 34행(`rows[30]` F1 위치 유지, 32~34 뒤에 추가). 이름 정정 |
| `I18nDictionaryTests` `Range(1, 31)` 두 곳(183·196행 부근) | 31 | 34 |
| `I18nDictionaryTests` L-U18(영어 44자) | - | 새 `prompt.*`가 한도 안이어야 함(`prompt.polylineNext`는 44자로 경계) |
| `UserSymbolTests` 작업 창 ID 목록(803행) | 새 ID 없음 | `S14.Work.Polyline`·`Rectangle` 추가 |
| `AutomationIds.snapshot.txt` | - | 새 ID 추가(`UPDATE_ID_SNAPSHOT=1`). 기존 ID 삭제 금지 |

- 선·원·호 기존 시험(AC-133~147, `InteractiveToolTests`, `NewEditCommandTests`)은 **수정 없이** 통과해야 한다. `AddArcCommand`는 생성자 추가만, `SnapService.Find`는 선택 인수 추가만이다.
- 키 충돌 확인: C(복사 ↔ 폴리선 닫기), U·Backspace, O·A(진행 중 재입력 = 방식 순환), B(Ctrl+B 배경색과 구분), P.

#### 1.15.3 사람 확인 (원본은 `docs/handoff.md` 8절, devops 2차에 옮김)
- ZWCAD 2024에서 저장 파일 열기: 열린·닫힌 폴리선, 사각형, 2점·3점 원, 중심 호(AC-420).
- 실제 화면: 고무줄·닫힘 예고 선의 구분, 방식 패널이 도면을 가리는 정도(1024×680, 영어), 새 아이콘.
- 실제 키보드·마우스: 한글 입력 상태의 C·U, 더블클릭 종료, 방식 패널 Tab·낭독.
- Windows 실행은 미검증(CI Windows 러너·회사 PC).

#### 1.15.4 실행 결과와 보강 (QA, 2026-12-24)
- 보강 전 전체 1539개 통과(Core 657 · Dwg 186 · Desktop 696), 보강 후 **1562개 통과**(657 · 195 · 710), 실패·건너뜀 0. 그중 `DrawShapes*` 136건(Core 52 · Dwg 25 · Desktop 59).
- 보강(시험 코드만): 읽기 전용에서 네 도구의 단추·메뉴·단축키·방식 선택 차단(423), 점 찍는 중 저장 시 점 폐기·저장 대상 불포함(423), 다른 도면 열기 시 점 폐기(398), 점 되돌리기와 일반 실행 취소의 경계·진행 중 Ctrl+Y·스택 불변(397), Ctrl+C는 닫기 아님(393), 점 2개·오류 상태에서 방식 전환과 도면 교체 뒤 방식 유지(405), 사각형·2점·3점 원·중심 호의 임시 객체 속성 표시·같은 핸들 다시 실행(420·421), 열린 방식 패널의 언어 전환(424), Dwg 왕복에 AC1024·1027·1018 추가와 "0"이 아닌 레이어 유지 확인(420).
- 기존 시험 갱신 확인: 단추 17→19, 그룹 `[2,7,4,2,2,2]`, 도움말 31→34행, ID 스냅샷은 추가만. 창 높이 800→820은 800에서 막대 707 > 작업 공간 700이라 필요한 변경이며 800 높이의 무스크롤을 요구하는 AC는 찾지 못했다(1024×680 스크롤 도달·알림 3줄 확인은 유지). 약화로 보지 않는다.
- 공백: 배치 탭(423)은 화면에 배치 탭이 없어 시험 불가. 저장 시험은 가짜 파일 서비스 기준이고 실제 파일 왕복은 Dwg 층에서 따로 확인(화면→실파일 한 번에는 없음). 방식 패널 Tab 이동·낭독(405), 미리보기의 실제 그림(399·404·411·418은 ViewModel 값과 캡처만), 제목 `*` 표시(421은 `IsDirty`만), ZWCAD 열기(420), Windows 실행은 미검증. 커버리지는 측정하지 않았다.

#### 1.15.5 그리기 도구 유지 (AC-427~AC-431, auto dev, 2026-12-25)
파일: `tests/IdpDrawingTool.Desktop.Tests/StickyToolTests.cs`(Headless).

| AC | 시험 |
|---|---|
| 427 | `S4_AC427_AfterObject_ToolStaysAtFirstPoint`(사각형·원 3방식·호 2방식), `S14_AC427_WorkWindow_ToolStays_AndSaveStaysAvailable` |
| 428 | `S4_AC428_*`(선 Enter 두 번, 빈 입력 Enter, 폴리선 Enter·C·더블클릭·1점, 사각형 끌기 두 번, 상대좌표 기준) |
| 429 | `S4_AC429_*`(단축키 전환, 같은 키·입력 상자 글자, 측정·손·구역 확대·이동·문자) |
| 430 | `S4_AC430_UndoAtFirstPoint_RemovesLastObject_KeepsTool`(캔버스·입력 상자), `S4_AC430_UndoMidLine_…` |
| 431 | `S4_AC431_EscSaveReplaceCloseReadOnly_TurnToolOff`, `S6_AC431_EnteringCompare_TurnsDrawToolOff` |

- 기존 시험 갱신: "완료 뒤 명령 종료"를 확인하던 곳은 "같은 도구의 첫 점 단계·진행 중 점 없음"(`EditAsserts.Rearmed`)으로 바꿨다(AC-93·133·136·139·143·391~393·396·397·401·407·414·421·424·426). AC-175의 "명령 중 구역 확대 비활성"은 이동 명령으로 확인하고, 선 도구에서는 활성임을 더했다.
- 사람 확인은 handoff 8.12의 121.

### 1.16 정확히 찍기 시험 추적 (F-52~F-54, AC-435~AC-460, 26개, auto dev, 2026-12-25)
**2026-12-25 실행(Mac): 26개 모두 자동 시험이 있고 통과.** 성능(AC-460)의 기준 PC 판정과 화면 눈 확인은 미검증(아래). 약어: CS = Core `PrecisionSnapTests`, CB = Core `PrecisionBoundaryTests`(QA 보강), CG = Core `PrecisionGeometryTests`, O/I/S = Desktop `PrecisionOrthoTests`/`PrecisionInputTests`/`PrecisionSettingsTests`, X = Desktop `PrecisionIntegrationTests`(QA 보강). 실제 이름은 `--filter "AC=AC-n"`로 조회.

| AC | 시험 | 확인 내용(경계·실패 경로) |
|---|---|---|
| 435 | O, X | F8 즉시 반영, 명령·점·입력 글자 유지, 입력 상자 포커스, 비교 화면의 F8은 다음 차이(직교 불변) |
| 436 | CG, O | 큰 축 유지, 절댓값 같으면 수평, 미리보기 = 클릭 |
| 437 | O, X | 폴리선·원 반지름·호·이동·회전·거리 측정의 기준점. 각도 측정·호 3점·원 2점/3점은 단계별 시험 없음(같은 `OrthoBase` 표) |
| 438 | O, X | 끌어서 이동, 첫 점·기준점에는 미적용 |
| 439 | O | 사각형 둘째 모서리 미적용 |
| 440 | O, X | 스냅 우선, 종류를 끄면 직교 복귀 |
| 441 | O, X | `@dx,dy`, `거리<각도`, `@거리<각도` 제한 없음 |
| 442 | O, X | Shift 누름·뗌, 끌어 이동 중 반전, 작업 창. 창 비활성화 때 해제는 자동 시험 없음 |
| 443 | S, O, X | 기본 4종, F3 뒤 조합 유지, 명령 중 전환 즉시 반영 |
| 444 | CS | 원·호·타원·폴리선 호, 선 위, 블록, 꺼진 레이어, 편집 뒤 갱신 |
| 445 | CS, CB | 연장선·겹침·동심·타원 제외, 접촉 허용 0.0005/거절 0.01, 큰 좌표, 블록 |
| 446 | CS | 호 범위, 비균일 블록(중심만), 거울 블록 |
| 447 | CS, CB, O | 선분 끝 발 허용 0.0005/거절 0.01, 호 범위 밖·원 중심에서는 없음 |
| 448 | CS, CB | 두 해 중 가까운 쪽, 원 안·원 위(0.0005)는 없음, 0.01 밖은 있음, 호 범위 |
| 449 | CS, O | 직전 점 없으면 수직·접점 없음 |
| 450 | CS | 1px 이내 종류 순서, 점 > 수직 > 접점 > 선 위 중심 |
| 451 | 화면 캡처(`docs/screenshots/S-4-precision-snap.png`) | **표식 7종 모양·이름의 자동 단정 없음**, 눈 확인 |
| 452 | CS, CB, X | 폴리선 진행 구간, 잠김 O / 꺼짐·동결 X, 작업 창 설정 공유. 문자·심볼 위치의 새 종류 스냅은 같은 `Resolve` 경로이며 별도 시험 없음 |
| 453 | I, X | 원점 기준·직전 점 기준 |
| 454 | I, X | 직교·스냅 반영 방향, 커서가 나가도 유지 |
| 455 | I | 방향 없음(가리킨 적 없음·0.001 이내), 0·음수·초과, 단계 유지 |
| 456 | I | 반지름 의미 유지, 첫 점·사각형 둘째 모서리 거절 |
| 457 | I | 잘못된 형식·지수·범위 초과 |
| 458 | S, O, 화면 캡처 | 상태 표시줄 단추, 종류 Flyout, Esc는 Flyout만 닫음. 키보드만 조작은 사람 확인 |
| 459 | S, X | 즉시 저장, 구설정 파일 읽기, 설정 화면, 작업 창 공유 |
| 460 | CS, CB, PerfTests | 200개 상한(198+1 발견, 200+1 제외). Mac 참고값: 확대 p95 0.04~0.91ms·최대 22.6ms. 극단(10px 안에 전부) p95 94ms·최대 187ms로 20/100ms 초과(멈춤은 없음) |

**기존 시험 기대값 변경 점검(38e6378..d69666f)**: `AC87`(원·타원 후보 없음)은 끝점·중점으로 좁힘(F-53이 중심·사분점을 추가한 결과, 새 후보는 AC-444·446이 확인). `DrawShapesTests`는 첫 점 안내 문구를 바꾸고 다음 점 안내 단정을 추가. `I18nDictionaryTests`는 `prompt.tip.*`(툴팁)를 상태 표시줄 길이 검사에서 제외. 단축키 표는 34→35행. 약화로 볼 것은 없음.

**미검증**: AC-460 기준 PC 성능, 표식·상태 표시줄 눈 확인(1024×680, 한/영), 실제 키보드의 Shift·F8(macOS는 fn 조합 가능)과 Windows exe. 원본은 `docs/handoff.md` 8절.

**막대 묶음(AC-432~434, PR #14 리뷰 R2 반영)**: `EditBarNewButtonsTests`. AC-432 = 23단추·5묶음(2/7/8/2/4, 다듬기 4개 추가 반영)·접근성 이름·32×32, AC-433 = 1024×680·800에서 한/영 스크롤 없음·묶음 이름 안 잘림, AC-434 = 방향키 끝 정지·비활성 건너뛰기·Tab/Shift+Tab 한 번에 진입·이탈. 묶음 이름의 화면 읽기 프로그램 노출은 미검증(Windows 내레이터).

### 1.17 다듬기 시험 추적 (F-55~F-58, AC-461~AC-499, 39개, auto dev, 2026-12-25)
**2026-12-25 실행(Mac): 39개 모두 자동 시험이 있다. 전체 1789 통과·0 실패·2 건너뜀(아래 결함).** 약어: C = Core `TrimTests`·`ExtendTests`·`OffsetTests`·`MirrorTests`(+`ModifyEdgeTests`), T = Desktop `ModifyToolTests`(+`ModifyEdgeToolTests.cs`), R = Dwg `ModifyRoundTripTests`(+`ModifyRoundTripEdgeTests.cs`). 시험 이름의 `AC-n`으로 조회한다(`--filter "FullyQualifiedName~AC486"`).

| AC | 시험 | 확인 내용 |
|---|---|---|
| 461 | T | 거리 0·음수·문자·초과 거부, Enter 재사용 |
| 462 | C,T | 통과점, 원본 위 거부, 구간 끝 바깥·연장선 위(관찰 1) |
| 463 | T | 커서 쪽 미리보기 |
| 464 | C,T | 안·밖 반지름, 0.001 이하 거부와 안내 |
| 465 | C | 사각형(시계 방향 포함), 접선 호 구간, 호 2개짜리 원형 |
| 466 | C,T | 소멸·뒤집힘·좁은 U·자기교차·자기접촉, 안내 |
| 467 | R | Z·선종류 축척 상속, 폭·XData 없음 |
| 468 | C,T | 미지원 객체 |
| 469 | T | 도구 유지, 적용당 1단계 |
| 470 | T | 선택 집합 일괄 처리 안 함 |
| 471 | T | 잠김·꺼짐·동결·패널 숨김 |
| 472 | R | 저장 왕복, 저장 전 연속 간격띄우기, Undo/Redo 뒤 저장 |
| 473 | C,T | 잠긴 레이어는 경계, 숨김 3종은 제외 |
| 474 | C | 끝점에서 만남(0, 0.0005), 접선 |
| 475 | C,T | 겹침·평행·0.01 틈·동심·호 끝 접촉·교차 없음 |
| 476 | C,R | 시작점 쪽 핸들 유지 |
| 477 | C,T,R | 원→호, 접선 1개 거부·2개 허용, 선택 정리 |
| 478 | C,R | bulge 양·음, 닫힘 해제, 모서리 통과, 자기교차 폴리선 |
| 479 | C,T,R | 선·호·폴리선 끝(시계 방향 bulge), 접선 원 |
| 480 | C,T | 경계 없음, 같은 직선(관찰 2), 온 원 금지 |
| 481 | C,T | 원·닫힌 폴리선 |
| 482 | T | Shift 전환 |
| 483 | T | 미리보기 종류 |
| 484 | T | 도구 유지, 결과가 다음 경계, Ctrl+Z/Y 계열 |
| 485 | C,T,R | 2D·폭 폴리선은 경계만, 정점 수 변경 저장 거부 |
| 486 | R | 저장 왕복(결함 D-1.17-1·2 수정) |
| 487 | C | 10만 객체 100ms(Mac 참고값) |
| 488 | C,T | 선택·잠김 제외 안내 |
| 489 | C,T | 같은 점 거부 |
| 490 | C,T,R | 사본·원본 지우기, 폭 유지 |
| 491 | C,R | 선·호·bulge·점·솔리드 |
| 492 | C,R | 문자 방향(TEXT·MTEXT 왕복) |
| 493 | C,T | 미지원 제외 개수 |
| 494 | C,T | 여러 객체도 Undo 1단계 |
| 495 | R | 저장 왕복, 원본 지우기 Undo/Redo 뒤 저장 |
| 496 | T | 막대 시작·눌림, 입력 도중 전환, 측정·구역 확대·손 도구 |
| 497 | T | 읽기 전용·저장 중·비교, 심볼 작업 창 사용. 저장 불가는 같은 `IsEditAllowed`, 배치 탭은 앱에 없음 |
| 498 | T | Esc |
| 499 | T | 한/영 키(대표 7개, 전체 키 집합은 I18n 시험) |

**결함(2026-12-25 수정 완료, 시험 Skip 해제. 원인 설명은 발견 당시 기록)**

| 번호 | 내용 | 심각도 | 시험 |
|---|---|---|---|
| D-1.17-1 | 원 자르기 저장 뒤 Undo·저장 → 되살린 원이, 이어 Redo·저장 → 호가 Z·선종류 축척을 잃는다(9→0, 4→1). 추정: 첫 저장에서 원이 파일에서 지워져 복원 때 Core 값만 쓰고, Redo의 `DerivedSources`가 옛 원 핸들을 가리킨다. architecture 5.19.7은 새 핸들·XData 손실만 적었다 | 중 | `AC486_CircleToArc_RedoAfterSave_KeepsZAndScale` |
| D-1.17-2 | 저장 전에 원 자르기 → 그 호를 다시 자르면 새 조각이 Z 0·축척 1로 저장된다. 추정: 조각이 Clone이라 `ChangeApplier.FindSource`가 원을 찾지만 `TryClone`은 종류가 달라 새로 만들고, `DerivedSources`가 없어 `Inherit`가 적용되지 않는다 | 중 | `AC486_ChainBeforeSave_CircleToArc_Trim_Offset_InheritZ` |

**관찰(현재 동작 고정, 사람 판단)**: ① 간격띄우기 통과점이 선분의 연장선 위(원본 밖)이면 "할 수 없음"으로 거부한다(AC-462는 원본 위만 거부). ② 연장 방향의 같은 직선 위 선분은 경계로 보지 않는다. ③ 대칭·자르기로 복제한 객체에는 XData가 옮겨지지 않는다(대칭 사본 확인, AC-490 "같은 속성"에 XData가 드는지 불명확).

**미검증**: ZWCAD에서 열기, Windows exe, 기준 PC 성능(AC-487), 미리보기 모양 눈 확인(AC-483).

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

**새 기능 테스트 ID 요청(2026-12-13, frontend-dev, ui-guide 12절 이름을 그대로)**
| 화면 ID | 요소 | 테스트 ID |
|---|---|---|
| S-4 | 막대 신규 5단추 | `S4.EditBar.Circle`, `S4.EditBar.Arc`, `S4.EditBar.Rotate`, `S4.EditBar.Style`, `S4.EditBar.ZoomWindow` (막대 `S4.EditBar` 안 15개 모두, 순서 시험 N-U01) |
| S-4 | 막대 스크롤 영역(`ScrollViewer`) | `S4.EditBar.Scroll` `[요청]` (ui-guide 12절에 없음. 막대 높이 시험 N-U02가 스크롤 여부를 읽기 위해 필요) |
| S-4·S-6 | 메뉴 | `S4.Menu.Edit.Rotate`, `.Circle`, `.Arc`, `.Style`, `S4.Menu.View.ZoomWindow`, `S6.Toolbar.ZoomWindow` |
| S-12 | 색·선종류 창 | `S12.Style`, `.Selection`, `.Color.Current/NoChange/Set/Aci/Swatch/ByLayer/ByBlock/PaletteToggle/Palette/Palette.Item.<번호>/TrueColorNote/Error`, `.Linetype.Current/NoChange/Set/List/Item.<이름>/Note/Error`, `.DimNote`, `.Error`, `.Apply`, `.Cancel` |
| S-11 | 단축키 탭 행 | 목록 컨테이너 `S11.Shortcuts.List` `[요청]`(행 31개 개수·순서 시험 N-U08, 행은 `Name`으로 찾음) |
| 공통 | 구역 줌 사각형·커서 | 캔버스가 현재 구역 줌 미리보기 사각형(`Rect?`)·커서 종류를 노출 `[요청]`(픽셀 비교 없이 N-V09·N-V17 판정) |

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
| 새 편집·구역 줌 (F-25·27·28·33·39, 2026-12-13) | 1.7절 "회귀 추가" 목록: N-C10, N-C23, N-D10, N-D12, N-D13, N-D17, N-V03, N-V04, N-V14, N-U01, N-U02 | 치수 이동 결함 수정·`LineTypes` 불변·줌 가드·읽기 전용 불변은 되돌리기 어렵거나 재발하기 쉬움 |
| 화면 언어 (F-40, 2026-12-13) | 1.8.6절 목록: L-U01, L-U03, L-U05, L-U08, L-U11, L-U14, L-H04, L-H09, L-H11, L-H28(한국어 고정 기존 시험 전체) | 번역 누락·`ComboBoxItem` 퇴행·상태 유실·AutomationId 변동 방지 |
| 그리기 확장 (F-48~51, 2026-12-24) | 기존 선·원·호 시험 전체(AC-133~147), `AC406_…`, `AC420_RoundTrip_…`, `AC421_…`, `AC423_…` (1.15절) | 기존 그리기 동작·저장 호환·차단 상태 회귀 방지 |
| 기존 회귀 이름 정정(2026-12-13 QA) | 실제 코드 이름: `AC83_open_save_open_…`·`AC83_N_D17_round_trip_after_each_new_command`(왕복), `AC85_UndoThenRedo_…`·`AC86_Undo_AtLeast50Steps_…`(Core `UndoRedoTests`), 새 명령 Undo는 N-C09·N-C13·N-C20·N-C28 | 위 표의 `AC83_RoundTrip_AfterEachCommand`·`AC85_EachCommand_…`·`AC86_Undo50Steps_…` 이름은 코드에 없다(`docs/test-results-more-edit-tools.md` 4절) |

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
| **[2026-12-13 새 기능]** ACadSharp `ApplyTransform`·`ApplyRotation`이 각도 속성에 반대 부호를 더함(SP-7) → 어댑터가 종류별 직접 쓰기를 해야 하는데 회귀하기 쉬움 | architecture 5.4.1 | N-D01·N-D02(종류×각도 4종×연속·이동), N-D08(큰 좌표) |
| **[2026-12-13]** 치수 `*D` 도형이 이동에서도 틀어지는 기존 결함(반지름·각도 치수) | SP-7 | N-D10(이동·복사), 회귀 세트 |
| **[2026-12-13]** ACadSharp가 `new LineType(name)` 대입·`Entities.Add`만으로 빈 정의를 도면에 등록, `new Color(257)`을 예외 없이 만듦 | SP-9 | N-D12·N-D13(`LineTypes` 개수 불변, 없는 이름), N-C21(−1·257 거부) |
| **[2026-12-13]** 좌표 1e9에서 double 간격 1.19e-7이라 "거리 r±1e-9·r"을 문자대로 요구할 수 없음 | SP-8 | 시험 허용 오차 `max(1e-9·r, 4·ulp)`(N-C18, N-V07) |
| **[2026-12-13]** 구역 줌 그리기 포함 100ms는 Mac·Headless에서 측정 불가, 가드 3가지 없으면 NaN·배율 붕괴 | SP-10 | N-V03~N-V05 가드 시험, N-P02는 M-5 |
| **[2026-12-13]** ZWCAD가 회전한 치수 문자 방향·연관 해치·치수 색을 어떻게 보이는지는 사람만 확인 | SP-7·SP-9 | N-M01~N-M05(H4 체크), 결과 전까지 해당 부분 "미검증" |
| 비활성 컨트롤 툴팁·실제 배지 색은 Headless에서 눈으로 확인 불가 | ui-guide S-4 읽기 전용 | 속성·텍스트는 자동, 실제 표시는 M-9 |

## F-59 사용 설명서 시험 (2026-12-25, auto dev)
| AC | 자동 시험(`ManualTests`) | 수동 확인 |
|---|---|---|
| AC-500 | 메뉴 명령이 두 언어에서 설명서 경로를 열기 요청, 메뉴 항목의 명령 연결, 도움말 창 단추 클릭 | Windows에서 실제 기본 브라우저로 열리는지 |
| AC-501 | 파일 없음, 브라우저 실행 실패의 안내 창 | - |
| AC-502 | 출력 폴더의 그림 파일 존재, 외부 참조·스크립트 없음, 목차 링크 | 그림의 번호 위치·가림(`scripts/manual.sh`로 다시 만든 뒤 눈으로 확인), publish zip 내용 |
| AC-503 | 설명서 단축키 표와 앱 도움말 단축키 표 일치 | - |

`ManualCaptureTests`는 시험이 아니라 그림 생성 도구이며 `IDP_CAPTURE_DIR`가 없으면 바로 끝난다. 인수 조건 확인으로 세지 않는다.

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
| 새 편집 명령 (AC-174) | p95 ≤ 100ms | FX-PERF 부분 집합(선택 1,000개) | 회전·원·호·색선종류 명령 실행 → 화면 갱신 완료(1.7절 N-P01) | 명령별 20회 p50·p95·최대 | 기준 PC (M-5) |
| 구역 줌 (AC-172) | p95 ≤ 100ms | FX-PERF | 구역 지정 완료 → 그리기 완료(N-P02, SP-3 방식) | 20회 | 기준 PC (M-5) |
| 상한 | 200MB 경고, 120초 중단 | FX-BIG, 시간 주입 | 기능 테스트(AC-34, AC-35) | 자동 | Mac·CI |
- 기준 PC: Windows 10/11 64비트, 4코어, 8GB, 내장 그래픽(요구 9.2). 측정 기록에 CPU·RAM·그래픽·OS·앱 버전·ACadSharp 버전을 함께 적는다. Mac 측정값은 "참고"로만 적는다.

## 9. 최근 실행 결과
| 일시 | 종류 | 명령 | 통과 | 실패 | 건너뜀 | 비고 |
|---|---|---|---|---|---|---|
| **2026-12-25 (다듬기 F-55~F-58, 1.17)** | 합계 | `LOCKED_MODE=1 ./scripts/lint.sh && ./scripts/build.sh && ./scripts/test.sh` (Mac) | **1789** (Core 739 · Dwg 210 · Desktop 840) | 0 | 2 | 종료 0, 빌드 경고 0·오류 0. 건너뜀 2 = D-1.17-1·2 |
| 2026-12-25 (다듬기, 리뷰 수정 b9ec2dd 뒤) | 합계 | 같은 명령 (Mac, 팀장 실행) | **1799** (Core 740 · Dwg 219 · Desktop 840) | 0 | 0 | 종료 0, 빌드 경고 0. D-1.17-1·2 해결, 건너뜀 해제 |
| 2026-12-25 (다듬기 r1 수정) | 합계 | `LOCKED_MODE=1 ./scripts/lint.sh && ./scripts/build.sh && ./scripts/test.sh` (Mac) | **1799** (Core 740 · Dwg 219 · Desktop 840) | 0 | 0 | 종료 0, 빌드 경고 0. 리뷰 B1·R1·N1·Q1, D-1.17-1·2 수정 |
| **2026-12-24 (그리기 확장 F-48~F-51, 1.15)** | 합계 | `LOCKED_MODE=1 ./scripts/lint.sh && ./scripts/build.sh && ./scripts/test.sh` (Mac) | **1562** (Core 657 · Dwg 195 · Desktop 710) | 0 | 0 | 종료 0, 빌드 경고 0·오류 0. QA 보강 전 1539. Windows·ZWCAD·기준 PC 성능 미실행, 상세 1.15.4 |
| **2026-12-14 (손 도구 F-42, 0.5.0)** | 합계 | `./scripts/lint.sh` · `./scripts/build.sh` · `./scripts/test.sh` (Mac) | **1127** (Core 461 · Dwg 148 · Desktop 518) | 0 | 0 | 린트 종료 0, 빌드 경고 0·오류 0. 환경: Mac, Avalonia Headless. Windows·ZWCAD·기준 PC 성능은 미실행 |
| 2026-12-12 | - | (실행 없음) | - | - | - | 개발 전 계획 단계. 테스트 코드·테스트 프로젝트 없음. 픽스처 이동만 함(SHA-256 이동 전후 동일 확인) |
| 2026-12-13 (기준 실행) | 단위 Core | `./scripts/test.sh` (Release, Mac) | 250 | 0 | 0 | 실행 전 기준값 |
| 2026-12-13 (기준 실행) | 통합·왕복 Dwg | 같음 | 97 | 0 | 0 | |
| 2026-12-13 (기준 실행) | UI Headless Desktop | 같음 | 163 | 0 | 0 | |
| **2026-12-13 (QA 보강 후 최종)** | 단위 Core | `./scripts/test.sh` (Release, Mac, .NET 10) | **253** | 0 | 0 | +3: AC-62 정답 쌍 시험 |
| 2026-12-13 | 통합·왕복 Dwg | 같음 | **97** | 0 | 0 | 변경 없음(AC 라벨 1건 정정) |
| 2026-12-13 | UI Headless Desktop | 같음 | **182** | 0 | 0 | +19: AC-16·18·28·29 시험 16, 보안·아키텍처 3. 잘못 붙은 AC 라벨 약 50건 정정(9.2절) |
| 2026-12-13 | **합계** | | **532** | **0** | **0** | 환경: Mac mini(Darwin 25.6), Avalonia Headless. Windows 실제 창·ZWCAD·기준 PC 성능은 실행하지 못함(10절). PerfTests는 콘솔 앱이라 이 명령에서 제외 |
| 2026-12-13 (새 기능 QA) | Core·Dwg·Desktop | `LOCKED_MODE=1 ./scripts/lint.sh && ./scripts/build.sh && ./scripts/test.sh` | **370 / 129 / 340 = 839** | 0 | 0 | 새 편집 기능·구역 줌·막대 15단추 포함(AC-121~176). AC별 결과·계획과의 차이·N-D10 수정 전 코드 실패 확인·성능 참고 값은 `docs/test-results-more-edit-tools.md`. 위 합계 532는 이 기능 이전 값 |
| 2026-12-13 | 커버리지 | (측정 못 함) | - | - | - | `coverlet`이 `Directory.Packages.props`·시험 프로젝트에 없고 `src/`·빌드 파일 소유 밖이라 추가하지 않았다. 측정하려면 `coverlet.collector` 패키지(+lock) 추가가 필요하다(팀장 결정) |

### 9.1 발견한 결함
| 번호 | 내용 | 심각도 | 재현 | 관련 AC·파일 | 담당 |
|---|---|---|---|---|---|
| (이번 실행에서 구현 결함 없음) | 모든 자동 시험 통과. 시험 코드의 AC 라벨 오류는 9.2절 | - | - | - | - |
| D-1.15-1 (2026-12-24, **해결** 2026-12-24: 작업 도면 창을 열기 전 진행 중인 원·호 명령을 취소. 재현 시험 `S14_AC405_AC413_OpeningWorkWindow_…` 수정 전 실패 2건·수정 후 통과) | 방식 기억을 주 창과 작업 도면 창이 공유하는데, 원·호 명령 진행 중 편집 메뉴의 "새로 그려서 만들기"(명령을 취소하지 않음)에서 방식을 바꾸면 주 창의 진행 단계와 방식이 어긋난다. 예: 3점 원 첫 점 뒤 2점으로 바뀌면 둘째 점에서 2점 원이 생긴다. 패널·안내 갱신 알림도 없다 | 낮음 | 임시 시험에서 공유 기억 값을 직접 바꿔 재현(작업 창 조작까지는 재현하지 않음) | AC-405·413, `EditController.Draw.cs`, `MainWindowViewModel.Edit.cs` `RunDrawSymbolAsync` | frontend-dev |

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
| 6-2 | 새 편집 도구 ZWCAD 2024 확인(체크 H4-1·H4-2·H4-4·H4-5·H4-6, 호·회전·색선종류·치수 색): 절차·기록표 `docs/spikes/human-check-sp7-sp10.md`. 시험 연결 N-M01~N-M06(1.7.6절). 원본 목록 `docs/handoff.md` 8절(H4 항목 추가 필요 `[요청]`) | N-M01~N-M06 | 회사 PC |
| 6-3 | 화면 언어(F-40) Windows 확인 5항목(전환 p95·메모리·글리프·배율·팝업)과 영어 번역 훑기·첫 실행 OS 언어·엑셀 CSV. 시험 연결 L-M01~L-M08(1.8.4절). 원본 목록 `docs/handoff.md` 8절(devops가 갱신) | L-M01~L-M08 | Windows PC |
| 6-4 | POINT·SOLID(F-46) ZWCAD 2024 열림·DWG TRACE·PDMODE 표식 육안·기준 PC 성능(점 5만·솔리드 2만). 원본 목록 `docs/handoff.md` 8.10절(97~104번) | AC-355, AC-345, AC-357 | 회사 PC |
| 7 | auto-dev-log의 가정 ①~⑧과 비교 결정(색·선종류만 바뀐 객체를 변경으로 볼지 등) 검토 | - | 사람 |

## 11. 변경 이력
| 날짜 | 변경 내용 | 사유 |
|---|---|---|
| 2026-12-25 | **사용 설명서(F-59) 시험 절 추가(auto dev).** AC-500~503 매핑, 리뷰 r1의 메뉴 연결·창 단추 시험 2건 | 리뷰 `docs/reviews/feature-manual-r1.md` R3·R4 |
| 2026-12-25 | **다듬기 시험 실행·보강(1.17절, auto dev).** AC-461~499 매핑, 퇴화 기하·Undo/Redo 뒤 저장·레이어 상태·도구 전환 시험 추가, "Nineteen" 시험 이름 정정. 결함 D-1.17-1·2 기록. 제품 코드 변경 없음 | 팀장 지시(F-55~F-58) |
| 2026-12-24 | **그리기 확장 실행(1.15.4절).** 전체 1562개 통과, 시험 23건 보강, 결함 D-1.15-1(낮음) 기록. 제품 코드 변경 없음 | QA 실행 단계 |
| 2026-12-24 | **그리기 확장 시험 계획 추가(1.15절, auto dev, 계획만).** AC-390~424 35개 전부 매핑, 기존 시험 영향(단추 17→19, 도움말 31→34행), 사람 확인 항목. 5절 회귀 행 추가. 시험 코드·실행 결과 없음 | 팀장 지시(F-48~F-51) |
| 2026-12-23 | **POINT·SOLID 시험 추적 추가(1.13절, auto dev, devops 2차).** AC-342~366 25개를 Core·Dwg·Desktop `PointSolid*` 시험에 매핑. 수동 1개(AC-355), 부분 1개(AC-345 DXF만), 사람 확인 목록은 handoff 8.10절 97~104번. 시험 코드 변경 없음 | devops 2차(F-46) |
| 2026-12-23 | **앱 자체 파일 창 시험 추적 추가(1.12절, auto dev, devops 2차).** AC-325~341 17개를 Core `FileBrowsingTests.cs`·Desktop `FileDialogTests.cs`에 매핑. 자동 시험 이름 있음 15개(AC-334 간접), 부분 1개(AC-337 Tab 순서 없음), 수동 1개(AC-338). 시험 코드 변경 없음 | devops 2차(F-45, 0.6.1) |
| 2026-12-24 | **레이어 필터 시험 추적 추가(1.14절, auto dev, devops 2차).** AC-367~389 23개를 `LayerFilterTests.cs`(Desktop Headless)와 `LayerVisibilityBatchTests.cs`(Core)에 매핑. 시험 코드 변경 없음 | devops 2차(F-47) |
| 2026-12-14 | **손 도구 시험 추적 추가(1.10절, auto dev, devops 2차).** AC-257~282 26개를 `HandToolTests.cs`(Headless 18개 메서드)에 매핑. 자동 태그 21개, 미시험 3개(268·279·280), 사람 확인 2개(262 커서·277 성능). 시험 코드 변경 없음 | devops 2차(F-42) |
| 2026-12-13 | **끌어서 이동 시험 추적 추가(1.9절, 마무리 문서 동기화).** AC-243~256 14개를 `DragMoveTests.cs`(Headless 22개)에 매핑, 사람 확인 항목을 handoff 8.6절 61~65번으로 연결. 시험 코드 변경 없음 | devops 2차(F-41) |
| 2026-12-13 | **화면 언어 선택 시험 계획 추가(auto dev, 계획만).** 1.8절 신설: AC-177~AC-198 22개 전부 매핑(자동 51개: 단위 23·Headless 28, 사람 확인 8개 L-M01~L-M08), 한국어 문구 단정 AC 48개 영향 목록과 한국어 고정 방침(1.8.5), 시험 데이터·`Harness` 언어 지정·스파이크 `SP-11` 코드 이식 방침(1.8.6), 구현 단위 ①②③ 배분(1.8.7), 테스트 ID 요청(1.8.8). 5절 회귀 행·0.1절·10.2절 요약 추가. AC-1~176 시험·결과 변경 없음 | 팀장 지시(auto dev), requirements F-40·Q-31, architecture 5.10, ui-guide 4.0.2·9.2·11.7·12 |
| 2026-12-13 | **새 편집 기능·구역 줌 시험 계획 추가(auto dev, 계획만).** 1.7절 신설: AC-121~AC-176 56개 전부 매핑(시험 110개: Core 30·Dwg 18·Desktop 52·성능 2·수동 8), 구현 단위별 배치표, 새 픽스처(FX-ROT 등, H4 파일 재사용 구분), AC 추적표, `[가정]`·어긋남. 0.1·5·4-1·7·8.1·10.2절에 한 줄씩 추가. AC-1~120 시험·결과는 변경 없음 | 팀장 지시(auto dev), requirements 6.4, architecture 5.4.1·5.7.1·15.1 |
| 2026-12-13 | **QA 실행·검증 단계.** 전체 시험 실행(Core 250·Dwg 97·Desktop 163 기준값, 보강 후 253·97·182 전부 통과), AC와 시험 코드 대조(1.6절), Desktop 시험의 잘못된 AC 라벨 정정(9.2절), AC-16·18·28·29·62 시험과 보안·아키텍처 시험 3개 추가, FX-HANDSEED-BAD를 AfterRead 시뮬레이션 방식으로 정정(6.1·7절), 실행 결과·결함·수동 항목 최신화(9·10절), 상태를 완료(Mac 자동 시험 기준, 수동 항목 대기)로 변경 | 팀장 지시(auto dev) |
| 2026-12-12 | 최초 작성: 유효 AC 96개 매핑(폐기 AC 제외, AC-105·106 포함), 실패 경로·경계값, Core 계약 테스트, Headless 흐름, 테스트 ID 요청, 회귀 세트, 픽스처 목록(제작 필요 포함), 성능 측정 방법, 수동 확인 목록 M-1~M-8 | 개발 전 테스트 계획 |
| 2026-12-12 | architecture 승인 후 보완 반영: 1.5절 설정 복원 검증(화면 밖 창 위치, 패널 너비 자르기, 잘못된 필드만 기본값), 스냅 끝점·중점 기본값, S-5 Probe 인라인 오류·[비교] 활성 조건, 메모리 예산 분기(유지 / 닫기 확인 / 저장 확인 선행) | 팀장 지시, architecture 5.2·5.8·9.1 |
| 2026-12-12 | ui-guide 승인 후 보완(fbf65e6) 반영: S-5 `inline.*` 문구별 시험, 메모리 예산 분기를 `confirm.closeViewForCompare` / `…Unsaved`(저장 확인 합친 대화상자, 저장 실패 시 S-5) 기준으로 재작성, AutomationId 요청 추가, 열린 질문 T-17~T-19 | ui-guide 보완, 팀장 재지시 |
| 2026-12-12 | 저장소 루트 `dwg/`의 파일을 `tests/fixtures/sample/`, `tests/fixtures/generators/make-sample/`로 이동, 출처를 `tests/fixtures/README.md`에 기록 | 팀장 지시(사람 승인된 진행) |
| 2026-12-12 | **요구 변경 2건·스파이크 SP-1·SP-2 결과 반영.** (1) AC-78 수정: 이전 "원본 버전으로 저장·WritableVersions 전부"(AC1015·AC1018 저장을 가정) 케이스를 AC1021 이상 4개 기준으로 교체(`AC78_Save_SourceVersionWritable_SavedInSameVersion` 등을 새 이름으로 대체, 이전 이름 `AC78_Save_SourceNotWritable_NeedsVersionChoice`·`S7_AC78_VersionDialog_DefaultIsDefaultSaveVersion`은 AC-107·AC-78 새 시험으로 흡수). AC-83 왕복의 저장 대상에서 AC1015·AC1018 제외. (2) 신규 AC-107~AC-114 시험(1.4-1절), 유효 AC 96 → 104개. (3) 1.5절 d(임시 ID·핸들 대응표), e(어댑터 매핑 순서·`*D`·VIEWPORT 분리), f(읽기 전용 불변: `CadDocument` 객체 수·핸들·HandleSeed·원본 해시·수정 일시), g(세션 오염 `SessionCorrupted`와 `Add` 예외 주입 방법) 추가. AC-91 시험을 임시 ID 기준으로 수정. (4) 2.1·2.2·2.4 추가(저장 형식 목록, 읽기 전용 비활성, 오염 연타), 4-1 AutomationId를 ui-guide 12절 이름으로 교체·추가(`S7.Version.*` → `S7.SaveVersion.*` 등)와 테스트 가능성 요청 #6·#7, 5절 회귀 3행, 6.1 픽스처(FX-KOREAN-LEGACY·FX-HANDSEED-BAD, 제작 필요)·FX-KOREAN·FX-VERSIONS 설명 수정, 7절 위험 6행, 수동 M-9~M-11, M-1·M-3·M-8 보강. (5) SP-1·SP-2 사실 반영: 구형 한글 파일은 ACadSharp로 못 만듦(사람 ZWCAD), 핸들은 `Add`로만 부여되어 Core가 지정 못 함(AC-91 시험), 읽기는 AC1015~AC1032 전부 확인됨, 저장 대상 AC1021 이상, ZWCAD 열림은 사람 확인 대기 | 요구 변경(requirements 2026-12-12), architecture 3.3·3.4·5.2·5.3·13절, ui-guide 12절, SP-1·SP-2 결과 |
| 2026-12-25 | 정확히 찍기 실행·보강: 1.16절(AC-435~460 매핑), 경계값·화면 간 시험 추가, N-U02 갱신과 AC-432~434 반영(PR #14 리뷰 R2). lint·build·test 통과(Core 687, Dwg 195, Desktop 807). |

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
