# IDP_Drawing_Tool — 프로젝트 개요

모델·도구에 관계없이 이 파일 하나만 읽어도 프로젝트를 파악할 수 있게 유지한다. (Claude Code, 사내 하네스, 사람 모두 대상)
상세 규칙은 `AGENTS.md`, 진행 상태는 `docs/status.md`.

## 1. 서비스 한 줄 설명
ZWCAD 없이 Windows PC에서 DWG 도면을 열어 보고, 두 도면의 차이를 비교하고, 간단한 2D 편집 후 ZWCAD에서 열 수 있는 DWG로 저장하는 데스크톱 독립 앱.

## 2. 현재 단계
준비 (승인 ① 완료 2026-12-12 → devops 1차·테스트 계획 진행). 상세는 docs/status.md

## 3. 기술 스택
(architect가 승인 ① 후 기입)
| 영역 | 선택 | 버전 |
|---|---|---|
| 서비스 유형 | (서버+클라이언트 / 데스크톱 독립 앱) | |
| 클라이언트 | (웹 React / 모바일 React Native Android / Windows WPF / 데스크톱 Avalonia 중 해당) | |
| 백엔드 | | |
| DB | | |
| 테스트 | | |
| 린트·포맷 | | |

## 4. 문서 지도
| 무엇이 궁금한가 | 문서 |
|---|---|
| 무엇을 만드는가, 인수 조건 | docs/requirements.md |
| 구조, 스택 결정 근거, 요구사항 추적표 | docs/architecture.md |
| API 계약 (서버가 있을 때) | docs/api/openapi.yaml |
| 기술 검증(스파이크) 결과 | docs/spikes/ |
| 테이블, 마이그레이션 | docs/db-design.md, db/migrations/ |
| 화면, UI 규칙 | docs/ui-guide.md, docs/ui-mockups/ |
| 사람이 준 화면 시안 (PPT·이미지) | docs/ui-input/ |
| 구현 화면 스크린샷 | docs/screenshots/ |
| 코드 리뷰 기록 | docs/reviews/ |
| auto dev 진행 근거 | docs/auto-dev-log.md |
| 테스트 계획과 결과 | docs/test-plan.md |
| 회사 PC에서 이어받기 | docs/handoff.md |
| 보안·데이터 규칙 | docs/security-rules.md |
| 코딩 규칙, 금지 사항 | AGENTS.md |

## 5. 실행·테스트 명령
(devops가 기입. 스크립트는 scripts/ 에 .sh/.ps1 쌍)
| 단계 | Mac (bash) | Windows (PowerShell) |
|---|---|---|
| 설치 | `./scripts/setup.sh` | `.\scripts\setup.ps1` |
| 개발 환경 | | |
| 마이그레이션 | | |
| 실행 | | |
| 린트 | | |
| 테스트 | | |
| 계약 테스트 | | |
| E2E | | |
| 빌드 | | |
| 버전 올리기 | | |

## 6. 핵심 규칙 (요약. 전체는 AGENTS.md)
- 사내 업무정보(실제 스키마, 시스템명, 계정, URL)를 저장소에 넣지 않는다.
- 승인된 설계(architecture, db-design)를 따른다. 벗어나야 하면 문서를 먼저 고친다.
- SQL은 파라미터 바인딩, 비밀값은 환경변수, 보호 엔드포인트는 권한 검사.
- main에 직접 push하지 않는다. 머지는 사람이 한다.

## 7. 용어
| 용어 | 뜻 |
|---|---|
