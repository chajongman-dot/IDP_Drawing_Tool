# 새 기능 시험 결과: AC별 표 (F-40 화면 언어 선택, AC-177~AC-198)

상태: 완료(Mac 자동 시험 기준). 실행 2026-12-13, 브랜치 `feature/i18n-language`, auto dev. 이 문서는 AC-177~AC-198 22개의 **실제 실행 결과**만 적는다(계획은 `docs/test-plan.md` 1.8절). 사람 확인 항목의 원본은 `docs/handoff.md` 8절 한 곳이고 여기에는 시험 ID 링크만 둔다.

## 0. 시험 한계 (먼저 읽을 것)
- 모든 자동 시험은 **Mac mini의 Avalonia.Headless**에서 실행했다. 실제 Windows 창·글꼴·배율(100/150/200%)·팝업·메모리 분해능·엑셀·OS 표시 언어는 **측정하지 않았다**(L-M01~L-M08, 미검증).
- **영어 번역 품질**(용어표 일치, 어색한 문구)은 자동 시험이 판정하지 못한다. 시험은 키 누락 0·자리표시자 일치·한국어 복사 의심 목록만 본다. 사람(영어 가능자)이 확인한다(L-M06).
- 1초 이내(AC-178) 판정은 Mac 기준이다. Windows 값은 L-M01에서 사람이 잰다.
- 실행하지 않은 것은 통과로 쓰지 않았다. 계획에 있으나 시험 코드가 없는 항목은 4절에 따로 적었다.

## 1. 실행 요약
- 명령: `LOCKED_MODE=1 ./scripts/lint.sh && ./scripts/build.sh && ./scripts/test.sh`(Release, .NET 10). 종료 코드 0, 경고·오류 0. 근거 TRX: `artifacts/test-results/*_18_11_3*_net10.0*.trx`(3개).
- 시험 1개를 보강했다(L-U17, 4절). 보강 전 첫 실행은 923(Core 377·Dwg 138·Desktop 408) 전부 통과, 보강 뒤 재실행 924 전부 통과.

| 프로젝트 | 통과 | 실패 | 건너뜀 | 합계 |
|---|---|---|---|---|
| IdpDrawingTool.Core.Tests | 377 | 0 | 0 | 377 |
| IdpDrawingTool.Dwg.Tests | 138 | 0 | 0 | 138 |
| IdpDrawingTool.Desktop.Tests | 409 | 0 | 0 | 409 |
| **합계** | **924** | **0** | **0** | **924** |

- 언어 시험(`Plan` 태그 `L-U`·`L-H`): 메서드 50개(LanguageTests 23, I18nDictionaryTests 19, LayoutTests 12 + L-H16 Theory 2케이스 포함), 전부 통과.
- 커버리지(줄 수)는 측정하지 않았다(coverlet 미도입, 기존 결정과 같음).
- **L-H28 한국어 회귀 = 위 전체 실행**: 기존 AC-1~AC-176 시험은 한국어로 고정된 `Harness`로 그대로 돌고 전부 통과했다. 따옴표 안 한국어 문구를 단정한 AC 48개(test-plan 1.8.5)의 회귀는 이 통과가 근거다(별도 영어 상태 단정 시험은 없다).

## 2. 집계 (AC 22개)
| 결과 | 개수 | 뜻 |
|---|---|---|
| 통과 | 17 | 연결된 자동 시험이 있고 전부 통과. 일부는 사람 확인(L-M)이 **병행**으로 남는다(마지막 열) |
| 통과, 단 계획 항목 일부 시험 없음 | 5 | AC-179·185·189·192·197: 자동 시험은 통과하나 계획된 일부 확인이 시험 코드에 없다(4절) |
| 사람 확인 필요(단독) | 0 | 자동 시험이 하나도 없어 사람만 판정하는 AC는 없다 |
| 자동 시험 없음 | 0 | |
| 실패 | 0 | |

판정 규칙 `[가정]`: 결과는 시험 메서드의 TRX 결과로 정했다. L-M(Windows·사람) 항목이 남아도 자동으로 확인 가능한 부분이 통과면 "통과"로 두고 마지막 열에 L-M을 적었다(근거: 일부만 사람 확인인 AC를 "사람 확인"으로 몰면 자동 시험이 확인한 사실이 가려진다). L-M은 모두 **미검증**이다.

## 3. AC별 결과표
시험 ID는 test-plan 1.8.2·1.8.3 번호. 메서드 이름은 줄여 적었다(`Plan` 태그로 코드에서 찾는다: `grep 'Plan", "L-H05'`). 클래스: LanguageTests=LT, I18nDictionaryTests=DT, LayoutTests=YT.

| AC | 요약 | 연결된 시험 ID와 메서드 | 결과 | 근거 | 사람 확인(L-M) |
|---|---|---|---|---|---|
| AC-177 | 상단 오른쪽 언어 컨트롤, 모든 화면, 1024×680 | L-H01 `LT.S4_AC177_LanguageControl_AtMenuRowRightEnd…`, L-H22 `YT.S6_AC192_Layout1024x680_…`(AC-177 태그) | 통과 | S-1·S-4·S-6에서 같은 위치·크기·겹침 없음, 영어 레이아웃 시험이 컨트롤 보임을 같이 확인 | L-M04 |
| AC-178 | 앱 재시작 없이 전환, 1초, 10왕복 | L-H05 `LT.S4_AC178_OpenMenuAndTooltip…`, L-H03 `YT.S6_AC178_SwitchToEnglish_NoKoreanLeft_AndSwitchTimeUnderOneSecond`, L-H04 `YT.S6_AC186_TenRoundTrips…`(AC-178 태그) | 통과 | 영어 전환 후 한국어 잔존 0, Mac 전환 시간 1초 이내, 10왕복 오류·인스턴스 변경 0. 메모리 1MB는 Mac에서 판정 불가 | L-M01, L-M02, L-M05 |
| AC-179 | 대화상자 전부 선택 언어 | L-H06 `LT.S8_AC198_SettingsOpenWhileSwitching…`(AC-179 태그), L-H07 `DT.S3_AC183_ModalOpenedAfterSwitch…`(AC-179 태그), L-U05·06·10(키 존재, AC-188) | 통과(공백) | S-8을 연 채 전환, 오류·확인·저장오류 대화상자 문구 영어/한국어 확인. 이동·복사·회전·원·호 값 입력, S-7, S-12, 글꼴 대체 현황, 비교 설정 대화상자를 영어로 **띄워 본 시험은 없음**(키 존재만 확인됨) | L-M06 |
| AC-180 | 표시 중 안내 즉시 갱신 | L-H05, L-H08 `LT.S4_AC180_ShownNoticeAndStatus_AreRedrawn…`, L-U20 `LT.S0_AC180_LocalizedText_FollowsCurrentLanguage…`, L-U08 `DT.S0_AC180_Xaml_ComboBoxItem_MustNotUse…` | 통과 | 알림 띠·상태 안내가 새 언어로 다시 그려짐, 닫힌 콤보 퇴행 방지 | L-M05 |
| AC-181 | 설정 저장·복원·잘못된 값·쓰기 실패 | L-U12 `LT.S0_AC181_Settings_SaveRestore_InvalidValues…`, L-H19 `LT.S1_AC181_RestartKeepsChoice…` | 통과 | 재시작 시뮬레이션에서 선택 유지, 잘못된 값은 OS 규칙, 쓰기 실패 시 선택 유지·알림 | - |
| AC-182 | 첫 실행 OS 언어 규칙 | L-U11 `LT.S0_AC182_Resolve_SavedValueWins…`(10케이스), L-U12, L-H19 | 통과 | `ko`/`ko-KR`→한국어, 그 밖→English, 저장값 우선, 고르기 전 미저장 | L-M07 |
| AC-183 | 번역 범위, 도면 데이터 불변 | L-U20, L-U06 `DT.S0_AC188_ConcatenatedKeys…`(AC-183 태그), L-H07, L-H16 `YT.S4_AC183_DrawingData_IsUnchanged…`(2케이스), L-H26 `YT.S3_AC195_ErrorScreen…`(AC-183 태그) | 통과 | 한글·영어 도면 데이터가 전환 전후 화면·저장 파일에서 동일, 인자(레이어·파일 이름) 비번역 | L-M06 |
| AC-184 | 비교 결과 용어 언어 추종, 판정 불변 | L-U15 `DT.S6_AC194_Csv_SameStructureBothLanguages…`, L-U16 `DT.S0_AC184_KoreanLocalizedFormatter_EqualsCore…`, **L-U17 `DT.S6_AC184_SamePair_ComparedInBothLanguages…`(이번에 추가)**, L-H15 `DT.S6_AC184_LanguageSwitch_KindNamesFiltersAndRows_Refresh…`, `YT.S6_AC186_DiffListScrollPosition…`(AC-184 태그) | 통과 | 같은 도면 쌍을 두 언어로 비교해 번호·종류·핸들·레이어·좌표·건수·순서가 같음, 한국어 서식 출력은 Core와 동일 | - |
| AC-185 | 작업·모달 중 전환, 상태 무영향 | L-H12 `LT.S4_AC185_SwitchWhileSaving…`, L-H13 `LT.S3_AC185_WhileModalDialogIsOpen_…`, L-H11 `LT.S4_AC186_StateIsUnchanged_…`(진행 중 편집 단계 포함) | 통과(공백) | 저장 중 전환 시 컨트롤 활성·결과 메시지가 현재 언어. L-H13은 모달이 주 창의 소유 창이고 닫은 뒤 후속 안내가 선택 언어임을 확인. **모달 중 주 창 입력이 실제로 막히는지는 확인하지 않음**(시험 주석: 플랫폼 계약, 사람 확인) | L-M05 |
| AC-186 | 상태·창·열린 파일 유지 | L-H11 `LT.S4_AC186_StateIsUnchanged_KoEnKo…`, L-H04, L-H11(S-6) `YT.S6_AC186_DiffListScrollPosition…`, `DT.S6_AC184_…`(AC-186 태그) | 통과 | 선택·Undo·배율·창·열린 파일·차이 선택·스크롤 위치가 한→영→한 후 동일 | - |
| AC-187 | 누락 번역 0, 자리표시자, 대체 동작 | L-U01 `DT.S0_AC187_KeySets_AreIdentical…`, L-U02, L-U03, L-U04, L-U09 `LT.S0_AC187_MissingEnglishKey_FallsBack…` | 통과 | 두 사전 키 집합 일치(양방향), 영어 값 비지 않음, 자리표시자 일치, 복사 의심은 목록 출력, 키 하나 빼면 한국어 대체 | L-M06 |
| AC-188 | 코드·XAML 키 전부 존재, 키 이름 비노출 | L-U05, L-U06, L-U07, L-U10 (`DT.S0_AC188_…` 4개) | 통과 | 코드·XAML·연결 키·enum 순회 모두 두 사전에 존재, `StaticResource` 문구 참조 0 | - |
| AC-189 | 접근성 이름·툴팁·키보드·`Alt+L` | L-H02 `LT.S4_AC189_LanguageControl_Accessibility_Keyboard…`, L-U19 `DT.S0_AC189_AccessKeys…`, L-U23 `LT.S0_AC189_LanguageLabels_AreConstants…` | 통과(공백) | 접근성 이름·툴팁·선택 표시(●)·←→ 이동·`Alt+L` 포커스만 이동, 액세스 키 중복·`L` 미사용 확인. **기존 메뉴 `Alt+F` 동작 불변, Space/Enter 변경은 시험 없음** | - |
| AC-190 | AutomationName 변경, AutomationId 불변 | L-H09 `LT.S4_AC190_AutomationIdSet_IsSameInBothLanguages…`, L-H10 `DT.S4_AC190_EditBar_NamesAndTooltips…`, L-H27 `DT.S6_AC192_ToolbarAliases…`, L-H03 | 통과 | ID 집합이 두 언어에서 같고 기준 목록 포함, 편집 도구 막대 이름·툴팁 영어, 도구 모음 별칭은 툴팁·접근성 이름이 정식 용어 | L-M05 |
| AC-191 | UI 글꼴·기호·줄 높이 | L-H23 `LT.S4_AC191_LineHeight_DoesNotJump…`, L-H25 `YT.S0_AC191_StatusSymbolsAreVectorIcons…`·`YT.S4_AC191_LockedAndFrozenLayers_ShowVectorIcons…`, L-H24 `YT.S6_AC191_Screenshots_BothLanguages…` | 통과 | `FontUi` 적용, 기호 문자가 벡터 아이콘으로 대체, 줄 높이 점프 0, 스크린샷 생성 확인. Mac 대체 글꼴 기준이며 실제 Segoe UI·맑은 고딕의 글리프는 미확인 | L-M03 |
| AC-192 | 1024×680 영어 레이아웃 | L-H22 `YT.S6_AC192_Layout1024x680_…`·`…Toolbar_FitsAvailableWidth…`·`…NoFixedWidthOnTextControls…`·`…StatusMessageAndDropHint_TrimOrWrap…`, L-U18 `DT.S0_AC192_LengthBudgets…`, L-H27, L-H24 | 통과(공백) | 영어에서 한국어 기준선 대비 새 클립·겹침·스크롤 0, 도구 모음 폭 맞음, 길이 예산 통과. 레이아웃 감사 대상 화면은 S-1·S-4·S-6·S-5·S-8(범주별)·S-11(탭별)·S-3뿐이다. **S-7·S-9·S-10·S-12는 영어 레이아웃 시험이 없다** | L-M04 |
| AC-193 | 소수점 `.`, 날짜, 문화권 불변 | L-U14 `LT.S0_AC193_Formats_AreFixed…`, L-H20 `LT.S4_AC193_ScreenFormats_UseDotDecimal…` | 통과 | `de-DE` 프로세스 문화권에서도 두 언어 서식 동일, `Set`이 문화권을 바꾸지 않음 | - |
| AC-194 | CSV 구조 불변, 머리글·종류 이름 선택 언어 | L-U15, L-U16, L-H21 `DT.S6_AC194_ExportPath_UsesSelectedLanguage…` | 통과 | 한국어 CSV는 기존과 바이트 동일, 영어 CSV는 BOM·열 수 동일, 머리글·종류 영어, 레이어·핸들·좌표 원본 | L-M08 |
| AC-195 | 로그·ErrorCode·설정 키 불변, S-3 상세 원문 | L-U22 `LT.S0_AC195_Log_HasOnlyLanguageCodeField…`, L-H26 `YT.S3_AC195_ErrorScreen_UserTextFollowsLanguage…` | 통과 | 사용자 문구만 언어 추종, 기술 상세·코드·로그는 불변 | - |
| AC-196 | 오프라인, 새 파일·도면 변경 없음 | L-U21 `LT.S0_AC196_CoreAndDwg_DoNotReferenceDesktop…`, L-H17 `LT.S4_AC196_Switching_DoesNotTouchDrawingFiles…` | 통과 | 전환 경로에 네트워크·`File.Create` 사용 없음, 전환 전후 도면 파일 해시 동일·설정 외 새 파일 0 | - |
| AC-197 | 읽기 전용·저장 불가·배치·S-6·S-1에서도 전환 | L-H14 `LT.S4_AC197_ReadOnlyDrawingAndCompare_CanSwitch…` | 통과(공백) | 읽기 전용 도면·비교 화면에서 전환되고 사유 문구가 새 언어, 읽기 전용 상태 불변, 창 제목·배지도 새 언어. **저장 불가 상태·배치 탭은 시험 없음**(S-1 전환은 L-H19 재시작 시험이 간접 확인) | - |
| AC-198 | S-8 항목 ↔ 상단 컨트롤 동기화 | L-U13 `LT.S0_AC198_SetSameLanguage_NoEventNoSaveNoDictionaryChange`, L-H06, L-H18 `LT.S8_AC198_ControlAndSettingsItem_SyncBothWays…` | 통과 | 양방향 즉시 동기, 같은 값 재선택 무변화, 모달 중 변경이 즉시 저장됨 | - |

## 4. 계획에는 있으나 시험 코드가 없는 항목
| 계획 ID | 내용 | 관련 AC | 처리 |
|---|---|---|---|
| L-U17 | 같은 도면 쌍을 두 언어로 비교해 차이 목록 동일 | AC-184 | **이번에 추가·통과**(`DT.S6_AC184_SamePair_ComparedInBothLanguages_…`). 추가 전에는 시험 없음 |
| L-H22 일부 | S-7(저장 버전)·S-9·S-10·S-12(색·선종류) 영어 1024×680 레이아웃 | AC-192 | **시험 없음.** 감사 화면 목록에 없다. 추가하려면 해당 대화상자를 만드는 시험 하네스가 필요해 이번에는 보강하지 않았다 |
| L-H07 일부 | 이동·복사·회전·원·호 값 입력, S-7, S-12, 글꼴 대체 현황, 비교 설정·내보내기 대화상자를 영어로 띄워 문구 확인 | AC-179 | **시험 없음**(키 존재는 L-U05·06·10이 보장, 화면 표시는 미확인) |
| L-H13 일부 | 모달 중 주 창 입력이 실제로 막히는지 | AC-185 | **시험 없음**(소유 관계만 확인, 시험 주석대로 사람 확인 대상) |
| L-H02 일부 | 기존 메뉴 액세스 키(`Alt+F` 등) 동작 불변, Space·Enter로 언어 변경 | AC-189 | **시험 없음**(`Alt+L`·방향키만) |
| L-H14 일부 | 저장 불가(세션 오염 시뮬레이션)·배치 탭에서 전환과 사유 문구 | AC-197 | **시험 없음**(읽기 전용 도면·S-6만 확인) |
| L-H28 | 한국어 고정 회귀 | 177~198 전반 | 별도 시험이 아니라 전체 실행(1절). 통과 |
| L-H03·L-H04 | 메모리 1MB, Windows 1초 | AC-178 | Mac 자동 판정 불가 → L-M01·L-M02 |

보강한 시험: L-U17 1개(`tests/IdpDrawingTool.Desktop.Tests/I18nDictionaryTests.cs`). 제품 코드(`src/`)는 수정하지 않았다.

## 5. 한국어 문구 단정 AC 48개 회귀
언어를 한국어로 고정한 `Harness`에서 기존 시험 전체(Core 377·Dwg 138·Desktop 409 중 언어 시험 외 전부)가 통과했다. 영어 상태에서 이 48개 AC의 문구를 다시 단정하지는 않는다(방침상 한국어가 기준 언어, 영어 문구는 L-U01~L-U03·L-H10·L-H27이 키 단위로 확인).

## 6. 사람 확인 항목(미검증)
원본은 `docs/handoff.md` 8절이다(여기서는 수정하지 않음). 계획 시험 ID: L-M01(Windows 1초), L-M02(메모리), L-M03(실제 글꼴 기호), L-M04(배율·1024×680 전 화면), L-M05(열린 팝업·내레이터), L-M06(영어 번역 품질·시나리오 1회), L-M07(OS 언어별 첫 실행), L-M08(영어 CSV 엑셀 열기). 전부 **미검증**, 실행 위치는 Windows PC(L-M06은 영어 가능한 사람). 4절의 시험 없음 항목 중 모달 입력 차단은 사람 확인 후보로 handoff 8절에 넣을지 팀장 판단이 필요하다.

## 7. 결함·열린 질문
- 결함: 이번 실행에서 실패한 시험은 없고 제품 결함을 발견하지 못했다.
- 열린 질문 1: 저장 불가·배치 탭 전환 시험(AC-197)과 모달 입력 차단 시험을 추가할지(저장 불가 시뮬레이션 하네스가 이미 있으면 qa-tester가 보강 가능).
- 열린 질문 2: S-7·S-9·S-10·S-12 영어 레이아웃과 값 입력 대화상자 영어 표시 시험을 추가할지(frontend-dev가 하네스에서 대화상자를 만드는 방법을 알려 주거나 qa-tester가 시간을 더 쓰면 됨). 지금은 L-M04(Windows 사람 확인)가 유일한 근거다.
