# 코드 리뷰: feature/manual r1 (origin/main..0270188)

code-reviewer 보고. 보안 점검 미수행, 린트·빌드·테스트·publish는 리뷰어가 실행하지 않음(팀장 확인: 1806 통과, 경고 0). 차단 3, 권장 4, 참고 4.
약칭: D=`src/IdpDrawingTool.Desktop`, T=`tests/IdpDrawingTool.Desktop.Tests`

## 차단
- B1 `D/Manual/manual.html:185` 면적을 "점을 찍어" 잴 수 있다는 설명은 틀림. 면적 모드는 닫힌 객체만 고른다(`D/ViewModels/MeasureViewModel.cs:40,69-72`).
- B2 `D/Manual/manual.html:370` 비교 시작 때 도면이 닫히고 저장을 묻는 것은 메모리 예산 초과 때만(`D/ViewModels/MainWindowViewModel.Compare.cs:164-167`). 보통은 도면을 유지하고 저장 안 한 편집은 비교에 반영되지 않음. 조건을 나눠 쓰고 먼저 저장하라고 안내.
- B3 `D/Manual/img/main.png` 번호 7(안내줄)의 위치와 테두리가 틀림(`T/ManualCaptureTests.cs:66`의 영역 확장).

## 권장
- R1 `T/ManualCaptureTests.cs:27-35` 환경 변수가 없으면 단언 없이 통과하면서 AC-502로 집계됨.
- R2 번호가 글자를 가림: `compare.png` 1번, `status.png` 2·3번.
- R3 `T/ManualTests.cs` 도움말 창의 `S11.Manual` 단추와 메뉴 바인딩 시험 없음.
- R4 `docs/ui-guide.md`, `docs/test-plan.md`에 F-59 미반영.

## 참고
- N1 PNG 약 2.0MB. 다시 만들 때마다 이력이 늘어남. 화면이 바뀔 때만 한 OS에서 재생성.
- N2 `scripts/manual.sh`·`.ps1`이 그림 폴더를 먼저 지워 실패하면 그림이 사라진 채 남음.
- N3 `manual.html:388` `.bak` 보관은 앱 실행 중 세션 기준.
- N4 `docs/user-guide.md:44-45` 면적 설명이 서로 다름(기존 문제, B1의 출처로 보임).

## 확인 결과
- 파일 열기 경로는 고정 값이라 외부 입력 없음. 파일 없음·실행 실패는 안내 창 처리.
- `CanvasLayers.cs` 수정의 회귀는 찾지 못함.
- 설명서 대조는 표본 확인이며 전 문장 확인은 아님.
