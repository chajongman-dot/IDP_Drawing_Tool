# SP-1 결과: ACadSharp DWG 읽기 범위, 쓰기 형식, 왕복 손실

상태: **Mac에서 할 수 있는 단계 완료, ZWCAD 2024 확인(4단계)은 사람 확인 대기**

- 일시: 2026-12-12
- 실행자: frontend-dev (스파이크 담당)
- 환경: macOS (Darwin 25.6.0, arm64), Apple M4, RAM 16GB, .NET SDK 10.0.405 (콘솔, net10.0). 그래픽 무관.
- 라이브러리: ACadSharp **3.8.67** (NuGet 고정, net10.0 빌드 사용). 다른 패키지 없음.
- 코드: `spikes/SP-1-dwg-io/` (제품 솔루션에 포함하지 않는 버리는 코드, `spikes/Directory.Build.props`·`Directory.Packages.props`로 루트 설정과 격리). 재실행: `cd spikes/SP-1-dwg-io && dotnet run -- all`
- 원 데이터(표 전체): `spikes/reports/step0.md`, `step1-read.md`, `step2-roundtrip.md`, `step2b-korean-codepage.md`, `step3-loss.md`, `step5-edit.md`, `step5b-dimension.md`
- 사람이 열어 볼 파일 세트: `spikes/out/human/` (30개, 400KB, `MANIFEST.md`), 절차서 `docs/spikes/human-check-sp1-sp2.md`

## 입력 파일과 한계 (중요)
| 입력 | 출처 | 비고 |
|---|---|---|
| FX-SAMPLE | `tests/fixtures/sample/sample.dxf` (사람이 만든 가상 샘플), 생성기 초안 `generators/make-sample/Program.cs` | 파일 수정 없음 |
| FX-BASIC **대용** | ACadSharp로 직접 생성한 가상 도면 `Fixtures.Basic()`: AC-8의 12종 각 3개(36개), 레이어 5개(꺼짐·동결·잠금 포함), ACI·BYLAYER·BYBLOCK 색 | ZWCAD가 만든 실제 파일이 **아님** |
| FX-NESTED 대용 | `Fixtures.Nested()`: 3단 중첩 블록, 축척·회전, 속성(ATTDEF·ATTRIB) | 위와 같음 |
| FX-KOREAN 대용 | `Fixtures.Korean()`: 한글 TEXT·MTEXT 3쌍, 문자 스타일 3개(TrueType 1, SHX 2, 가상 이름 `sample_kr.shx`·`txt.shx`) | 위와 같음 |
| FX-VERSIONS 대용 | 위 도면을 AC1015·1018·1021·1024·1027·1032로 각각 쓴 파일 | 위와 같음 |
| (보조) rich | 사용자 사전+XRECORD·XDATA·그룹·레이아웃+뷰포트·치수 스타일·연관 해치를 넣은 도면 | 손실 항목 시험용 |

**한계**: 모든 입력은 ACadSharp가 직접 쓴 파일이다. 그래서 "ACadSharp가 쓰고 ACadSharp가 읽는" 자기 참조 시험이다. ZWCAD·AutoCAD가 만든 실제 DWG(프록시 객체, 응용 프로그램 객체, 다른 코드 페이지, 큰 파일 등)에서의 읽기 성공은 **이번에 확인하지 못했다**. FX 판(c)(사람이 ZWCAD에서 같은 내용을 그린 도면)이 오면 같은 도구로 다시 시험해야 한다.

## 0단계 결과
| 항목 | 결과 |
|---|---|
| 생성기 초안(원문) 컴파일·실행 | **수정 없이 컴파일·실행 성공**. `sample-from-generator.dwg` 8,686B, AC1032, 다시 읽기: LWPOLYLINE 1·CIRCLE 1·ARC 1·LINE 2 = 5개(초안 설명과 같음), 레이어 `0`만, 읽기 알림 0 |
| 초안이 sample.dxf와 같은 내용인가 | 아님(README 메모 그대로): ELLIPSE·TEXT 없음, 레이어 `0`만. 이번에는 초안을 고치지 않고 DXF 변환 경로로 대신 확인 |
| DXF → DWG (`sample.dxf` → ACadSharp DxfReader → DwgWriter) | **성공**. 읽은 DXF 판 AC1032, 모형 공간 7개(LINE 2·LWPOLYLINE 1·CIRCLE 1·ARC 1·ELLIPSE 1·TEXT 1)가 DWG로 쓴 뒤 다시 읽어도 7개, 레이어 `0, Defpoints, OUTLINE, CENTER, TEXT` 유지, 좌표 차이 0, 문자 일치, 핸들 일치. 6개 판(AC1015~AC1032) 모두 같은 7개로 쓰기·읽기 성공 |
| DXF→DWG에서 달라진 값 | 엔티티 투명도 `ByLayer(-1)` → `0`(명시값), 레이어 `PlotStyleName` 핸들 19 → 0, 치수 스타일 `DimensionFit` 0 → 3 등 18개 테이블 속성. 입력 변환(스파이크 한정) 경로라 제품에는 영향 없음 |
| 사람이 ZWCAD 2024로 여는 첫 판정 | **사람 확인 대기** (`H0-first/` 2개 파일) |

## 1단계 결과: 판별 읽기 (4개 도면 × 6개 판 = 24개 파일, 표 전체는 `step1-read.md`)
| 항목 | 결과 |
|---|---|
| 읽기 예외 | **0건** (AC1015·1018·1021·1024·1027·1032 모두) |
| 읽기 알림(`OnNotification`) | **0건** (Warning·Error·기타 모두 0) |
| `UnknownEntity`로 들어온 객체 | 0개 (건너뛴 종류 없음) |
| AC-8 12종이 모형 공간 모델로 들어왔는가 (basic, 6개 판 모두 동일) | LINE 3·CIRCLE 3·ARC 3·LWPOLYLINE 3·POLYLINE(2D) 3·ELLIPSE 3·SPLINE 3·TEXT 3·MTEXT 3·INSERT 3·HATCH 3·DIMENSION 3. **12종 전부 들어옴** (SPLINE·HATCH·DIMENSION 포함) |
| 블록·배치 안에서 따로 보이는 객체 | 치수 익명 블록(`*D...`) 안 LINE·POINT·SOLID·MTEXT, 종이 공간 VIEWPORT, 블록 안 ATTDEF. 어댑터가 `*D`·종이 공간을 구분해야 함 |
| 읽기 시간 | 파일이 10KB 안팎이라 파일당 0~4ms(이전 실행에서 첫 파일 29ms 관측, JIT 추정). 성능 시험은 SP-3 몫 |
| ACadSharp 3.8.67 README 호환성 표 vs 실제 | **일치**: AC1015~AC1032 6개 판 모두 쓰기·읽기 성공. AC1014는 이번에 시험하지 않음(요구 범위 밖, AC-31) |
| `DwgReaderConfiguration` 기본값 | `Failsafe=True`, `KeepUnknownEntities=False`, `KeepUnknownNonGraphicalObjects=False`. **미지원 객체는 기본으로 조용히 버려짐** — "건너뛴 종류·개수" 집계(AC-33, AC-81)를 하려면 `KeepUnknownEntities=true`와 알림 수집이 필요한지 **실제 미지원 객체가 든 파일로 확인해야 함**(이번엔 그런 파일이 없어 미확인) |

## 2단계 결과: 쓰기 → 재읽기 비교 (허용 오차 1e-9)
방법: 1단계 파일(AC1032)을 읽어 `Header.Version`만 바꿔 쓰고 다시 읽은 뒤, 모든 블록의 모든 객체를 공개 속성 전체(리플렉션)로 비교. (표 전체 `step2-roundtrip.md`)

| FX | 대상 판 | 객체 수 | 종류 | 좌표 | 레이어 | 블록 | 문자 | 핸들 | 그 밖의 속성 차이 |
|---|---|---|---|---|---|---|---|---|---|
| basic (69개, 모든 블록) | AC1032·AC1027 | 같음 | 0 | 0 (최대 차 0) | 0 | 0 | 0 | 0 | 0 |
| basic | AC1024·AC1021·AC1018 | 같음 | 0 | 0 | 0 | 0 | 0 | 0 | 3 (SPLINE `KnotParametrization` Chord→Custom, 스플라인 3개) |
| basic | AC1015 | 같음 | 0 | 0 | 0 | 0 | 0 | 0 | 54 (엔티티 투명도 0→ByLayer 48항목(엔티티 24개×2), 스플라인 3, 해치 GradientColor 이름 ""→null 3) |
| nested (11개) | 6개 판 모두 | 같음 | 0 | 0 | 0 | 0 | 0 | 0 | 0 |
| korean (7개) | AC1021·1024·1027·1032 | 같음 | 0 | 0 | 0 | 0 | 0 | 0 | 0 |
| korean | **AC1015·AC1018** | 같음 | 0 | 0 | 0 | 0 | **9건 불일치** (TEXT 3·MTEXT 3×2 필드: 한글이 `?`로 바뀜) | 0 | 0 |
| rich (72개) | 6개 판 | 같음 | 0 | 0 | 0 | 0 | 0 | 0 | basic과 같음 |

- 같은 판 왕복(각 판 원본 → 같은 판으로 쓰기): 24개 조합 모두 차이 0. 단, korean AC1015·AC1018의 원본 자체가 이미 `?`로 쓰인 파일이라 이 0은 의미가 약하다.
- 객체 수·종류·좌표·레이어·블록·핸들·문자(AC1021 이상) 불일치 **0건**. 테이블(레이어·문자 스타일·치수 스타일·선종류·AppId) 속성도 차이 0.
- 최대 좌표 차이 0 (이진 같음). 성공 기준(1e-9) 충족.
- **한글 쓰기 한계(AC1015·AC1018)**: ACadSharp 3.8.67은 AC1021 이전 형식에서 문자열을 헤더 코드 페이지(기본 `ANSI_1252`)로 인코딩한다.
  - 기본 상태: 한글이 `?`로 치환되어 저장됨(`?? ?? 0 ???? ABC 123`).
  - `Header.CodePage = "ANSI_949"`(또는 `ansi_949`, `UTF8`)로 바꿔도 **바이트는 UTF-8로 쓰이고 파일 헤더 코드 페이지는 `ansi_1252`로 남아** 다시 읽으면 깨진 문자(`í•œê¸€ ...`)가 된다. `ANSI_932`는 `?`.
  - 즉 **AC1015·AC1018 저장은 한글을 보존하지 못한다**(`step2b-korean-codepage.md`). AC1021 이상(UTF-16 저장)은 `CodePage` 값과 무관하게 일치.
- 다른 소소한 변화: 코드 페이지 문자열 `ANSI_1252` → `ansi_1252`(소문자), 선종류 목록 순서 변화(`ByLayer, ByBlock, Continuous` → `Continuous, ByBlock, ByLayer`), 읽은 뷰포트의 `ScaleFactor`가 `Infinity`(양쪽 동일).

## 3단계 결과: 왕복 손실 항목 (`step3-loss.md`)
방법: 메모리 생성 → 쓰기 → 읽기(1세대) → 쓰기 → 읽기(2세대), AC1032와 AC1018에서 각각.

| 항목 | 유지 여부 | 비고 |
|---|---|---|
| 사전 객체(사용자 사전 `SPIKE_DICT`, 루트 사전 15개 항목 이름) | 유지 | |
| XRECORD 항목(문자열·실수) | 유지 | |
| XDATA(문자열·정수·실수) | 유지 | AC1032·AC1018 모두 |
| 그룹(이름, 멤버 2개) | 유지 | |
| 레이아웃(이름 3개), 종이 공간 객체, 뷰포트 | 유지 | VIEWPORT 객체 수 포함 |
| 치수 스타일(사용자 정의 값) | 유지 | |
| 치수 객체와 익명 블록(`*D`) 내용 | 유지 | 3개, 각 10개 객체 |
| 해치 연관성(`IsAssociative`, 경계 객체) | 유지 | 단, 경계 객체의 `Reactors` 수가 0이라 **연관 반응자(경계↔해치 역참조)를 ACadSharp가 모델로 관리하는지는 불명**. ZWCAD에서 경계를 옮길 때 해치가 따라오는지는 사람 확인 |
| 문자 스타일(글꼴 파일·큰 글꼴 이름) | 유지 | `step2`의 테이블 차이 0 |
| 레이어 상태(꺼짐·동결·잠김) | 유지 | |
| 색 BYBLOCK·BYLAYER | 유지 | |
| 블록 정의 | 유지 | |
| 요약 정보(SummaryInfo) | 시험한 값이 비어 있어 판단 불가 | |
| 코드 페이지 | 문자열만 소문자로 변함 | |
| 엔티티 투명도 | AC1015에서 손실(명시값 0 → ByLayer), AC1018 이상 유지 | R2000 형식에 투명도가 없음 |
| 스플라인 `KnotParametrization` | AC1015~AC1024에서 `Chord`→`Custom` | 제어점·매듭 좌표는 그대로 |
| **프록시 객체, 알 수 없는 객체, 응용 프로그램 객체(예: 3D 솔리드, MLEADER 등)** | **이번에 검증하지 못함** | ACadSharp가 만든 파일에는 없고 실제 파일이 없었다. 기본 설정이 `Keep* = False`라 읽을 때 버려질 가능성이 있음 → AC-81 경고 대상 정의는 실제 파일 시험 뒤 확정 |

## 5단계 결과: 원본 문서 유지 + 바뀐 객체만 반영 (`step5-edit.md`, `step5b-dimension.md`)
방법: AC1032 파일을 읽어 `CadDocument`를 그대로 고치고 쓰고 다시 읽음 (architecture 3.3 방식). 손대지 않은 객체는 핸들로 대응해 속성을 비교.

| 편집 | 결과 (AC1032) |
|---|---|
| 이동 (10종: LINE·CIRCLE·ARC·LWPOLYLINE·POLYLINE·ELLIPSE·SPLINE·TEXT·MTEXT·INSERT, `ApplyTransform`) | 반영됨, 손대지 않은 29개 변화 0 |
| 삭제 (LINE 1·CIRCLE 1) | 반영됨, 변화 0, 핸들 사라짐 0 (삭제 대상 제외) |
| 복사 (CIRCLE·ARC·TEXT·INSERT, `Clone` + 이동 + 추가) | 반영됨, 변화 0 |
| 선 추가 | 반영됨 |
| 문자 수정 (TEXT·MTEXT `Value`) | 반영됨(한글 포함), 변화 0 |
| 레이어 변경 | 반영됨(잠금 레이어로도) |
| 위 전부 한 번에 (`all`) | AC1032: 손대지 않은 24개 변화 0, 핸들 사라짐 0. AC1018: 스플라인 `KnotParametrization` 2건, AC1015: 같은 2건 + 해치 GradientColor 3건 (위 2단계의 형식 변화와 같은 원인) |
| 해치 이동 (`ApplyTransform`) | 경계 좌표 이동됨 |
| **치수 이동** | `ApplyTransform`만으로는 정의점만 이동하고 **익명 블록 `*D`의 도형은 제자리**(블록 경계 최소 (0,460) 그대로). `UpdateBlock()`을 불러야 블록이 (10,480)로 이동. 쓰고 읽어도 유지 |
| **치수 복사 (`Clone`)** | **복제본이 원본과 같은 `*D` 블록 객체를 공유**하고 문서에 넣으면 블록 이름이 바뀜(`*D141`→`*D169`). 이후 `UpdateBlock()`을 부르면 **원본 치수도 같이 움직인다**(원본·복제본 블록 경계가 둘 다 (105,465)). 올바른 방법: 복제 후 `Block = null`, 이동, `Add`, `UpdateBlock()` (원본 `*D141` 유지, 새 `*D169` 생성, 쓰고 읽어도 확인). 블록 레코드를 따로 만들어 붙이는 방법도 동작 |
| 편집 결과의 ZWCAD 열림·AUDIT | **사람 확인 대기** (`H2-edits/` 13개 파일) |

## 성공 기준 판정
| 기준 | 판정 | 근거 |
|---|---|---|
| AC1015~AC1032 FX 파일을 예외 없이 읽고 AC-8 12종이 모델로 들어온다 | **조건부 통과** | ACadSharp가 만든 가상 도면 6개 판에서 예외 0·알림 0·12종 확인. ZWCAD가 만든 실제 파일은 미확인 |
| ZWCAD 2024에서 오류 없이 열리는 쓰기 형식 ≥ 1 | **사람 확인 대기** | 파일 준비됨 (`H1-versions/`) |
| 그 형식으로 저장한 FX-BASIC·NESTED·KOREAN 왕복에서 객체 수·종류·좌표·레이어·문자 불일치 0 | **통과 (ACadSharp 재읽기 기준)**, AC1021 이상. **AC1015·AC1018은 KOREAN 문자 불일치 9건으로 실패** | 위 2단계 표. ZWCAD 열림은 대기 |
| 5의 편집 반영 파일이 ZWCAD 2024에서 열리고 AUDIT 오류 0 | **사람 확인 대기**. ACadSharp 재읽기 기준 편집 결과·손대지 않은 객체 불변은 통과(AC1032). 치수 복사는 방법 조정 필요 | 위 5단계 |
| 왕복 손실 항목 목록이 만들어져 AC-81 경고 대상을 정의할 수 있다 | **조건부 통과** | 목록 작성됨. 프록시·알 수 없는 객체는 실제 파일이 있어야 확정 |

## architecture 반영 사항 (제안, 확정은 architect)
1. **지원 버전**: 2.1절 호환성 표의 "이 앱 열기·저장"은 README와 실제가 일치한다. 다만 AC1015·AC1018 저장은 한글을 보존하지 못하므로 `[스파이크 확인]`을 "지원(한글 등 비ANSI 문자 제외)"으로 바꾸고, 저장 버전 선택 창(AC-78)에서 **문서에 ANSI_1252로 표현할 수 없는 문자가 있으면 AC1015·AC1018을 선택 불가 또는 경고**로 처리할 것을 제안.
2. **기본 저장 형식**: AC1032 유지 가능(ACadSharp 재읽기 기준 모든 시험 통과). ZWCAD 2024 열림이 확인되면 확정. 실패 시 후보는 **AC1027(2013) → AC1024(2010)** (ACadSharp 쓰기 결과는 AC1032와 같고 스플라인 `KnotParametrization`만 다름).
3. **원본 형식 저장(AC-78)**: 원본이 AC1015·AC1018이고 문서에 한글이 있으면 같은 형식 저장이 불가하다는 안내(저장 버전 선택으로 유도) 필요. 열 때 한글이 정상 디코딩되는지는 SP-4 몫.
4. **치수(SP-6 선행 정보)**: 이동 시 `UpdateBlock()` 호출, 복사 시 복제본의 `Block`을 비우고 추가한 뒤 `UpdateBlock()`. 이 규칙은 `EditCommand` 계약 또는 어댑터 반영기(3.3)에 명시해야 한다. ZWCAD에서의 표시 확인은 SP-6.
5. **왕복 손실 목록(AC-81 후보)**: 투명도(AC1015 저장 때), 스플라인 매듭 파라미터화(AC1015~AC1024 저장 때), 해치 그라데이션 이름(AC1015), 한글 등(AC1015·AC1018 저장 때), 선종류 순서·코드 페이지 표기. 프록시·응용 객체는 실제 파일 확인 뒤 추가.
6. **`ACadSharp` 형식 계층 주의**: `Arc`는 `Circle`의 하위 클래스다. 어댑터 매퍼에서 `Arc`를 `Circle`보다 먼저 검사해야 한다. `Hatch`·`Dimension`·`Insert`의 읽기 단위는 위 3·4절 표 참조.

## 남은 위험
- ZWCAD 2024가 ACadSharp가 쓴 파일을 여는지(전 단계가 이것에 달림). 사람 확인 전까지 "ZWCAD에서 열림"을 어디에도 확정하지 않는다.
- 실제 ZWCAD 파일(특히 프록시·응용 프로그램 객체, 외부 참조, 다른 코드 페이지) 읽기와 "미지원 객체 집계" 방법(`KeepUnknownEntities` 동작).
- 5단계의 `ApplyTransform` 이동이 비균등 축척·회전 INSERT, 속성 있는 INSERT, 연관 해치에서 ZWCAD 표시와 일치하는지는 SP-6과 사람 확인.
- 이번 시험은 파일이 작아(10KB대) 성능·메모리 정보는 없다(SP-3).
