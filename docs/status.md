# 진행 상태

모드: auto dev (2026-12-12 22:00 사람 지시, 근거 docs/auto-dev-log.md). 머지·main push는 사람

| 항목 | 상태 |
|---|---|
| 요구사항 | 검토 대기 (차단 질문 해결, 승인 ①에서 함께 승인) |
| 설계 (architecture, ui-guide. 데스크톱 독립 앱이라 openapi·db-design 없음) | requirements·architecture·spike-plan·ui-guide 승인됨 (architecture 후속 보완 진행) |
| 승인 ① | 승인됨 (2026-12-12). 요구 변경 후 requirements·architecture·ui-guide·test-plan 재승인은 auto dev로 대체(자동 진행) |
| 준비 (devops 1차, 테스트 계획) | 완료 (Mac 빌드·린트·테스트 직접 재실행 통과. .ps1·GitHub Actions는 미실행) |
| 구현 | 미착수 |
| 검증 (테스트, 쿼리 성능 검토) | 미착수 |
| 리뷰 | 미착수 |
| 마무리 (devops 2차) | 미착수 |
| PR / 승인 ② | 대기 |

## 결정 기록
(결정 / 후보 / 근거 / 날짜)
- 서비스 형태: 데스크톱 독립 앱 (ZWCAD 플러그인 아님) / 후보: ZWCAD .NET 플러그인 / ZWCAD 없이 DWG를 직접 다루는 도구를 원함 / 2026-12-12
- DWG·DXF 처리 라이브러리 후보: ACadSharp (MIT) / 대안: ODA(유료) / 사람이 추천받아 제안, 최종 확정은 architect / 2026-12-12
- 차단 질문 답변: 편집 1차=삭제·이동·복사·선·문자 수정·레이어 변경·실행 취소·저장 / 비교=같은 파일의 개정본, 핸들 기반 / 표시=나란히 보기만 / ZWCAD 2024 / 2026-12-12
- dwg/ 샘플: sample.dxf는 사람이 ezdxf로 직접 만든 가상 도면(R2018 DXF, 모형 공간 LINE 2·LWPOLYLINE 1·CIRCLE 1·ARC 1·ELLIPSE 1·TEXT 1), make-sample/Program.cs는 ACadSharp DWG 생성기 초안(미실행, DXF와 내용이 다름 — SP-1에서 보완). 2026-12-12 qa-tester가 tests/fixtures/로 이동(SHA-256 동일 확인) / 2026-12-12
- 스택(제안, 승인 ① 대상): .NET 10 LTS, Avalonia 11.3.23, ACadSharp 3.8.67 고정, Serilog, xUnit + Avalonia.Headless / 대안: WPF(Mac 불가), ODA(SP-1 실패 시) / 2026-12-12
- 승인 ①: 사람이 설계 문서 4종 승인, 열린 질문은 모두 제안값 채택 / 2026-12-12
  - 앱 표시 이름: "도면 도구"(제안값) / 기본 저장 형식 AC1032(DWG 2018, 회사 PC 확인 필요) / 번들 한글 글꼴 포함 / Avalonia 11.3 / 스냅 끝점·중점 / 캔버스 기본 배경 검정
  - 승인 시 합의한 후속: ui-designer 지적 3건(AppSettings 필드, 비교 설정 즉시 Probe, 비교 중 메모리 상한)을 architect가 architecture에 반영 (변경 이력 기록)
- 개발 환경: Homebrew dotnet@10 (SDK 10.0.405)을 Mac에 설치, NuGet 미러는 nuget.config 대신 스크립트의 NUGET_SOURCE_URL 환경변수로 처리 / 2026-12-12
- 스파이크 SP-1·SP-2 (Mac, ACadSharp가 만든 가상 도면, 자기 참조 시험): AC1015~AC1032 읽기·쓰기 예외 0, AC1021 이상 왕복 불일치 0, AC1015·AC1018은 한글 저장 불가(9건 불일치), 핸들 왕복 불일치 0이나 라이브러리가 Add 시 핸들을 부여(Core 지정 불가) → 임시 ID + 대응표 방식으로 설계 변경 필요, CadDocument.RestoreHandles() 호출 금지. ZWCAD 2024 열림·핸들 유지는 사람 확인 대기 / 2026-12-12
- 요구 변경(스파이크 결과 후 사람 결정): ① AC1015·AC1018(DWG 2000·2004)은 열기만, 저장 버전 목록은 AC1021 이상만(비ANSI 유무와 무관, Q-29 [가정]) ② HANDSEED 비정상 파일은 읽기 전용으로 열기·보기·비교만 허용, 편집·저장 차단. 신규 AC-107~AC-114, AC-78 수정. requirements·architecture·ui-guide·test-plan 재승인 대상 / 2026-12-12
- 핵심 기능 범위: 도면 보기, 두 도면 비교, 간단한 2D 편집 (편집 상세는 사람이 나중에 정의) / 2026-12-12

## 열린 질문
- 코드 서명: 제안값 없음. 1차는 서명 없이 빌드하고, 배포 전 사람이 결정 (사내 인증서 서명 / 사내 배포 경로)
- 회사 PC 확인(사람, 절차서 docs/spikes/human-check-sp1-sp2.md): ZWCAD 2024에서 저장 DWG 열림, ZWCAD 개정본 핸들 유지 (SP-1·SP-2) — 일정 필요
- 진행 모드(기본 / auto dev): 사람이 나중에 결정
- (가정 가능) Q-27 스냅 범위(제안: 끝점·중점, 중), Q-28 비객체 변경 보고 방식: 승인 ① 때 확인
