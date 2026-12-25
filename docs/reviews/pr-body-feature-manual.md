## 요약
- 앱 안의 한국어 사용 설명서(HTML, 19개 절, 번호를 붙인 화면 그림 28장)를 추가하고 **도움말 > 사용 설명서**와 도움말 창 단추에서 기본 브라우저로 연다 (F-59, v0.12.0). 인터넷 연결이 필요 없고 배포 zip에 포함된다.
- 그림은 `scripts/manual.sh`(.ps1)로 다시 만든다.
- 함께 고침: 캔버스 커서 라벨의 한글이 네모로 보일 수 있던 글꼴 지정(`CanvasLayers.cs`).
- 진행 모드: **auto dev**, 경량 경로 (`docs/auto-dev-log.md`). `[가정]` 설명서는 한국어만(English 화면에서도 같은 파일), 그림 PNG는 저장소에 커밋.

## 인수 조건 대응
| 조건 ID | 구현 | 테스트 |
|---|---|---|
| AC-500~503 (`docs/requirements.md`) | `Manual/manual.html`, 도움말 메뉴·도움말 창, `IManualOpener` | `ManualTests.cs`, `docs/test-plan.md` |

## 테스트 결과
Mac: `LOCKED_MODE=1 ./scripts/lint.sh` 통과, `./scripts/build.sh` 통과, `./scripts/test.sh` 1808개 통과(Core 740·Dwg 219·Desktop 849, 실패 0), `./scripts/publish.sh` zip에 Manual 파일 포함.

## 화면
`src/IdpDrawingTool.Desktop/Manual/img/` (Mac의 화면 없는 렌더링, 가상 도면)

## 사람이 확인할 항목 (원본 `docs/handoff.md` 8.16)
- Windows에서 메뉴·단추로 브라우저가 열리는지 (미확인)
- 설명서 내용이 실제 동작과 맞는지 읽어 보기 (리뷰는 표본 대조)
- `scripts/manual.ps1` 미실행
- GitHub CI는 기존부터 워크플로 문제로 실패 중이라 이 PR에서도 검증되지 않는다

## 리뷰 의견
- r1: 차단 3·권장 4 → 모두 반영. r2: 차단 0·권장 0
- 참고(미반영): 새 이름으로 저장한 뒤에는 .bak이 생기지 않는 예외, 설정 창의 최근 파일 지우기는 바로 적용, 그림 저장소 용량 (`docs/reviews/feature-manual-r2.md`)

## 의존성 변경
없음

## 사내 정보 미포함 확인
- [x] 비밀값, 사내 스키마·시스템명·URL 없음

🤖 Generated with [Claude Code](https://claude.com/claude-code)
