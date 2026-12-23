## 요약
- F-45 앱 자체 파일 열기·저장 창(S-15, AC-325~341, US-44, Q-36 가정)을 추가하고 Windows 기본 파일 선택창 호출을 없앴다. 개인 Windows PC에서 기본 선택창이 뜬 뒤 마우스가 먹지 않고 약 5초 뒤 앱이 꺼지던 문제에 대한 **우회**다. 원인은 규명하지 못했다.
- 대상 호출부: 열기(Ctrl+O, 시작 화면, 비교 설정 A·B 파일 선택), 다른 이름으로 저장(Ctrl+Shift+S), 비교 결과 CSV 내보내기. 같은 창이 열기 모드와 저장 모드로 뜬다.
- 마지막 폴더는 `%APPDATA%\IdpDrawingTool\lastfolder.json`에 폴더 경로만 기억한다(설정 파일 전체 재저장과 분리).
- 버전 0.6.1 (`VERSION`, CHANGELOG `[0.6.1]`).
- 진행 모드: **auto dev로 진행됨**. 사람 대신 넘긴 지점과 가정은 `docs/auto-dev-log.md`(2026-12-23 행), 사람이 확인할 항목의 원본은 `docs/handoff.md` 8.9절(85~96번)이다.
- 머지·승인은 사람이 한다. 기준 브랜치 `main`.

## 인수 조건 대응
| 조건 ID | 구현 | 테스트 |
|---|---|---|
| AC-325 열기 모드 기본·창 구성·기본 선택창 미호출 | `FileDialogWindow`, `InAppFileDialogService` | Desktop `S15_AC325_…` |
| AC-326 목록 정렬·확장자·숨김 제외 | `FileBrowsing` | Core `AC326_…` (3건) |
| AC-327 탐색·상위·드라이브 목록 | `FileDialogViewModel` | Core·Desktop `AC327_…` |
| AC-328 경로 입력·따옴표·잘못된 경로 | `PathInput` | Core·Desktop `AC328_…` |
| AC-329 응답 없는 경로 비차단·시한 | 백그라운드 작업 + 10초 시한 | Core·Desktop `AC329_…` (Windows 실제 UNC는 사람 확인 #86) |
| AC-330 파일 선택·열기 단추 활성 | 선택 전 열기 비활성 | Desktop `AC330_…` |
| AC-331 마지막 폴더 기억·폴백 | `LastFolderStore` (임시 파일 + 교체) | Desktop `AC331_…` (4건) |
| AC-332 저장 모드·CSV 목록 | 저장 모드 목록 필터 | Desktop `AC332_…` |
| AC-333 확장자 자동·예약 이름 | `SaveFileName.Check` | Core·Desktop `AC333_…` |
| AC-334 덮어쓰기 확인은 기존 흐름 | 창은 경로만 반환 | 새 시험 이름 없음(기존 `SaveFlowTests` 근거, 사람 확인 권장) |
| AC-335 접근 불가 폴더 | 직전 폴더 유지·안내 | Core·Desktop `AC335_…` |
| AC-336 대량 목록·취소 | 읽기 세대 번호 취소 | Core `AC336_…` (5000개 시험) |
| AC-337 키보드·접근성 | 시작 포커스, 단축키 | 일부만 시험(Tab 순서 시험 없음, 사람 확인 #91) |
| AC-338 마우스 회귀·개인 PC 10회 | 수동 확인 | 자동 시험 없음(사람 확인 #85) |
| AC-339 화면 언어 전환 | 열린 창 문구 갱신 | Desktop `AC339_…` (2건) |
| AC-340 호출부·인터페이스 유지 | `IFileDialogService` 유지 | Desktop `AC340_…` |
| AC-341 정규화·UNC | `Path` 정규화 | Core `AC341_…` (Windows에서만 전체 실행, #89) |

## 테스트 결과
- 리뷰 r2 시점 팀장 보고: `LOCKED_MODE=1 ./scripts/lint.sh && ./scripts/build.sh && ./scripts/test.sh` 기준 자동 시험 **1362개 통과**(Core 586, Dwg 161, Desktop 615), 실패 0, 빌드 경고 0.
- 실행 환경은 Mac(.NET 10, Avalonia Headless)뿐이다. Windows `.ps1` 스크립트와 Windows 실제 창은 이 PR에서 실행하지 않았다.
- 이 PR의 문서 변경(버전·CHANGELOG·handoff·test-plan 등)은 코드를 바꾸지 않는다.

## 화면 스크린샷
- S-15 스크린샷은 없다. Windows 실제 창에서 확인한 뒤 `docs/screenshots/`에 추가한다(사람 확인 #90). 화면 규칙은 `docs/ui-guide.md` S-15.

## 리뷰 의견
- 차단: 없음. r1 차단 1(경로 존재 확인이 UI 스레드에서 동기로 실행됨)은 `b5f50a3`에서 백그라운드 작업과 10초 시한으로 고쳤고 r2에서 해결을 확인했다.
- 권장(비차단, 사람 확인 #93~96으로 넘김):
  - 방치된 작업이 OS 시한까지 스레드 풀 스레드를 점유할 수 있다(무응답 UNC에서 Enter 반복 시).
  - 예외가 드물게 "시간 초과"로 보고될 수 있다.
  - 저장 모드에서 Invalid일 때 확인이 최악 20초 걸릴 수 있다.
  - 초기화 중 사용자 이동이 실패하면 현재 폴더와 드라이브 목록이 없는 상태가 될 수 있다.
- 참고: r1 권장 1·2·4·5(초기화 경합, 언어 전환 갱신, 임시 파일 쓰기, 예약 이름)는 `b5f50a3`에서 반영되었다. 리뷰 파일은 `docs/reviews/feature-in-app-file-dialog-r1.md`, `-r2.md`.

## 의존성 변경
- 새 패키지 없음. `packages.lock.json`과 `Directory.Packages.props` 변경 없음.
- 제거: `AvaloniaFileDialogService`와 `Platform.cs`의 `StorageProvider` 구현(Windows 기본 선택창 호출).
- 파일 설정 폴더는 `Environment.SpecialFolder`로 얻고 하드코딩 경로가 없다. 사내 미러에 새로 필요한 패키지 없음.

## 사내 정보 미포함 확인
- [x] 비밀값, 사내 스키마·시스템명·URL 없음 (UNC 시험은 가상 서버 이름만 쓴다)
- [x] 실제 사용자 폴더 경로·계정 이름 없음

🤖 Generated with [Claude Code](https://claude.com/claude-code)
