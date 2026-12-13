# 코드 리뷰 r1: feature/symbols (심볼 F-43·F-44, 커밋 a158ea2·1d7990c)

- 대상: 097cee0..HEAD(src·tests). 린트·빌드·테스트 1296개 통과는 팀장이 확인. 보안 점검 미수행.
- 결과: **차단 0, 권장 5, 참고 4, 확인 필요 3**
- 양호: 라이브러리 원자적 교체·.lock·.bak·손상 사본 보존·버전 거부, 사용자 이름은 JSON 값과 블록 이름에만 쓰이고 경로에는 안 쓰임, 설정 폴더 밖 쓰기 없음, 이름 충돌 `_2`~`_99`·사용자 블록 불변, 배율·각도·이름·한도 검증, 새로 그려서 만들기는 별도 메모리 도면(`AllowSymbols=false`, 닫기 확인), 연속 배치 Ctrl+Z.

## 권장
- **R1** `SymbolBlockResolver.cs:69-70` SameContent가 문자의 Rotation·WidthFactor·Oblique·Style·정렬, 색·레이어를 비교하지 않아 다른 모양을 같은 정의로 재사용할 수 있음(같은 이름으로 지우고 다시 만들면 새 심볼이 옛 정의로 그려짐). 비교에 넣고 시험 추가.
- **R2** `ChangeApplier.cs:150` 파일에 이미 있는 블록을 내용 확인 없이 건너뜀. 저장→실행 취소→다른 내용·같은 이름 삽입 시 새 INSERT가 옛 정의를 가리키고, 건너뛴 경로에서 `ApplyBlockDefinitions`가 호출되지 않아 모델 블록이 임시 핸들로 남음. 건너뛸 때 파일 정의를 모델에 매핑하거나 내용 비교, 시험 추가(Q1·Q2 함께 확인).
- **R3** `JsonSymbolLibraryStore.cs:55-58` 검증 실패 레코드(빈 문자·높이 0·폭 계수 0·좌표 1e12 초과·문자 4096자 초과)를 `InvalidName`으로 돌려 사용자에게 틀린 안내. `SymbolFromSelection.Build`에서 먼저 검증해 `SymbolTooLarge`·`InvalidArgument` 등으로 안내하거나 `LibraryError.InvalidShape` 추가.
- **R4** `UserSymbolTests.cs:181-184,591` 읽기 전용 폴더 시험이 root·Windows에서 조용히 return해 통과 집계. skip 메커니즘 또는 Windows 대체 시험(FileShare.None으로 쓰기 실패 유도), 건너뜀 사유를 시험 계획에 기록.
- **R5** `JsonSymbolLibraryStore.cs:118` `Mutate`가 크기 검사 전에 `ReadAllText`. 크기 검사를 읽기 앞으로.

## 참고
- N1 `DialogService._open` 스택: 맨 위가 아닌 창이 먼저 닫히면 닫힌 창이 남음, 방어 코드(닫힌 창 제거) 권장.
- N2 `.lock` 파일 3초 대기·미삭제는 설계상 허용.
- N3 `Rename`이 내장 이름 충돌을 저장소에서 검사하지 않음(VM에서 검사하는지 시험으로 확인).
- N4 `ToDefinition`·`Build`의 같은 임시 핸들 기준(`1UL<<40`), 블록 안에서만 쓰여 충돌 없음.

## 확인 필요
- Q1 모델 블록에 임시 핸들이 남는 상태가 비교(AC-57)·재저장에 미치는 영향. Q2 저장 중 `ApplyException` 시 `cad.BlockRecords.Add`가 남는지·재시도 흐름. Q3 화면 언어 전환 중 열린 심볼 창·작업 창 상태.
