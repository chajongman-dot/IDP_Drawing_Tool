# PR 본문 초안: feature/point-solid (0.6.2, F-46 POINT·SOLID 지원)

> **기준 브랜치: PR 시점에 `main`.** 이 브랜치는 미머지 `feature/in-app-file-dialog`(0.6.1, F-45) 위에 쌓였다. 그 PR이 먼저 `main`에 머지되어야 하고, 머지 전에는 `feature/in-app-file-dialog`를 기준으로 PR을 열거나 머지 후 이 브랜치를 `main`으로 올린다(rebase 또는 merge). 머지·승인은 사람이 한다.
> 원격이 Bitbucket이면 브랜치 push 후 웹 화면에서 이 본문을 붙여 넣는다(`docs/handoff.md` 1절).

## 요약
- 실제 DWG에서 **점(POINT)과 솔리드(SOLID)가 보이지 않던 문제**를 해결하고, 지원 객체를 12종에서 **14종**으로 늘린다(F-46, US-45, AC-342~AC-366, 가정 Q-37).
  - 점: 도면 헤더의 PDMODE·PDSIZE를 따르는 표식. 알 수 없는 값이면 십자 표식(`[가정]`).
  - 솔리드: DXF 순서(1→2→4→3)의 채움 도형. 3·4번째 점이 같으면 삼각형.
  - 선택·속성 창·스냅·삭제·이동·복사·회전·레이어·색 변경·실행 취소·비교(핸들 기준)·저장(편집하지 않은 값 보존)·측정 스냅을 다른 객체와 같은 규칙으로 지원.
- TRACE: ACadSharp이 DXF TRACE를 SOLID로 읽으면 같이 지원(AC-345). DWG TRACE는 실제 확인하지 않음.
- 진행 모드: **auto dev로 진행됨** (사람 지시. 설계 판단은 `docs/auto-dev-log.md` 2026-12-23(POINT·SOLID) 행 참조).
- 커밋: 구현 3753c60(Core·Dwg), 7e3376a(Desktop), 리뷰 반영 b1a3883, 마무리 문서·버전 0.6.2.

## 인수 조건 대응
| 조건 ID | 구현 | 테스트 |
|---|---|---|
| AC-342 | 지원 객체 14종, 미지원 집계 제외 | Dwg `AC342_point_and_solid_are_read_as_supported_not_counted_as_skipped` |
| AC-343 | 점 표식 PDMODE·PDSIZE, 알 수 없는 값 십자 | Core·Dwg·Desktop `AC343_*`, `S4_AC343_*` |
| AC-344 | 솔리드 채움, DXF 순서·삼각형 | Core·Desktop `AC344_*`, `S4_AC344_*` |
| AC-345 | TRACE를 Solid로 읽음 (DXF만 확인) | Dwg `AC345_dxf_trace_*` (DWG TRACE는 수동 미확인) |
| AC-346 | 숨김·잠금 레이어 처리 | Core `AC346_*` |
| AC-347·347a | 점 위치 5px, 솔리드 면 안, 창·교차 | Core `AC347_*` |
| AC-348 | 속성 창 (ko/en) | Desktop `S4_AC348_*` |
| AC-349 | 노드·꼭짓점 스냅 | Core `AC349_*` |
| AC-350 | 삭제·실행 취소 | Core `AC350_*` |
| AC-351 | 이동·복사 저장·재열기 | Dwg `AC351_*` |
| AC-352 | 회전·이동, 꼭짓점 순서 유지 | Core `AC352_*` |
| AC-353 | 편집 없이 저장, 두께·헤더 보존 | Dwg `AC353_*` |
| AC-354·354a | 정보 보존, 경고 없이 저장, 비정상 좌표는 미지원 집계 | Dwg `AC354_*`, `AC359_*` |
| AC-355 | ZWCAD 2024 열림 | **수동** (handoff 8.10 #97) |
| AC-356 | 비교: 변경·추가·삭제, 이름 "점"·"솔리드" | Core `AC356_*` |
| AC-357 | 성능 (점 5만·솔리드 2만) | Desktop `S4_AC357_*` (기준 PC 수치는 미측정, 8.10 #99) |
| AC-358 | 읽기 전용에서 편집 거부 | Core `AC358_*` |
| AC-359 | 비정상 입력·겹친 점 다수 | Dwg `AC359_*`, Desktop `S4_AC359_*` |
| AC-360 | PDMODE 1에서도 선택·스냅·삭제 | Core `AC360_*` |
| AC-361 | 문구 키 집합 ko/en | Desktop `S0_AC361_*` |
| AC-362 | 블록 안 점·솔리드 INSERT 변환 | Core `AC362_*` |
| AC-363 | 측정 꼭짓점 스냅, 면적은 점 입력 | Core `AC363_*` |
| AC-364 | 레이어·색 변경 저장·재열기 | Dwg `AC364_*` |
| AC-365 | 점·솔리드 없는 도면 회귀 | Dwg `AC365_*` |
| AC-366 | 표식 윤곽 1px, 반크기 최대 100px `[가정]` | Desktop `S4_AC366_*` |

전체 시험 추적: `docs/test-plan.md` 1.13절.

## 테스트 결과
- 실행 환경: Mac (.NET 10, Avalonia Headless). `./scripts/lint.sh`, `./scripts/build.sh`, `./scripts/test.sh`.
- 자동 시험 **1391개 통과**: Core 599, Dwg 170, Desktop 622. 실패 0. 린트 OK, 빌드 경고 0 (팀장 직접 확인).
- `.ps1` 스크립트와 Windows 실제 창에서는 실행하지 않았다.

## 화면 스크린샷
- 점 표식·솔리드·속성 창의 화면 스크린샷은 없다(`docs/screenshots/` 추가 필요). 확인 위치: Windows 실제 창, 가상 도면.

## 리뷰 의견
- 차단: 없음 (리뷰 r1, `docs/reviews/feature-point-solid-r1.md`)
- 권장 (모두 반영, b1a3883):
  - R1 PDMODE 100(4+96)을 알려진 값으로 인식하도록 수정
  - R2 AC 시험 공백 보강(AC-346·350·354·358·360~364)
  - R3 점 선택은 위치 5px로 문서 정정(AC-347a)
  - R4 Q-37 모순 문장을 AC-343에 맞춤
- 참고 (8.10절 104번으로 넘김): N1 점마다 표식 크기 계산 반복, N2 점마다 표시 항목 할당(규모가 커지면 점 전용 배열 검토). N3 읽기·쓰기 경로 정상 확인. 재리뷰는 생략(변경 작고 차단 없음, 사람 지시).

## 의존성 변경
- 없음. ACadSharp 3.8.67 그대로.

## 알려진 한계 (이 PR)
- 3DFACE·XLINE 등 그 밖의 객체 종류는 여전히 미지원(개수 알림). 외부 참조 표시 안 함. 솔리드 면적 측정 없음.
- 점 선택은 위치 5px 기준이라 큰 표식에서는 불편할 수 있음(AC-347a, 사람 판단).

## 사람 확인 항목
원본은 `docs/handoff.md` 8.10절 (97~104번): ZWCAD 2024 열림(AC-355), DWG TRACE(AC-345), 기준 PC 성능·메모리 1.5GB(AC-357), PDMODE 표식 육안, 점 선택 5px(AC-347a), 비정상 좌표 경고 건수(AC-354a), 스크린샷, 점 전용 배열 검토.

## 사내 정보 미포함 확인
- [x] 비밀값, 사내 스키마·시스템명·URL 없음 (가상 도면과 가상 파일 이름만 사용)

🤖 Generated with [Claude Code](https://claude.com/claude-code)
