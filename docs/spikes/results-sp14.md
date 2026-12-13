# SP-14 결과: 심볼(F-43·F-44) 블록 정의·INSERT 저장·재열기

상태: **통과(기계 검증 118/118) — ZWCAD 열림·표시(사람)는 `[사람 확인 대기]`** (auto dev, 사람 미승인)

- 일시: 2026-12-14, 실행자 architect(auto dev). 환경: macOS, .NET SDK 10, ACadSharp **3.8.67**.
- 코드: `spikes/SP-14-symbols/`(제품 `src/`·`tests/` 수정 0, Dwg 프로젝트는 `AcadDrawingFileService.OpenAsync` 호출용으로만 참조). 재실행: `cd spikes/SP-14-symbols && dotnet run`. 원 데이터 `spikes/reports/sp14-symbols.md`, 생성 도면 `spikes/out/sp14/`.
- 방법: `BlockRecord`(이름 `IDP_SYM_ARROW`, `IDP_USR_내 심볼-A 1`)에 LINE·CIRCLE·ARC·LWPOLYLINE(bulge, 닫힘)·TEXT(한글)를 색 BYBLOCK으로 넣고, 모델 공간에 INSERT 5개(배율 2 + 회전 30°, 0.001, 1000 + 회전 3.0 rad, 한글 이름 블록 1.5, 비균등 2×0.5 + 회전 0.5)를 추가해 AC1021·AC1032에서 **새 도면·기존 도면(저장 후 다시 읽은 도면)** 각각 저장 → 재열기 → 필드별 비교. 앱 읽기 어댑터(`AcadDrawingFileService.OpenAsync` → `ModelMapper`)로도 열어 확인.

## 판정
| 질문 | 결과 | 설계 반영 |
|---|---|---|
| (a) 블록 정의+INSERT 왕복 | **통과(4조합 모두)**. 블록 정의 수·이름 1개씩, 블록 내 5종 엔티티·좌표(1e-9)·호 각·bulge·닫힘·한글 TEXT·색 BYBLOCK 유지, INSERT 블록 이름·삽입점·배율·회전(라디안, 1e-9)·레이어 일치. 기존 도면의 기존 LINE 유지 | 5.14.1·5.14.5 |
| (b) 정의 재사용 | INSERT 4개가 같은 `BlockRecord` 하나를 가리킨다(정의 중복 없음). 읽은 도면을 다시 저장해도 정의·INSERT 수 동일 | AC-295 |
| (c) 이름 규칙 | `IDP_USR_접지 표시-1`, 공백·`-`·`_`, 한글 40자(총 48자) 왕복 통과. ACadSharp는 `< / ;`도 막지 않는다(왕복 되지만 ZWCAD 호환 불명) → **앱이 입력 단계에서 거부**(AC-313 금지 문자) | 5.14.4 `SymbolNameRules` |
| (d) 같은 이름 블록 | `BlockRecords.Contains`는 대소문자 무시. 같은 이름 `Add`는 **`ArgumentException`**. 사용자 블록은 그대로 두고 `IDP_SYM_ARROW_2` 새 정의+INSERT 저장·재열기 통과 | 5.14.3 이름 확정 규칙(`_2`…, 내용이 같으면 재사용) |
| (e) 비균등 배율 | X=2·Y=0.5·회전 0.5 읽기 통과(모델 `InsertEntity.Scale`로도) | AC-302 안내 가능 |
| (f) 앱 읽기 어댑터 | `ModelMapper`가 새 INSERT 5개를 올바른 삽입점·배율·회전·레이어로, `Blocks`에 정의 2개(엔티티 5개)를 올려 준다 | 읽기 코드 변경 없음 |

## 발견·주의
1. 이 스파이크는 ACadSharp 직접 호출이다. **앱 저장 경로(`ChangeApplier`)에는 아직 블록 정의 생성 단계가 없다**(현재 모델 공간 엔티티만 반영). 구현 단위 ①에서 추가하며 같은 시험(정의 수·이름·내용·INSERT)을 `Dwg.Tests`로 옮긴다.
2. 블록 안 엔티티는 레이어 `0`+색·선종류 BYBLOCK이면 INSERT의 속성을 따른다(CAD 관례). ZWCAD 표시는 사람 확인.
3. 실패 파일은 없다(대안 불필요). 대안 후보(참고): TEXT를 포함한 블록에서 ZWCAD가 문제를 보이면 내장 심볼은 이미 문자 없음(AC-283)이므로 영향 없고, 내 심볼만 "문자 제외"로 좁힌다.

## 사람 확인 대기
- H14-1: 앱이 만든 도면(`spikes/out/sp14/sp14_AC1032-existing.dwg`와 구현 후 실제 산출물)을 ZWCAD 2024에서 열어 블록 정의 목록(`IDP_SYM_*`, `IDP_USR_*`), INSERT 위치·배율·회전·레이어, BYBLOCK 색이 INSERT를 따르는지, 도면 오류 없음 확인(AC-297).
- H14-2: 한글·공백이 든 블록 이름이 ZWCAD 블록 목록에서 정상 표시되는지.
