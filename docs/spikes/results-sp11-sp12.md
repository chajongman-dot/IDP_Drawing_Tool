# SP-11·SP-12 결과: 화면 언어 전환 갱신 범위·영어 레이아웃 (F-40)

상태: **SP-11 부분 통과(전환 방식 채택 가능, 갱신 안 되는 지점 목록 확정, 메모리 기준은 판정 불가), SP-12 부분 통과(대화상자 통과, S-6 도구 모음·상태 표시줄·S-11 표는 조건부)** (auto dev, 사람 미승인)

- 일시 2026-12-13, 실행자 frontend-dev(auto dev). 환경: macOS 26.6.2 arm64 M4, .NET 10.0.16, Avalonia 11.3.23 Headless+Skia(실제 렌더). **Windows 기준 PC 아님, Segoe UI·맑은 고딕 없음**(기본 글꼴 Helvetica, 한글은 Apple SD Gothic Neo 대체).
- 코드: `spikes/SP-11-i18n-switch/`(제품 `MainWindow`·VM·대화상자를 수정 없이 참조, 제품 tests의 `Harness`를 링크). 재실행 `cd spikes/SP-11-i18n-switch && dotnet test`. 원 데이터 `spikes/reports/sp11-*.md`, `sp12-layout.md`, `sp12-glyphs-fonts.md`. 스크린샷 `docs/spikes/sp11-screenshots/`, `docs/spikes/sp12-screenshots/`(ko·p20·p25·real·short).
- 제품 `src/`·`tests/` 수정 0. `./scripts/lint.sh` OK, `./scripts/build.sh` OK(경고 0, 오류 0).
- 방법상 한계(가정): 영어 사전은 시험용(키 앞에 `EN:` 접두, 또는 의사 영어). `StringTable` 교체는 제품 `Strings.Cache`를 리플렉션으로 비우는 것으로 대신했다(조회 결과는 같다). 영어 번역은 정식이 아닌 SP-12 임시 번역(119키).

## SP-11 판정

| 기준 | 결과 | 판정 |
|---|---|---|
| 덧씌움 순서 | `MergedDictionaries`에 **나중에 추가한 쪽이 이김**(실측). 맨 앞(한국어보다 먼저)에 넣으면 한국어가 이김 → 영어 사전은 반드시 끝에 추가. 영어에 없는 키는 한국어로 나옴. 같은 자리 교체(`md[i]=…`)는 변경 통지 1회, Remove+Add는 2회(중간 한국어, 렌더 전이라 안 보임). 열린 메뉴·툴팁·컨텍스트 메뉴·AutomationName이 모두 갱신됨 | 통과 |
| 대안(단일 사전 641키 덮어쓰기) | S-1에서 한 방향 평균 263ms, p95 941ms | 기각(덧씌움 교체가 1~5ms) |
| 전환 p95 ≤ 1초 | 프레임 완료까지 p95: S-4(선 2만) 20.7ms, S-6 1,000건 14.2ms, S-6 50,000건 106ms(40회씩). 가상화 행 시제품 5만 행 21ms | 통과(Mac 실측, Windows 미측정) |
| 10왕복 메모리 ≤ 1MB | `GC.GetTotalMemory`가 잡음 ±2~4MB(문구와 무관한 빈 사전 교체 대조군도 같은 톱니). 10왕복 +1.9/+3.7/+4.3MB, 50왕복 +3.6/+0.1/+5.5MB로 단조 증가 없음, 200왕복 기울기 −18~+12KB/왕복(톱니). 약한 구독 시제품: 500개 중 GC 후 10(보관분)→해제 후 0 | **판정 불가(1MB 분해능 없음), 누수 증거 없음**. Windows에서 dotMemory 등으로 재측정 필요 |
| 상태 유지 | 창·VM 인스턴스 동일, 배율·중심·선택·Undo·변경 표시(*) 전후 동일 | 통과 |

### 갱신 안 되는 지점 (실측)
| # | 지점 | 원인 | 조치 |
|---|---|---|---|
| 1 | 창 제목 `WindowTitle` | `=>` 식이 아니라 `UpdateTitle()`가 값을 저장 하는 속성(architecture 5.10.2 가정과 다름) | `OnLanguageChanged`에서 `UpdateTitle()` 호출 |
| 2 | 상태 표시줄 `StatusMessage`, 알림 띠 `NoticeViewModel.Text`(`Strings.Get` 값 저장) | 문자열 보관 | `LocalizedText`(설계대로) |
| 3 | S-6 `DiffRow`(종류·객체·요약)·`LayerDiffRow`·`FilterChoice.Label`(필터 콤보 목록·선택 상자)·`FontChoice.Label` | 생성자에서 문구 저장 | 행은 enum+`Version` MultiBinding(아래), 콤보 라벨은 재생성 또는 `LocalizedText` |
| 4 | 대화상자 `Title`(코드 비하인드 `Title = Strings.Get`, 8곳: S5·S8·S11·S9·S7·S12·레이어·`model.Title`) | 한 번 대입 | 열려 있는 채 언어가 바뀌는 건 S-8뿐 → S-8·비모달 창만 `LanguageChanged`에서 재설정, 나머지는 닫고 다시 열면 새 언어 |
| 5 | `MainWindow.axaml.cs` `RebuildRecentMenu`의 "최근 목록 지우기" 항목 | 코드로 만든 `Header` | 언어 변경 때 재구성 |
| 6 | `MessageDialogModel`(제목·본문·단추) | 문자열 보관, 모달 | 허용(닫고 다시 열면 새 언어, 영어 상태에서 새로 연 것 확인) |
| 7 | `ComboBoxItem Content={DynamicResource}`의 **닫힌 선택 상자** | `SelectionBoxItem`이 값을 복사해 재선택 전까지 안 바뀜(실측). 제품에는 이 패턴이 없음(전부 `ItemTemplate`+VM 라벨) | ②에서 이 패턴 금지, 라벨은 VM 속성 갱신 |
| 8 | 닫힌 컨텍스트 메뉴 항목 `Header` | 트리에 붙기 전엔 `null`, **열릴 때 현재 언어로 해석**(열린 채 전환도 갱신 확인) | 문제 아님 |
| 9 | 캔버스 스냅 라벨(`CanvasLayers.cs` `Strings.Get`) | 코드 확인만(미시험). 캐시를 비우면 다음 프레임부터 새 언어 | 전환 직후 캔버스 `InvalidateVisual` |

갱신 확인(안전): `DynamicResource`(메뉴 닫힘·**열림**, 툴팁 **열린 채**, 컨텍스트 메뉴 열린 채, 템플릿 안 `s6.detail.title`, 비모달·**모달 열린 채**의 본문 문구), `AutomationProperties.Name`·UIA 피어 `GetName()`(`AutomationId` 98개 집합 전후 동일), `=>` 속성식(**캐시 비움 + `PropertyChanged("")` 둘 다 있어야**: 캐시만 비우면 TextBlock이 안 바뀜), VM 바인딩 툴팁(`BarSelectTip` 등, 통지 필요), 가상화 행 시제품(`Kind` enum + `LangVersion.Version` MultiBinding: 보이는 행·스크롤로 새로 만들어진 행 모두 새 언어, 선택 유지, 5만 행도 21ms). 행 단위 구독 불필요.
- **5.10.4 기대 수정**: "이미 열린 모달 안 문구는 바뀌지 않는다"는 틀림. 모달의 `DynamicResource` 문구는 **즉시 바뀐다**(S-8 열린 채 실측). 문구 혼재는 S-8에서 제목(#4)·콤보 라벨(#3)처럼 값으로 쥔 것만 남는다.
- ItemsSource 재설정 대안: 9~16ms, 하지만 **선택이 해제됨**(복원 코드 필요) → 쓰지 않음.
- 열린 메뉴 팝업 화면 캡처(`docs/spikes/sp11-screenshots/menu-open-after-switch-en.png`)로 그려진 글자가 바뀐 것 확인. 사람 확인(Windows 깜빡임·체감)은 못 함.

## SP-12 판정 (1024×680, 판정 건수는 한국어 기준선 대비)
방법: 의사 영어(한글 n자→영문 k·n자, 한글 외 글자·자리표시자·`…` 유지, 액세스 키 `_X`) k=1.5/2.0/2.5/3.0 + 실제 영어 119키(`real`) + 도구 모음 단축안(`short`) × 화면 12종(S-1, S-4 2상태, S-6, S-5, S-8 4범주, S-3 2종, S-11 3탭, S-7 2종, S-12, S-10 2종, S-9). 자동 판정은 `FormattedText` 자연 폭 대 할당 폭, 조상 클립, 겹침, 스크롤, 창 밖.

| 항목 | 결과 |
|---|---|
| 글자 폭 비(실측, 14px, Mac 글꼴) | 한글 1자 12.1px, 영어 1자 6.3~6.8px(0.52~0.56배). 글자 수 2.0배 ≈ 폭 1.12배, 2.5배 ≈ 1.40배. 실제 영어/한국어 폭 비 중앙값 1.24, 58개 중 24개가 1.3 초과, 최대 2.38(`비교`→`Compare`) |
| 메뉴 줄 | 폭 가용 876(=1024−언어 컨트롤 132−여백 8−간격 8) 대비 필요: ko 416, 2.0n 333, 3.0n 445, real 343. **언어 컨트롤은 모든 화면·변형에서 가려지지 않음**(여유 ≥ 431) |
| S-4 도구 모음 | 필요 ko 581, 2.0n 646, 3.0n 785, real 697 / 가용 1024 → 통과(3.0n도 여유 239) |
| **S-6 도구 모음(단추 11개)** | 필요 ko 870(여유 154), 2.0n 993(여유 31), **2.5n 1143(−119 넘침)**, 3.0n 1328, **real(용어표 그대로) 1239(−215, 오른쪽 `CSV`·`닫기` 단추가 창 밖)**, short 862(여유 162, 통과). 한국어 +30%는 글자 합 615px에 +185 필요 > 여유 154 → **+30% 설계 여유는 S-6 도구 모음에서 성립 안 함(실제 여유 +25%)** |
| 상태 표시줄 | 안내 메시지가 쓸 수 있는 폭: S-4 왼쪽 칸 ko 575/real 696 → 메시지 가용 ko 약 433, real 약 300px(영어 약 44자). 70자 안내는 한국어에서도 이미 잘림(`status.styleChanged.both` 501px > 433px, 기준선). 제품 안내 칸에 말줄임 없음 → 창 밖으로 잘림(스크린샷 S4-view-real) |
| S-6 차이 목록 종류 열(고정 56px) | real `− Removed` 75px > 56 → 잘려 다음 열과 겹침(스크린샷). 의사 영어 3.0n에서도 65>56이 나올 수 있음 |
| S-11 단축키 표(고정 열 `90,*,160,90`) | 한국어에서도 `Ctrl+Z / Ctrl+Y, Ctrl+Shift+Z`(244>160) 등 4건 기준선. 영어 2.0n에서 1건 추가, 2.5n 5건 |
| 대화상자(S-5·S-8·S-3·S-7·S-12·S-10·S-9) | **3.0n까지 잘림·겹침·스크롤 0건**, 높이 증가 최대 +17px(S-3), 전부 ≤ 680. S-1 드롭 안내는 3.0n에서 1건(467>444) |
| 스크롤 | 편집 도구 막대 세로 스크롤(필요 571 > 514~549, 알림 띠 있을 때)은 **한국어 기준선**에도 있음(영어 무관, 가로 스크롤 0건) |
| 글꼴·글리프 | 후보 Segoe UI·맑은 고딕·Noto Sans KR은 이 PC에 **없어 못 측정**. 사전에 쓰인 비ASCII·비한글 24종 중 기본 글꼴(Helvetica)이 가진 것은 `° · Δ – — … −`뿐, `→ ↔ ①~⑥ ⓘ ◆ ○ ◌ ⚠ ⛔ ✓ ❄ 🔒`는 대체 글꼴 필요(Mac에서는 모두 대체 글꼴 존재, 두부 글자 0). `°`·`×`·`…`·`²`는 Apple SD Gothic Neo·Helvetica Neue·Arial 모두 포함, `−`(U+2212)는 Apple SD Gothic Neo에 없어 대체됨 |
| 줄 높이 점프 | 제품 현재(글꼴 미지정): 영어만 14.0px, 한글 포함 17.0px → **한↔영 전환 때 줄 높이 3px 변동**. `FontUi` 목록(Segoe UI, Malgun Gothic, Apple SD Gothic Neo, Noto Sans KR) 지정 시 모두 17.0px로 일정 |
| 배율 150·200% | 못 측정(DIP 기준 배치는 같을 것이라는 가정). Windows 확인 필요 |

### 길이 예산 확정 값 (실측 근거, 기존 `[가정]` 2.0배·16자 대체)
1. **상대 예산 "한글×2.0"은 폐기**하고 절대 예산을 쓴다. 짧은 한국어 단추(2~3자)가 영어로 3.5~5.5배가 되므로 비율은 의미가 없다.
2. 상단 도구 모음 단추 영어 ≤ **12자**(기존 16). **S-6 도구 모음 11개 합계 ≤ 95자**(실측 환산 `폭 ≈ 314 + 6.85×글자 수`, 1016px에서 102자, 10% 여유), **S-4 도구 모음 합계 ≤ 80자**.
3. 메뉴 줄 최상위 항목 ≤ 10자(합계 폭은 여유 충분), 팝업 메뉴 항목 ≤ 32자(폭 제한 없음, 참고값), 대화상자 제목 ≤ 32자(미측정, 창 장식 폭은 Windows 확인), 대화상자 본문은 줄바꿈이라 길이 제한 없음(3.0n 통과).
4. 상태 표시줄 안내 칸 ≤ **44자**(S-4 모든 칸 표시 기준), 넘치면 말줄임+툴팁 필수(기존 ≤70자 폐기). 알림 띠로 보낼 긴 문구는 줄바꿈 가능.
5. S-6 영어 단축안 확정 필요: `Previous`·`Next`·`Recompare`·`Setup…`·`Export CSV…`·`Close`·`Extents`·`Zoom Area`(합 80자, 폭 862)는 통과, 용어표(`Previous Difference`·`Compare Again`·`Close Comparison`·`Zoom Extents` 등)는 넘침 → 용어 대응표 11.7에 단추용 별칭 등록 필요(ui-designer).
6. 고정 폭을 `MinWidth`+내용 맞춤으로 바꿔야 할 목록: S-6 차이 목록 열 `36,56,80,*`(종류 열 ≥ 80, 객체 종류 열 ≥ 110 또는 `Auto`+`SharedSizeGroup`), S-11 단축키 표 `90,*,160,90`(`Auto`/`*` 비율로), S-8 콤보 `Width=200`·`160`, S-5 허용 오차 `Width=140`(숫자라 유지 가능), S-1 드롭 안내(말줄임/줄바꿈).

## 구현 단위별 설계 수정 제안
**① 전환 인프라**
- 영어 사전은 `MergedDictionaries` **끝에 추가**(앞이면 무효). 교체는 `md[i]=` 한 번(제거+추가 금지 권장).
- `Set`에 4가지를 모두 넣는다: 사전 추가/제거 → `Strings` 캐시 비움 → `PropertyChanged("")` → **`UpdateTitle()` 호출**(5.10.2 3번의 "`WindowTitle` =>" 문장 정정). 캐시만 비우거나 통지만 하면 어긋남.
- 5.10.4 정정: 열린 모달의 `DynamicResource` 문구는 바뀐다. S-8 열린 채 전환을 위해 8개 대화상자 `Title` 대입을 `LanguageChanged` 처리 또는 XAML `Title={DynamicResource}`로 바꾼다(S-8·비모달만 필수).
- `RebuildRecentMenu` 재호출, 캔버스 무효화를 `OnLanguageChanged`에 포함. 문구 저장 지점 분류표에 위 #1~#9를 출발 목록으로 쓴다(DiffRow 계열은 enum+`LocalizationService.Version` MultiBinding, 5만 행 21ms).
- `FontUi` 토큰을 ①에 앞당긴다(제품에 없고 한↔영 줄 높이 점프 3px 실측).
**② 번역**: 길이 예산 3·4·5번을 번역 규칙으로. 도구 모음 단추 별칭을 용어표에 먼저 등록. 시험 추가: `ComboBoxItem`에 `DynamicResource` 금지, 모달 포함 영어 상태 신규 대화상자 문구 확인.
**③ 레이아웃**: 위 6번 고정 폭 목록 수정, 상태 표시줄 안내 칸 `TextTrimming`+툴팁(현재 없음), 도구 모음 단추 12자·합계 예산 시험(자연 폭 합계로 자동 판정), 편집 도구 막대 높이(알림 띠 2개일 때 스크롤, 기준선)는 별도 판단.

## 못 한 것·열린 질문
- Windows 실측(전환 시간, 메모리 1MB 분해능, 실제 글꼴·글리프, 150/200% 배율, 팝업 깜빡임)은 못 함. `docs/spikes/human-check-*` 형식의 Windows 확인 절차를 ③에 넣을 것을 제안.
- 언어 컨트롤 자체는 제품에 없어 가림 여부는 메뉴 줄 폭 계산(여유 ≥ 431px)으로만 판정(렌더 확인 못 함).
- 질문: S-6 도구 모음 단축 별칭(`Previous`/`Next`/`Close` 등)을 채택할지, 아이콘+툴팁으로 전환할지(AC-173 충돌 가능) → ui-designer/pm 판단 필요.
