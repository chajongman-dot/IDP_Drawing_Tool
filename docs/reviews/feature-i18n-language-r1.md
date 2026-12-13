# 코드 리뷰: feature/i18n-language (r1)

- 대상: `7db3aca..75f7867` 중 이 기능 커밋 5개(src·tests 중심, 52파일), 리뷰어 code-reviewer, 일시 2026-12-13, auto dev
- 변경 요약: F-40 화면 언어(ko/en) 전환 인프라(StringTable 스냅샷, LocalizationService, LocalizedText, ViewModelBase 통지), 영어 사전 697키, 설정 저장, 시험 추가
- 관련 ID: F-40, AC-177~198, S-1·S-6·S-8
- 보안 점검: 미수행(로그·경로 노출은 일반 점검만)
- 이 문서는 리뷰어 본문을 팀장이 저장한 것이다(리뷰어는 파일을 수정하지 않는다).

## 실행 결과
`LOCKED_MODE=1 ./scripts/lint.sh`, `./scripts/build.sh`, `./scripts/test.sh` 모두 통과. Core 377 + Dwg 138 + Desktop 409 = 924, 실패·건너뜀 0.

## 차단
없음. 확인한 범위: 정확성 핵심 경로(Set 4동작, 스냅샷 교체, 설정 저장 실패, 첫 실행 규칙, 잘못된 설정값, 글꼴 표지값 호환), 갱신 안 되는 지점 표의 `MainWindowViewModel` 사용처 전수, 시험 구조.

## 권장
- **R1.** 스타일 적용 상태 안내가 언어 전환 때 갱신되지 않음(`ViewModels/MainWindowViewModel.Edit.cs:280-293`). `Strings.Format` 결과 문자열을 `SetStatus(text, 5|8초)`에 넘겨 `LocalizedText.Literal`이 된다. 표시 중(5~8초) 언어를 바꾸면 이전 언어로 남아 AC-180(상태 안내가 새 언어로 다시 그려짐)과 어긋난다. 수정: `LocalizedText.Concat(" ", Of(key,..), Of("status.skippedLocked",..), ...)`. 같은 패턴(`SetStatus(string`, `Strings.Format` 결과를 상태·알림에 넘기는 곳)을 한 번 훑는다.
- **R2.** `LanguageNotifier.Targets`가 전환 전까지 정리되지 않음 `[추정]`(`Services/LocalizationService.cs`). 죽은 WeakReference는 `Raise()`에서만 제거되어, 언어를 안 바꾸는 장시간 세션에서 도면을 열 때마다 `LayerItemViewModel`·`NoticeViewModel`·`FilterChoice` 항목이 쌓인다. 수정: `Register`에서 N회마다(예: 1024건) 정리하거나 도면을 닫을 때 정리. 실측은 하지 않았다.
- **R3.** `entity.kind.*`와 `label.entityKind.*` 키 12쌍이 같은 값으로 중복(`Strings.axaml:152-163` vs `:679-690`, 영어 사전도 동일). `entity.kind.*`는 `LocalizedDiffTextFormatter.cs:29`에서만 쓴다. 한쪽만 번역이 바뀔 위험이 있다. `label.entityKind.*`로 통일하고 키 집합 시험도 줄인다.
- **R4.** QA "통과(공백)" 5건 판단:
  - AC-179(값 입력 대화상자·S-7·S-12·비교 설정 영어 표시 시험 없음): 위험 중간. 대화상자 열기 레이아웃 시험 추가 권장.
  - AC-192(S-7·S-9·S-10·S-12 영어 레이아웃): 위험 중간. L-M04에 이 화면들이 들어 있는지 handoff 8절에서 확인.
  - AC-185(모달 중 주 창 입력 차단): 플랫폼 계약이라 사람 확인(L-M05)로 충분. 위험 낮음.
  - AC-189(Space/Enter, `Alt+F` 불변): 위험 낮음. 단순해서 추가 가치 있음.
  - AC-197(저장 불가·배치 탭에서 전환): 저장 불가(`IsSaveBlocked`)는 `title.saveBlockedSuffix` 경로라 시험 1건 추가 권장. 위험 낮음~중간.
  - 다섯 건 모두 차단 사유 아님.

## 참고
- **N1.** `Strings.Format`은 `"{a{n}}"`처럼 이름 안에 `{`가 있으면 첫 `{`~첫 `}`를 한 이름으로 본다. 사전 키에는 없어 영향 없음. 한 번 훑기, 인자 값 속 `{..}` 비치환, 닫히지 않은 `{` 유지, null은 빈 문자열 처리는 확인.
- **N2.** `LocalizationService.Save`는 UI 스레드에서 동기 파일 쓰기. 전환 직후에 하고 실패는 알림 띠로 처리하며 선택은 유지된다. 현재 구조로 충분.
- **N3.** `ViewModelBase`가 `DrawingViewModel`·`LayerItemViewModel`·`FilterChoice`까지 넓어져, 통지 한 번에 레이어 수천 개가 모두 다시 읽힌다. 큰 도면에서 전환 지연을 사람이 확인하는 항목(L-M)에 넣는다.

## 중점 항목별 확인
1. 정확성: 전환은 `Strings.Set`에서 (a)사전 교체 (b)`StringTable.Install` 스냅샷 교체(Volatile.Write, FrozenDictionary) (c)`LanguageNotifier.Raise` (d)제목 갱신 순. 같은 언어면 false로 즉시 반환. 뷰포트·선택·Undo는 `PropertyChanged("")`만 내므로 건드리지 않고, 창 제목 `*`는 `UpdateTitle`이 `Drawing.IsDirty`를 다시 읽어 유지. 설정 `[확인]`은 `Build(Settings)`로 현재 설정 위에 써서 언어값을 옛 값으로 덮지 않음(`MainWindowViewModel.Edit.cs:316`). 인식 못 하는 `Language`는 null이 되어 OS 언어 규칙을 따름. `DefaultFontName`은 `"bundled"`로 바뀌고 옛 값은 `IsBundledFont`·검증기·`FontResolver.Concrete`가 인정. Core는 BCL만 사용.
2. 설계 일치: `MainWindowViewModel`에서 문구를 값으로 쥐는 곳은 `UpdateTitle`뿐(재생성됨). 예외는 R1. CSV는 `LocalizedDiffTextFormatter`로 바뀌고 기본 파일 이름은 `<접두어>_<A>_<B>_<시각>.csv`.
3. 정보: 로그는 언어 코드와 예외 형식 이름만 남기고 문구·도면 내용·경로는 없음. `artifacts/`는 `.gitignore`에 있어 스크린샷 출력은 추적되지 않음. `spikes/out/human/*.dwg` 수정은 이 기능과 무관하니 커밋에 섞지 않는다.
4. 시험: 언어 시험은 `[Collection("Language")]`로 묶고 끝에 한국어로 복원, 순서 의존 문제는 이번 실행에서 보이지 않음. 길이 예산은 단추·도구 모음·메뉴·제목·상태 안내만 덮음(R4).
5. 영어 사전 697키는 한국어 키 집합과의 일치를 시험이 확인. `Strings.Get`의 `Application.TryGetResource` 대체 경로는 UI 스레드가 아닌 곳에서 부르면 비안전하나 조회표에 키가 없을 때만 타서 영향이 작다 `[추정]`.

## 기존 문제
없음.

## 확인 필요
- 이 diff에서 `README.md`·`PROJECT.md`·`docs/handoff.md`가 바뀌지 않았다. devops 2차에서 갱신하고, handoff 8절에 사람 확인 항목(L-M01~)과 `AppSettings.DefaultFontName` 값 변경에 따른 settings.json 호환 안내를 넣는다.

## 실행하지 못한 항목
- Windows 실행, 실제 화면 확인(영어 레이아웃 시각 점검, L-M 8건)
- 시험 전체 본문을 줄 단위로 읽지는 않았다(`LanguageTests.cs` 969줄, `LayoutTests.cs` 876줄). 구조·복원·길이 예산·자리표시자·QA 공백 목록 위주로 확인.
