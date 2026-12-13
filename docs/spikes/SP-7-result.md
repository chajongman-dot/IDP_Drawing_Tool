# SP-7 결과: 회전 저장 (종류별 가능·불가)

상태: **조건부(기계 검증)** — 아키텍처 5.4.1의 종류별 회전 표 중 `ApplyTransform` 기반 항목은 **틀렸다**. 직접 속성 쓰기로 대체하면 전 종류 가능. ZWCAD 표시는 `[사람 확인 대기]` (auto dev, 사람 미승인)

- 일시: 2026-12-13
- 실행자: frontend-dev (auto dev)
- 환경: macOS 26.6.2 (arm64), Apple M4, RAM 16GB, .NET SDK 10.0.405
- 라이브러리: ACadSharp **3.8.67**
- 코드: `spikes/SP-7-10-newtools/Sp7.cs` (`BuildRot()` = FX-ROT 가상 도면, 객체 27개). 재실행: `cd spikes/SP-7-10-newtools && dotnet run -- sp7`
- 원 데이터: `spikes/reports/sp7-rotate.md` (표 9개)
- 입력: FX-ROT(가상): LINE, CIRCLE, ARC 2(끝각<시작각 포함), LWPOLYLINE(bulge), POLYLINE2D, ELLIPSE 2(전체·호), SPLINE 2(제어점형·맞춤점형+접선), TEXT 2(왼쪽·정렬점), MTEXT, INSERT 2(속성 블록·X 반전), 치수 5(선형·선형+Rotation·정렬·반지름·각도), HATCH 3(ANSI31 연관·SOLID bulge·ANSI31 선호 에지). 회전각 +90°, +30°, −45°, 450°. 기준점 (50,−20). AC1032·AC1021 저장·재열기. 사람 확인 파일은 `spikes/out/human/H4-new-tools/H4-2*`, `H4-5*`.
- 제품 `CompareEngine`·`AcadDrawingFileService`는 `ProjectReference`로 읽기 전용 호출.

## 판정

**조건부.** 모든 종류가 회전 후 저장·재열기에서 값 일치(오차 ≤ 1.4e-13)로 가능하지만, **ACadSharp의 `ApplyTransform`/`ApplyRotation`은 각도를 가진 속성에 회전각을 반대 부호로 더하는 결함이 있어 사용할 수 없다**(점은 맞고 각도·방향 벡터가 틀림). 아키텍처가 `ApplyTransform`을 쓰도록 한 HATCH·DIMENSION 처리는 반드시 바꿔야 한다.

## 종류별 가능·불가표 (가능 = 속성 직접 쓰기 M, 재열기 오차 ≤ 1e-9, 4개 각도 × 2개 버전)

| 종류 | 판정 | 방법 / 조건 | 비고 |
|---|---|---|---|
| LINE | 가능 | 양 끝점 회전 | `ApplyTransform`도 가능 |
| CIRCLE | 가능 | 중심 회전 | `ApplyTransform`도 가능 |
| ARC | 가능 | 중심 회전, 시작·끝각 `+θ` 후 정규화 | `ApplyTransform`은 각도 부호 오류로 **불가** |
| LWPOLYLINE | 가능 | 꼭짓점 회전, bulge 불변 | `ApplyTransform`도 가능 |
| POLYLINE(2D) | 가능 | 꼭짓점 회전 | |
| ELLIPSE (전체·호) | 가능 | 중심·`MajorAxisEndPoint` 회전, 비율·시작/끝 매개변수 불변 | Core 모델(Center, MajorAxis, 비율, 매개변수)로 충분. `ApplyTransform`은 **불가** |
| SPLINE 제어점형 | 가능 | 제어점 회전, 매듭·가중치·차수 불변 | `ApplyTransform`도 가능 |
| SPLINE 맞춤점형 | **조건부** | 맞춤점 + **`StartTangent`·`EndTangent`도 회전** | Core `SplineEntity`에 접선 없음 → 어댑터가 원본 접선을 읽어 회전(Core 필드 추가 불필요). 재열기 후 제어점·매듭은 0개이며 `FitPoints`가 형상 |
| TEXT (왼쪽·정렬점) | 가능 | `InsertPoint`·`AlignmentPoint` 회전, `Rotation += θ` | `ApplyTransform` **불가**(정렬점 이동·각도 반대) |
| MTEXT | 가능 | `InsertPoint` 회전, **`AlignmentPoint`(방향 벡터)를 회전**(`Rotation`은 읽기 전용) | `ApplyTransform` **불가** |
| INSERT (속성 블록 포함, X 반전 포함) | 가능 | 삽입점 회전, `Rotation += θ`, **속성(ATTRIB)의 `InsertPoint`·`AlignmentPoint`·`Rotation`도 회전**; 배율·정의 불변 | `ApplyTransform` **불가** |
| HATCH (연관·SOLID·선/호 에지) | **조건부** | 경계(폴리선 꼭짓점·bulge 불변, 선 끝점, 호 중심·각도), **무늬 선 각도·기준점·간격(offset)**, `PatternAngle`, `SeedPoints`를 직접 쓴다. `PatternAngle` 세터가 무늬선도 함께 돌리므로 **세터를 먼저 호출한 뒤 무늬선 값을 덮어쓴다**. 연관 해치만 돌리면 연관을 끊는다(아래) | `ApplyTransform`은 호 에지 반지름·무늬 각도가 깨져 **불가** |
| DIMENSION 선형·정렬·반지름·각도 | **조건부** | 방법 E: 정의점·문자점·`FirstPoint`/`SecondPoint`/`AngleVertex`/`DimensionArc` 회전, 선형 `Rotation += θ`, **`*D` 블록 내부 LINE·SOLID·MTEXT·POINT·ARC·TEXT를 강체 변환**(`UpdateBlock()`을 쓰지 않는다) | 방법 D(`UpdateBlock`)와 T1(`ApplyTransform`+`UpdateBlock`)은 **불가**(문자 방향·위치 오차 약 60). 치수 측정값 변화 ≤ 1e-13 |

- 연속 회전(+30°, +60° = +90° 한 번): 전 종류 오차 ≤ 2.3e-13. 회전 후 이동·이동 후 회전(다른 기준점): 전 종류 ≤ 2.3e-13. (M·E 방식)
- 불가가 없는 종류는 없으므로 **제외 대상 종류 없음**. 단 HATCH·DIMENSION·SPLINE(맞춤점)은 위 조건을 지키는 어댑터 구현이 필요하다.

## 측정·관찰 결과 (핵심)

### 1. `ApplyTransform`의 부호 오류 (라이브러리 결함, 사실)
- ARC(시작 0.3 rad, +30° 회전): `ApplyTransform` 결과 −0.2236, 기대 0.8236(=0.3+0.5236) → 각도를 `−θ`만큼 더한다. TEXT·MTEXT·INSERT·ELLIPSE 장축·SPLINE 접선·HATCH 무늬 각도도 같다. 점(좌표)은 모든 종류에서 맞다.
- 관찰 오차(재열기 최대): ARC 38(점) / 3.1(각), ELLIPSE 장축 42, INSERT 3.1 rad, HATCH 호 에지 반지름 22.4(기대 15) 등. 상세는 `sp7-rotate.md` 표 2.
- 따라서 5.4.1의 "ApplyTransform 계열을 쓴다"는 방침은 폐기하고 **종류별 직접 쓰기**(위 표)로 간다.

### 2. 치수
- `UpdateBlock()`은 **이동에도 영향이 있다**(제품 `EntityWriter.UpdateDimension`이 이동 때 모든 종류에 쓰는 방식): 선형·정렬은 이동 후 정상이지만, **반지름 치수는 `*D`를 엉뚱하게 다시 만들고(문자가 x≈1050, 20 단위 반지름에서 지시선이 x≈1049까지)**, **각도 치수(`DimensionAngular2Line`)는 `UpdateBlock()`이 아무 도형도 만들지 않아 `*D`가 따라오지 않는다**(`sp7-rotate.md` 표 9). 이 제품의 현 동작이 SP-6 결과와 어긋나는 부분이라 **architect에게 알린다**(아래 반영 사항 1).
- `BlockRotation`·`BlockOffset` 합성 규칙(회전: `BlockOffset = R(θ)(BlockOffset − pivot) + pivot`, `BlockRotation += θ`; 이동: `BlockOffset += d`)은 누적 4단계 후 ACadSharp 강체 변환과 정확히 일치(BlockRotation 1.308996938995747, 오프셋 차이 ≈1e-14). 아키텍처 5.4.1의 규칙은 맞다. 단 적용 방식은 **`*D` 도형 강체 변환 방법 E**여야 한다(`UpdateBlock()`이 아님).
- 치수 `TextRotation`·`HorizontalDirection`은 0에서 변하지 않는다(ACadSharp가 쓰는 값). 문자 방향이 ZWCAD에서 선과 같이 도는지는 사람 확인(H4-2).

### 3. 연관 해치
- 연관 해치만 회전하고 경계 폴리선을 그대로 두면 `IsAssociative=True`인 채 경계 참조가 안 돌아간 폴리선을 가리킨다. 처리안: `IsAssociative=false`로 하고 `Paths[].Entities`를 비운다(재열기 정상). ZWCAD가 연관 불일치로 경고하거나 해치를 다시 계산하는지는 사람 확인(H4-5). 기본 가정: 처리안을 쓴다(AC-130 "연관 해치는 경계도 함께 회전"이면 이 문제가 없음: 경계도 선택 범위에 들어 있을 때).

### 4. Core 표현과 비교 엔진
- ELLIPSE·SPLINE: Core 공식(`center + cos·major + sin·minor`)이 ACadSharp 표본점과 5.7e-14·1.1e-13 이내 일치. 모델 필드(Center, MajorAxis, 비율, 시작·끝 매개변수 / 제어점, 매듭, 가중치, 맞춤점)로 충분. 맞춤점형 접선은 어댑터가 처리(Core 필드 추가 불필요).
- 대응점으로 변환 복원(Core가 점 쌍만 줄 경우): 각도 오차 3e-16(좌표 500, 간격 40) ~ 3.2e-10(좌표 1e9), 평행이동 오차는 1e9에서 0.44. **권장: Core가 회전각·기준점을 `RotateCommand`에서 어댑터로 직접 넘긴다.** 점 쌍으로 복원하는 설계는 큰 좌표에서 부정확하다.
- 제품 `CompareEngine`: 27개 모두 +30° 회전 → 변경 27(Geometry: Arc·Circle·Dimension·Ellipse·Hatch·Line·Polyline·Spline, InsertPoint·Rotation: Insert·MText·Text), 동일 0. LINE 3개만 +90° 회전 → 변경 3·동일 24. 비교 변경 목록이 회전을 정확히 잡는다(AC-176).

## 성공 기준 판정
| 기준 | 판정 |
|---|---|
| 종류별 회전 후 재열기 값 일치(점 1e-6, 각도·방향 1e-9) | **통과(M·E 방법)**, `ApplyTransform` 방법은 ARC·ELLIPSE·SPLINE(맞춤점)·TEXT·MTEXT·INSERT·HATCH(연관·호 에지)·DIMENSION에서 실패 |
| 치수 `*D`·해치 패턴 각도가 따라오는지 | 통과(직접 쓰기), `UpdateBlock`·`ApplyTransform` 방식은 불가 |
| ELLIPSE·SPLINE Core 표현 | 통과(접선은 어댑터 처리) |
| 사람 확인(ZWCAD에서 모양·치수 문자·해치 무늬) | **[사람 확인 대기]** H4-2, H4-5 |

## architecture 반영 사항
1. **5.4.1 종류별 회전 표(필수 변경)**: `ApplyTransform`/`ApplyRotation`을 쓰지 않는다(각도 속성이 반대 부호로 더해짐, ACadSharp 3.8.67). 위 종류별 표의 "방법"으로 대체한다.
   - HATCH: 직접 쓰기(경계, 무늬 선 `Angle`/`BasePoint`/`Offset`, `PatternAngle`, `SeedPoints`). `PatternAngle` 세터는 무늬선도 돌리므로 무늬선 값을 나중에 덮어쓴다. 연관 해치만 돌릴 때는 `IsAssociative=false` + `Paths[].Entities` 비우기.
   - DIMENSION: 정의점·`Rotation` 직접 쓰기 + **`*D` 내부 도형 강체 변환**. `UpdateBlock()` 금지(회전). 이동도 같은 방법으로 통일해야 함.
   - SPLINE 맞춤점형: `StartTangent`·`EndTangent`도 회전. MTEXT: `AlignmentPoint` 벡터 회전. INSERT: ATTRIB 위치·각도 회전. ARC·TEXT: 각도 가산 후 `[0,2π)` 정규화.
2. **기존 제품 위험(SP-6 후속)**: 현 `EntityWriter.UpdateDimension`의 이동 방식(`ApplyTranslation` + `UpdateBlock()`)은 반지름·각도 치수에서 틀린 `*D`를 만든다(위 2절). 5.4의 이동 처리도 `*D` 도형 직접 이동으로 바꾸거나, 반지름·각도 치수를 이동 가능 종류에서 제외하고 안내해야 한다. `[가정]` 이 확인은 스파이크 한정이며 제품 코드는 고치지 않았다.
3. Core → 어댑터 전달값: 회전각·기준점을 직접 전달(점 쌍 복원은 큰 좌표에서 부정확).
4. 시험(qa): 위 표의 종류 × (+90°, +30°, −45°, 450°) × 연속·이동 조합을 어댑터 통합 시험에 넣는다(스파이크 코드 `Sp7.cs`의 `Manual`·`DimBlockRigid`·`ManualHatch`가 참고 구현).

## 남은 위험
- 치수 문자 방향(`TextRotation`)과 연관 해치가 ZWCAD에서 어떻게 보이는지 미확인(H4-2, H4-5).
- 반지름·각도 치수는 `*D`를 직접 강체 변환하는 방식이 이번 가상 입력에서만 검증됨(ZWCAD가 저장한 실제 `*D` 구조는 더 다양할 수 있음. 도면 변수 `DIMSTYLE` 오버라이드 포함).
- 지름 치수·좌표 치수·지시선 치수는 입력에 넣지 않았다(대상 밖; 아키텍처에서 편집 불가 종류에 해당하는지 확인 필요).
