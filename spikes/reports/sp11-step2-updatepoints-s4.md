# SP-11 단계 2·3: 갱신 지점 표 (S-4, 원 데이터)

- 파일 메뉴 열림: True, Popup=있음, IsOpen=True, Child=Border
- 툴팁 열림(IsOpen): True / ToolTip 정적 필드: TipProperty,IsOpenProperty,PlacementProperty,HorizontalOffsetProperty,VerticalOffsetProperty,CustomPopupPlacementCallbackProperty,ShowDelayProperty,BetweenShowDelayProperty,ShowOnDisabledProperty,ServiceEnabledProperty,ToolTipProperty,ToolTipOpeningEvent,ToolTipClosingEvent
- 영어 덧씌움 사전(시험용 부분 번역): 192키 (접두사 app. menu. btn. tool. tip. panel. status. empty. s6.detail editbar. dlg.settings.)

| 지점 | 방식 | ① 한국어 | ② 사전만 추가 | ③ +Strings 캐시 비움 | ④ +PropertyChanged("") | 최종 판정 |
|---|---|---|---|---|---|---|
| 메뉴 Header (닫힘) S4.Menu.Edit | DynamicResource | 편집(_E) | EN:편집(_E) | EN:편집(_E) | EN:편집(_E) | 갱신됨 |
| 메뉴 Header (열린 메뉴) S4.Menu.File.Open | DynamicResource | 열기… | EN:열기… | EN:열기… | EN:열기… | 갱신됨 |
| 열린 메뉴 팝업의 실제 그려진 글자(첫 4개) | DynamicResource(팝업 시각 트리) | 열기… / Ctrl+O / 최근 파일 / 저장 | EN:열기… / Ctrl+O / EN:최근 파일 / EN:저장 | EN:열기… / Ctrl+O / EN:최근 파일 / EN:저장 | EN:열기… / Ctrl+O / EN:최근 파일 / EN:저장 | 갱신됨 |
| 툴팁(열려 있는 동안) layerVisibilityNotSaved | ToolTip.Tip=DynamicResource | ToolTip.Content=화면 표시 전환은 저장되지 않습니다 | ToolTip.Content=EN:화면 표시 전환은 저장되지 않습니다 | ToolTip.Content=EN:화면 표시 전환은 저장되지 않습니다 | ToolTip.Content=EN:화면 표시 전환은 저장되지 않습니다 | 갱신됨 |
| ToolTip.Tip 값(레이어 제목) | DynamicResource | 화면 표시 전환은 저장되지 않습니다 | EN:화면 표시 전환은 저장되지 않습니다 | EN:화면 표시 전환은 저장되지 않습니다 | EN:화면 표시 전환은 저장되지 않습니다 | 갱신됨 |
| 컨텍스트 메뉴 항목 Header (닫혀 있을 때: 트리에 붙기 전) | DynamicResource(트리 밖) | (null) | (null) | (null) | (null) | **안 바뀜** |
| 창 제목 Title (바인딩 WindowTitle) | VM => 속성식 | 샘플-브래킷.dwg — 도면 도구 | 샘플-브래킷.dwg — 도면 도구 | 샘플-브래킷.dwg — 도면 도구 | 샘플-브래킷.dwg — 도면 도구 | **안 바뀜** |
| 도구 모음 단추 Content btn.open | DynamicResource | 열기 | EN:열기 | EN:열기 | EN:열기 | 갱신됨 |
| 패널 제목 panel.layers | DynamicResource | 레이어 | EN:레이어 | EN:레이어 | EN:레이어 | 갱신됨 |
| 상태 표시줄 Status.Message (VM에 저장한 문구) | VM 저장 문구(SetStatus(Strings.Get)) | 준비 | 준비 | 준비 | 준비 | **안 바뀜** |
| 알림 띠 텍스트(VM에 저장한 문구) | VM 저장 문구(NoticeViewModel) | DWG 파일만 열 수 있습니다. | DWG 파일만 열 수 있습니다. | DWG 파일만 열 수 있습니다. | DWG 파일만 열 수 있습니다. | **안 바뀜** |
| 상태 표시줄 배율 TextBlock (바인딩 ScaleText) | VM => 속성식(바인딩) | 배율 11.1263 | 배율 11.1263 | 배율 11.1263 | EN:배율 11.1263 | 갱신됨 |
| 상태 표시줄 선택 개수 TextBlock (바인딩 SelectionText) | VM => 속성식(바인딩) | 선택 0개 | 선택 0개 | 선택 0개 | EN:선택 0개 | 갱신됨 |
| 코드 비하인드/VM이 부르는 Strings.Get("menu.file") | Strings 영구 캐시 | 파일(_F) | 파일(_F) | EN:파일(_F) | EN:파일(_F) | 갱신됨 |
| 편집 막대 AutomationProperties.Name(속성값) | AutomationName(DynamicResource) | 선택 | EN:선택 | EN:선택 | EN:선택 | 갱신됨 |
| 편집 막대 UIA 피어 GetName() | AutomationName(피어) | 선택 | EN:선택 | EN:선택 | EN:선택 | 갱신됨 |
| 메뉴 Edit UIA 피어 GetName() | AutomationName(피어, Header에서 파생) | 편집(E) | EN:편집(E) | EN:편집(E) | EN:편집(E) | 갱신됨 |
| 편집 막대 툴팁(Binding BarSelectTip, VM 문자열) | VM 문자열(Strings.Get) | 선택 (Esc) | 선택 (Esc) | 선택 (Esc) | EN:EN:선택 (Esc) | 갱신됨 |

- AutomationId 집합 전후 동일: True (개수 98)
- 안 바뀐 지점: 컨텍스트 메뉴 항목 Header (닫혀 있을 때: 트리에 붙기 전); 창 제목 Title (바인딩 WindowTitle); 상태 표시줄 Status.Message (VM에 저장한 문구); 알림 띠 텍스트(VM에 저장한 문구)
- 컨텍스트 메뉴 열린 채 전환: IsOpen=True, 항목 Header 현재 레이어로 지정 → EN:현재 레이어로 지정, 그려진 글자 EN:현재 레이어로 지정 | EN:선택 객체를 이 레이어로 옮기기 | EN:이 레이어만 표시
