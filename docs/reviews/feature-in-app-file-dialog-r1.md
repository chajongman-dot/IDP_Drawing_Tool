# 리뷰 r1: feature/in-app-file-dialog (커밋 f6e4c4f, F-45 / S-15 / AC-325~341)

범위: `git diff origin/main...HEAD` 코드 읽기. 린트·빌드·테스트는 팀장 보고(Core 575, Dwg 161, Desktop 610, 경고 0)를 신뢰하고 다시 실행하지 않았다. 보안 점검 미수행.
요약: 폴더 읽기·드라이브 목록은 UI 스레드 밖/비접촉이라 구조는 좋다. 다만 경로 입력 경로의 동기 파일시스템 호출이 남아 있어 원래 목표(먹통 방지)에 구멍이 있다.

## 차단
1. 경로 입력(Enter)이 UI 스레드에서 동기 `Directory.Exists`/`File.Exists`/`GetFullPath`를 호출한다. 응답 없는 UNC·끊긴 네트워크 드라이브를 입력하면 수십 초 UI가 멈춘다(AC-329 "창이 멈추지 않고" 위반).
   - src/IdpDrawingTool.Core/Files/FileBrowsing.cs:216-224 (`PathInput.Resolve`), src/IdpDrawingTool.Desktop/ViewModels/FileDialogViewModel.cs:250 (`GoPathAsync`) 및 :295 (`TrySplitNewFile`의 `Directory.Exists`).
   - 수정 방향: 존재 확인을 `Task.Run`+타임아웃(FolderReader와 같은 방식)으로 옮기고, 취소·진행 표시를 공유한다. 시험은 느린 경로 대역(주입 가능한 존재 확인)으로 UI 비차단을 확인.

## 권장
1. 초기화 중 사용자 이동이 덮어써진다. `InitializeAsync`가 후보를 순차 시도하는데, 사용자가 읽는 도중 드라이브·폴더를 누르면 `NavigateAsync`(silent)가 "더 새로운 이동"으로 false를 반환하고 루프가 다음 후보로 진행하거나 `ShowDriveList()`로 사용자의 이동을 취소한다. 느린 마지막 폴더(UNC)일수록 잘 일어난다. FileDialogViewModel.cs:114-125, 152-155. 이동 취소(Superseded)와 실패를 구분해 루프를 중단할 것.
2. AC-339 일부 미충족: 언어 변경 시 `OnLanguageChangedCore`가 `Title`만 알린다. `ConfirmText`, `ErrorText`, `NameErrorText`는 갱신되지 않고 창 `Title`도 생성 시 한 번만 설정(FileDialogWindow.axaml.cs:24). FileDialogViewModel.cs:338. 시험(S15_AC339)은 키 집합만 보고 열린 창의 전환은 검증하지 않는다.
3. 시험 공백: AC-327 Backspace·드라이브 선택, AC-329 UNC/무응답 UI 비차단(시험은 timeout=0만), AC-337 Tab 순서·AutomationId·TextSearch, AC-338은 수동(handoff 8절에 있는지 확인 필요), AC-341 UNC 정규화. 시험 이름의 AC 표기는 있으나 일부 AC는 단언이 약하다.
4. `LastFolderStore.Save`는 임시 파일 없이 `File.WriteAllText`로 덮어쓴다(LastFolderStore.cs:34). 프로세스 이중 실행·강제 종료 시 잘린 파일이 생길 수 있다. 읽기는 손상(JsonException)을 무시하므로 시작 실패는 없다(양호). 임시 파일+`File.Move(overwrite)` 권장. `Save`는 SecurityException·NotSupportedException을 잡지 않는다(`Path.GetDirectoryName` 등), 편의 기능이므로 넓게 잡아도 된다.
5. Windows 예약 이름(CON, NUL, COM1 등)과 "." 만으로 된 이름 `.dwg`가 `SaveFileName.Check`를 통과한다(FileBrowsing.cs:256). 저장 시점 오류로 이어지므로 거부 목록 추가 권장.

## 참고
- 양호: 드라이브 목록은 `DriveInfo.Name`만 써 `IsReady` 같은 동기 호출이 없다(FileBrowsing.cs:108). 빈 이동식·끊긴 드라이브는 들어갈 때 백그라운드 읽기+10초 한도. 취소는 세대 번호로 처리, 방치된 읽기의 예외는 관찰된다. 포커스 루프·소유 창: `ShowDialog(parent)` 표준 사용, FileDialogWindow·ProgressDialog 제외로 자기 자신을 소유자로 잡지 않는다.
- 경로 순회·금지 문자: 이름에 `\ / :`가 막혀 `Path.Combine`으로 폴더 밖 탈출 불가(FileDialogViewModel.cs:315). 로그에 경로 기록 없음 확인(Logger 호출 없음). lastfolder.json은 폴더 경로만 저장.
- 문구 키: ko/en 각 16개 동일 키. `btn.save`/`btn.open` 등 기존 키 의존. AutomationId·AutomationProperties.Name 부여됨. 목록 `Glyph` "▸"는 하드코딩 문자지만 장식.
- `GoPathAsync`의 `PathKind.File`(저장) 분기는 이동 실패해도 FileName을 채운다(:261-262). 경미.
- `async void` 핸들러(FileDialogWindow.axaml.cs:43-77)는 예외가 앱 종료로 이어질 수 있다. 현재 던질 경로는 없으나 방어적 try/catch 한 겹 고려.
- `ReadAsync`의 `Task.Delay(Infinite, token)`은 작업이 먼저 끝나면 보류 상태로 남는다(링크 토큰 폐기 시 정리되나 미완료). 영향 미미.
- 문서: requirements/architecture/ui-guide/auto-dev-log 갱신 확인. README·PROJECT.md 변경 없음(선택창 관련 설명 유무는 확인 필요). Platform.cs의 StorageProvider 구현 삭제는 AC-325와 부합.
- 회사 환경(Windows): 하드코딩 경로 없음, `Environment.SpecialFolder` 사용. 실행은 Mac 기준 시험만이라 Windows 실제 먹통 해소는 AC-338 수동 확인 전까지 미검증.
