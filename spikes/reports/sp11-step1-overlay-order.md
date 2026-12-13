# SP-11 단계 1: 덧씌움 사전 조회 순서 (원 데이터)

- 기본: menu.file = 파일(_F) / MenuItem.Header = 파일(_F)
- A 추가: Application.TryGetResource = A:File / Header = A:File
- A 뒤에 B 추가(나중 추가): B:File / Header = B:File  → 나중에 추가한 쪽이 이기는가: True
- B 제거: A:File / Header = A:File
- A 제거(원복): 파일(_F) / Header = 파일(_F)
- A를 맨 앞(Tokens 앞, 한국어보다 먼저)에 삽입: 파일(_F) / Header = 파일(_F)  → 앞에 두면 한국어가 이김: True
- 영어에 없는 키(menu.edit)는 한국어: Header = 편집(_E)
- 같은 자리 교체(md[i] = D): Header = D:File, Header 변경 통지 2회 [C:File,D:File]
- Remove+Add(D→C): Header = C:File, 변경 통지 2회 [파일(_F),C:File] (중간에 한국어가 한 번 보이면 2회)
- 대안(단일 사전 641키 덮어쓰기): 한 방향 평균 263.5 ms, p95 941.2 ms, 최대 941.2 ms (S-1 화면, 10회). 이때 Header 통지 21회/20방향.
- 덮어쓰기 후 Header = 파일(_F), 원복 확인: True 파일(_F)
