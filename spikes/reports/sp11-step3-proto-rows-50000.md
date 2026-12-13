# SP-11 단계 3: 가상화 행·ComboBox 시제품 (행 50,000개, 원 데이터)

- 실제로 만들어진(실체화된) 행 컨테이너: 10개 / 전체 50,000
- 전환 전(한국어) 보이는 행: 1: DR=+ 추가 / MB=+ 추가 / 저장=+ 추가 || 2: DR=+ 추가 / MB=~ 변경 / 저장=~ 변경
- 전환 시간(이 창만): 사전+Version 갱신 1.6 ms, 레이아웃 완료까지 21.4 ms
- 전환 직후 보이는 행: 1: DR=EN:+ 추가 / MB=EN:+ 추가 / 저장=+ 추가 || 2: DR=EN:+ 추가 / MB=EN:~ 변경 / 저장=~ 변경
- 선택 유지(SelectedIndex 5): 5
- 맨 끝으로 스크롤(새로 실체화): 49992: DR=EN:+ 추가 / MB=EN:− 삭제 / 저장=− 삭제 || 49991: DR=EN:+ 추가 / MB=EN:= 동일 / 저장== 동일
- 처음으로 되돌린 뒤: 6: DR=EN:+ 추가 / MB=EN:~ 변경 / 저장=~ 변경 || 1: DR=EN:+ 추가 / MB=EN:+ 추가 / 저장=+ 추가
- ComboBox 열린 목록(정적 ComboBoxItem + DynamicResource) 전환 전 Content: Avalonia.Controls.Presenters.ItemsPresenter | EN:파일(_F) | EN:편집(_E)
- ComboBox 열린 채 영어→한국어 복귀: Avalonia.Controls.Presenters.ItemsPresenter | 파일(_F) | 편집(_E) (열려 있음=True)
- ComboBox 선택 상자 글자(닫힘, 선택된 항목 표시): 파일(_F)
- ComboBox(VM이 문구를 쥔 FilterChoice 방식) 열린 목록 영어 전환 후: 파일(_F) | 편집(_E)  → VM에 담은 문구는 안 바뀜
- 대안 (3) ItemsSource 재설정: 15.7 ms, 보이는 행 저장 문구: 1: DR=EN:+ 추가 / MB=EN:+ 추가 / 저장=+ 추가 || 2: DR=EN:+ 추가 / MB=EN:~ 변경 / 저장=~ 변경, 선택 유지=False (선택 인덱스 -1)
- 대안 (3) + 선택 복원: 선택 유지=True
