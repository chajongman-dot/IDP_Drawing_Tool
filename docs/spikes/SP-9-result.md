# SP-9 결과: 색·선종류 쓰기

상태: **부분 통과(기계 검증) — 치수는 조건부, ZWCAD 표시(사람)는 `[사람 확인 대기]`** (auto dev, 사람 미승인)

- 일시: 2026-12-13
- 실행자: frontend-dev (auto dev)
- 환경: macOS 26.6.2 (arm64), Apple M4, RAM 16GB, .NET SDK 10.0.405
- 라이브러리: ACadSharp **3.8.67**
- 코드: `spikes/SP-7-10-newtools/Sp9.cs` (`BuildStyle()` = FX-STYLE 가상 도면). 재실행: `cd spikes/SP-7-10-newtools && dotnet run -- sp9`
- 원 데이터: `spikes/reports/sp9-style.md`
- 입력: FX-STYLE(가상): 선종류 DASHED·CENTER·HIDDEN, 색 샘플 선 5개(BYBLOCK·ACI1·ACI255·BYLAYER·트루컬러), 트루컬러 원, BYBLOCK 선·원·ACI2 선이 든 블록 + 속성(ACI3) 삽입, 선형 치수, 연관 해치(ANSI31), TEXT·MTEXT. Continuous만 있는 판도 생성. 사람 확인 파일: `spikes/out/human/H4-new-tools/H4-4*`, `H4-6*`.
- 6단계 비교는 제품 `CompareEngine`·`AcadDrawingFileService`를 `ProjectReference`로 읽기 전용 호출해 확인.

## 판정

**부분 통과.** 색(0·1·255·256), 선종류 참조·이름 유지, 없는 이름 거절, 해치·INSERT·ATTRIB·TEXT·MTEXT, 트루컬러 덮어쓰기, 비교 엔진 연동은 **통과**. **치수는 조건부**: `*D` 블록 내부 도형 10개 중 7개(화살촉·문자·점)가 BYLAYER라 치수 객체의 색·선종류를 그대로는 따르지 않는다. 어댑터가 색·선종류 변경 때 `*D` 내부 도형을 ByBlock으로 맞추면 저장·재열기는 통과(ZWCAD 표시는 사람 확인).

## 측정·관찰 결과

### 0. 사실 확인
- `CadDocument.LineTypes`는 새 문서에서 `ByLayer`, `ByBlock`, `Continuous`가 이미 들어 있고, **정의가 Continuous뿐인 도면도 세 이름이 모두 있다**. 저장·재열기 후에도 같다. 즉 **기존 도면 읽기에서 `LineTypes` 이름 목록을 얻을 수 있다**(`doc.LineTypes.Select(l => l.Name)`).
  - 아키텍처 5.4.1의 "기본 두 가지는 제외"는 `Linetypes`(이름 목록) 구성에서 ByLayer·ByBlock·Continuous 세 가지를 모두 제외하는 것으로 구현하면 `AvailableLinetypes()`의 "세 가지 항상 포함"과 중복 없이 일치한다.
- 이름 조회는 대소문자를 무시한다(`TryGetValue("dashed")` → 객체 이름 `DASHED`). 목록 객체를 그대로 대입하면 저장되는 이름은 정의 표기다. `LineTypes["NOPE"]` 인덱서는 `KeyNotFoundException`, `TryGetValue`는 false.

### 1. 색 값 (6개 버전 AC1015~AC1032)
| 쓴 값 | 재읽기 → Core |
|---|---|
| 0 | ByBlock |
| 1 | Aci(1) |
| 255 | Aci(255) |
| 256 | ByLayer |

전 버전 통과. 참고: `new Color(-1)`은 `ArgumentOutOfRangeException`, `new Color(257)`은 예외 없이 index=257(ByLayer도 ByBlock도 아님)로 만들어지므로 **명령의 범위 검사(색 −1·257 거부)가 유일한 방어선**이다(어댑터는 0..256만 받는다는 가정).

### 2. 선종류 참조 (6개 버전)
`DASHED`, `CENTER`, `ByBlock`, `Continuous` 명시, `ByLayer`를 쓰고 재열기하면 이름이 모두 유지되고, `DASHED`·`CENTER`는 재열기 문서의 `LineTypes`의 **같은 객체**를 참조한다. **Continuous를 명시한 객체와 ByLayer는 구별되어 보존**된다(`Continuous` vs `ByLayer`).

### 3. 도면에 없는 선종류 이름 (**중요 사실**)
| 시도 | 결과 |
|---|---|
| 준비 단계 `LineTypes.TryGetValue("NOPE")` | false, 문서 변화 없음(`Count` 불변) → 어댑터는 이것으로 `Update` 이전에 거절 가능 |
| (a) 문서에 있는 `Line.LineType = new LineType("GHOST_LT")` | **즉시 `LineTypes`에 등록됨**(6→7). 저장 성공, 재열기에서 `GHOST_LT`가 도면에 정의로 생김(세그먼트 없는 빈 정의) |
| (b) 새 `Line{ LineType = new LineType("GHOST_ADD") }`를 `Entities.Add` | **Add가 선종류를 자동 등록**(6→7), 저장·재열기에서 정의로 남음 |
| (c) 같은 이름 `new LineType("DASHED")` 대입 | 저장 성공, 재열기 선종류 DASHED, `LineTypes` 개수 변화 없음(이름으로 기존 정의에 합쳐짐) |

→ ACadSharp는 **이름만 만든 새 `LineType`을 대입하면 말없이 빈 선종류 정의를 도면에 추가**한다(AC-153 위반). 차단 방법: (1) 어댑터는 항상 `doc.LineTypes.TryGetValue(name)`이 돌려준 **문서 소유 객체**만 대입한다(`new LineType`을 쓰지 않는다). (2) 5.3 (2) "문서를 건드리지 않는 준비" 단계에서 보류 핸들의 선종류 이름이 `LineTypes`·`ByLayer`·`ByBlock`에 없으면 `SaveFailed`(아키텍처 설계 그대로 유효, 이 단계가 유일한 방어선이므로 방어용이라도 반드시 구현).

### 4. 종류별 반영 (AC1032)
| 종류 | 결과 |
|---|---|
| TEXT·MTEXT | 색·선종류 변경 후 재열기 값 유지: 통과 |
| INSERT | 참조 자신의 색(1)·선종류(CENTER) 유지, **블록 정의 내부 불변**(BYBLOCK 선·원은 BYBLOCK 그대로, ACI2 선은 그대로, ATTDEF 그대로): 통과. 블록 안 BYBLOCK 객체가 참조 색을 따르는 것은 파일 의미(ZWCAD)와 이 앱 렌더러의 몫(AC-9) |
| ATTRIB | 참조 색을 바꿔도 속성 자체 색(ACI3) 불변: 통과 |
| HATCH | 해치 객체 색 5·선종류 HIDDEN 유지, 연관 경계 폴리선은 별도 객체로 영향 없음(자기 색 유지): 통과. 해치는 한 객체라 선·무늬 모두 같은 색·선종류. 경계 폴리선이 따로 보이면 해치 색을 바꿔도 경계선 색은 그대로 보임(AC-157 문구에 반영) |
| **DIMENSION** | 치수 객체의 `Color`·`LineType` 변경은 재열기 후 유지(통과). 그러나 `*D` 블록 내부(10개) 중 **LINE 3개만 BYBLOCK, 나머지 7개(SOLID 화살촉 2·MTEXT 1·POINT 4)는 BYLAYER**라 치수 색·선종류 변경이 치수선·보조선에만 적용되고 화살촉·문자는 레이어색으로 남는다. `UpdateBlock()` 후에도 같다(`Block=null` 후 다시 만들어도 같음). **대안**: 변경 시 `*D` 내부 도형을 전부 `Color=ByBlock`, `LineType=ByBlock`으로 바꾸면 저장·재열기 유지(10/10 ByBlock): 통과(ZWCAD 표시는 사람 확인 H4-6). |

### 5. 트루컬러에 ACI 덮어쓰기 (AC1032·AC1021·AC1018)
트루컬러(10,200,30)를 읽은 객체에 `entity.Color = new Color(1)`을 대입 → `IsTrueColor=false`, 재열기 `Aci(1)`. `Color`가 값 형식이라 **RGB 잔여가 없다**. 3개 버전 모두 통과. 색 이름(`BookColor`)은 이번 입력으로 확인하지 못했다: ACadSharp 3.8.67에서 `BookColor`를 쓰면 재열기에서 해당 객체를 읽지 못함(`DwgException`)이라 가상 입력을 만들 수 없었다 `[가정]` → ZWCAD가 만든 색상표 객체는 사람 파일이 필요. 어댑터는 ACI 적용 때 `BookColor = null`을 명시하는 것이 안전(부작용 없음).

### 6. 비교 엔진 (제품 `CompareEngine` 실제 호출)
원본(FX-STYLE) vs 선 하나 색 변경 + 선 하나 선종류 변경 + 원 트루컬러→ACI1:
- 전체 비교: 추가 0·삭제 0·**변경 3**(`Linetype(ByLayer→DASHED)`, `Color(1→7)`, `Color(#0AC81E→1)`)·동일 9. 통과.
- `GeometryOnly`: 변경 0·동일 12. 통과(AC-160).

## 성공 기준 판정
| 기준 | 판정 |
|---|---|
| 1~6 값·참조 유지, 새 선종류 정의 0건, 없는 이름 거절 | 통과(단 **조건: 항상 문서 소유 객체만 대입**) |
| 치수·해치에서 일부가 안 맞으면 부분 통과 | 해치 통과, **치수 부분 통과(조건부)**: 기본 `*D`는 일부 도형만 치수 색을 따름 → `*D` 내부 ByBlock 맞춤 필요 |
| 사람 확인(ZWCAD 표시) | **[사람 확인 대기]** H4-4, H4-6 |

## architecture 반영 사항
1. **AC-153 방어 보강(필수)**: 5.4.1 "저장 반영기의 선종류 검증"에 **"새 `LineType` 객체를 만들어 대입하지 않는다. ACadSharp는 대입·Add만으로 빈 정의를 자동 등록한다(SP-9)"** 를 명시하고, 준비 단계 검증 + 문서 소유 객체 대입 두 가지를 모두 요구한다. 시험(qa)에 "저장 뒤 `LineTypes` 개수 불변"을 넣는다.
2. **치수 색·선종류(AC-157 `[가정]` 확정)**: 치수의 색·선종류 변경은 허용하되 어댑터가 `*D` 내부 도형을 `ByBlock`으로 맞춘다(`ApplyStyle`이 치수일 때 `dim.Block.Entities`를 순회). 사람 확인(H4-6)이 6b 방식(전체 따라옴)이 아니면 치수를 변경 대상에서 제외하고 안내(ui-designer 문구)한다.
3. `Linetypes` 구성: 기본 세 이름(ByLayer·ByBlock·Continuous)을 목록에서 제외(5.4.1 "기본 두 가지" 문구를 세 가지로 정정).
4. **트루컬러 → ACI 덮어쓰기 통과**: 5.4.1 "[가정]" 그대로 확정. `BookColor`는 방어적으로 null 처리(구현 팁).
5. 색 값 방어: ACadSharp는 `new Color(257)`을 예외 없이 만든다. `ChangeColorLinetypeCommand`의 0..256 검사가 유일한 방어이므로 시험에 −1·257 거부를 포함(이미 설계에 있음).

## 남은 위험
- 치수 `*D` ByBlock 맞춤이 ZWCAD에서 실제로 전체 색 변경으로 보이는지(그리고 ZWCAD가 치수를 다시 만들 때 다시 BYLAYER로 되돌리지 않는지) 사람 확인 전 미확정.
- 해치: 해치 색을 바꾸면 연관 경계 폴리선 색은 그대로. ZWCAD 표시 확인 필요(H4-4).
- `BookColor`(색상표 색) 객체는 가상 입력으로 시험하지 못함.
- ZWCAD에서 DASHED 등 정의가 없는 도면(Continuous만)은 UI 목록에 세 가지만 나온다(설계 그대로).
