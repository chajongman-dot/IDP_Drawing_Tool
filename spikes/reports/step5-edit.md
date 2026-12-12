# SP-1 5단계: 원본 문서 유지 + 바뀐 객체만 반영 (읽은 CadDocument를 그대로 고쳐 쓰기)
원본 = basic-AC1032.dwg(1단계) 읽은 문서. 편집 후 쓰고 다시 읽어, (1) 편집 결과, (2) 손대지 않은 객체의 속성·핸들 변화, (3) 읽기 알림을 확인한다.
| 편집 | 판 | 파일 | 쓰기 | 재읽기 | 편집 결과 확인 | 손대지 않은 객체 수 | 속성 변화 객체 | 핸들 사라짐 | 읽기 알림 |
|---|---|---|---|---|---|---|---|---|---|
| move-basic | AC1032 | edit-move-basic-AC1032.dwg | OK | AC1032 | LINE#0 시작점=10,20,0, CIRCLE#0 중심=35,45,0, INSERT#0 삽입점=10,350,0, TEXT#0 삽입점=10,290,0 | 29 | 0 | 0 | 0 |
| move-hatch-dimension | AC1032 | edit-move-hatch-dimension-AC1032.dwg | OK | AC1032 | HATCH#0 경계첫점=10,420,0, DIM#0 정의점=60,490,0, DIM 블록=*D126 블록 객체 수=10 | 37 | 0 | 0 | 0 |
| delete | AC1032 | edit-delete-AC1032.dwg | OK | AC1032 | LINE 수=2, CIRCLE 수=2 | 37 | 0 | 0 | 0 |
| copy | AC1032 | edit-copy-AC1032.dwg | OK | AC1032 | CIRCLE 수=4, ARC 수=4, TEXT 수=4, INSERT 수=4 | 39 | 0 | 0 | 0 |
| copy-hatch-dimension-NAIVE | AC1032 | edit-copy-hatch-dimension-NAIVE-AC1032.dwg | OK | AC1032 | HATCH 수=4, DIMENSION 수=4, 마지막 DIM 블록=*D170 블록 객체 수=10, DIM 블록 이름들=*D126,*D170,*D155,*D170 | 39 | 1 | 0 | 0 |
| copy-hatch-dimension-fixed | AC1032 | edit-copy-hatch-dimension-fixed-AC1032.dwg | OK | AC1032 | HATCH 수=4, DIMENSION 수=4, DIM 블록 이름들=*D126,*D141,*D155,*D170 | 39 | 0 | 0 | 0 |
| add-line | AC1032 | edit-add-line-AC1032.dwg | OK | AC1032 | 마지막 LINE=-100,-100,0->-50,-80,0, 레이어=LY_CENTER | 39 | 0 | 0 | 0 |
| edit-text | AC1032 | edit-edit-text-AC1032.dwg | OK | AC1032 | TEXT#1='수정된 문자 Edited 123', MTEXT#1='수정된 여러 줄\P둘째 줄 Edited' | 37 | 0 | 0 | 0 |
| change-layer | AC1032 | edit-change-layer-AC1032.dwg | OK | AC1032 | LINE#1 레이어=LY_CENTER, CIRCLE#1 레이어=LY_LOCKED | 37 | 0 | 0 | 0 |
| all | AC1032 | edit-all-AC1032.dwg | OK | AC1032 | [move-basic] LINE#0 시작점=10,20,0, CIRCLE#0 중심=35,45,0, INSERT#0 삽입점=10,350,0, TEXT#0 삽입점=10,290,0; [delete] LINE 수=3, CIRCLE 수=3; [copy] CIRCLE 수=3, ARC 수=4, TEXT 수=4, INSERT 수=4; [add-line] 마지막 LINE=-100,-100,0->-50,-80,0, 레이어=LY_CENTER; [edit-text] TEXT#1='수정된 문자 Edited 123', MTEXT#1='수정된 여러 줄\P둘째 줄 Edited'; [change-layer] LINE#1 레이어=LY_CENTER, CIRCLE#1 레이어=LY_LOCKED | 24 | 0 | 0 | 0 |
| all | AC1018 | edit-all-AC1018.dwg | OK | AC1018 | [move-basic] LINE#0 시작점=10,20,0, CIRCLE#0 중심=35,45,0, INSERT#0 삽입점=10,350,0, TEXT#0 삽입점=10,290,0; [delete] LINE 수=3, CIRCLE 수=3; [copy] CIRCLE 수=3, ARC 수=4, TEXT 수=4, INSERT 수=4; [add-line] 마지막 LINE=-100,-100,0->-50,-80,0, 레이어=LY_CENTER; [edit-text] TEXT#1='수정된 문자 Edited 123', MTEXT#1='수정된 여러 줄\P둘째 줄 Edited'; [change-layer] LINE#1 레이어=LY_CENTER, CIRCLE#1 레이어=LY_LOCKED | 24 | 2 | 0 | 0 |
| all | AC1015 | edit-all-AC1015.dwg | OK | AC1015 | [move-basic] LINE#0 시작점=10,20,0, CIRCLE#0 중심=35,45,0, INSERT#0 삽입점=10,350,0, TEXT#0 삽입점=10,290,0; [delete] LINE 수=3, CIRCLE 수=3; [copy] CIRCLE 수=3, ARC 수=4, TEXT 수=4, INSERT 수=4; [add-line] 마지막 LINE=-100,-100,0->-50,-80,0, 레이어=LY_CENTER; [edit-text] TEXT#1='수정된 문자 Edited 123', MTEXT#1='수정된 여러 줄\P둘째 줄 Edited'; [change-layer] LINE#1 레이어=LY_CENTER, CIRCLE#1 레이어=LY_LOCKED | 24 | 5 | 0 | 0 |

- [copy-hatch-dimension-NAIVE AC1032] 손대지 않은 DIMENSION@8D 속성 변화 Block: *D141 -> *D170
- [all AC1018] 손대지 않은 SPLINE@63 속성 변화 KnotParametrization: Chord -> Custom
- [all AC1018] 손대지 않은 SPLINE@70 속성 변화 KnotParametrization: Chord -> Custom
- [all AC1015] 손대지 않은 SPLINE@63 속성 변화 KnotParametrization: Chord -> Custom
- [all AC1015] 손대지 않은 SPLINE@70 속성 변화 KnotParametrization: Chord -> Custom
- [all AC1015] 손대지 않은 HATCH@7B 속성 변화 GradientColor.Name:  -> null
- [all AC1015] 손대지 않은 HATCH@7C 속성 변화 GradientColor.Name:  -> null
- [all AC1015] 손대지 않은 HATCH@7D 속성 변화 GradientColor.Name:  -> null
