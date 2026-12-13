# SP-11 단계 2: 갱신 지점 표 (S-6 비교 결과, 차이 약 1,000건, 원 데이터)

- 차이 1,000건
| 지점 | 방식 | ① 한국어 | ② 사전만 추가 | ③ +캐시 비움 | ④ +PropertyChanged("") | 판정 |
|---|---|---|---|---|---|---|
| 도구 모음 이전 차이 단추 Content btn.prevDiff | DynamicResource | 이전 차이 | EN:이전 차이 | EN:이전 차이 | EN:이전 차이 | 갱신됨 |
| S-6 종류 토글 Content (바인딩 DeletedText) | VM => 속성식 | − 삭제 400 | − 삭제 400 | − 삭제 400 | EN:− 삭제 400 | 갱신됨 |
| 탭 머리글 레이어 (바인딩 LayersTabText) | VM => 속성식 | 레이어 차이 0 | 레이어 차이 0 | 레이어 차이 0 | EN:레이어 차이 0 | 갱신됨 |
| 차이 목록 첫 보이는 행(KindText·ObjectText 저장) | VM 저장 문구(DiffRow 생성자) | 1 − 삭제 선 | 1 − 삭제 선 | 1 − 삭제 선 | 1 − 삭제 선 | **안 바뀜** |
| 세부 패널 제목 s6.detail.title (DataTemplate 안 DynamicResource) | DynamicResource(DataTemplate) | 선택한 차이 | EN:선택한 차이 | EN:선택한 차이 | EN:선택한 차이 | 갱신됨 |
| 창 제목 | VM 저장(UpdateTitle) | 도면 도구 | 도면 도구 | 도면 도구 | EN:도면 도구 | 갱신됨 |
| 도구 모음 단추 btn.open | DynamicResource | 열기 | EN:열기 | EN:열기 | EN:열기 | 갱신됨 |
| 메뉴 비교 Header | DynamicResource | 비교(_C) | EN:비교(_C) | EN:비교(_C) | EN:비교(_C) | 갱신됨 |
| 필터 콤보 선택 상자(VM FilterChoice.Label) | VM 저장 문구 | 전체 | 전체 | 전체 | 전체 | **안 바뀜** |
| S6 버전 표시(바인딩 VersionsText) | VM => 속성식 | A DWG 2018 · B DWG 2018 | A DWG 2018 · B DWG 2018 | A DWG 2018 · B DWG 2018 | EN:A EN:DWG 2018 · B EN:DWG 2018 | 갱신됨 |

- 영어 상태에서 끝으로 스크롤해 새로 실체화된 마지막 행: 1 − 삭제 선 (행 개체가 한국어 문구를 쥐고 있어 안 바뀜 → 행 문구는 종류 enum + LocalizationService.Version 변환기 필요)
