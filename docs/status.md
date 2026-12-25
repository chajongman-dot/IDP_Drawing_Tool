# 진행 상태

모드: auto dev (2026-12-12 22:00 사람 지시, 근거 docs/auto-dev-log.md). 머지·main push는 사람

## 현재 상태 (2026-12-25)
- 버전 0.12.0. PR #1~#19가 모두 `main`에 머지되었고 열린 PR은 없다.
- 최근 반영: 앱 안의 HTML 사용 설명서 F-59(PR #18), CI 수정(PR #19).
- v0.12.0은 GitHub Release 시험판으로 배포함. PR #19의 수정은 이 시험판에 없다.
- CI(GitHub Actions): `main`에서 ubuntu·windows 빌드·테스트와 win-x64 zip 생성 성공(2026-12-25, `0d3185e`). 그 전까지는 워크플로 파일 오류로 한 번도 실행되지 않았다.
- 자동 시험 1809개(Core 740·Dwg 219·Desktop 850).
- PR #19 확인 남음: 상태 표시줄과 비교 설정 창 눈 확인. 줄 높이는 상태 표시줄만 고정했다. 리뷰 에이전트 검토는 하지 않았고 CHANGELOG에는 넣지 않았다.
- 새 작업은 최신 `main`에서 브랜치를 만든다.
- 사람 지시: 새 기능마다 설명서를 만들어 도움말에 넣는다(`docs/workflow.md` 경량 경로).
- 규칙: 에이전트는 한 번에 하나, 진행 알림 반복 금지(요청 시에만), 머지·main push 금지, 실행 결과는 직접 재실행해 확인.

## 남은 일
- 사람 확인(원본 `docs/handoff.md` 8절): ZWCAD 2024 열림·핸들 유지, Windows 실제 창, 기준 PC 성능 등. 0.12.0 설명서는 8.16절.
- 사람 결정 대기: 저장소 공개(public) 유지 여부(비공개 전환은 미룸), 수정된 `spikes/out/human/` DWG 4개를 되돌릴지(커밋하지 않음), CSV 머리글 언어 정책, 매뉴얼 영어판.

## 다음 작업 메모
- **크기 바꾸기 (제안만 함, 사람 승인 전이므로 시작하지 않는다)**: 지금은 일반 도형의 축척·신축·그립 편집이 없다. 제안 순서는 ① 축척(SCALE, F-34: 기준점과 배율) → ② 그립 편집(끝점·중심·꼭짓점 끌기) → ③ 신축(STRETCH: 영역에 걸친 끝점 이동).
- **테스트 통합 분석 (개선은 나중에 하기로 함)**: 분석 당시(0.11.0) 1799개(Core 740·Dwg 219·Desktop 840), 빌드 포함 108초, Desktop 89초(Mac 측정). 아래 감소량은 시험 이름·소요 시간으로 본 **추정**이며 시험 내용은 하나씩 읽지 않았다.

| 안 | 내용 | 총 개수 | 전체 시간 |
|---|---|---|---|
| ① | 스크린샷 생성 시험 12개를 평소 실행에서 분리(약 -6초), 내 심볼 잠금 대기 시험 2개(각 약 3초) 단축(약 -6초) | 1787 | 약 96초 |
| ② | ① + Desktop 입력값만 다른 시험 합치기(-197, 최대 -14초), 읽기 전용·저장 중 차단 반복(약 -36), 편집 막대(약 -17) | 약 1,540 | 약 80~85초 |
| ③ | ② + Core(-335)·Dwg(-70) 합치기 | 약 1,130 | ②와 비슷 |

- 권고: ①은 적용, Core 합치기는 비권장(시간 이득 거의 없고 실패 원인 찾기가 어려워짐). 시간이 목적이면 Desktop 시험을 두 묶음으로 나눠 동시에 실행하는 방법(약 -40초 추정, 상호 간섭 확인 필요). 토큰 사용량은 ①로 거의 줄지 않는다.

## 열린 질문
- 코드 서명: 제안값 없음. 1차는 서명 없이 빌드하고, 배포 전 사람이 결정 (사내 인증서 서명 / 사내 배포 경로)
- 회사 PC 확인(사람, 절차서 docs/spikes/human-check-sp1-sp2.md): ZWCAD 2024에서 저장 DWG 열림, ZWCAD 개정본 핸들 유지 (SP-1·SP-2) — 일정 필요

## 결정 기록
- CI 수정(2026-12-25): 단계 `shell:`의 `matrix` 참조를 작업 `defaults.run`으로 옮기고, CI에서 드러난 시험 실패(로그 파일 닫힘, 상태 표시줄 줄 높이, 찾아보기 단추 폭)를 고침. PR #19 / 2026-12-25
- 손 도구 F-42 마무리(devops 2차, 2026-12-14): 버전 0.4.0 → 0.5.0([가정] 호환되는 기능 추가라 minor, `bump-version.sh minor`), 새 패키지 없음, 시험 1127개(Core 461, Dwg 148, Desktop 518), 태그 없음, 커밋 안 함 / 2026-12-14
- 끌어서 이동 F-41 마무리(devops 2차, 2026-12-13): 버전 0.4.0 유지(같은 미릴리스 브랜치), 코드 변경 없음, 시험 1109개(Core 461, Dwg 148, Desktop 500), 태그 없음, 커밋 안 함 / 2026-12-13
- 문자 추가·수정 통합 마무리(devops 2차, 2026-12-13): 버전 0.4.0 유지(같은 미릴리스 브랜치의 변경), 코드 변경 없음, 시험 1087개, 태그 없음 / 2026-12-13
- 문자 추가 마무리(devops 2차, 2026-12-13): 버전 0.3.0 → 0.4.0([가정] 호환되는 기능 추가라 minor), 새 패키지 없음(제품 csproj 변경 없음), 시험 1068개, 태그 없음. 작업 폴더의 `spikes/out/human/` DWG 2개 수정본은 커밋하지 않음 / 2026-12-13
- 화면 언어 마무리(devops 2차, 2026-12-13): 버전 0.2.0 → 0.3.0([가정] 호환되는 기능 추가라 minor), 새 패키지 없음, 시험 929개, 태그 없음 / 2026-12-13
(결정 / 후보 / 근거 / 날짜)
- 서비스 형태: 데스크톱 독립 앱 (ZWCAD 플러그인 아님) / 후보: ZWCAD .NET 플러그인 / ZWCAD 없이 DWG를 직접 다루는 도구를 원함 / 2026-12-12
- DWG·DXF 처리 라이브러리 후보: ACadSharp (MIT) / 대안: ODA(유료) / 사람이 추천받아 제안, 최종 확정은 architect / 2026-12-12
- 차단 질문 답변: 편집 1차=삭제·이동·복사·선·문자 수정·레이어 변경·실행 취소·저장 / 비교=같은 파일의 개정본, 핸들 기반 / 표시=나란히 보기만 / ZWCAD 2024 / 2026-12-12
- dwg/ 샘플: sample.dxf는 사람이 ezdxf로 직접 만든 가상 도면(R2018 DXF, 모형 공간 LINE 2·LWPOLYLINE 1·CIRCLE 1·ARC 1·ELLIPSE 1·TEXT 1), make-sample/Program.cs는 ACadSharp DWG 생성기 초안(미실행, DXF와 내용이 다름 — SP-1에서 보완). 2026-12-12 qa-tester가 tests/fixtures/로 이동(SHA-256 동일 확인) / 2026-12-12
- 스택(제안, 승인 ① 대상): .NET 10 LTS, Avalonia 11.3.23, ACadSharp 3.8.67 고정, Serilog, xUnit + Avalonia.Headless / 대안: WPF(Mac 불가), ODA(SP-1 실패 시) / 2026-12-12
- 승인 ①: 사람이 설계 문서 4종 승인, 열린 질문은 모두 제안값 채택 / 2026-12-12
  - 앱 표시 이름: "도면 도구"(제안값) / 기본 저장 형식 AC1032(DWG 2018, 회사 PC 확인 필요) / 번들 한글 글꼴 포함 / Avalonia 11.3 / 스냅 끝점·중점 / 캔버스 기본 배경 검정
  - 승인 시 합의한 후속: ui-designer 지적 3건(AppSettings 필드, 비교 설정 즉시 Probe, 비교 중 메모리 상한)을 architect가 architecture에 반영 (변경 이력 기록)
- 개발 환경: Homebrew dotnet@10 (SDK 10.0.405)을 Mac에 설치, NuGet 미러는 nuget.config 대신 스크립트의 NUGET_SOURCE_URL 환경변수로 처리 / 2026-12-12
- 스파이크 SP-1·SP-2 (Mac, ACadSharp가 만든 가상 도면, 자기 참조 시험): AC1015~AC1032 읽기·쓰기 예외 0, AC1021 이상 왕복 불일치 0, AC1015·AC1018은 한글 저장 불가(9건 불일치), 핸들 왕복 불일치 0이나 라이브러리가 Add 시 핸들을 부여(Core 지정 불가) → 임시 ID + 대응표 방식으로 설계 변경 필요, CadDocument.RestoreHandles() 호출 금지. ZWCAD 2024 열림·핸들 유지는 사람 확인 대기 / 2026-12-12
- 요구 변경(스파이크 결과 후 사람 결정): ① AC1015·AC1018(DWG 2000·2004)은 열기만, 저장 버전 목록은 AC1021 이상만(비ANSI 유무와 무관, Q-29 [가정]) ② HANDSEED 비정상 파일은 읽기 전용으로 열기·보기·비교만 허용, 편집·저장 차단. 신규 AC-107~AC-114, AC-78 수정. requirements·architecture·ui-guide·test-plan 재승인 대상 / 2026-12-12
- 핵심 기능 범위: 도면 보기, 두 도면 비교, 간단한 2D 편집 (편집 상세는 사람이 나중에 정의) / 2026-12-12

- 구현·QA·리뷰(2026-12-13): 구현 단위 1~5 완료, QA 시험 532개(+22), 리뷰 r1 차단 B1 수정 후 540개, r2 차단 0. 근거 `docs/auto-dev-log.md` / 2026-12-13
- 새 편집 기능 마무리(devops 2차, 2026-12-13): 버전 0.1.0 → 0.2.0([가정] 호환되는 기능 추가라 minor), 새 패키지 없음, 시험 852개 / 2026-12-13
- 마무리(devops 2차, 2026-12-13): 버전 0.1.0 유지(릴리스·태그는 사람 승인 후), 배포 zip에 THIRD-PARTY-NOTICES.md 복사 추가(`publish.*`), `.ps1`·GitHub Actions·Jenkins는 미실행 / 2026-12-13

## 지난 기록
아래는 작성 당시의 내용이며 갱신하지 않는다. "PR 대기", "push 대기" 등은 지금 상태가 아니다.

> **이 브랜치 요약 (2026-12-25, `feature/manual`, 0.12.0, auto dev)**
> - 앱 안의 HTML 사용 설명서 F-59(AC-500~503). 구현·리뷰 r1·r2(차단 0)·PR까지. 머지는 사람. 사람 확인은 `docs/handoff.md` 8.16절.
> - 사람 지시: 새 기능마다 설명서를 만들어 도움말에 넣는다(`docs/workflow.md` 경량 경로 5번).
> - v0.11.0은 GitHub Release 시험판으로 배포함(0.12.0은 미배포). GitHub CI는 워크플로 문제로 계속 실패 중(원인 미확인).
>
> **이 브랜치 요약 (2026-12-25, `feature/modify-tools`, 0.11.0, auto dev)**
> - 다듬기 F-55 간격띄우기(F)·F-56 자르기(X)·F-57 연장(E)·F-58 대칭(V)(AC-461~499, US-54~57, Q-43·Q-44 가정). 구현 순서는 대칭 → 간격띄우기 → 자르기 → 연장(architecture 5.19.6).
> - 구현·QA·리뷰 r1(차단 1 B1 저장 결함 수정 b9ec2dd, 권장 2·참고 2 반영)·재리뷰 r2(차단 0, 참고 1 미반영: 지운 폴리선 저장→실행 취소→저장 시험 공백, `docs/reviews/feature-modify-tools-r1.md`)·마무리 문서(VERSION 0.11.0, CHANGELOG, README, user-guide, PROJECT 2절, handoff 8.15절) 완료. PR 본문 `docs/reviews/pr-body-feature-modify-tools.md`(기준 `main`).
> - 시험 Core 740·Dwg 219·Desktop 840 통과, 건너뜀 0(Mac, 팀장 실행, r2 이후).
> - 사람 확인: ZWCAD 2024 열기, 자른 도면 저장, 연관 해치·치수, XData, 정점 5,000 상한, AC-487 기준 PC 성능, Windows 실행, Q-43·Q-44는 `docs/handoff.md` 8.15절(131~138). push·PR 생성은 사람 지시 대기. 머지는 사람이 한다.
>
> **이전 브랜치 요약 (2026-12-25, `feature/precision-input`, 0.10.0, auto dev, `main` 반영됨)**
> - 정확히 찍기 F-52 직교(F8)·F-53 객체 스냅 7종(끝점·중점·중심·교차점·사분점·수직·접점)·F-54 좌표 입력 확장(`거리<각도`, 직접 거리 입력)(AC-435~460, US-51~53, Q-42 가정). `feature/toolbar-groups`(0.9.0) 위에 쌓았다. 두 브랜치는 PR #14·#15로 머지되어 `main`에 반영되었다(사람이 머지, 2026-12-25 확인).
> - 구현·QA·리뷰 r1(차단 0, 권장 1 수정 a969c4d, 참고 2 미수정, `docs/reviews/feature-precision-input-r1.md`)·마무리 문서(VERSION 0.10.0, CHANGELOG, README, user-guide, PROJECT 2절, handoff 8.14절) 완료. PR 본문 `docs/reviews/pr-body-feature-precision-input.md`.
> - 자동 시험 Core 687·Dwg 195·Desktop 810 통과(Mac, 팀장 실행). AC-460 극단 조건 Mac p95 85~94ms(기준 20ms 초과), 기준 PC 미측정. 편집 직후 첫 이동 약 0.27초(Mac). Windows 실기 F8·Shift, 스냅 표식 7종 눈 확인, Q-42 가정은 미확인(`docs/handoff.md` 8.14절).
>
> **이전 브랜치 요약 (2026-12-24, `feature/draw-tools`, 0.8.0, auto dev)**
> - 그리기 확장 F-48 폴리선(P)·F-49 사각형(B)·F-50 원 2점·3점·F-51 호 중심·시작·끝(AC-390~424, US-47~50, Q-39·Q-41 가정). 구현·QA·리뷰 r1(차단 0, 권장 1은 문서로 처리, 참고 N1~N4 미수정, `docs/reviews/feature-draw-tools-r1.md`)·마무리 문서(VERSION 0.8.0, CHANGELOG, README, user-guide, PROJECT 2절, handoff 8.12절) 완료.
> - 자동 시험 Core 657·Dwg 195·Desktop 770 통과(Mac). Windows 실행과 ZWCAD 2024 열림은 미확인(`docs/handoff.md` 8.12절 113~118번).
> - PR #11(0.7.0)이 머지된 `main`에서 시작했다. PR 본문 `docs/reviews/pr-body-feature-draw-tools.md`. push와 PR 생성까지 하고 머지는 사람이 한다.
>
> **이전 작업(2026-12-13 인계용 요약)**
> - 브랜치 쌓임: `main` → `feature/requirements`(PR #1 열림, 머지 전) → `feature/edit-toolbar`(원격 있음, PR 없음) → `feature/more-edit-tools`(원격 push 완료, v0.2.0, PR 없음, 본문 초안 `docs/reviews/pr-body-feature-more-edit-tools.md`) → **`feature/i18n-language`(현재, v0.3.0, 로컬만, push 대기)**.
> - **(0.7.0, 현재 브랜치 `feature/layer-filter`) F-47 레이어 패널 필터(AC-367~389, US-46, Q-38)**: 이름 검색·모두 켜기/끄기·고른 레이어만 남기기(화면 표시만, 저장·실행 취소 안 함). 구현·QA·리뷰 r1(차단 0·권장 2 반영) 완료, 마무리(devops 2차) 문서 반영 완료. 자동 시험 1343개 통과(Core 559, Dwg 161, Desktop 623), 빌드 경고 0. 취약점 점검은 건너뜀(미확인). 사람 확인은 `docs/handoff.md` 8.11절(106~112). 커밋·push·PR은 팀장·사람 지시 대기. PR 본문 초안 `docs/reviews/pr-body-feature-layer-filter.md`. 번호·VERSION·CHANGELOG는 feature/point-solid(F-46 등) PR과 충돌 가능, 병합 순서는 사람이 정한다.
> - **(0.6.2, 현재 브랜치 `feature/point-solid`) F-46 POINT·SOLID 지원(AC-342~366, AC-347a·AC-354a, US-45, Q-37)**: 실제 DWG에서 점·솔리드가 보이지 않던 문제 해결, 지원 객체 12종→14종. 구현(Core·Dwg 3753c60, Desktop 7e3376a)·리뷰 r1(차단 0, 권장 4 반영 b1a3883)·마무리(devops 2차) 문서 반영 완료. 자동 시험 1391개 통과(Core 599, Dwg 170, Desktop 622, 팀장 직접 확인), 린트 OK, 경고 0. push·PR은 아직 하지 않았다. 선행 브랜치 `feature/in-app-file-dialog`가 머지된 뒤 `main` 기준 PR. 사람 확인은 `docs/handoff.md` 8.10절(97~104번)
> - **(0.6.1, `feature/in-app-file-dialog`) F-45 앱 자체 파일 열기·저장 창(S-15, AC-325~341, US-44, Q-36)**: Windows 기본 선택창이 개인 PC에서 마우스 무응답·5초 후 종료되어 앱 안의 창으로 대체(원인 미규명, 우회). 구현·리뷰 r1(차단 1 해결, b5f50a3)·r2(차단 0) 완료, 마무리(devops 2차) 문서 반영 완료. 자동 시험 1362개 통과(리뷰 r2 시점 팀장 보고: Core 586, Dwg 161, Desktop 615). 커밋·push·PR은 아직 하지 않았다(사람 지시 대기). 사람 확인은 `docs/handoff.md` 8.9절(85~96번, AC-338 개인 PC 10회 연속이 먼저). PR 본문 초안 `docs/reviews/pr-body-feature-in-app-file-dialog.md`, 기준 브랜치 `main`.
> - **(0.6.0, `feature/symbols`) F-43 내장 심볼 삽입·수정(AC-283~308, US-42, Q-35)과 F-44 사용자 심볼 만들기·내 라이브러리·관리(AC-309~324, US-43)**: 구현(단위 ①②)·QA·리뷰 r1(차단 0·권장 5 반영)·r2(차단 0·권장 2 반영) 완료, 마무리(devops 2차) 문서 반영 완료. 자동 시험 1311개 통과(Core 553, Dwg 161, Desktop 597), 빌드 경고 0. 린트 서식 검사 통과, 취약점 점검은 이 환경에서 NuGet 감사 응답 500으로 실패(환경 문제, 재실행 필요. `SKIP_VULN_CHECK=1`은 통과). 사람 확인은 `docs/handoff.md` 8.8절(72~). 커밋·push·PR은 아직 하지 않았다(사람 지시 대기). PR 본문 초안 `docs/reviews/pr-body-feature-symbols.md`. 기준 브랜치는 PR 생성 시 확정.
> - **(0.5.0, `feature/hand-pan`) F-42 손 도구(AC-257~282, US-41, Q-34)**: 구현·QA·리뷰 r1(차단 0·권장 3 반영·참고 4) 완료, 마무리(devops 2차) 문서 반영 완료. 자동 시험 1127개 통과(Core 461, Dwg 148, Desktop 518), 린트·빌드 경고 0. 사람 확인은 `docs/handoff.md` 8.7절(66~71번). 커밋·push·PR은 아직 하지 않았다(사람 지시 대기). PR 본문 초안 `docs/reviews/pr-body-feature-hand-pan.md`.
> - **(0.4.0, `feature/add-text`) F-41 끌어서 이동(AC-243~256, US-40, Q-33)**: 구현·QA·리뷰 r3(차단 0·권장 4 반영·참고 2 반영, 참고 1·4 보류) 완료. 마무리(devops 2차) 문서 반영 완료, 자동 시험 1109개 통과(Core 461, Dwg 148, Desktop 500). 사람 확인은 `docs/handoff.md` 8.6절 61~65번. 커밋·push·PR은 아직 하지 않았다.
> - **(0.4.0, 현재 브랜치 `feature/add-text`) F-31 문자 추가·수정**: 문자 내용 수정(F-30)을 F-31 수정 모드로 통합(S-10·'문자 수정' 단추 제거, 막대 15단추). 구현·QA·리뷰 r1(차단 0·권장 3 반영)·r2(차단 0·권장 2 반영) 완료, 자동 시험 1087개 통과(Core 461 + Dwg 148 + Desktop 478), 린트·빌드 경고 0. 마무리 문서(버전 0.4.0, CHANGELOG, README, user-guide, handoff 8.6절, PR 본문) 통합 반영 완료. PR 본문 초안 `docs/reviews/pr-body-feature-add-text.md`(기준 브랜치 `feature/i18n-language`). 사람 확인은 `docs/handoff.md` 8.6절. 커밋·push·PR은 아직 하지 않았다(사람 지시 대기).
> - **F-40 화면 언어(한국어/English)**: 구현·QA·코드 리뷰 완료. 자동 시험 929개 통과(Core 377 + Dwg 138 + Desktop 414), AC-177~198 22개 중 17 통과·5 "통과(공백)"·실패 0(`docs/test-results-i18n-language.md`), 리뷰 r1 차단 0·권장 4·참고 3(`docs/reviews/feature-i18n-language-r1.md`). 마무리(devops 2차) 문서 완료: CHANGELOG 0.3.0, README, user-guide, handoff 8.5절, Windows 확인 절차서 `docs/spikes/human-check-i18n.md`, PR 본문 초안 `docs/reviews/pr-body-feature-i18n-language.md`. **다음: 팀장 커밋 → push(PR은 사람 지시 시). 쌓인 PR이면 base는 `feature/more-edit-tools`.**
> - 사람 확인 항목의 원본은 `docs/handoff.md` 8절(이 기능은 8.5절): Windows 5항목, 영어 번역 품질(불확실 14키), 영어 대화상자 S-7·S-9·S-10·S-12, 큰 도면 전환 지연, CSV 파일 이름 형식 변경 등.
> - 사람 결정 대기: 저장소 `IDP_Drawing_Tool`이 **공개(public)** 상태(비공개 전환은 사람이 다음으로 미룸), 샘플 `spikes/out/human/` 아래 수정된 DWG 2개를 되돌릴지(커밋하지 않고 남겨 둠), CSV 머리글 언어 정책, 매뉴얼 영어판 필요 여부(이번 범위 제외).
> - 규칙: 에이전트는 한 번에 하나, 진행 알림 반복 금지(요청 시에만), 머지·main push 금지, 실행 결과는 직접 재실행해 확인.

| 항목 | 상태 |
|---|---|
| 요구사항 | 자동 진행(auto dev). 사람 검토 대기 |
| 설계 (architecture, ui-guide. 데스크톱 독립 앱이라 openapi·db-design 없음) | requirements·architecture·spike-plan·ui-guide 승인됨, 승인 후 변경분과 구현 동기화(2026-12-13)는 자동 진행(auto dev), 사람 검토 대기 |
| 승인 ① | 승인됨 (2026-12-12). 요구 변경 후 requirements·architecture·ui-guide·test-plan 재승인은 auto dev로 대체(자동 진행) |
| 준비 (devops 1차, 테스트 계획) | 완료 (Mac 빌드·린트·테스트 통과. .ps1·GitHub Actions는 미실행) |
| 구현 | 완료 (단위 1 Core 기반, 2 Dwg 어댑터, 3 Core 선택·스냅·측정·비교, 4 Desktop 셸·캔버스·보기, 5 편집·저장·비교·설정 화면. 보류·미구현 14행은 architecture 16절) |
| 검증 (QA) | 완료(Mac 자동 시험 기준): 532개 통과 → 리뷰 수정 후 540개(Core 254, Dwg 101, Desktop 185) 통과, 구현 결함 없음. 유효 AC 104개 중 자동 102, 자동 없음 2(AC-19 성능, AC-84 ZWCAD 열림), 부분 통과 2(AC-12·AC-109). 수동 M-1~M-11 대기 |
| 쿼리 성능 검토 | 해당 없음 (DB 없음) |
| 리뷰 | 완료: r1 차단 1(B1 저장이 백그라운드 스레드에서 Core 상태 변경) → 수정 → r2 차단 0 (`docs/reviews/feature-requirements-r1.md`, `-r2.md`) |
| 마무리 (devops 2차) | 완료 (README, handoff, CHANGELOG, THIRD-PARTY-NOTICES, PR 본문 초안, 버전 0.1.0 유지) |
| PR / 승인 ② | PR 대기 (본문 초안 `docs/reviews/pr-body-feature-requirements.md`). 머지·승인은 사람. 사람 확인 항목은 `docs/handoff.md` 8절 |

### POINT·SOLID 브랜치 `feature/point-solid` (버전 0.6.2)
| 항목 | 상태 |
|---|---|
| 요구·설계 | F-46 pm 요구(AC-342~366, AC-347a·AC-354a 보완, Q-37 가정), 설계 architecture 5.16. 팀장이 architect·ui-designer·qa 계획 단계를 생략하고 frontend-dev가 구현(auto dev) |
| 구현 | Core·Dwg 3753c60(모델·읽기·저장·선택·스냅·비교, 미지원 집계 제외), Desktop 7e3376a(점 표식 PDMODE·PDSIZE, 솔리드 채움, 속성 창, ko/en 문구), 리뷰 r1 반영 b1a3883(PDMODE 100 인식, AC 시험 보강, AC-347a·354a 문서 보완, Q-37 정정) |
| 리뷰 | r1 차단 0, 권장 4 모두 반영(재리뷰 생략: 변경 작고 차단 없음). 파일 `docs/reviews/feature-point-solid-r1.md`. 참고 N1·N2는 8.10절 104번 |
| 검증 | 자동 시험 1391개 통과(Core 599, Dwg 170, Desktop 622), 린트 OK, 빌드 경고 0. 환경은 Mac뿐 |
| 마무리 (devops 2차) | 완료: 버전 0.6.2(`scripts/bump-version.sh 0.6.2`), CHANGELOG `[0.6.2]`, handoff 8.10절, test-plan 1.13절, README, user-guide, PROJECT.md 2절, PR 본문 초안 `docs/reviews/pr-body-feature-point-solid.md`(기준 `main`, 선행 PR 머지 후) |
| 남은 일 | 커밋·push·PR(사람 지시, 선행 `feature/in-app-file-dialog` 머지 뒤 `main` 기준), ZWCAD 2024 열림(AC-355), DWG TRACE(AC-345), 기준 PC 성능과 메모리(AC-357), PDMODE 육안, 점 선택 5px 불편 여부(AC-347a), 스크린샷. 목록은 `docs/handoff.md` 8.10절 |

### 앱 자체 파일 창 브랜치 `feature/in-app-file-dialog` (버전 0.6.1)
| 항목 | 상태 |
|---|---|
| 요구·구현 | F-45 pm 요구(AC-325~341, Q-36 가정), 구현 frontend-dev(Core `FileBrowsing`, Desktop S-15 `FileDialogWindow`·`FileDialogViewModel`·`InAppFileDialogService`, `lastfolder.json`). 설계 architecture 5.15, ui-guide S-15(auto dev, 팀장이 architect·ui-designer·qa 계획을 생략) |
| 리뷰 | r1 차단 1(경로 존재 확인이 UI 스레드) → b5f50a3에서 해결, r2 차단 0. 파일 `docs/reviews/feature-in-app-file-dialog-r1.md`·`-r2.md` |
| 마무리 (devops 2차) | 완료: 버전 0.6.1(`scripts/bump-version.sh 0.6.1`), CHANGELOG `[0.6.1]`, README, user-guide, PROJECT.md 2절, handoff 8.9절, test-plan 1.12절, PR 본문 초안 `docs/reviews/pr-body-feature-in-app-file-dialog.md` |
| 남은 일 | 커밋·push·PR(사람 지시, 기준 `main`), AC-338 개인 PC 10회, UNC 10초 안내, 빈 드라이브·숨김 폴더, S-15 스크린샷, Tab 순서, 원인 재규명 필요 여부(`docs/handoff.md` 8.9절) |

### 심볼 브랜치 `feature/symbols` (버전 0.6.0)
| 항목 | 상태 |
|---|---|
| 기능 | 내장 심볼 10종 삽입(S-14, 위치·배율·각도·레이어, 연속 배치, 단축키 I, 막대 17단추)과 선택 심볼 수정(F-43, AC-283~308). 사용자 심볼 만들기(선택에서·새로 그려서), 내 라이브러리(`%APPDATA%\IdpDrawingTool\symbols.json`), 이름 바꾸기·삭제(F-44, AC-309~324) |
| 구현·QA | 완료. 자동 시험 1311개 통과(Core 553, Dwg 161, Desktop 597). 시험 추적 `docs/test-plan.md` 1.11절. 스크린샷 미작성, Windows 미실행 |
| 리뷰 | r1 차단 0·권장 5(반영)·참고 4·확인 필요 3(`docs/reviews/feature-symbols-r1.md`). r2 차단 0·권장 2(반영)·참고 2(`docs/reviews/feature-symbols-r2.md`) |
| 설계 | requirements F-43·F-44·US-42·43·Q-35, architecture 5.14, 스파이크 SP-14 통과 118/118(`docs/spikes/results-sp14.md`) |
| 마무리 (devops 2차) | 완료: 버전 0.6.0(`[가정]` minor), CHANGELOG `[0.6.0]`, README, user-guide, PROJECT.md 2절, handoff 8.8절, PR 본문 초안 `docs/reviews/pr-body-feature-symbols.md` |
| PR / 승인 ② | PR 대기(push 전). 기준 브랜치는 `feature/more-edit-tools`를 기본으로 하되 PR 생성 시 확정(PR #5 main 반영 여부 확인). 사람 확인은 `docs/handoff.md` 8.8절 |

### 손 도구 브랜치 `feature/hand-pan` (버전 0.5.0)
| 항목 | 상태 |
|---|---|
| 기능 | 손 도구 켜기·끄기(편집 막대 손 단추, 보기 메뉴, H), 켜진 동안 끌어 화면만 이동, Esc·선택·H·다른 편집 명령으로 끔, 읽기 전용·저장 중·비교 화면(S-6)에서도 사용, 켜짐은 저장 안 함 (F-42, AC-257~282). 편집 막대 15→16단추 |
| 구현·QA | 완료. 자동 시험 1127개 통과(Core 461, Dwg 148, Desktop 518). 시험 파일 `HandToolTests.cs`. AC 26개 중 자동 태그 21개, 자동 태그 없음 5개(262 커서, 268 배율 한계, 277 성능, 279 위치 유지, 280 일시 이탈 복귀). `docs/test-plan.md` 1.10절 |
| 리뷰 | r1 차단 0·권장 3(반영)·참고 4(`docs/reviews/feature-hand-pan-r1.md`) |
| 설계 | requirements F-42·US-41·AC-257~282·Q-34, architecture 5.13 |
| 마무리 (devops 2차) | 완료: 버전 0.5.0(`[가정]` minor), CHANGELOG `[0.5.0]`, README, user-guide, PROJECT.md 2절, handoff 8.7절, test-plan 1.10절, architecture 5.13, PR 본문 초안 `docs/reviews/pr-body-feature-hand-pan.md` |
| PR / 승인 ② | PR 대기(push 전). 기준 브랜치 `feature/more-edit-tools`. 이 이력에 0.4.0 병합 커밋(`8490937`)이 있어 기준 diff에 앞 변경이 함께 보인다. 사람이 기준을 정한다. 사람 확인은 `docs/handoff.md` 8.7절 |

### 문자 추가 브랜치 `feature/add-text` (버전 0.4.0)
| 항목 | 상태 |
|---|---|
| 기능 | 한 줄 TEXT 추가(위치·내용·높이·글꼴·색·각도)와 선택한 TEXT 수정 모드(내용·높이·글꼴·색·각도, 위치·레이어 제외), 입력 창 S-13 공용, 막대 15단추, 단축키 T·F2 (F-31, AC-199~242). 끌어서 이동(F-41, AC-243~256): 선택 객체 4픽셀 이상 끌기, 이동 명령 재사용 |
| 구현·QA | 완료. 자동 시험 1109개 통과(Core 461, Dwg 148, Desktop 500). AC-222 사람 확인, AC-227 미측정, FX-BAD 미수행, 수정 모드 화면 미확인. 끌어서 이동은 자동 시험만(화면·성능 미확인) |
| 리뷰 (끌어서 이동) | r3: 차단 0·권장 4(반영)·참고 4(권장·참고 2 반영, 참고 1·4 보류). `docs/reviews/feature-add-text-r3.md` |
| 설계 | architecture 5.11, requirements Q-32 가정, 스파이크 SP-13 통과 66/66(`docs/spikes/results-sp13.md`) |
| 리뷰 | r1 차단 0·권장 3(반영)·참고 2(`docs/reviews/feature-add-text-r1.md`). r2(통합 후) 차단 0·권장 2(반영)·참고 5(`docs/reviews/feature-add-text-r2.md`) |
| 마무리 (devops 2차) | 완료(추가·수정 통합 반영): 버전 0.4.0, CHANGELOG, README, user-guide, handoff 8.6절, PR 본문 초안 `docs/reviews/pr-body-feature-add-text.md` |
| PR / 승인 ② | PR 대기(push 전). **기준 브랜치는 `feature/i18n-language`**. 머지 순서: PR #1 → `feature/edit-toolbar` → `feature/more-edit-tools` → `feature/i18n-language` → 이 브랜치. 사람 확인은 `docs/handoff.md` 8.6절 |

### 화면 언어 브랜치 `feature/i18n-language` (버전 0.3.0)
| 항목 | 상태 |
|---|---|
| 기능 | 화면 언어 한국어/English 즉시 전환·설정 저장·첫 실행 OS 언어·CSV 머리글 언어 (F-40, AC-177~198) |
| 구현·QA | 완료. 자동 시험 929개 통과(Core 377, Dwg 138, Desktop 414). AC 22개 중 통과 17, "통과(공백)" 5(AC-179·185·189·192·197), 실패 0. `docs/test-results-i18n-language.md` |
| 리뷰 | r1 차단 0·권장 4·참고 3. R1·R2 수정, R3 보류, R4 중 일부 시험 추가. 재리뷰 생략(`docs/reviews/feature-i18n-language-r1.md`) |
| 마무리 (devops 2차) | 완료: 버전 0.3.0, CHANGELOG, README, 사용자 매뉴얼(한국어만), handoff 8.5절, `docs/spikes/human-check-i18n.md`, PR 본문 초안 `docs/reviews/pr-body-feature-i18n-language.md` |
| PR / 승인 ② | PR 대기(push 전). **머지 순서**: PR #1 → `feature/edit-toolbar` → `feature/more-edit-tools` → 이 브랜치. 사람 확인 항목은 `docs/handoff.md` 8.5절 |

### 새 편집 기능 브랜치 `feature/more-edit-tools` (버전 0.2.0)
| 항목 | 상태 |
|---|---|
| 기능 | 회전·원·호·색선종류·구역 확대·편집 도구 막대 15단추 (F-25·27·28·33·38·39, AC-121~176) |
| 구현·QA | 완료. 자동 시험 852개 통과(Core 370, Dwg 138, Desktop 344, 경고 0). AC 56개 중 통과 54, 사람 확인 2(AC-172·174 기준 PC 100ms). `docs/test-results-more-edit-tools.md` |
| 리뷰 | r1 차단 B1 수정, r2 읽은 범위에서 차단 없음(`docs/reviews/feature-more-edit-tools-r1.md`·`-r2.md`) |
| 마무리 (devops 2차) | 완료: 버전 0.2.0, CHANGELOG, README, 사용자 매뉴얼, handoff, PR 본문 초안 `docs/reviews/pr-body-feature-more-edit-tools.md` |
| PR / 승인 ② | PR 대기. **머지 순서**: PR #1(`feature/requirements`) → `feature/edit-toolbar` → 이 브랜치. 사람 확인 항목은 `docs/handoff.md` 8절(9a~9d) |

### 이전 "남은 일" 목록
0f. (0.6.2) POINT·SOLID(F-46): 커밋·push 후 PR(사람 지시, 선행 `feature/in-app-file-dialog` 머지 뒤 `main` 기준), 사람 확인 97~104번(`docs/handoff.md` 8.10절), 머지 후 태그 `v0.6.2`은 사람 지시로만
0e. (0.6.1) 앱 자체 파일 창(F-45): 커밋·push 후 PR(사람 지시, 기준 `main`), AC-338 개인 Windows PC 10회 연속 조작, UNC 10초 안내, 빈 이동식 드라이브, 숨김 폴더, S-15 스크린샷, Tab 순서, 리뷰 r2 권장 4건(`docs/handoff.md` 8.9절). 머지 후 태그 `v0.6.1`은 사람 지시로만
0d. (0.6.0) 심볼: 커밋·push 후 PR(사람 지시, 기준 브랜치 확정), ZWCAD H14-1(블록 정의·INSERT·BYBLOCK 색)·H14-2(한글·공백 블록 이름), 새로 그려서 만들기·관리 창 스크린샷, 기준점 클릭 방식 필요 여부, 라이브러리 손상·동시 실행(`docs/handoff.md` 8.8절), 머지 후 태그 `v0.6.0`은 사람 지시로만
0c. (0.5.0) 손 도구: 커밋·push 후 PR(사람 지시, 기준 `feature/more-edit-tools`, 앞 브랜치 머지 순서 확인), 사람 확인 Q-34·커서 모양·S-6 단추 필요 여부·재시작 시 꺼짐(`docs/handoff.md` 8.7절), 머지 후 태그 `v0.5.0`은 사람 지시로만
0b. (0.4.0) 문자 추가·끌어서 이동: 커밋·push 후 PR(사람 지시, 기준 `feature/i18n-language`), ZWCAD 표시 H5-1~3·Windows 창·영어 번역·AC-227 성능, 끌기 화면·성능·Q-33(`docs/handoff.md` 8.6절), 머지 후 태그 `v0.4.0`은 사람 지시로만
0a. (0.3.0) 화면 언어: 커밋·push 후 PR(사람 지시), Windows 5항목·영어 번역 확인(`docs/handoff.md` 8.5절, 절차서 `docs/spikes/human-check-i18n.md`), 머지 후 태그 `v0.3.0`은 사람 지시로만
0. (0.2.0) PR #1 → 편집 도구 막대 → 이 브랜치 순서로 검토·머지, 새 기능의 ZWCAD 확인·S-12 실화면·알려진 한계 P1(`docs/handoff.md` 8.1절 9a~9d), 머지 후 태그 `v0.2.0`은 사람 지시로만
1. 사람: ZWCAD 2024 열림·핸들 유지 확인 → Windows 실제 창 → 기준 PC 성능 → 기타 결정 (`docs/handoff.md` 8절 번호 순)
2. 사람: PR 검토·머지(승인 ②), 머지 후 태그 `v0.1.0` 지시
3. CI: GitHub Actions·Windows `.ps1`·Jenkins 첫 실행 확인
4. 보류 항목 선택(architecture 16절), 리뷰 N5~N7·`DrawingOpener.LogException` 정정(src 수정), 코드 서명·번들 글꼴·앱 이름 결정
5. 제3자 고지의 `확인 필요` 항목 정리, 앱 정보 화면과 THIRD-PARTY-NOTICES.md 연결
