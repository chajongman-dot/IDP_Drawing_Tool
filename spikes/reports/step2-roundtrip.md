# SP-1 2단계: 읽기 -> 쓰기 -> 다시 읽기 비교 (허용 오차 1e-9)
원본 = 1단계가 쓴 AC1032 파일을 읽은 문서. 대상 판으로 `Header.Version`을 바꿔 쓰고 다시 읽어 비교.

## A. AC1032 원본 -> 각 판으로 쓰기
| FX | 대상 판 | 쓰기 | 재읽기 | 객체 수 A->B | 종류/수 불일치 | 레이어 | 좌표 | 문자 | 블록 | 색 | 기타속성 | 핸들 | 핸들 집합 같음 | 블록 집합 차이 | 테이블 차이 | 최대 좌표 차 |
|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|
| basic | AC1015 | OK | AC1015 | 69->69 | 0 | 0 | 0 | 0 | 0 | 3 | 51 | 0 | True | 0 | 0 | 0.0E+000 |
| basic | AC1018 | OK | AC1018 | 69->69 | 0 | 0 | 0 | 0 | 0 | 0 | 3 | 0 | True | 0 | 0 | 0.0E+000 |
| basic | AC1021 | OK | AC1021 | 69->69 | 0 | 0 | 0 | 0 | 0 | 0 | 3 | 0 | True | 0 | 0 | 0.0E+000 |
| basic | AC1024 | OK | AC1024 | 69->69 | 0 | 0 | 0 | 0 | 0 | 0 | 3 | 0 | True | 0 | 0 | 0.0E+000 |
| basic | AC1027 | OK | AC1027 | 69->69 | 0 | 0 | 0 | 0 | 0 | 0 | 0 | 0 | True | 0 | 0 | 0.0E+000 |
| basic | AC1032 | OK | AC1032 | 69->69 | 0 | 0 | 0 | 0 | 0 | 0 | 0 | 0 | True | 0 | 0 | 0.0E+000 |
| nested | AC1015 | OK | AC1015 | 11->11 | 0 | 0 | 0 | 0 | 0 | 0 | 0 | 0 | True | 0 | 0 | 0.0E+000 |
| nested | AC1018 | OK | AC1018 | 11->11 | 0 | 0 | 0 | 0 | 0 | 0 | 0 | 0 | True | 0 | 0 | 0.0E+000 |
| nested | AC1021 | OK | AC1021 | 11->11 | 0 | 0 | 0 | 0 | 0 | 0 | 0 | 0 | True | 0 | 0 | 0.0E+000 |
| nested | AC1024 | OK | AC1024 | 11->11 | 0 | 0 | 0 | 0 | 0 | 0 | 0 | 0 | True | 0 | 0 | 0.0E+000 |
| nested | AC1027 | OK | AC1027 | 11->11 | 0 | 0 | 0 | 0 | 0 | 0 | 0 | 0 | True | 0 | 0 | 0.0E+000 |
| nested | AC1032 | OK | AC1032 | 11->11 | 0 | 0 | 0 | 0 | 0 | 0 | 0 | 0 | True | 0 | 0 | 0.0E+000 |
| korean | AC1015 | OK | AC1015 | 7->7 | 0 | 0 | 0 | 9 | 0 | 0 | 0 | 0 | True | 0 | 0 | 0.0E+000 |
| korean | AC1018 | OK | AC1018 | 7->7 | 0 | 0 | 0 | 9 | 0 | 0 | 0 | 0 | True | 0 | 0 | 0.0E+000 |
| korean | AC1021 | OK | AC1021 | 7->7 | 0 | 0 | 0 | 0 | 0 | 0 | 0 | 0 | True | 0 | 0 | 0.0E+000 |
| korean | AC1024 | OK | AC1024 | 7->7 | 0 | 0 | 0 | 0 | 0 | 0 | 0 | 0 | True | 0 | 0 | 0.0E+000 |
| korean | AC1027 | OK | AC1027 | 7->7 | 0 | 0 | 0 | 0 | 0 | 0 | 0 | 0 | True | 0 | 0 | 0.0E+000 |
| korean | AC1032 | OK | AC1032 | 7->7 | 0 | 0 | 0 | 0 | 0 | 0 | 0 | 0 | True | 0 | 0 | 0.0E+000 |
| rich | AC1015 | OK | AC1015 | 72->72 | 0 | 0 | 0 | 0 | 0 | 3 | 51 | 0 | True | 0 | 0 | 0.0E+000 |
| rich | AC1018 | OK | AC1018 | 72->72 | 0 | 0 | 0 | 0 | 0 | 0 | 3 | 0 | True | 0 | 0 | 0.0E+000 |
| rich | AC1021 | OK | AC1021 | 72->72 | 0 | 0 | 0 | 0 | 0 | 0 | 3 | 0 | True | 0 | 0 | 0.0E+000 |
| rich | AC1024 | OK | AC1024 | 72->72 | 0 | 0 | 0 | 0 | 0 | 0 | 3 | 0 | True | 0 | 0 | 0.0E+000 |
| rich | AC1027 | OK | AC1027 | 72->72 | 0 | 0 | 0 | 0 | 0 | 0 | 0 | 0 | True | 0 | 0 | 0.0E+000 |
| rich | AC1032 | OK | AC1032 | 72->72 | 0 | 0 | 0 | 0 | 0 | 0 | 0 | 0 | True | 0 | 0 | 0.0E+000 |

### A. AC1032 원본 -> 각 판으로 쓰기 상세
### basic -> AC1015 (basic-AC1032.dwg) 알림 0건
- [집계] other | LINE | Transparency.IsByLayer: 10건 (예 @87 False -> True)
- [집계] other | LINE | Transparency.Value: 10건 (예 @87 0 -> -1)
- [집계] other | ARC | Transparency.IsByLayer: 1건 (예 @4E False -> True)
- [집계] other | ARC | Transparency.Value: 1건 (예 @4E 0 -> -1)
- [집계] other | SPLINE | KnotParametrization: 3건 (예 @56 Chord -> Custom)
- [집계] other | CIRCLE | Transparency.IsByLayer: 1건 (예 @5A False -> True)
- [집계] other | CIRCLE | Transparency.Value: 1건 (예 @5A 0 -> -1)
- [집계] other | LWPOLYLINE | Transparency.IsByLayer: 1건 (예 @69 False -> True)
- [집계] other | LWPOLYLINE | Transparency.Value: 1건 (예 @69 0 -> -1)
- [집계] other | POLYLINE | Vertices[n].Transparency.IsByLayer: 3건 (예 @6A False -> True)
- [집계] other | POLYLINE | Vertices[n].Transparency.Value: 3건 (예 @6A 0 -> -1)
- [집계] other | POLYLINE | Transparency.IsByLayer: 1건 (예 @6A False -> True)
- [집계] other | POLYLINE | Transparency.Value: 1건 (예 @6A 0 -> -1)
- [집계] other | ELLIPSE | Transparency.IsByLayer: 1건 (예 @6F False -> True)
- [집계] other | ELLIPSE | Transparency.Value: 1건 (예 @6F 0 -> -1)
- [집계] other | SPLINE | Transparency.IsByLayer: 1건 (예 @70 False -> True)
- [집계] other | SPLINE | Transparency.Value: 1건 (예 @70 0 -> -1)
- [집계] other | TEXT | Transparency.IsByLayer: 1건 (예 @71 False -> True)
- [집계] other | TEXT | Transparency.Value: 1건 (예 @71 0 -> -1)
- [집계] other | MTEXT | Transparency.IsByLayer: 1건 (예 @72 False -> True)
- [집계] other | MTEXT | Transparency.Value: 1건 (예 @72 0 -> -1)
- [집계] other | INSERT | Transparency.IsByLayer: 1건 (예 @7A False -> True)
- [집계] other | INSERT | Transparency.Value: 1건 (예 @7A 0 -> -1)
- [집계] color | HATCH | GradientColor.Name: 3건 (예 @7B  -> null)
- [집계] other | HATCH | Transparency.IsByLayer: 1건 (예 @7D False -> True)
- [집계] other | HATCH | Transparency.Value: 1건 (예 @7D 0 -> -1)
- [집계] other | DIMENSION | Transparency.IsByLayer: 1건 (예 @9B False -> True)
- [집계] other | DIMENSION | Transparency.Value: 1건 (예 @9B 0 -> -1)
### basic -> AC1018 (basic-AC1032.dwg) 알림 0건
- [집계] other | SPLINE | KnotParametrization: 3건 (예 @56 Chord -> Custom)
### basic -> AC1021 (basic-AC1032.dwg) 알림 0건
- [집계] other | SPLINE | KnotParametrization: 3건 (예 @56 Chord -> Custom)
### basic -> AC1024 (basic-AC1032.dwg) 알림 0건
- [집계] other | SPLINE | KnotParametrization: 3건 (예 @56 Chord -> Custom)
### korean -> AC1015 (korean-AC1032.dwg) 알림 0건
- [집계] text | TEXT | Value: 3건 (예 @4F 한글 문자 0 가나다라 ABC 123 -> ?? ?? 0 ???? ABC 123)
- [집계] text | MTEXT | PlainText: 3건 (예 @50 여러 줄 문자 0\n둘째 줄: 한글과 English -> ?? ? ?? 0\n?? ?: ??? English)
- [집계] text | MTEXT | Value: 3건 (예 @50 여러 줄 문자 0\P둘째 줄: 한글과 English -> ?? ? ?? 0\P?? ?: ??? English)
### korean -> AC1018 (korean-AC1032.dwg) 알림 0건
- [집계] text | TEXT | Value: 3건 (예 @4F 한글 문자 0 가나다라 ABC 123 -> ?? ?? 0 ???? ABC 123)
- [집계] text | MTEXT | PlainText: 3건 (예 @50 여러 줄 문자 0\n둘째 줄: 한글과 English -> ?? ? ?? 0\n?? ?: ??? English)
- [집계] text | MTEXT | Value: 3건 (예 @50 여러 줄 문자 0\P둘째 줄: 한글과 English -> ?? ? ?? 0\P?? ?: ??? English)
### rich -> AC1015 (rich-AC1032.dwg) 알림 0건
- [집계] other | LINE | Transparency.IsByLayer: 10건 (예 @87 False -> True)
- [집계] other | LINE | Transparency.Value: 10건 (예 @87 0 -> -1)
- [집계] other | ARC | Transparency.IsByLayer: 1건 (예 @4E False -> True)
- [집계] other | ARC | Transparency.Value: 1건 (예 @4E 0 -> -1)
- [집계] other | SPLINE | KnotParametrization: 3건 (예 @56 Chord -> Custom)
- [집계] other | CIRCLE | Transparency.IsByLayer: 1건 (예 @5A False -> True)
- [집계] other | CIRCLE | Transparency.Value: 1건 (예 @5A 0 -> -1)
- [집계] other | LWPOLYLINE | Transparency.IsByLayer: 1건 (예 @69 False -> True)
- [집계] other | LWPOLYLINE | Transparency.Value: 1건 (예 @69 0 -> -1)
- [집계] other | POLYLINE | Vertices[n].Transparency.IsByLayer: 3건 (예 @6A False -> True)
- [집계] other | POLYLINE | Vertices[n].Transparency.Value: 3건 (예 @6A 0 -> -1)
- [집계] other | POLYLINE | Transparency.IsByLayer: 1건 (예 @6A False -> True)
- [집계] other | POLYLINE | Transparency.Value: 1건 (예 @6A 0 -> -1)
- [집계] other | ELLIPSE | Transparency.IsByLayer: 1건 (예 @6F False -> True)
- [집계] other | ELLIPSE | Transparency.Value: 1건 (예 @6F 0 -> -1)
- [집계] other | SPLINE | Transparency.IsByLayer: 1건 (예 @70 False -> True)
- [집계] other | SPLINE | Transparency.Value: 1건 (예 @70 0 -> -1)
- [집계] other | TEXT | Transparency.IsByLayer: 1건 (예 @71 False -> True)
- [집계] other | TEXT | Transparency.Value: 1건 (예 @71 0 -> -1)
- [집계] other | MTEXT | Transparency.IsByLayer: 1건 (예 @72 False -> True)
- [집계] other | MTEXT | Transparency.Value: 1건 (예 @72 0 -> -1)
- [집계] other | INSERT | Transparency.IsByLayer: 1건 (예 @7A False -> True)
- [집계] other | INSERT | Transparency.Value: 1건 (예 @7A 0 -> -1)
- [집계] color | HATCH | GradientColor.Name: 3건 (예 @7B  -> null)
- [집계] other | HATCH | Transparency.IsByLayer: 1건 (예 @7D False -> True)
- [집계] other | HATCH | Transparency.Value: 1건 (예 @7D 0 -> -1)
- [집계] other | DIMENSION | Transparency.IsByLayer: 1건 (예 @9B False -> True)
- [집계] other | DIMENSION | Transparency.Value: 1건 (예 @9B 0 -> -1)
### rich -> AC1018 (rich-AC1032.dwg) 알림 0건
- [집계] other | SPLINE | KnotParametrization: 3건 (예 @56 Chord -> Custom)
### rich -> AC1021 (rich-AC1032.dwg) 알림 0건
- [집계] other | SPLINE | KnotParametrization: 3건 (예 @56 Chord -> Custom)
### rich -> AC1024 (rich-AC1032.dwg) 알림 0건
- [집계] other | SPLINE | KnotParametrization: 3건 (예 @56 Chord -> Custom)

## B. 각 판 원본 -> 같은 판으로 쓰기(같은 판 왕복)
| FX | 대상 판 | 쓰기 | 재읽기 | 객체 수 A->B | 종류/수 불일치 | 레이어 | 좌표 | 문자 | 블록 | 색 | 기타속성 | 핸들 | 핸들 집합 같음 | 블록 집합 차이 | 테이블 차이 | 최대 좌표 차 |
|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|
| basic | AC1015 | OK | AC1015 | 69->69 | 0 | 0 | 0 | 0 | 0 | 0 | 0 | 0 | True | 0 | 0 | 0.0E+000 |
| basic | AC1018 | OK | AC1018 | 69->69 | 0 | 0 | 0 | 0 | 0 | 0 | 0 | 0 | True | 0 | 0 | 0.0E+000 |
| basic | AC1021 | OK | AC1021 | 69->69 | 0 | 0 | 0 | 0 | 0 | 0 | 0 | 0 | True | 0 | 0 | 0.0E+000 |
| basic | AC1024 | OK | AC1024 | 69->69 | 0 | 0 | 0 | 0 | 0 | 0 | 0 | 0 | True | 0 | 0 | 0.0E+000 |
| basic | AC1027 | OK | AC1027 | 69->69 | 0 | 0 | 0 | 0 | 0 | 0 | 0 | 0 | True | 0 | 0 | 0.0E+000 |
| basic | AC1032 | OK | AC1032 | 69->69 | 0 | 0 | 0 | 0 | 0 | 0 | 0 | 0 | True | 0 | 0 | 0.0E+000 |
| nested | AC1015 | OK | AC1015 | 11->11 | 0 | 0 | 0 | 0 | 0 | 0 | 0 | 0 | True | 0 | 0 | 0.0E+000 |
| nested | AC1018 | OK | AC1018 | 11->11 | 0 | 0 | 0 | 0 | 0 | 0 | 0 | 0 | True | 0 | 0 | 0.0E+000 |
| nested | AC1021 | OK | AC1021 | 11->11 | 0 | 0 | 0 | 0 | 0 | 0 | 0 | 0 | True | 0 | 0 | 0.0E+000 |
| nested | AC1024 | OK | AC1024 | 11->11 | 0 | 0 | 0 | 0 | 0 | 0 | 0 | 0 | True | 0 | 0 | 0.0E+000 |
| nested | AC1027 | OK | AC1027 | 11->11 | 0 | 0 | 0 | 0 | 0 | 0 | 0 | 0 | True | 0 | 0 | 0.0E+000 |
| nested | AC1032 | OK | AC1032 | 11->11 | 0 | 0 | 0 | 0 | 0 | 0 | 0 | 0 | True | 0 | 0 | 0.0E+000 |
| korean | AC1015 | OK | AC1015 | 7->7 | 0 | 0 | 0 | 0 | 0 | 0 | 0 | 0 | True | 0 | 0 | 0.0E+000 |
| korean | AC1018 | OK | AC1018 | 7->7 | 0 | 0 | 0 | 0 | 0 | 0 | 0 | 0 | True | 0 | 0 | 0.0E+000 |
| korean | AC1021 | OK | AC1021 | 7->7 | 0 | 0 | 0 | 0 | 0 | 0 | 0 | 0 | True | 0 | 0 | 0.0E+000 |
| korean | AC1024 | OK | AC1024 | 7->7 | 0 | 0 | 0 | 0 | 0 | 0 | 0 | 0 | True | 0 | 0 | 0.0E+000 |
| korean | AC1027 | OK | AC1027 | 7->7 | 0 | 0 | 0 | 0 | 0 | 0 | 0 | 0 | True | 0 | 0 | 0.0E+000 |
| korean | AC1032 | OK | AC1032 | 7->7 | 0 | 0 | 0 | 0 | 0 | 0 | 0 | 0 | True | 0 | 0 | 0.0E+000 |
| rich | AC1015 | OK | AC1015 | 72->72 | 0 | 0 | 0 | 0 | 0 | 0 | 0 | 0 | True | 0 | 0 | 0.0E+000 |
| rich | AC1018 | OK | AC1018 | 72->72 | 0 | 0 | 0 | 0 | 0 | 0 | 0 | 0 | True | 0 | 0 | 0.0E+000 |
| rich | AC1021 | OK | AC1021 | 72->72 | 0 | 0 | 0 | 0 | 0 | 0 | 0 | 0 | True | 0 | 0 | 0.0E+000 |
| rich | AC1024 | OK | AC1024 | 72->72 | 0 | 0 | 0 | 0 | 0 | 0 | 0 | 0 | True | 0 | 0 | 0.0E+000 |
| rich | AC1027 | OK | AC1027 | 72->72 | 0 | 0 | 0 | 0 | 0 | 0 | 0 | 0 | True | 0 | 0 | 0.0E+000 |
| rich | AC1032 | OK | AC1032 | 72->72 | 0 | 0 | 0 | 0 | 0 | 0 | 0 | 0 | True | 0 | 0 | 0.0E+000 |

### B. 각 판 원본 -> 같은 판으로 쓰기(같은 판 왕복) 상세

