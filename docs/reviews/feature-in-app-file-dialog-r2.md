# 코드 리뷰 r2 — feature/in-app-file-dialog (앱 자체 파일 창 S-15, F-45)

- 범위: `f6e4c4f..b5f50a3` (r1 반영분만). 직전 리뷰: `feature-in-app-file-dialog-r1.md`.
- 리뷰어는 코드만 읽었고 린트·빌드·테스트는 다시 돌리지 않았다. 팀장이 직접 확인한 결과: 린트 OK, 경고 0, Core 586 / Dwg 161 / Desktop 615 통과, 실패 0. 보안 점검은 하지 않았다.
- 리뷰어가 파일 저장을 못 해서 팀장이 본문을 옮겨 저장했다.

## 결과: 새 차단 없음

### r1 차단 1건 — 해결됨
- `GoPathAsync`(FileDialogViewModel.cs)는 존재 확인을 `PathInput.ResolveAsync`·`SplitNewFileAsync`로 옮겼다. 둘 다 `BoundedWork`로 스레드 풀에서 돌고 기본 10초 제한과 취소가 있다. UI 스레드는 await만 한다.
- 세대 번호 경합은 정확하다. 이동 시작 때 이전 읽기를 취소하고 `++_generation` 한다. 뒤처진 결과는 반영되지 않는다.
- 무응답 시험은 진짜다(20초 대기하는 가짜 probe). Core는 TimedOut·Cancelled를, Desktop은 즉시 반환·IsLoading·오류 문구를 확인한다.
- 방치된 작업의 예외는 관찰되어 앱이 죽는 경로가 없다.

### 권장 (모두 비차단)
1. 방치된 작업이 OS 타임아웃(30~90초)까지 스레드 풀 스레드를 점유한다. 무응답 UNC에서 Enter를 반복하면 쌓일 수 있다(`FolderReader`와 같은 패턴, 단일 사용자 앱이라 실영향 작음).
2. 작업이 예외로 실패해도 TimedOut으로 보고될 수 있다(가능성 낮음).
3. 저장 모드에서 Invalid일 때 확인이 최대 10초씩 두 번(최악 20초) 순차 실행된다.
4. 초기화 중 사용자의 이동이 Failed로 끝나면 현재 폴더와 드라이브 목록이 없는 상태가 될 수 있다(오류 문구는 보임).

### r1 권장 반영 확인
- Ok/Failed/Superseded 구분, 언어 전환 갱신, LastFolderStore 임시 파일+Move, 예약 이름·`.dwg` 단독 이름 거부: 모두 해결.
- 시험 공백: AC-327·329·331·339·341 추가. AC-341은 Windows에서만 실행. AC-337 Tab 순서와 AC-338 수동 확인은 남음.

### 참고
- Desktop 시험의 `Elapsed < 300ms` 단언은 느린 환경에서 흔들릴 수 있다.
- `PathKind`의 새 값(TimedOut·Cancelled)은 `FileDialogViewModel.cs` 한 곳에서만 분기하며 모두 처리됨(팀장 확인).
- 실제 Windows 먹통 해소는 AC-338 수동 확인 전까지 미검증.
