# 회사 PC 이어받기

회사에서는 이 저장소를 Bitbucket으로 옮겨 계속 개발한다. 회사 CI는 Jenkins/Bamboo, 패키지는 사내 미러를 쓴다. (devops가 최신으로 유지)

## 1. GitHub → Bitbucket 이전
```
git clone --mirror <GitHub 저장소 URL>
cd <저장소>.git
git push --mirror <Bitbucket 저장소 URL>
```
- 이전 후: main 브랜치 보호, PR 기본 설명에 `docs/templates/pr-template.md` 내용 등록
- 이후 PR은 Bitbucket 웹 화면에서 만든다. 리뷰 기록은 `docs/reviews/`를 쓴다.
- `.claude/`(에이전트·스킬)는 git에서 제외되어 있어 이전되지 않는다. `AGENTS.md`가 안내하는 스택 규칙 파일(`.claude/skills/*/SKILL.md`)이 필요하면 팀 저장소(sw_agent_team)의 `.claude/skills/`를 회사 PC의 프로젝트 폴더에 직접 복사한다(커밋하지 않는다).

## 2. 패키지 미러 (사내 주소는 저장소에 쓰지 않는다)
| 도구 | 환경변수 | 확인 방법 |
|---|---|---|
| npm | NPM_CONFIG_REGISTRY | `npm config get registry` |
| pip | PIP_INDEX_URL | `pip config list` |
| NuGet | NUGET_SOURCE_URL | `dotnet nuget list source` |
- 미러에 없을 수 있는 의존성:

## 3. 설치·실행 (PowerShell)
(devops가 기입. PROJECT.md 5절과 같게)

## 4. 회사 CI 연결
- Jenkins: `ci/Jenkinsfile` 사용. Windows 에이전트는 `scripts/*.ps1`을 부른다.
- Bamboo: 같은 스크립트를 단계(Task)로 등록한다.
- 필요한 자격 증명(이름만):

## 5. 사내 환경에서 채울 값 (실제 값은 쓰지 않는다)
| 환경변수 | 용도 | 비고 |
|---|---|---|
| | | |

## 6. 사내 환경에서 바꿀 것
- 사내 연동 어댑터 구현 위치:
- DB 스키마 매핑:

## 7. Mac에서 실행하지 못한 테스트
| 테스트 | 회사에서 실행 방법 |
|---|---|

## 8. 수정할 때 알아둘 것
- 설계 의도는 `docs/architecture.md`, `docs/db-design.md` 참고
- 코딩 규칙은 `AGENTS.md`, 명령은 `PROJECT.md` 5절
