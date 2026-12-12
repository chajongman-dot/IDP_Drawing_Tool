# 진행 상태

모드: 기본 (진행 모드는 사람이 나중에 확정 예정. auto dev면 docs/auto-dev-log.md 참고)

| 항목 | 상태 |
|---|---|
| 요구사항 | 검토 대기 (차단 질문 해결, 승인 ①에서 함께 승인) |
| 설계 (architecture, ui-guide. 데스크톱 독립 앱이라 openapi·db-design 없음) | architecture·spike-plan 검토 대기, ui-guide 진행 중 (ui-designer) |
| 승인 ① | 대기 / 승인됨 / 자동 진행(auto dev) |
| 준비 (devops 1차, 테스트 계획) | 미착수 |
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
- dwg/ 샘플: sample.dxf는 사람이 ezdxf로 직접 만든 가상 도면(R2018 DXF), make-sample/Program.cs는 ACadSharp DWG 생성기 초안(미실행). 테스트 사용 가능, 테스트 준비 단계에서 qa-tester가 tests/fixtures/로 이동 / 2026-12-12
- 스택(제안, 승인 ① 대상): .NET 10 LTS, Avalonia 11.3.23, ACadSharp 3.8.67 고정, Serilog, xUnit + Avalonia.Headless / 대안: WPF(Mac 불가), ODA(SP-1 실패 시) / 2026-12-12
- 핵심 기능 범위: 도면 보기, 두 도면 비교, 간단한 2D 편집 (편집 상세는 사람이 나중에 정의) / 2026-12-12

## 열린 질문
- 진행 모드(기본 / auto dev): 사람이 나중에 결정
- (가정 가능) Q-27 스냅 범위(제안: 끝점·중점, 중), Q-28 비객체 변경 보고 방식: 승인 ① 때 확인
