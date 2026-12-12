# 테스트 픽스처 (가상 도면)

이 폴더에는 **가상 데이터만** 둔다. 회사 실제 도면, 실제 레이어 규칙·글꼴 이름·시스템 이름은 넣지 않는다(`docs/security-rules.md`).
새 파일을 넣을 때는 아래 "파일 목록"에 한 줄을 추가한다(출처, 만든 도구, 날짜, 내용, 라이선스). 이 문서가 architecture 11절의 `MANIFEST.md` 역할을 한다.
테스트 계획과 FX-* 정의는 `docs/test-plan.md` 6절, `docs/spikes/spike-plan.md` "공통 준비"를 따른다.

## 폴더 규칙
| 폴더 | 내용 | 커밋 |
|---|---|---|
| `sample/` | 사람이 만든 작은 가상 샘플 (FX-SAMPLE) | 커밋 |
| `generators/` | 픽스처 생성기 소스(초안 포함). 테스트 프로젝트에 포함하지 않는다 | 커밋 |
| `basic/`, `nested/`, `far/`, `korean/`, `versions/`, `special/` | 생성기·사람이 만든 작은 가상 도면 (제작 예정) | 커밋 (파일당 1MB 이하 권장) |
| `zwcad/` | 사람이 회사 PC ZWCAD 2024에서 **가상 내용으로** 새로 그린 도면 (제작 예정) | 커밋 (사람 확인 후) |
| `compare/` | 비교 정답 쌍 + 정답 목록 JSON (AC-62 등, 제작 예정) | 커밋 |
| `generated/` | FX-PERF, FX-BAD, FX-BIG 같은 큰 파일·생성물. 테스트 실행 때 생성 | **커밋하지 않음** (.gitignore 요청) |

## 파일 목록
| 경로 | FX ID | 출처 | 만든 도구 | 날짜 | 내용 (실제 확인값) | 라이선스·사용 허가 | SHA-256 |
|---|---|---|---|---|---|---|---|
| `sample/sample.dxf` | FX-SAMPLE | 사람(프로젝트 담당자)이 직접 만든 가상 도면. 저장소 루트 `dwg/`에서 이동(2026-12-12, qa-tester) | ezdxf (헤더 `$LASTSAVEDBY`=ezdxf) | 파일 일시 2026-12-12 | DXF R2018(`$ACADVER`=AC1032), `$DWGCODEPAGE`=ANSI_1252. 모형 공간 객체 7개: LINE 2(레이어 CENTER), LWPOLYLINE 1(닫힌 사각형 0,0~200,100, 레이어 OUTLINE), CIRCLE 1(중심 100,50 반지름 30), ARC 1(중심 200,100 반지름 25), ELLIPSE 1(중심 100,50), TEXT 1("Sample Drawing / 샘플 도면", 높이 8, 레이어 TEXT). 레이어: 0, Defpoints, OUTLINE, CENTER, TEXT | 가상 데이터, 테스트 사용 허용(팀장 확인, 2026-12-12 docs/status.md) | `4c085d08d253ba79d462749ce30db0854389a2e90040eda7f7cb3b9c8d130c4c` |
| `generators/make-sample/Program.cs` | FX-SAMPLE 생성기 | 사람이 작성한 ACadSharp DWG 생성기 초안. 저장소 루트 `dwg/make-sample/`에서 이동(2026-12-12, qa-tester) | C# / ACadSharp (버전 미지정 — 실행 시 3.8.67로 고정할 것) | 파일 일시 2026-12-12 | **미실행·컴파일 미확인.** 코드상 생성 객체 5개: LWPOLYLINE 1(닫힌 사각형 0,0~200,100), CIRCLE 1(100,50 r30), ARC 1(200,100 r25, 180°~270°), LINE 2. 모두 레이어 0. TEXT·ELLIPSE 없음. 기본 출력 경로 `../sample.dwg`(실행 폴더 기준 상대 경로) | 가상 데이터, 테스트 사용 허용(팀장 확인) | `532895c65841054270dc22835649b243058d9ff686f6e2999f7a1156a22b16af` |

### 확인 메모 (2026-12-12, qa-tester)
- `docs/status.md`·`docs/spikes/spike-plan.md`에는 sample.dxf 내용이 "LINE 2·CIRCLE 1·ARC 1·LWPOLYLINE 3·TEXT 3"으로 적혀 있으나, 파일을 그룹 코드 단위로 읽어 보면 **모형 공간 ENTITIES는 위 표의 7개**다. "LWPOLYLINE 3·TEXT 3"은 파일 안 문자열 출현 횟수(블록 정의 안 LWPOLYLINE 2개, 레이어 이름 TEXT 등)를 센 값으로 보인다. 테스트 기대값은 위 표(실제 확인값)를 쓴다.
- `make-sample/Program.cs`가 만드는 `sample.dwg`는 sample.dxf와 **같은 내용이 아니다**(ELLIPSE·TEXT 없음, 레이어 다름). SP-1 0단계에서 "같은 내용"으로 비교하려면 생성기 보완이 필요하다(스파이크 담당 frontend-dev).
- 생성기는 스파이크(SP-1) 단계에서 `spikes/SP-1-dwg-io/`로 복사해 실행한다. 이 폴더에서 직접 실행하지 않는다. 장기적으로 `tools/IdpDrawingTool.FixtureGen/`(architecture 11절)으로 옮긴다.
