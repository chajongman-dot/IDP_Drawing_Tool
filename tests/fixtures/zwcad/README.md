# tests/fixtures/zwcad/ — ZWCAD 2024에서 가상 내용으로 그리는 도면

이 폴더의 파일은 **회사 PC의 ZWCAD 2024에서 사람이 가상 내용으로 새로 그려 저장한 것**만 둔다.
ACadSharp·생성기로 만든 파일은 여기에 두지 않는다(출처가 섞이면 "ZWCAD가 만든 실제 파일" 검증의 의미가 사라진다).
회사 실제 도면, 실제 레이어 규칙·글꼴 이름·시스템 이름·도면 번호는 쓰지 않는다(`docs/security-rules.md`).
파일을 넣으면 `tests/fixtures/README.md`의 파일 목록에 한 줄 추가한다(출처, ZWCAD 버전, 날짜, 내용).

## 그릴 파일 (우선순위 순, 각 파일은 작게 — 객체 수십 개)
| 파일 | 내용 | 저장 형식 | 연결 |
|---|---|---|---|
| `FX-BASIC-ZW.dwg` | LINE, CIRCLE, ARC, LWPOLYLINE, ELLIPSE, SPLINE, TEXT, MTEXT, HATCH, DIMENSION, INSERT 각 2~3개. 레이어 5개(꺼짐·동결·잠금 포함). 색은 ACI·BYLAYER·BYBLOCK 섞기. 선종류 점선 포함 | ZWCAD 2024 기본 형식 | AC-8, SP-1 |
| `FX-NESTED-ZW.dwg` | 3단 중첩 블록(축척·회전 섞음), 속성(ATTRIB)이 있는 블록 | 기본 형식 | AC-9, SP-1, SP-6 |
| `FX-KOREAN-ZW.dwg` | 한글 TEXT·MTEXT. 글꼴: TrueType 1개, SHX 2개(가상 스타일 이름) | ZWCAD 2024 기본 형식 | AC-12, SP-1 |
| `FX-KOREAN-LEGACY-AC1015.dwg`, `FX-KOREAN-LEGACY-AC1018.dwg` | (2026-12-12 추가, **제작 필요**) FX-KOREAN-ZW와 같은 가상 한글 내용 + **한글 레이어 이름 1개, 한글 블록 이름 1개, 한글 문자 스타일 이름 1개**. FX-KOREAN-ZW를 열어 **다른 이름으로 저장 → DWG 2000 형식 / DWG 2004 형식**으로 각각 저장(코드 페이지 ANSI_949). 저장 뒤 ZWCAD에서 다시 열어 한글이 그대로인지 확인 | DWG 2000(AC1015), DWG 2004(AC1018) | AC-109, AC-12(구형 읽기), AC-107·AC-108(한글 도면 판), M-10. **ACadSharp는 이 두 형식에 한글을 쓰지 못해(`?`로 치환, SP-1) 생성기로 대신 만들 수 없다** |
| `FX-UNSUP-ZW.dwg` | 3D 솔리드, 래스터 이미지(가상 이미지), OLE 개체 + 일반 객체 몇 개 | 기본 형식 | AC-33, AC-81 |
| `FX-REV-A.dwg`, `FX-REV-B.dwg` | A = FX-BASIC-ZW. B = A를 열어 이동·삭제·추가·레이어 변경·문자 변경·블록 정의 변경 후 **같은 파일에서 저장**. 바꾼 내용을 `FX-REV-answer.md`에 사람이 적는다(어느 객체를 어떻게) | 기본 형식 | AC-56, AC-62, SP-2 |

여러 버전 저장본(FX-VERSIONS)은 `../versions/`에 둔다. 만드는 절차와 핸들 유지율 계산은 `docs/spikes/human-check-sp1-sp2.md`를 따른다.
