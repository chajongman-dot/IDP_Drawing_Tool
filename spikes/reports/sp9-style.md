# SP-9 실행 로그: 색·선종류 쓰기
- 실행: 2026-12-13 08:22, ACadSharp 3.8.67

## 0. LineTypes 테이블 기본 사실
- 새 문서 `LineTypes` 이름: ByLayer, ByBlock, Continuous, DASHED, CENTER, HIDDEN (개수 6)
- 저장·재열기 후 `LineTypes`: Continuous, DASHED, CENTER, HIDDEN, ByBlock, ByLayer (개수 6) → **기존 도면 읽기에서 목록을 얻을 수 있음**
- 대소문자 조회: TryGetValue("dashed")=True (이름 'DASHED'), TryGetValue("DASHED")=True, Contains("dashed")=True, 인덱서 ["dashed"]=DASHED
- 기본 세 가지: ByLayer=True, ByBlock=True, Continuous=True; 정적 `LineType.ByLayer`=ByLayer, `ByBlock`=ByBlock, `Continuous`=Continuous
- 기본 두 가지(ByLayer·ByBlock)를 빼고 Continuous까지 목록에 있음: 아키텍처 5.4.1 '기본 두 가지는 제외'는 ByLayer·ByBlock을 뜻하는지 Continuous를 포함하는지 모호 → 어댑터는 Continuous·ByLayer·ByBlock 셋을 제외하면 안전 (AvailableLinetypes가 세 가지를 항상 더함)
- 선종류 정의가 Continuous뿐인 판: 이름 ByLayer, ByBlock, Continuous

## 1. 색 0(BYBLOCK)·1·255·256(BYLAYER) 저장·재열기
| 항목 | 판정 | 상세 |
|---|---|---|
| AC1032 색 0·1·255·256 | 통과 | ByBlock Aci(1) Aci(255) ByLayer |
| AC1027 색 0·1·255·256 | 통과 | ByBlock Aci(1) Aci(255) ByLayer |
| AC1024 색 0·1·255·256 | 통과 | ByBlock Aci(1) Aci(255) ByLayer |
| AC1021 색 0·1·255·256 | 통과 | ByBlock Aci(1) Aci(255) ByLayer |
| AC1018 색 0·1·255·256 | 통과 | ByBlock Aci(1) Aci(255) ByLayer |
| AC1015 색 0·1·255·256 | 통과 | ByBlock Aci(1) Aci(255) ByLayer |
- 참고(명령이 -1·257을 거부하므로 어댑터는 접근하지 않음): new Color(-1) → 예외 ArgumentOutOfRangeException; new Color(257) → index=257, ByLayer=False, ByBlock=False; new Color(256) → index=256, ByLayer=True, ByBlock=False; new Color(0) → index=0, ByLayer=False, ByBlock=True

## 2. 선종류 참조 연결·유지
| 항목 | 판정 | 상세 |
|---|---|---|
| AC1032 이름 유지(DASHED, CENTER, ByBlock, Continuous 명시, ByLayer) | 통과 | DASHED CENTER ByBlock Continuous ByLayer |
| AC1032 참조가 문서 LineTypes의 같은 객체 | 통과 |  |
| AC1027 이름 유지(DASHED, CENTER, ByBlock, Continuous 명시, ByLayer) | 통과 | DASHED CENTER ByBlock Continuous ByLayer |
| AC1027 참조가 문서 LineTypes의 같은 객체 | 통과 |  |
| AC1024 이름 유지(DASHED, CENTER, ByBlock, Continuous 명시, ByLayer) | 통과 | DASHED CENTER ByBlock Continuous ByLayer |
| AC1024 참조가 문서 LineTypes의 같은 객체 | 통과 |  |
| AC1021 이름 유지(DASHED, CENTER, ByBlock, Continuous 명시, ByLayer) | 통과 | DASHED CENTER ByBlock Continuous ByLayer |
| AC1021 참조가 문서 LineTypes의 같은 객체 | 통과 |  |
| AC1018 이름 유지(DASHED, CENTER, ByBlock, Continuous 명시, ByLayer) | 통과 | DASHED CENTER ByBlock Continuous ByLayer |
| AC1018 참조가 문서 LineTypes의 같은 객체 | 통과 |  |
| AC1015 이름 유지(DASHED, CENTER, ByBlock, Continuous 명시, ByLayer) | 통과 | DASHED CENTER ByBlock Continuous ByLayer |
| AC1015 참조가 문서 LineTypes의 같은 객체 | 통과 |  |
- 소문자 `dashed`로 조회해 연결한 선종류의 저장 이름: DASHED (목록 표기로 정규화됨 = 목록 객체를 그대로 쓰므로 표기는 정의 이름)

## 3. 도면에 없는 선종류 이름
- 조회: `LineTypes.TryGetValue("NOPE")` = False → 어댑터는 이 결과로 Update 이전(준비 단계)에 거절 가능. 인덱서 `LineTypes["NOPE"]` 는 예외 KeyNotFoundException
- 준비 단계 검증은 읽기뿐이므로 `LineTypes.Count` 불변: 전 6, 후 6
- (a) 이미 문서에 있는 Line.LineType = new LineType("GHOST_LT") 직후 `LineTypes.Count` 전 6 후 7, 포함=True
- (a) 저장: 예외=없음
- (a) 재열기: `LineTypes` Continuous,DASHED,CENTER,HIDDEN,GHOST_LT,ByBlock,ByLayer, 첫 선 선종류 = GHOST_LT (GHOST_LT가 도면에 생겼나: True)
- (b) 새 Line(LineType=GHOST_ADD)을 `Entities.Add` 후 `LineTypes.Count` 전 6 후 7, 포함=True → **Add가 선종류를 자동 등록한다(차단 필요)**
- (b) 저장: 예외=없음
- (b) 재열기: GHOST_ADD가 도면에 생김 = True, `LineTypes` 개수 7
- (c) 문서에 있는 DASHED와 같은 이름의 새 객체 대입 저장: 예외=없음; 재열기 선종류=DASHED, `LineTypes` 개수 6 (원래 6), 정의 길이(DASHED 세그먼트) 2
- 결론: 어댑터는 항상 `doc.LineTypes.TryGetValue(name)`으로 얻은 **문서 소유 객체**만 대입해야 한다. 이름만 만든 새 `LineType`을 대입하면 위 (a)(b)(c) 결과대로 동작이 달라지므로 금지. 도면에 없는 이름은 준비 단계에서 `TryGetValue` 실패로 거절한다.
| 도면에 없는 이름 거절(준비 단계 TryGetValue=false, 읽기만이라 문서 불변) | 통과 | found=False |

## 4. 종류별 반영 (AC1032)
| 항목 | 판정 | 상세 |
|---|---|---|
- 치수 `*D` 블록 내부(색 변경 전, *D95): POINT:ByLayer/ByLayer POINT:ByLayer/ByLayer POINT:ByLayer/ByLayer POINT:ByLayer/ByLayer LINE:ByBlock/ByLayer SOLID:ByLayer/ByLayer SOLID:ByLayer/ByLayer LINE:ByBlock/ByLayer LINE:ByBlock/ByLayer MTEXT:ByLayer/ByLayer
| 치수: 색·선종류만 바꾸면 *D 블록 내부는 그대로(참조 변경은 BYBLOCK 도형에만 영향) | 통과 | 블록 변경 없음=True |
- `UpdateBlock()` 후 블록 *D95(전 *D95, 도형 10개, 전 10개): MTEXT:ByLayer/ByLayer LINE:ByBlock/ByLayer LINE:ByBlock/ByLayer SOLID:ByLayer/ByLayer SOLID:ByLayer/ByLayer LINE:ByBlock/ByLayer POINT:ByLayer/ByLayer POINT:ByLayer/ByLayer POINT:ByLayer/ByLayer POINT:ByLayer/ByLayer
| 치수: 재열기 후 치수 객체 색 1·선종류 DASHED | 통과 | Aci(1) / DASHED |
- 재열기 `*D` 블록 내부: MTEXT:ByLayer/ByLayer LINE:ByBlock/ByLayer LINE:ByBlock/ByLayer SOLID:ByLayer/ByLayer SOLID:ByLayer/ByLayer LINE:ByBlock/ByLayer POINT:ByLayer/ByLayer POINT:ByLayer/ByLayer POINT:ByLayer/ByLayer POINT:ByLayer/ByLayer
- `*D` 내부 도형 색이 모두 ByBlock/ByLayer이면 치수 색을 따른다: True (ByBlock이어야 치수 객체 색 1이 도형에 적용됨; ByLayer이면 레이어 색)
- `*D` 내부 ByBlock 도형 3개 / ByLayer 7개 / 명시 색 0개
| 치수: Block=null 후 UpdateBlock 해도 치수 객체 색 유지 | 통과 | Aci(1), 새 블록 *D95 MTEXT:ByLayer/ByLayer LINE:ByBlock/ByLayer LINE:ByBlock/ByLayer SOLID:ByLayer/ByLayer SOLID:ByLayer/ByLayer LINE:ByBlock/ByLayer POINT:ByLayer/ByLayer POINT:ByLayer/ByLayer POINT:ByLayer/ByLayer POINT:ByLayer/ByLayer |
| 치수 대안: 색·선종류 변경 시 *D 내부 도형 전부를 ByBlock으로 두면 저장·재열기 유지 | 통과 | 내부 10개 중 ByBlock 10개, 치수 Aci(1)/DASHED |
- 위 대안은 치수 선·화살촉·문자 전부가 치수 객체의 색·선종류를 따르게 한다(ACadSharp가 만드는 `*D` 기본값은 선 3개만 ByBlock, 문자·화살촉·점 7개는 ByLayer라 치수 객체 색을 따르지 않는다). **ZWCAD 표시는 사람 확인 항목(H4-6)**.
| 해치: 해치 객체 색 5·선종류 HIDDEN 유지, 연관 경계 폴리선은 별도 객체로 영향 없음 | 통과 | 해치 Aci(5)/HIDDEN, 경계 ByLayer/ByLayer, 무늬선 1개, 연관=True, 경계 참조 1개 |
- 해치는 한 객체라 색·선종류 하나가 경계 선·무늬 선·채움에 모두 적용된다(ZWCAD 표시는 사람 확인). 연관 경계 객체(폴리선)는 자기 색을 유지하므로, 앱이 해치 색을 바꿔도 경계 폴리선이 따로 보이면 색이 다르게 보일 수 있음(AC-157 문구 참고).
| INSERT: 참조 자신 색 1·선종류 CENTER, 블록 정의 내부 불변 | 통과 | 블록 전 `LINE:ByBlock/ByLayer CIRCLE:ByBlock/ByBlock LINE:Aci(2)/ByLayer ATTDEF:ByLayer/ByLayer` / 후 `LINE:ByBlock/ByLayer CIRCLE:ByBlock/ByBlock LINE:Aci(2)/ByLayer ATTDEF:ByLayer/ByLayer` |
| ATTRIB: 참조 색 변경 시 속성 자체 색(ACI 3) 불변 | 통과 | Aci(3) |
- 블록 내부 BYBLOCK 객체(선·원)는 정의에 BYBLOCK 그대로 저장되어 ZWCAD가 참조 색(1)을 따라 그린다. 이 앱 렌더러는 이미 ByBlock 상속(AC-9)을 구현해야 함: LINE:ByBlock/ByLayer CIRCLE:ByBlock/ByBlock LINE:Aci(2)/ByLayer ATTDEF:ByLayer/ByLayer
| TEXT·MTEXT 색·선종류 유지 | 통과 | Aci(1)/DASHED, Aci(2)/CENTER |

## 5. 트루컬러 객체에 ACI 덮어쓰기
| AC1032 트루컬러 읽음 → ACI 1 덮어쓰기 → 재열기 | 통과 | 읽은 값 TrueColor(10,200,30); 메모리 IsTrueColor=False, Index=1; 재열기 Aci(1), IsTrueColor=False, 트루컬러 값(raw)=-1, R,G,B=255,0,0 |
| AC1021 트루컬러 읽음 → ACI 1 덮어쓰기 → 재열기 | 통과 | 읽은 값 TrueColor(10,200,30); 메모리 IsTrueColor=False, Index=1; 재열기 Aci(1), IsTrueColor=False, 트루컬러 값(raw)=-1, R,G,B=255,0,0 |
| AC1018 트루컬러 읽음 → ACI 1 덮어쓰기 → 재열기 | 통과 | 읽은 값 TrueColor(10,200,30); 메모리 IsTrueColor=False, Index=1; 재열기 Aci(1), IsTrueColor=False, 트루컬러 값(raw)=-1, R,G,B=255,0,0 |
- 색 이름(BookColor) 쓰기 시험: 재열기에서 원이 사라짐(읽기 알림: Error: Could not read CIRCLE with handle: 84 [DwgException])
- 참고: `Color` 구조체가 값 형식이라 `entity.Color = new Color(index)` 한 줄로 RGB가 통째로 대체된다(R·G·B 잔여 없음은 `IsTrueColor=false`로 확인). 색 이름(ColorBook)은 별도 속성이라 자동으로 지워지지 않을 수 있음 → 위 상세의 `BookColor` 항목 참조. 잔여가 보이면 어댑터가 ACI 적용 때 `BookColor = null`을 명시해야 함.

## 6. 비교 엔진(5.5)으로 원본 vs 색·선종류만 바꾼 도면 (제품 `CompareEngine` 실제 호출)
| 비교: 전체 비교에서 색·선종류만 바꾼 3개가 '변경' | 통과 | 추가 0, 삭제 0, 변경 3, 동일 9 | Line[Linetype(ByLayer→DASHED)]; Circle[Color(#0AC81E→1)]; Line[Color(1→7)] |
| 비교: GeometryOnly에서 모두 '동일'(변경 0) | 통과 | 추가 0, 삭제 0, 변경 0, 동일 12 |

## 결과: 실패 0개
