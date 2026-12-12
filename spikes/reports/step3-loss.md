# SP-1 3단계: 왕복 손실 항목 (메모리 생성 -> 쓰기 -> 읽기(1세대) -> 쓰기 -> 읽기(2세대))

## AC1032  (1세대 읽기 알림 0건, 2세대 읽기 알림 0건)
| 항목 | 메모리(쓰기 전) | 1세대(읽은 직후) | 2세대 | 판정 |
|---|---|---|---|---|
| 사전: 사용자 사전 SPIKE_DICT 존재 | 있음 | 있음 | 있음 | 유지 |
| 사전: SPIKE_DICT 안 XRECORD 항목 | 1=virtual-string;40=3.14159 | 1=virtual-string;40=3.14159 | 1=virtual-string;40=3.14159 | 유지 |
| 사전: 루트 사전 항목 이름 목록 | ACAD_COLOR,ACAD_GROUP,ACAD_IMAGE_DICT,ACAD_LAYOUT,ACAD_MATERIAL,ACAD_MLEADERSTYLE,ACAD_MLINESTYLE,ACAD_PDFDEFINITIONS,ACAD_PLOTSETTINGS,ACAD_SCALELIST,ACAD_SORTENTS,ACAD_TABLESTYLE,ACAD_VISUALSTYLE,AcDbVariableDictionary,SPIKE_DICT | ACAD_COLOR,ACAD_GROUP,ACAD_IMAGE_DICT,ACAD_LAYOUT,ACAD_MATERIAL,ACAD_MLEADERSTYLE,ACAD_MLINESTYLE,ACAD_PDFDEFINITIONS,ACAD_PLOTSETTINGS,ACAD_SCALELIST,ACAD_SORTENTS,ACAD_TABLESTYLE,ACAD_VISUALSTYLE,AcDbVariableDictionary,SPIKE_DICT | ACAD_COLOR,ACAD_GROUP,ACAD_IMAGE_DICT,ACAD_LAYOUT,ACAD_MATERIAL,ACAD_MLEADERSTYLE,ACAD_MLINESTYLE,ACAD_PDFDEFINITIONS,ACAD_PLOTSETTINGS,ACAD_SCALELIST,ACAD_SORTENTS,ACAD_TABLESTYLE,ACAD_VISUALSTYLE,AcDbVariableDictionary,SPIKE_DICT | 유지 |
| XDATA: 첫 LINE의 SPIKE_APP | ExtendedDataString=xdata-string;ExtendedDataInteger16=42;ExtendedDataReal=2.5 | ExtendedDataString=xdata-string;ExtendedDataInteger16=42;ExtendedDataReal=2.5 | ExtendedDataString=xdata-string;ExtendedDataInteger16=42;ExtendedDataReal=2.5 | 유지 |
| 그룹: SPIKE_GROUP 멤버 수 | 2 | 2 | 2 | 유지 |
| 레이아웃: 이름 목록 | Model,Layout1,SPIKE_LAYOUT | Model,Layout1,SPIKE_LAYOUT | Model,Layout1,SPIKE_LAYOUT | 유지 |
| 레이아웃: SPIKE_LAYOUT 종이 공간 객체 | VIEWPORT,LINE,VIEWPORT | VIEWPORT,LINE,VIEWPORT | VIEWPORT,LINE,VIEWPORT | 유지 |
| 뷰포트: SPIKE_LAYOUT.Viewports 수 | 2 | 2 | 2 | 유지 |
| 치수 스타일: DS_SPIKE TextHeight/ArrowSize | 3.5/2.5 | 3.5/2.5 | 3.5/2.5 | 유지 |
| 치수: DIMENSION 3개의 익명 블록(*D) 내용 수 | *D126:10/*D141:10/*D155:10 | *D126:10/*D141:10/*D155:10 | *D126:10/*D141:10/*D155:10 | 유지 |
| 해치 연관성: IsAssociative와 경계 객체 참조 | IsAssociative=True, 경계 객체 수=1, 경계 에지 수=1 | IsAssociative=True, 경계 객체 수=1, 경계 에지 수=1 | IsAssociative=True, 경계 객체 수=1, 경계 에지 수=1 | 유지 |
| 해치 연관성: 경계 원의 Reactors 수 | 0 | 0 | 0 | 유지 |
| 레이어 상태: LY_OFF IsOn / LY_FROZEN Frozen / LY_LOCKED Locked | False/True/True | False/True/True | False/True/True | 유지 |
| 블록 정의: BLK_BASIC 객체 수 | 2 | 2 | 2 | 유지 |
| 블록 정의: *Model_Space 객체 수 | 38 | 38 | 38 | 유지 |
| 헤더: HANDSEED | B7 | B7 | B7 | 유지 |
| 헤더: 코드 페이지 | ANSI_1252 | ansi_1252 | ansi_1252 | 1세대에서 변함(쓰기·읽기 과정) |
| 요약 정보(SummaryInfo) Title |  |  |  | 유지 |
| CLAYER | 0 | 0 | 0 | 유지 |
| 선종류 목록 | ByLayer,ByBlock,Continuous | Continuous,ByBlock,ByLayer | Continuous,ByBlock,ByLayer | 1세대에서 변함(쓰기·읽기 과정) |
| 색 BYBLOCK/BYLAYER 객체 수 | 12/13 | 12/13 | 12/13 | 유지 |

## AC1018  (1세대 읽기 알림 0건, 2세대 읽기 알림 0건)
| 항목 | 메모리(쓰기 전) | 1세대(읽은 직후) | 2세대 | 판정 |
|---|---|---|---|---|
| 사전: 사용자 사전 SPIKE_DICT 존재 | 있음 | 있음 | 있음 | 유지 |
| 사전: SPIKE_DICT 안 XRECORD 항목 | 1=virtual-string;40=3.14159 | 1=virtual-string;40=3.14159 | 1=virtual-string;40=3.14159 | 유지 |
| 사전: 루트 사전 항목 이름 목록 | ACAD_COLOR,ACAD_GROUP,ACAD_IMAGE_DICT,ACAD_LAYOUT,ACAD_MATERIAL,ACAD_MLEADERSTYLE,ACAD_MLINESTYLE,ACAD_PDFDEFINITIONS,ACAD_PLOTSETTINGS,ACAD_SCALELIST,ACAD_SORTENTS,ACAD_TABLESTYLE,ACAD_VISUALSTYLE,AcDbVariableDictionary,SPIKE_DICT | ACAD_COLOR,ACAD_GROUP,ACAD_IMAGE_DICT,ACAD_LAYOUT,ACAD_MATERIAL,ACAD_MLEADERSTYLE,ACAD_MLINESTYLE,ACAD_PDFDEFINITIONS,ACAD_PLOTSETTINGS,ACAD_SCALELIST,ACAD_SORTENTS,ACAD_TABLESTYLE,ACAD_VISUALSTYLE,AcDbVariableDictionary,SPIKE_DICT | ACAD_COLOR,ACAD_GROUP,ACAD_IMAGE_DICT,ACAD_LAYOUT,ACAD_MATERIAL,ACAD_MLEADERSTYLE,ACAD_MLINESTYLE,ACAD_PDFDEFINITIONS,ACAD_PLOTSETTINGS,ACAD_SCALELIST,ACAD_SORTENTS,ACAD_TABLESTYLE,ACAD_VISUALSTYLE,AcDbVariableDictionary,SPIKE_DICT | 유지 |
| XDATA: 첫 LINE의 SPIKE_APP | ExtendedDataString=xdata-string;ExtendedDataInteger16=42;ExtendedDataReal=2.5 | ExtendedDataString=xdata-string;ExtendedDataInteger16=42;ExtendedDataReal=2.5 | ExtendedDataString=xdata-string;ExtendedDataInteger16=42;ExtendedDataReal=2.5 | 유지 |
| 그룹: SPIKE_GROUP 멤버 수 | 2 | 2 | 2 | 유지 |
| 레이아웃: 이름 목록 | Model,Layout1,SPIKE_LAYOUT | Model,Layout1,SPIKE_LAYOUT | Model,Layout1,SPIKE_LAYOUT | 유지 |
| 레이아웃: SPIKE_LAYOUT 종이 공간 객체 | VIEWPORT,LINE,VIEWPORT | VIEWPORT,LINE,VIEWPORT | VIEWPORT,LINE,VIEWPORT | 유지 |
| 뷰포트: SPIKE_LAYOUT.Viewports 수 | 2 | 2 | 2 | 유지 |
| 치수 스타일: DS_SPIKE TextHeight/ArrowSize | 3.5/2.5 | 3.5/2.5 | 3.5/2.5 | 유지 |
| 치수: DIMENSION 3개의 익명 블록(*D) 내용 수 | *D126:10/*D141:10/*D155:10 | *D126:10/*D141:10/*D155:10 | *D126:10/*D141:10/*D155:10 | 유지 |
| 해치 연관성: IsAssociative와 경계 객체 참조 | IsAssociative=True, 경계 객체 수=1, 경계 에지 수=1 | IsAssociative=True, 경계 객체 수=1, 경계 에지 수=1 | IsAssociative=True, 경계 객체 수=1, 경계 에지 수=1 | 유지 |
| 해치 연관성: 경계 원의 Reactors 수 | 0 | 0 | 0 | 유지 |
| 레이어 상태: LY_OFF IsOn / LY_FROZEN Frozen / LY_LOCKED Locked | False/True/True | False/True/True | False/True/True | 유지 |
| 블록 정의: BLK_BASIC 객체 수 | 2 | 2 | 2 | 유지 |
| 블록 정의: *Model_Space 객체 수 | 38 | 38 | 38 | 유지 |
| 헤더: HANDSEED | B7 | B7 | B7 | 유지 |
| 헤더: 코드 페이지 | ANSI_1252 | ansi_1252 | ansi_1252 | 1세대에서 변함(쓰기·읽기 과정) |
| 요약 정보(SummaryInfo) Title |  |  |  | 유지 |
| CLAYER | 0 | 0 | 0 | 유지 |
| 선종류 목록 | ByLayer,ByBlock,Continuous | Continuous,ByBlock,ByLayer | Continuous,ByBlock,ByLayer | 1세대에서 변함(쓰기·읽기 과정) |
| 색 BYBLOCK/BYLAYER 객체 수 | 12/13 | 12/13 | 12/13 | 유지 |

## 읽기 설정 기본값 (미지원 객체 처리)
- DwgReaderConfiguration 기본값: Failsafe=True, KeepUnknownEntities=False, KeepUnknownNonGraphicalObjects=False, IgnoreProxyGraphics=True, CrcCheck=False, ReadSummaryInfo=True
- 프록시 객체·알 수 없는 객체: 이 환경에서 만들 수 있는 실제 파일이 없어 **검증하지 못함**(ACadSharp가 만든 파일에는 프록시가 없다). 회사 PC 실파일 또는 공개 샘플 DWG가 필요.
