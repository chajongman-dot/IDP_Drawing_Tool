# SP-13 결과: 문자 추가(F-31) 저장·스타일 조회

상태: **통과(기계 검증 66/66) — ZWCAD 표시(사람)는 `[사람 확인 대기]`** (auto dev, 사람 미승인)

- 일시: 2026-12-13, 실행자 architect(auto dev). 환경: macOS, .NET SDK 10.0.405, ACadSharp **3.8.67**.
- 코드: `spikes/SP-13-text-add/`(제품 `src/`·`tests/` 수정 0). 재실행: `cd spikes/SP-13-text-add && dotnet run`. 원 데이터 `spikes/reports/sp13-text-add.md`, 생성 도면 `spikes/out/sp13/`.
- 방법: ACadSharp로 TEXT 9개(수평·수직 90°·임의 45.5°·270°·315°, 한글, 기호 `°±Ø`, 앞뒤 공백, `%%d`·`\fArial;\P` 제어 표기, 256자, 높이 0.0001, 색 BYLAYER·BYBLOCK·ACI 1·255, 문자 스타일 Standard·TrueType 지정 `ST_KR`·SHX+BigFont 지정 `ST_SHX`)를 새로 만들어 AC1021·AC1024·AC1027·AC1032로 저장하고 다시 읽어 필드별 비교. 기존 도면(재읽은 문서)에 TEXT를 추가해 저장·재열기도 확인.

## 판정
| 질문 | 결과 | 설계 반영 |
|---|---|---|
| 새 TEXT를 스타일·높이·회전·색·레이어와 함께 저장·재열기 시 동일한가 | **통과**(4개 버전 × 9개 모두). 삽입점·높이(1e-9)·회전(1e-6°)·내용(한글·공백·기호·`%%d`·256자 문자 그대로)·스타일 이름·레이어·선종류(BYLAYER)·색 모두 일치. 폭 비율 1·기울기 0 유지 | 5.11.4 |
| 회전 단위 | ACadSharp `TextEntity.Rotation`은 **라디안**(0/90/45.5/270°가 그대로 왕복). 기존 `EntityWriter.CreateText`가 `Rotation = t.Rotation`으로 넘기는 것과 일치 | 5.11.2 |
| 색 BYLAYER/BYBLOCK/ACI | 256→`IsByLayer`, 0→`IsByBlock`, 1·255→ACI 왕복(SP-9와 같음) | 5.11.2 |
| 도면에 새 스타일이 생기지 않는가 | 스타일 3개 유지(`noNewStyle`), 새 TEXT는 기존 `TextStyle` 객체 참조만 연결 | 5.11.4 |
| 스타일 목록 조회 | `CadDocument.TextStyles`(이름, `Filename`, `BigFontFilename`)로 가능. 새 도면 기본 스타일은 `Standard` 하나이고 `Filename`이 **빈 문자열** | 5.11.3 |
| 현재 스타일 조회 | `Header.CurrentTextStyleName`(및 `CurrentTextStyle`)로 **왕복 후에도 조회됨**(ST_KR). 새 도면은 `Standard`. **setter는 없는 이름을 주면 `KeyNotFoundException`**(손상 파일에서 읽을 때는 별도, 미확인) | 읽기는 `try/catch` + 폴백(Standard→첫 스타일), 5.11.3 |
| SHX 스타일 | `Filename=simplex.shx`·`BigFont=hanguldb.shx`로 TEXT 저장·재열기·한글 내용 보존(파일 안 문자열은 유니코드). **화면 그리기는 SHX를 못 하므로 기존 `FontResolver` 대체 규칙을 쓴다**(AC-210). ZWCAD에서 SHX가 한글을 담는지는 파일로 알 수 없음 | 5.11.5 `MayLackHangul` 휴리스틱, 사람 확인 H5-2 |
| TrueType 스타일 판별 | 이 시험은 `Filename=malgun.ttf`로 만들었다. 제품 `ModelMapper.TrueTypeFamily`는 XData 문자열을 읽으므로 실제 ZWCAD 도면은 XData에 패밀리가 든다. `Filename` 확장자(.shx/.ttf/.ttc/.otf)와 XData 둘 다 본다 | 5.11.3 `TextStyleFontInfo` |
| 문자 수 한도 | ACadSharp는 256자(한글 128 + 영문 128)를 제한 없이 저장·재열기. 한도는 앱 규칙(AC-205) | 5.11.2 |

## 발견·주의
1. **`%%d`·`%%c`·`%%p`(제어 표기)**: 파일에는 입력한 글자 그대로 저장된다(왕복 일치). 그러나 **AutoCAD 계열(ZWCAD 포함)은 TEXT를 표시할 때 `%%d`를 °로 바꿔 그린다.** 요구 AC-203("해석하지 않고 그대로 저장")은 저장 문자열에는 맞지만 ZWCAD 화면 표시는 다르다. 설계는 저장을 그대로 두고 앱 화면에서도 해석하지 않으며(현행 표시 규칙 AC-8과 같은지 구현 때 확인), 사람 확인 H5-3과 pm 확인 사항으로 올린다.
2. `Standard` 스타일의 글꼴 파일이 비어 있을 수 있다(새 도면). `TextStyleFontInfo`는 이를 `Unknown`으로 두고 `FontResolver`가 기본 대체를 쓴다.
3. 이 스파이크는 ZWCAD 열림을 확인하지 못했다(Mac, ZWCAD 없음). `docs/spikes/human-check-sp13.md`는 만들지 않고 사람 확인 항목을 architecture 5.11.9에 둔다(handoff 8절 원본 규칙).

## 사람 확인 대기
- H5-1: 이 앱이 추가한 TEXT(수평·수직·45°)를 ZWCAD 2024에서 열어 위치·높이·각도·색·레이어·한글 확인(AC-222).
- H5-2: SHX(한글 미지원) 스타일로 한글을 넣었을 때 ZWCAD 표시.
- H5-3: `%%d` 입력 시 ZWCAD 표시(°로 보이면 요구 AC-203 문구 재확인).
