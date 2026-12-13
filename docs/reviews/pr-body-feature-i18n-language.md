# PR 제목: feat: 화면 언어 선택 — 한국어/English 즉시 전환 (v0.3.0)

**auto dev로 진행됨.** 브랜치: `feature/i18n-language`. **머지와 승인(approve)은 사람이 한다.** auto dev의 판단 근거와 사람이 나중에 확인할 항목은 [`docs/auto-dev-log.md`](../auto-dev-log.md)(2026-12-13 14:10 "화면 언어" 행부터 18:19 행까지)에 있다.

> **머지 순서 경고**: 이 브랜치는 쌓인 브랜치 맨 위다. 순서: **PR #1(`feature/requirements`, 0.1.0) → `feature/edit-toolbar`(편집 도구 막대) → `feature/more-edit-tools`(편집 도구 5종, 0.2.0) → 이 PR**. 앞 셋이 머지되기 전에 이 PR을 `main` 기준으로 만들면 앞 변경이 함께 보인다. 쌓인 PR 방식이면 기준 브랜치를 **`feature/more-edit-tools`**로 한다.

## 요약
- 화면 오른쪽 위에서 **한국어 / English**를 고르면 앱을 다시 시작하지 않고 메뉴·도구 모음·편집 도구 막대·상태 표시줄·알림·대화상자·도움말이 바로 바뀐다(F-40, AC-177~198). 선택은 `settings.json`에 저장되고 설정 창(S-8)의 "화면 언어"와 동기된다. 첫 실행은 OS 표시 언어(한국어면 한국어, 그 밖은 English).
- CSV 내보내기의 머리글과 비교 종류 이름이 선택 언어를 따른다. 기본 파일 이름 형식이 `<A>-<B>-diff.csv`에서 `<접두어>_<A>_<B>_<yyyyMMdd-HHmm>.csv`로 바뀌었다.
- 버전 `VERSION` 0.2.0 → **0.3.0**(`[가정]` 호환되는 기능 추가의 minor). 릴리스·태그 아님. `CHANGELOG.md`의 `[0.3.0]` 참고.
- 설계 문서 `상태`는 `자동 진행(auto dev)`이며 `승인됨`이 아니다.

## 변경 범위
- 전환 인프라: `Strings`(스냅샷 교체), `LocalizationService`, `LocalizedText`, `ViewModelBase` 통지. 영어 사전 `Resources/Strings.en.axaml` 697키(한국어 사전과 키 집합 일치를 시험이 확인).
- 화면: 언어 컨트롤(`Main.Language`), S-8 화면 언어 항목, 상태 줄 말줄임, 고정 폭 제거, 기호를 벡터 아이콘으로 교체, `FontUi` 글꼴 토큰.
- 설정: `AppSettings.Language` 추가, **`AppSettings.DefaultFontName` 기본값이 `"bundled"`로 변경**(옛 저장값은 읽을 때 인정).
- Core·Dwg는 Desktop을 참조하지 않는다(시험이 확인). 도면 파일·데이터는 전환으로 바뀌지 않는다.
- 문서: requirements(F-40)·architecture 5.10·ui-guide·test-plan 1.8, 스파이크 SP-11·SP-12(`docs/spikes/results-sp11-sp12.md`), 시험 결과 `docs/test-results-i18n-language.md`, handoff 8.5절, Windows 확인 절차서 `docs/spikes/human-check-i18n.md`.
- **이 PR에 넣지 않는 것**: 사용자 매뉴얼 영어판(이번 범위 제외, `docs/user-guide.md`는 한국어만).
- 작업 폴더의 `spikes/out/human/` 아래 수정된 DWG 2개는 이 기능과 무관하며 커밋에 포함하지 않았다(리뷰 r1도 같은 지적).

## 인수 조건 대응
AC-177~AC-198 22개(`docs/test-results-i18n-language.md`가 AC별 표):
| 구분 | 건수 | 내용 |
|---|---|---|
| 통과 | 17 | 연결된 자동 시험이 있고 전부 통과 |
| 통과(공백) | 5 | AC-179·185·189·192·197: 자동 시험은 통과하나 계획된 일부 확인이 시험에 없다. 일부는 리뷰 뒤 시험이 추가되었고 나머지는 사람 확인으로 넘겼다(아래, `docs/handoff.md` 8.5.3절) |
| 실패 | 0 | |
| 사람 확인 단독 | 0 | Windows 5항목 등 L-M01~L-M08은 모두 미검증으로 병행 확인 대상 |

## 테스트 결과
Mac(.NET 10, Avalonia Headless). 마지막 커밋 `f7a67a5`의 메시지 기준 **929개 통과**(Core 377, Dwg 138, Desktop 414).
- 문서 단계 재실행(0.3.0으로 버전을 올린 뒤): `LOCKED_MODE=1 ./scripts/lint.sh && ./scripts/build.sh && ./scripts/test.sh` 종료 코드 0, Core 377·Dwg 138·Desktop 414 전부 통과(실패·건너뜀 0).
- QA 결과 문서는 924개 시점이고, 리뷰 r1 반영으로 5개가 늘었다(Desktop 409 → 414). 0.2.0은 852개, 0.1.0은 540개.
- 기존 AC-1~AC-176 시험은 한국어로 고정한 `Harness`로 그대로 통과했다(한국어 문구를 단정한 AC 48개의 회귀 근거). 영어 상태에서 이 48개를 다시 단정하지는 않는다.
- 커버리지(줄 수)는 측정하지 않았다.

## 화면 스크린샷
언어 시험이 `artifacts/i18n-screenshots/`에 두 언어 × 화면 12종 × 1024×680 스크린샷을 만든다(`artifacts/`는 추적되지 않아 이 PR에는 없다). Mac 대체 글꼴 기준이고 시안과의 눈 대조는 하지 못했다(미확인).

## 리뷰 의견
리뷰 기록: `docs/reviews/feature-i18n-language-r1.md`(1회차). 재리뷰는 차단이 없어 생략했고 수정분은 팀장이 직접 재실행으로 검증했다(`docs/auto-dev-log.md` 18:19 행).
- **차단: 0.** (정확성 핵심 경로, 갱신 안 되는 지점 표의 `MainWindowViewModel` 사용처 전수, 시험 구조를 확인함)
- **권장 4**
  - R1 스타일 적용 상태 안내가 언어 전환 때 갱신되지 않음(AC-180 관련) → **수정**(`LocalizedText.Concat`).
  - R2 `LanguageNotifier.Targets`의 죽은 약한 참조가 전환 전까지 정리되지 않음 → **수정**(커밋 `f7a67a5` "약한 참조 정리").
  - R3 `entity.kind.*`와 `label.entityKind.*` 12쌍이 같은 값으로 중복 → **이번 범위 밖으로 보류**(번역 변경 금지 규칙과 키 집합 시험 변경이 따라옴). 한쪽만 번역이 바뀔 위험이 있어 후속 정리 대상(`docs/handoff.md` 8.5.4절 48번).
  - R4 QA "통과(공백)" 5건 판단 → AC-197(저장 불가 상태 제목)·AC-189(Space/Enter) 시험 **추가**. AC-179·192(영어 대화상자 레이아웃)와 AC-185(모달 입력 차단)는 시험을 추가하지 않고 **사람 확인으로 이관**(8.5.3절 40~43번).
- **참고 3**: N1 `Strings.Format`의 `{`…`}` 처리 한계(사전 키에는 없어 영향 없음), N2 `LocalizationService.Save`는 UI 스레드의 동기 파일 쓰기(현 구조로 충분), N3 `ViewModelBase` 범위 확대로 큰 도면에서 전환 지연 가능 → **사람 확인**(8.5.4절 44번).
- **리뷰어가 읽지 못한 범위**: `LanguageTests.cs`(969줄)·`LayoutTests.cs`(876줄)의 줄 단위 전체 읽기, Windows 실행, 실제 화면 확인. 보안 점검은 하지 않았다.

## 사람이 확인할 항목 (원본은 [`docs/handoff.md`](../handoff.md) 8.5절)
1. **Windows 5항목**(33~37번): 전환 p95 1초, 10왕복 메모리 1MB, 실제 글꼴 글리프 24종, 150·200% 배율·1024×680, 팝업 깜빡임. 절차서·결과란 [`docs/spikes/human-check-i18n.md`](../spikes/human-check-i18n.md).
2. **영어 번역 품질**: AI가 쓴 번역이다. 불확실 14키(`Strings.en.axaml` 맨 위 주석)부터 확인(38·38a번). OS 언어별 첫 실행(39번), 영어 CSV를 엑셀에서 열기(39a번).
3. **영어 대화상자 S-7·S-9·S-10·S-12와 값 입력 대화상자**: 자동 시험이 영어로 열어 본 적이 없다(40번). 모달 입력 차단·`Alt+F` 불변·배치 탭 전환(41~43번).
4. **결정·호환**: 큰 도면 전환 지연(44번), **CSV 파일 이름 형식 변경**과 영향 범위(45번), CSV 머리글이 선택 언어를 따르는 정책(46번), `settings.json` 호환(47번), R3 중복 키 보류(48번), "다음에 열 때 새 언어"인 일회성 모달(49번).

## 알려진 한계
- 영어 번역은 사람 확인 전. 영어 사용자 매뉴얼은 만들지 않았다.
- 일회성 모달(오류·확인·값 입력·진행)은 이미 열린 것은 그대로이고 다음에 열 때 새 언어다. 설정 창만 열린 채 바뀐다.
- 사전 문구 앞의 기호(`⚠ …`·`ⓘ …`·`✓ …`)와 S-2의 `✓●○`는 번역 변경 금지 규칙에 따라 문자 그대로 둔다.
- 한국어 기준선에 이미 있던 레이아웃 위반 4건(편집 도구 막대 세로 스크롤, S-6 레이어 이름 1건, S-5 파일 경로 가로 스크롤 2건)은 이 기능에서 고치지 않았다(`docs/auto-dev-log.md` 18:10 행).
- Windows에서 측정하지 못했다(위 1번).

## 의존성 변경
제품 코드의 패키지 변경 없음(`*.csproj`·`Directory.Packages.props` 변경은 스파이크 프로젝트 `spikes/SP-11-i18n-switch/SpikeI18n.csproj` 추가뿐). `THIRD-PARTY-NOTICES.md` 변경 없음.

## 확인하지 못한 것
- Windows 실제 창·글꼴·배율·메모리·전환 시간, 영어 번역 품질, 영어 대화상자 4종 화면, OS 언어별 첫 실행, 엑셀 CSV.
- `.ps1` 스크립트와 GitHub Actions·Jenkins는 이번에도 실행하지 않았다(Mac에서 `.sh`만).

## 사내 정보 미포함 확인
- [x] 비밀값, 사내 스키마·시스템명·URL 없음 (새로 쓴 문서에 사내 값 없음. 패턴 전수 검색은 하지 않았다)
- [x] 도면은 모두 가상 데이터

**머지(승인 ②)는 사람이 한다.** 머지 후 태그 `v0.3.0`은 사람이 지시할 때만 만든다.

🤖 Generated with [Claude Code](https://claude.com/claude-code)
