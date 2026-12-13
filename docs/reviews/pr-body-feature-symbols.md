# PR 제목: feat: 심볼 삽입과 사용자 심볼 (F-43·F-44, v0.6.0)

**auto dev로 진행됨.** 브랜치: `feature/symbols`. **머지와 승인(approve)은 사람이 한다.** auto dev의 판단 근거는 [`docs/auto-dev-log.md`](../auto-dev-log.md)(2026-12-14 "심볼 F-43·F-44" 행들)에 있고, 사람 확인 항목의 원본은 [`docs/handoff.md`](../handoff.md) 8.8절이다.

> **기준 브랜치 안내**: 기준 브랜치는 PR 생성 시 확정한다(현재 후보 `feature/more-edit-tools`). 이 브랜치 이력에는 앞 브랜치(`feature/hand-pan`(0.5.0), `feature/add-text`(0.4.0, PR #3 병합 커밋 `8490937`), `feature/i18n-language`(0.3.0))의 커밋이 들어 있어, 기준 diff에 앞 변경이 함께 보인다.
> **머지 순서 경고**: 앞 브랜치(PR #1 `feature/requirements` → `feature/edit-toolbar` → `feature/more-edit-tools` → `feature/i18n-language` → `feature/add-text` → `feature/hand-pan`)는 아직 `main`에 머지되지 않았다. 앞 PR이 머지되기 전에 이 PR만 `main`에 머지하지 않는다.

## 요약
- **내장 심볼 삽입·수정 (F-43, US-42, AC-283~AC-308)**: 앱에 내장한 일반 도면 기호 10종(가상의 일반 도형)을 **블록 참조(INSERT)**로 넣는다. 편집 도구 막대의 **심볼 단추**(17번째), 편집 메뉴 **심볼 삽입…**, 단축키 **I**로 시작한다. 심볼 선택 창 S-14에서 심볼·배율(0.001~1000, 균등)·회전 각도·레이어를 정해 연속 배치한다(방금 배치는 Ctrl+Z로 취소). 선택한 INSERT의 배율·각도·레이어를 고친다.
- **사용자 심볼 (F-44, US-43, AC-309~AC-324)**: 선택에서 만들기(**심볼 만들기…**, 선·원·호·폴리선·TEXT 최대 1000개), 새로 그려서 만들기(**새로 그려서 심볼 만들기…**, 별도 창), 내 라이브러리(`%APPDATA%\IdpDrawingTool\symbols.json`, 모든 도면의 목록에 '내장/내 심볼' 구분으로 표시), 이름 바꾸기·삭제.
- 편집 도구 막대 **16단추 → 17단추**(AC-286이 AC-115·173·200·258의 단추 수를 갱신).
- 버전 `VERSION` 0.5.0 → **0.6.0**(`[가정]` 기능 추가의 minor, `scripts/bump-version.sh minor`). 릴리스·태그 아님.
- 의존성 변경 없음(제품 `.csproj`·`Directory.Packages.props`·`packages.lock.json` 변경 없음. 스파이크 `spikes/SP-14-symbols/`만 추가).

## 변경 범위
- Core: `SymbolDefinition`·`BuiltinSymbols`·`SymbolGeometry`·`SymbolBlockResolver`·`SymbolInputRules`, `AddSymbolCommand`·`EditInsertCommand`, `SymbolNameRules`·`SymbolFromSelection`·`CreateSymbolReplaceCommand`, `ErrorCode.SymbolTooLarge`.
- Dwg: `ChangeApplier`(블록 정의 생성·교체, 접두어 가드), 파일 정의를 모델 블록에 매핑.
- Desktop: `JsonSymbolLibraryStore`(원자적 교체·`.lock`·손상 시 `symbols.json.corrupt-<시각>` 보관), `SymbolCatalog`, S-14 심볼 창, 만들기 창, `SymbolWorkWindow`(새로 그려서 만들기), 편집 도구 막대 17단추, 문구 `sym.*` 키(한국어·English 사전 키 집합 일치).
- 시험: Core `SymbolTests.cs`·`UserSymbolTests.cs`, Dwg `SymbolTests.cs`, Desktop `SymbolTests.cs`·`EditBarNewButtonsTests.cs`·`UserSymbolTests.cs`(시험 추적 `docs/test-plan.md` 1.11절).
- 문서: requirements(F-43·F-44·US-42·43·Q-35), architecture 5.14, ui-guide(S-14·막대 17단추·문구), CHANGELOG `[0.6.0]`, README, user-guide(5·7·8절), PROJECT.md 2절, status, handoff 8.8절, test-plan 1.11절.
- 밖으로 뺀 것: 작업 폴더의 `spikes/out/human/` 아래 DWG 수정본과 `.gitignore` 변경(이 기능과 무관, 커밋하지 않음).

## 인수 조건 대응
- **AC-283~AC-324 42개**(`docs/requirements.md` F-43·F-44, 설계 `docs/architecture.md` 5.14). 자동 시험 태그와 미시험·사람 확인 항목은 `docs/test-plan.md` 1.11절 표를 따른다.
- 사람 확인 또는 미측정: AC-302(속성 있는 INSERT 레이어만, `[가정]`), 블록 정의·BYBLOCK 색의 ZWCAD 표시(H14-1), 한글·공백 블록 이름(H14-2), 화면 스크린샷(미작성).

## 테스트 결과
Mac(.NET 10, Avalonia Headless). 실행 출력 기준:
```
test.sh   종료 코드 0
  Passed!  - Failed: 0, Passed: 553, Skipped: 0  (IdpDrawingTool.Core.Tests.dll)
  Passed!  - Failed: 0, Passed: 161, Skipped: 0  (IdpDrawingTool.Dwg.Tests.dll)
  Passed!  - Failed: 0, Passed: 597, Skipped: 0  (IdpDrawingTool.Desktop.Tests.dll)
build.sh  0 Warning(s), 0 Error(s), 종료 코드 0
lint.sh   서식 검사(dotnet format --verify-no-changes) 통과
          취약점 점검(dotnet list package --vulnerable): 이 환경에서 NuGet 감사 응답이 HTTP 500으로 실패 → lint.sh 종료 1
          SKIP_VULN_CHECK=1 ./scripts/lint.sh 는 종료 0 ("lint OK"). 취약점 점검은 다른 네트워크에서 재실행 필요
```
합계 **1311개 통과**(실패 0, 건너뜀 0). `.ps1`과 GitHub Actions·Jenkins는 실행하지 않았다(Mac에서 `.sh`만).

## 스크린샷
심볼 창(S-14), 새로 그려서 만들기 창, 심볼 만들기 창, 관리 화면의 스크린샷은 없다. 화면 모양은 Windows에서 확인하지 않았다.

## 리뷰 의견
리뷰 기록: [`docs/reviews/feature-symbols-r1.md`](feature-symbols-r1.md)(1회차), [`docs/reviews/feature-symbols-r2.md`](feature-symbols-r2.md)(2회차).
- **r1 (1회차)**: 차단 0, 권장 5(반영), 참고 4, 확인 필요 3(Q1~Q3). 반영: 블록 정의 비교 강화(문자 속성 포함), 파일 정의 매핑·고아 정의 교체, 모양 검증 안내, 시험 보강(커밋 2651ab1).
- **r2 (2회차)**: 차단 0, 권장 2(반영), 참고 2. 반영: 블록 정의 교체 전 접두어 가드, 교체 중 실패 후 재저장 시험(커밋 68f4770).
- 참고(r2): 허용오차 1e-9가 DWG 저장·읽기 정밀도 안에 있는지, `CadColor` 값 비교 확인 필요. 모양 검증 정상 입력 거부 여부는 코드로 확인하지 못함.
- 확인 필요(r1 Q1~Q3): r2 보고서에 해결 언급이 없다. 사람 확인 항목 82번에 넣었다.

## 사람이 확인할 항목 (원본은 [`docs/handoff.md`](../handoff.md) 8.8절)
1. **72 H14-1** ZWCAD 2024에서 블록 정의·INSERT·BYBLOCK 색.
2. **73 H14-2** 한글·공백 블록 이름.
3. **74** 심볼 창·새로 그려서 만들기·만들기·관리 화면 스크린샷.
4. **75** 기준점은 x,y 입력만(클릭·스냅 미구현).
5. **76** 내 심볼 원본 색 미보존(BYBLOCK).
6. **77** 속성 있는 INSERT는 레이어만 수정.
7. **78** 라이브러리 파일 위치·동시 실행·손상 백업.
8. **79** Windows 시험 건너뜀 여부(`.\scripts\test.ps1`).
9. **80~82** 모양 검증 직접 시험 없음, 허용오차 1e-9, 리뷰 r1 Q1~Q3.
10. **83** Q-35 가정 (1)~(22)(`docs/requirements.md` 658~659행).

## 알려진 한계
- 사용자 심볼은 BYBLOCK 색·선종류로 통일되어 원본 색이 남지 않는다(`[가정]`).
- 연속 배치 중 Ctrl+Z는 방금 배치만 취소하고, 실행 취소 뒤 고아 블록 정의는 파일에 남는다.
- 라이브러리 저장·이름 바꾸기·삭제는 실행 취소 대상이 아니다(`[가정]`).

## 의존성 변경
없음(제품 프로젝트). 새로 필요한 사내 미러 패키지도 없다(`docs/handoff.md` 2절).

## 사내 정보 미포함 확인
- [x] 비밀값, 사내 스키마·시스템명·URL 없음(심볼 이름·도형은 가상의 일반 기호, 예시 이름은 `심볼 시험 1` 같은 가상 값)

🤖 Generated with [Claude Code](https://claude.com/claude-code)
