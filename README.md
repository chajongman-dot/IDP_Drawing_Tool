# 도면 도구 (IDP_Drawing_Tool)

ZWCAD 없이 Windows PC에서 DWG 도면을 열어 보고, 같은 도면의 두 개정본을 비교하고, 간단한 2D 편집을 한 뒤 ZWCAD 2024에서 열 수 있는 DWG로 저장하는 데스크톱 독립 앱이다. (.NET 10, Avalonia, ACadSharp. 서버·DB·로그인 없음, 오프라인 동작)

버전 0.6.0 (아직 릴리스 전, 사람 승인 대기. 0.1.0 PR → 편집 도구 막대 브랜치 → 편집 도구 5종 브랜치(0.2.0) → 화면 언어 브랜치(0.3.0) → 문자 추가 브랜치(0.4.0) → 손 도구 브랜치(0.5.0) → 이 브랜치(심볼, 0.6.0) 순서로 쌓여 있다). 변경 기록은 `CHANGELOG.md`.

## 사람이 아직 확인하지 못한 항목 (먼저 읽을 것)
이 앱은 Mac에서 개발·자동 시험(1311개 통과: Core 553 + Dwg 161 + Desktop 597)만 거쳤다. 아래는 **사람이 아직 확인하지 않았다.**
- **심볼(F-43·F-44)**: ZWCAD 2024에서 블록 정의·INSERT·BYBLOCK 색이 맞게 보이는지, 한글·공백 블록 이름, 심볼 창·새로 그려서 만들기·관리 창 화면(스크린샷 없음), 기준점 입력 방식(x,y만), 내 심볼의 원본 색 미보존, 라이브러리 파일(`%APPDATA%\IdpDrawingTool\symbols.json`)의 동시 실행·손상 처리(`docs/handoff.md` 8.8절).
- **손 도구(F-42)**: 손 모양 커서(켜짐 Hand, 끄는 중 SizeAll, `[가정]`), 편집 막대 16단추 화면과 최소 창 스크롤, 비교 화면에서의 동작, Esc로 끄는 방식, 재시작 시 꺼짐(`docs/handoff.md` 8.7절).
- **끌어서 이동(F-41)**: 끌기 미리보기 화면, 커서 모양, Windows 마우스·고배율 화면에서의 4픽셀 시작 기준, 성능(10,000개 1초, 미리보기 100ms)과 대형 도면 지연 실측, 선택되지 않은 객체를 바로 끄는 방식(Q-33)(`docs/handoff.md` 8.6절).
- **새 편집 기능(회전·원·호·색·선종류) 결과가 ZWCAD 2024에서 맞게 열리고 보이는지**(`docs/handoff.md` 8.1절 9a·9b), 색·선종류 창의 실제 화면(9c).
- **화면 언어(영어) 관련**: 영어 번역 품질(AI 작성, 사람 확인 전), Windows에서의 전환 시간·메모리·글꼴·배율(`docs/spikes/human-check-i18n.md`).
- **문자 추가·수정(F-31) 결과가 ZWCAD 2024에서 맞게 보이는지**(수평·수직·45°·한글, SHX 한글, `%%d`가 °로 바뀌는 표시), 수정 모드 화면(F2·더블클릭), Windows 한글 입력기(`docs/handoff.md` 8.6절).
- **ZWCAD 2024에서 이 앱이 저장한 DWG가 열리는지**, ZWCAD가 저장한 개정본에서 객체 핸들이 유지되는지(비교 기능의 전제). 기본 저장 형식 DWG 2018(AC1032)은 가정이다.
- **Windows 실제 창에서의 동작**(끌어다 놓기, 한글 입력기, 고배율 화면, 저장 대화상자, 시각 확인). 자동 시험은 화면 없는 시험(Headless)이다.
- **기준 PC(4코어·8GB) 성능**(마우스 반응 100ms, 비교 30초, 열기 10초).
- 실제 ZWCAD 도면으로 만든 시험 도면(구형 한글 도면 등)이 없다.
- `.ps1` 스크립트와 GitHub Actions는 한 번도 실행되지 않았다.

전체 목록과 순서는 `docs/handoff.md` 8절, 근거는 `docs/auto-dev-log.md`, 시험 계획은 `docs/test-plan.md` 10절.

## 현재 기능 (0.6.0)
- **보기**: DWG 열기(대화상자·끌어다 놓기), 2D 객체 표시(선·원·호·폴리선·타원·스플라인·문자·블록 참조·해치·치수), 확대·축소·이동, 레이어 켜기·끄기, 객체 선택(클릭·창·교차)과 속성 보기, 배치(종이 공간) 보기, 측정(거리·각도·면적), 최근 파일, 글꼴 대체 설정, 배경색 전환.
- **비교**: 같은 파일의 두 개정본을 핸들 기반으로 비교해 추가·삭제·변경을 나란히 보기(확대·이동 동기화)로 표시, 차이 목록과 위치 이동, 허용 오차·제외 레이어 옵션, CSV 내보내기.
- **편집 10종**: 삭제, 이동, 복사, 선 그리기, 레이어 변경, **회전(R)**, **원(O)**, **호(A, 3점)**, **색·선종류 변경(Ctrl+Shift+L)**, **문자 추가·수정(T, 한 줄 TEXT. 선택한 문자는 F2·더블클릭으로 내용·높이·글꼴·색·각도 수정)**. 실행 취소·다시 실행, 끝점·중점 스냅. 도면 오른쪽 **편집 도구 막대**(17단추, 스크롤)에서도 시작한다.
- **심볼(F-43·F-44)**: 내장 일반 기호 10종(화살표·방위·십자·기준점·경고·체크·네모 X·접지·저항·기준고)을 **I** 키, 편집 도구 막대의 심볼 단추, 편집 메뉴 **심볼 삽입…**으로 위치·배율·각도·레이어를 정해 연속 배치한다. 선택한 심볼은 배율·각도·레이어를 고칠 수 있다. 선택한 도형(선·원·호·폴리선·TEXT)으로 **내 심볼**을 만들거나(**심볼 만들기…**), **새로 그려서 심볼 만들기…**로 만든다. 내 심볼은 모든 도면의 목록에 나타나며 이름 바꾸기·삭제를 할 수 있다. 사용법은 `docs/user-guide.md` 5절.
- **구역 확대(Z)**: 사각형을 끌거나 두 번 클릭해 그 구역으로 확대. 읽기 전용 도면과 비교 화면(두 화면 동시)에서도 된다.
- **끌어서 이동(F-41)**: 선택한 객체 위를 4픽셀 이상 끌면 선택 전체가 따라 움직이고(점선 미리보기, 1000개 초과는 외곽선 상자), 놓으면 이동 명령으로 확정된다(실행 취소 한 번). Esc로 취소한다.
- **손 도구(F-42)**: 편집 막대의 손 모양 단추, 보기 메뉴, **H** 키로 켜고 끈다. 켜진 동안 끌면 화면만 움직이고 선택·편집은 하지 않는다. 끄기는 Esc·선택 단추·H·다른 편집 명령. 읽기 전용·저장 중·비교 화면에서도 쓸 수 있다.
- **저장**: 임시 파일에 쓰고 다시 읽어 확인한 뒤 교체(실패 시 원본 보존), 덮어쓰기 때 `.bak` 보관, 정보 손실 경고, 저장 버전 선택.
- **화면 언어(F-40)**: 화면 오른쪽 위에서 한국어 / English를 고르면 재시작 없이 바로 바뀌고 설정에 저장된다. 첫 실행은 Windows 표시 언어를 따른다. CSV 머리글·비교 종류 이름도 선택 언어를 따른다. 영어 사용자 매뉴얼은 이번 범위에서 제외했다(`docs/user-guide.md`는 한국어만).
- **읽기 전용 규칙**: 핸들 관리값(HANDSEED)이 비정상인 파일은 열기·보기·비교만 되고 편집·저장이 막힌다.

## 지원 범위와 제한
| 항목 | 내용 |
|---|---|
| 열기 | DWG R2000(AC1015) ~ 2018(AC1032) |
| 저장 | **AC1021(2007) 이상만**. AC1015·AC1018 원본은 저장 시 더 높은 버전 선택 창이 나온다 |
| AC1015·AC1018 저장 불가 이유 | 라이브러리가 이 두 형식에 한글 등 비ANSI 문자를 쓰지 못한다(`?`로 바뀜) |
| HANDSEED 이상 파일 | 읽기 전용으로 열림(편집·저장 차단) |
| 선종류 | 점선 등은 실선으로 대체 표시(색·선종류 창에서 바꾼 값은 파일에 저장됨) |
| 외부 참조(XREF) | 표시하지 않고 개수·파일 이름만 알림 |
| 3D 객체·래스터 이미지·OLE | 표시하지 않고 알림(저장 때 라이브러리가 보존하는 범위는 `docs/architecture.md` 참고) |
| 화면 언어 | 한국어 / English(영어 번역은 사람 확인 전). 사용자 매뉴얼은 한국어만 |
| 문자 추가 | 한 줄 TEXT만(여러 줄 MTEXT·세로쓰기 제외), 글꼴은 도면에 정의된 문자 스타일 중에서 선택, 정렬은 왼쪽 아래 기준, 최대 256자 |
| 아직 없는 기능(다음 단계 후보) | 폴리선 그리기, 축척, 대칭, 간격 띄우기, 자르기·연장, 겹쳐보기. 배치(종이 공간) 탭도 없음 |
| 알려진 한계 P1 | 해치·스플라인을 복사하고 저장 전에 그 복사본을 또 복사하면 저장된 DWG에서 무늬선·접선을 잃을 수 있음(저장 뒤 복사는 안전, `docs/handoff.md` 9d) |
| 미구현·보류 | 저장 진행 대화상자, 번들 한글 글꼴, 3GB 메모리 감시 등(`docs/architecture.md` 16절) |
| 코드 서명 | 미정(서명 없이 빌드) |

## 빌드·실행·테스트
요구 사항: .NET 10 SDK(`global.json` 10.0.100 이상). 저장소 루트에서 실행한다. 두 스크립트는 같은 일을 하고 같은 종료 코드를 낸다.
| 단계 | Mac / Linux (bash) | Windows (PowerShell) |
|---|---|---|
| 설치(복원) | `./scripts/setup.sh` | `.\scripts\setup.ps1` |
| 실행 | `./scripts/run.sh` | `.\scripts\run.ps1` |
| 린트 | `./scripts/lint.sh` | `.\scripts\lint.ps1` |
| 빌드 | `./scripts/build.sh` | `.\scripts\build.ps1` |
| 테스트 | `./scripts/test.sh` | `.\scripts\test.ps1` |
| 배포 zip(win-x64) | `./scripts/publish.sh` | `.\scripts\publish.ps1` |
| 버전 올리기 | `./scripts/bump-version.sh patch` | `.\scripts\bump-version.ps1 patch` |

- 환경변수: `NUGET_SOURCE_URL`(사내 NuGet 미러, 없으면 nuget.org), `CONFIGURATION`, `LOCKED_MODE=1`, `SKIP_VULN_CHECK=1`. 자세한 내용은 `PROJECT.md` 5절, `docs/handoff.md`.
- 일부 테스트만: `./scripts/test.sh --filter "FullyQualifiedName~AC31"`.
- 산출물: `artifacts/IdpDrawingTool-<버전>-win-x64.zip`(풀어서 `IdpDrawingTool.exe` 실행, 설치·관리자 권한 불필요). `artifacts/`는 커밋하지 않는다.
- 서버·DB가 없으므로 Docker, 마이그레이션, API 계약 테스트, E2E 단계는 없다.

## 폴더 구조
```
src/IdpDrawingTool.Core      도면 모델·편집 명령·비교·선택·스냅·측정 (ACadSharp·Avalonia 비의존)
src/IdpDrawingTool.Dwg       ACadSharp 어댑터 (DWG 읽기·쓰기, 안전 저장)
src/IdpDrawingTool.Desktop   Avalonia 화면·캔버스 그리기·설정
tests/                       Core·Dwg·Desktop(Headless) 시험, PerfTests(성능 측정 콘솔), fixtures(가상 도면)
scripts/                     .sh/.ps1 쌍 스크립트 (CI의 실체)
ci/Jenkinsfile               회사 Jenkins 예시
.github/workflows/ci.yml     GitHub Actions
docs/                        설계·시험·검토·인수 문서
spikes/                      기술 검증 실험 코드·결과
```

## 문서 지도
| 무엇이 궁금한가 | 문서 |
|---|---|
| 프로젝트 개요·스택·명령 | `PROJECT.md` |
| 코딩 규칙·금지 사항 | `AGENTS.md` |
| 요구사항·인수 조건 | `docs/requirements.md` |
| 구조·결정·보류 항목 | `docs/architecture.md` |
| 화면 규칙·문구 | `docs/ui-guide.md`, `docs/ui-mockups/` |
| 스크린샷 | `docs/screenshots/` |
| 사용자 매뉴얼(한 장) | `docs/user-guide.md` |
| 시험 계획·수동 확인 목록 | `docs/test-plan.md` |
| 새 편집 기능 시험 결과(AC-121~176) | `docs/test-results-more-edit-tools.md` |
| 화면 언어 시험 결과(AC-177~198) | `docs/test-results-i18n-language.md` |
| 기술 검증과 사람 확인 절차서 | `docs/spikes/` |
| 코드 리뷰 기록, PR 본문 초안 | `docs/reviews/` |
| auto dev 진행 근거와 사람 확인 항목 | `docs/auto-dev-log.md` |
| 진행 상태 | `docs/status.md` |
| 회사 PC·Bitbucket·CI 이어받기 | `docs/handoff.md` |
| 변경 기록 | `CHANGELOG.md` |
| 오픈소스 라이선스 고지 | `THIRD-PARTY-NOTICES.md` |
| 보안·데이터 규칙 | `docs/security-rules.md` |

## 데이터 규칙
이 저장소에는 가상 도면만 둔다. 회사 실제 도면, 사내 시스템 이름·주소·계정은 넣지 않는다(`docs/security-rules.md`).
