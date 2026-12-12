# AGENTS.md — IDP_Drawing_Tool

모델·도구에 관계없이 이 저장소를 읽고 수정하는 에이전트(Claude Code, 사내 하네스)와 사람을 위한 규칙.
**프로젝트 개요, 기술 스택, 문서 위치, 실행·테스트 명령은 `PROJECT.md`에 있다. 먼저 읽는다.**

## 코딩 규칙
- 승인된 설계를 따른다. 벗어나야 하면 먼저 문서를 고치고 변경 이유를 남긴다.
- 함수는 한 가지 일만, 이름은 의도를 드러낸다. 주석은 "왜"를 쓴다.
- SQL은 파라미터 바인딩. 비밀값은 환경변수. 모든 보호 엔드포인트에 권한 검사.
- 오류는 삼키지 않는다. 사용자에게 내부 정보를 노출하지 않는다.
- 의존성 추가 시 이유를 PR에 쓴다.
- 새 동작에는 테스트를 함께 둔다.
- 커밋: `type: 요약` (feat, fix, docs, test, refactor, chore). 브랜치: `feat/…`, `fix/…`.

## 스택 규칙 파일
스택별 상세 규칙은 아래 파일에 있다. 어떤 도구를 쓰든 해당 파일을 읽고 따른다.
- 백엔드: `.claude/skills/stack-python-fastapi/SKILL.md`, `.claude/skills/stack-aspnet-core/SKILL.md`
- 클라이언트: `.claude/skills/stack-react/SKILL.md`, `stack-react-native`, `stack-wpf`, `stack-avalonia`(데스크톱 독립 앱)
- 도메인: `.claude/skills/cad-acadsharp/SKILL.md`(CAD 도면)
- DB: `.claude/skills/db-oracle/SKILL.md`, `db-sqlserver`, `db-postgresql`
- 디자인 토큰: `.claude/skills/ui-design-tokens/SKILL.md`
- 코드 리뷰: `.claude/skills/reviewer-skill/SKILL.md`

## 팀 표준
- **추적 ID**: 기능 `F-n`, 스토리 `US-n`, 인수 조건 `AC-n`, 화면 `S-n`. ID는 바꾸지 않고, 없앨 때는 상태를 "폐기"로 둔다. 테스트 이름에 `AC-n` 또는 `S-n`을 넣는다.
- **문서 상태**: 설계 문서 맨 위 `상태: 초안 | 검토 대기 | 승인됨 | 자동 진행(auto dev)`. 구현은 `승인됨` 또는 `자동 진행(auto dev)`일 때만 시작한다. auto dev로 넘긴 근거는 `docs/auto-dev-log.md`.
- **API 계약**: `docs/api/openapi.yaml`이 정답이다. 백엔드는 명세대로 구현하고, 클라이언트는 명세에서 타입·클라이언트를 생성한다. 생성 코드(`generated/`, `Generated/`)는 직접 고치지 않는다. 명세 변경은 설계 담당이 한다.
- **API 호환성**: 배포된 API에서 응답 필드 삭제·이름·타입 변경, 필수 요청 필드 추가를 하지 않는다. 깨지는 변경은 `/v2` 경로로.
- **오류·로그**: 오류 응답은 openapi의 공통 형식, 요청 ID 포함. 로그는 JSON 구조화 로그, 개인정보·토큰은 남기지 않는다. 감사 로그는 분리한다.
- **DB**: 스키마 변경은 `db/migrations/`의 순수 SQL(`V001__*.sql` 적용, `U001__*.sql` 되돌림 짝). 이미 적용된 파일은 고치지 않고 새 파일로. 업무 테이블에 감사 컬럼(생성·수정 일시와 사용자, UTC), 기본은 소프트 삭제. 시드는 `db/seed/`, 가상 데이터만.
- **UI**: 색·간격·글꼴은 디자인 토큰만 쓴다. 문구는 `docs/ui-guide.md`의 문구 사전을 따른다. 화면 숨김은 보안이 아니다(서버 권한 검사 필수).
- **운영**: 백엔드는 `/health`, `/ready`를 제공한다. 빌드·테스트는 `scripts/`의 `.sh`/`.ps1` 쌍으로 실행한다(`PROJECT.md` 5절). 패키지 미러 주소는 환경변수로만 받는다.
- **버전**: 시맨틱 버전, 원본은 `VERSION` 파일 하나. 릴리스마다 `CHANGELOG.md` 항목.

## 문서 갱신 책임
- PROJECT.md 1·3·5절: 각각 pm(설명), architect(스택), devops(명령)가 갱신한다.
- 설계가 바뀌면 코드보다 먼저 docs/를 고치고 변경 이력을 남긴다.

## 금지
- 사내 업무정보(실제 스키마, 시스템명, 계정, URL)를 저장소에 넣지 않는다.
- main에 직접 push하지 않는다. 머지는 사람이 한다.
