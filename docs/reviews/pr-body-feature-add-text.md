# PR 제목: feat: 문자 추가·수정(F2)과 끌어서 이동 (v0.4.0)

**auto dev로 진행됨.** 브랜치: `feature/add-text`. **머지와 승인(approve)은 사람이 한다.** auto dev의 판단 근거와 사람이 나중에 확인할 항목은 [`docs/auto-dev-log.md`](../auto-dev-log.md)(2026-12-13 "문자 추가 F-31", "끌어서 이동 F-41" 행들)에 있고, 사람 확인 항목의 원본은 [`docs/handoff.md`](../handoff.md) 8.6절이다.

> **머지 순서 경고**: 이 브랜치는 `feature/i18n-language`(0.3.0, PR #2) 위에 쌓여 있다. 그 앞은 PR #1(`feature/requirements`, 0.1.0) → `feature/edit-toolbar` → `feature/more-edit-tools`(0.2.0) → `feature/i18n-language`(0.3.0) → 이 PR 순서다. 쌓인 PR이면 기준 브랜치를 **`feature/i18n-language`**로 한다. `main` 기준으로 만들면 앞 변경이 모두 함께 보인다.

## 요약
- **문자 추가·수정 (F-31)**: 편집 메뉴 **문자 추가…**, 단축키 **T**, 편집 도구 막대의 **문자 추가** 단추로 시작해 **한 줄 TEXT**를 현재 레이어에 만든다. 위치는 클릭·객체 스냅·좌표 입력, 내용 256자 이하(한글 입력기 가능), 높이 기본 2.5, 글꼴은 도면의 문자 스타일 중 선택, 색·각도(수평·90도 회전·숫자 입력)를 설정 창 S-13에서 정한다. 선택한 TEXT 하나는 **F2**·더블클릭·막대·편집 메뉴로 같은 창에서 수정한다(확정은 실행 취소 한 단계, 위치·레이어는 창에서 바꾸지 않음, MTEXT는 내용만). 선택이 없으면 추가 모드, **T**는 항상 추가 모드. 문자 내용 수정 창(S-10)과 '문자 수정' 막대 단추는 제거했다(막대 15단추).
- **끌어서 이동 (F-41, US-40)**: 이미 선택된 객체 위를 4픽셀 이상 끌면 선택 전체가 끌기만큼 움직인다. 점선 미리보기(선택 1000개 초과는 외곽선 상자), 놓으면 기존 이동 명령(F-23 재사용)으로 확정(실행 취소 한 번), Esc·마우스 캡처 상실·언어 전환·도면 교체 때 취소(도면 불변). 스냅은 목표점에만 적용하고, 이동량(ΔX, ΔY)은 명령 안내줄에 표시한다. 선택되지 않은 객체·빈 곳 끌기는 기존 창·교차 선택이다. 비교 화면(S-6)에는 없다.
- 버전 `VERSION` 0.3.0 → **0.4.0**(`[가정]` 호환되는 기능 추가의 minor). 릴리스·태그 아님. `CHANGELOG.md`의 `[0.4.0]` 참고.
- 설계 문서 `상태`는 `자동 진행(auto dev)`이며 `승인됨`이 아니다(architecture 5.11·5.12 재승인 대상, 가정은 requirements Q-32·Q-33).

## 변경 범위
- Core: `src/IdpDrawingTool.Core/Editing/TextAdd.cs`(문자 추가 명령과 입력 검증, 새로 만든 문자만 스타일 엄격 검사), 수정 모드 명령(바뀐 필드만 반영, 한 번의 실행 취소).
- Dwg: TEXT 쓰기와 저장 경로(AC1021 이상 저장, 스타일 참조만 연결, 새 스타일 생성 없음). 기존 TEXT 저장 때 수정한 높이·스타일 반영(저장 코드 보정).
- Desktop: 입력 창 `Views/AddTextDialog.axaml`(S-13, 추가·수정 모드 공용), 편집 도구 막대 15단추, 단축키 T·F2, 상태 표시줄 안내, 한글 글꼴 안내(스타일당 세션 1회). 끌어서 이동: `ViewModels/DrawingViewModel.DragMove.cs`(시작 판정·변위·확정·취소), `Controls/DrawingCanvas.cs`(4픽셀 문턱·포인터), `Controls/CanvasLayers.cs`(미리보기). 영어 번역 키 추가(수정 모드 문구 포함 여부는 `Strings.en.axaml`로 확인).
- 시험: 문자 `TextAdd` 관련 시험(Core·Dwg·Desktop), 끌어서 이동 `tests/IdpDrawingTool.Desktop.Tests/DragMoveTests.cs`(Headless 22개).
- 문서: requirements(F-31·F-41, US-31·US-40, AC-199~256, Q-32·Q-33), architecture 5.11·5.12·4절·5.4·5.1·13·14·16절, ui-guide(S-13, 막대 15단추, 단축키 9.1, S-10 제거), 스파이크 SP-13(`docs/spikes/results-sp13.md`), handoff 8.6절, user-guide(문자 추가·수정, 끌어서 이동 문단), test-plan 1.9절, README·PROJECT.md·status·CHANGELOG.
- **의존성 변경 없음**: 제품 `.csproj`·`Directory.Packages.props`·`packages.lock.json` 변경 없음. 추가된 csproj는 스파이크 프로젝트 `spikes/SP-13-text-add/SpikeTextAdd.csproj`뿐이다.
- **이 PR에 넣지 않은 것**: 작업 폴더의 `spikes/out/human/H0-first/H0-1_sample-generator_AC1032.dwg`, `spikes/out/human/H2-edits/H2-edit-copy-hatch-dimension-NAIVE_AC1032.dwg` 수정본(이 기능과 무관, 커밋 제외). 여러 줄 MTEXT·세로쓰기·정렬 선택, 끌기 자동 스크롤은 범위 밖이다.

## 인수 조건 대응
- **문자 추가·수정 AC-199~AC-242 44개**(추가 34개, 수정 10개, `docs/architecture.md` 5.11).
- **끌어서 이동 AC-243~AC-256 14개**(`docs/requirements.md` F-41, 설계 `docs/architecture.md` 5.12). 시험 `DragMoveTests.cs`.
- AC별 통과 건수를 집계한 QA 결과 문서는 아직 없다.

| 상태 | 조건 | 비고 |
|---|---|---|
| 자동 시험 | AC-199~242 대부분(AC-233~242 시험 포함), AC-243~256 대부분 | 전체 자동 시험 1109개 통과 |
| 사람 확인 | AC-222 | ZWCAD 2024 표시 (H5-1, 8.6절 50번) |
| 사람 확인 | 수정 모드 화면, F2 선택 없음 동작 | 8.6절 58·59번(스크린샷 없음) |
| 사람 확인 | AC-245·AC-254·AC-255의 화면 모양·커서 | 8.6절 61번(스크린샷 없음) |
| 사람 결정 | Q-33 선택되지 않은 객체를 바로 끌어 옮기는 방식 | 8.6절 62번 |
| 미측정 | AC-227(문자 추가 성능), AC-255 성능(10,000개 1초, 미리보기 100ms) | 8.6절 55번, 64번 |
| 시험 공백 | FX-BAD "현재 스타일 읽기 실패" | 8.6절 57번 |

## 테스트 결과
Mac(.NET 10, Avalonia Headless). 실제 실행 출력 기준(`./scripts/lint.sh && ./scripts/build.sh && ./scripts/test.sh`, 끌어서 이동 반영 후 2026-12-13 실행):
```
lint.sh   종료 코드 0 (dotnet format --verify-no-changes 포함)
build.sh  0 Warning(s), 0 Error(s), 종료 코드 0
Passed!  - Failed: 0, Passed: 461, Skipped: 0  (IdpDrawingTool.Core.Tests.dll)
Passed!  - Failed: 0, Passed: 148, Skipped: 0  (IdpDrawingTool.Dwg.Tests.dll)
Passed!  - Failed: 0, Passed: 500, Skipped: 0  (IdpDrawingTool.Desktop.Tests.dll)
test.sh   종료 코드 0
```
합계 **1109개 통과**(실패 0, 건너뜀 0). `.ps1`과 GitHub Actions·Jenkins는 이번에도 실행하지 않았다(Mac에서 `.sh`만).

## 스크린샷
`docs/screenshots/S-13-add-text-ko.png`, `S-13-add-text-en.png`, `S-4-add-text-preview.png`. 끌어서 이동 화면 스크린샷은 없다. Mac 대체 글꼴 기준이며 Windows 글꼴·배율과의 눈 대조는 하지 못했다.

## 리뷰 의견
리뷰 기록: [`docs/reviews/feature-add-text-r1.md`](feature-add-text-r1.md)(1회차), [`docs/reviews/feature-add-text-r2.md`](feature-add-text-r2.md)(2회차, 추가·수정 통합 후), [`docs/reviews/feature-add-text-r3.md`](feature-add-text-r3.md)(3회차, 끌어서 이동 변경분만).
- **r3 (3회차, 끌어서 이동, 차단 0)**: 권장 4, 참고 4.
  - 권장 1 두 번 클릭 문자 수정 시험의 단정 보강(반영).
  - 권장 2 1000개 초과 상자 미리보기와 100ms 시간 단정 추가(반영).
  - 권장 3 AC-251 비교 화면 시험, 저장 중 문구 단정, AC-252 전부 잠긴 경우 시험 추가(반영).
  - 권장 4 test-plan·architecture·CHANGELOG·user-guide·handoff 미갱신 → 이번 마무리에서 반영.
  - 참고 2 반영, 참고 1·4는 보류(`docs/reviews/feature-add-text-r3.md`).
  - 확인됨: 끌기 시작 판정이 기존 클릭·창·교차 선택·두 번 클릭·Shift·패닝과 충돌하지 않음, 취소 경로가 도면·선택·실행 취소 스택을 건드리지 않음, 이동 명령 재사용·변위 0·잠금·읽기 전용·저장 중 차단, 스냅은 목표점만.
- **r2 (2회차, 차단 0)**: 권장 2, 참고 5.
  - R1 F2·메뉴의 "선택 없음"이 추가 모드를 여는 동작: AC-233 요구와 일치, 조치 없음(사람 확인 8.6절 59번).
  - R2 기존 TEXT 저장 때 높이·스타일 쓰는 경로의 부작용 시험이 없음 → 시험 추가(커밋 86a4f60).
  - 참고 N1~N5: 수정 명령의 점검 항목 충족, 진입점 정합, S-10 흔적 없음, AC-233~242 단정, 문서 정합.
- **r1 (1회차, 차단 0)**: 권장 3 반영(커밋 97e3976), 참고 2.
  - AC-231 시험이 스타일을 지우지 않던 문제, 엄격 스타일 검사를 복사 원본 판정과 섞던 문제, AC-211 사유 코드 미단정 문제를 고침.
  - 참고 N1 `TextAdd.cs`의 탭 검사 분기 도달 불가(동작 문제 없음), N2 범위 검사 오류 코드가 InvalidArgument로 섞임(드묾).
- **리뷰어가 읽지 못한 범위(r1·r2)**: `AddTextDialog.axaml`, 렌더링(DisplayPainter·DisplayListBuilder·CanvasLayers), ui-guide, `Strings*.axaml`. Core·Desktop 시험은 일부만 읽음.

## 사람이 확인할 항목 (원본은 [`docs/handoff.md`](../handoff.md) 8.6절)
1. **H5-1~H5-3(50~52번)**: 수평·90°·45° 문자의 ZWCAD 2024 표시, SHX 한글 스타일의 한글 표시, `%%d`·`%%c`·`%%p`가 ZWCAD에서 °·Ø·±로 바뀌는지. 절차는 `docs/spikes/results-sp13.md`.
2. **수정 모드**(58~59번): F2·더블클릭으로 연 S-13이 현재 값을 채우는지, 확정 뒤 실행 취소 한 단계, MTEXT 내용만 바뀌는지(화면·스크린샷 미확인). 선택 없이 F2를 누르면 추가 모드인지.
3. **위치 변경 요구 여부**(60번): 수정 창에서 위치를 바꿀지. 바꾸라고 하면 pm 재호출과 문서 재승인이 필요하다.
4. **끌어서 이동 화면**(61번): 점선 미리보기, ΔX·ΔY 안내줄, 1000개 초과 외곽선 상자, 커서 모양(SizeAll).
5. **Q-33 끌어서 이동 방식**(62번): 선택되지 않은 객체를 바로 끌어 옮길지. 현재는 선택된 객체 위에서만 시작한다.
6. **Windows 실제 창·마우스**(53번, 63번): S-13 모양, 한글 입력기, 최소 창 1024×680에서 막대 15단추 스크롤, 4픽셀 시작 기준과 Esc 취소, 고배율 화면.
7. **영어 번역 24키 품질**(54번), **성능**(55번 문자 추가, 64번 끌어서 이동 10,000개 1초·미리보기 100ms), **대형 도면 끌기 지연**(65번), **Q-32 가정 확인**(56번: 높이 기본 2.5·상한 1e6·256자·단축키 T·정렬 왼쪽 아래 고정·입력 중 실행 취소·삭제 비활성).

## 알려진 한계
- `%%d` 같은 제어 표기는 저장 문자열에 그대로 남고, ZWCAD 계열 표시에서 바뀔 수 있다(AC-203 문구 재확인 필요).
- SHX 글꼴의 한글 포함 여부는 파일로 알 수 없어 휴리스틱 안내만 한다. 화면은 SHX를 그리지 못해 대체 글꼴로 그린다.
- 수정 모드 화면은 자동 시험만 했고 스크린샷이 없다. 수정 모드는 MTEXT 내용만 고친다.
- 입력 중에는 실행 취소·삭제가 비활성이다. 끌기 중에는 Ctrl+Z·Delete·단축키·F2가 무시된다.
- 끌어서 이동은 성능을 측정하지 않았고, 끌기 자동 스크롤은 없다.
- 기준 PC 성능, Windows 실제 창, ZWCAD 표시는 확인하지 못했다.

## 의존성 변경
없음(제품 패키지 변경 없음, 스파이크 프로젝트 `spikes/SP-13-text-add/SpikeTextAdd.csproj`만 추가). `THIRD-PARTY-NOTICES.md` 변경 없음.

## 사내 정보 미포함 확인
- [ ] 비밀값, 사내 스키마·시스템명·URL 없음 (새로 쓴 문서에 사내 값 없음. 패턴 전수 검색은 하지 않았다)
- [x] 도면은 모두 가상 데이터(SP-13 생성 도면, 시험 픽스처)

**머지(승인 ②)는 사람이 한다.** 머지 후 태그 `v0.4.0`은 사람이 지시할 때만 만든다.

🤖 Generated with [Claude Code](https://claude.com/claude-code)
