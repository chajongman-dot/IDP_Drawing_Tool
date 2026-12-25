# 워크플로우

```
0. 기획 전달 (사람)
1. 요구사항      pm                          → docs/requirements.md
2. 설계          architect                   → docs/architecture.md, docs/api/openapi.yaml
                 db-engineer, ui-designer(병렬) → docs/db-design.md, docs/ui-guide.md, docs/ui-mockups/
   ★ 승인 ①     사람: 설계 문서 확인 (auto dev면 건너뛰고 docs/auto-dev-log.md에 근거 기록)
3. 준비          devops 1차                  → scripts/, 개발 환경, CI 골격, PROJECT.md 5절
                 qa-tester 계획              → docs/test-plan.md
4. 구현          backend-dev, frontend-dev (기능·화면 단위, 병렬 가능)
5. 검증          qa-tester 실행 (실패 시 4)
                 db-engineer 쿼리 성능 검토 (DB 접근 코드가 바뀐 경우)
6. 점검          code-reviewer (차단 시 4) → docs/reviews/
7. 마무리        devops 2차                  → README, docs/handoff.md, 버전·CHANGELOG
8. PR            push + PR + 리뷰 코멘트 (Bitbucket이면 PR 본문 파일을 사람에게)
   ★ 승인 ②     사람: 머지 (auto dev여도 사람)
```

## 규칙
- 기본 모드: 승인 ① 전에는 구현 코드를 쓰지 않는다. 승인되면 팀장이 설계 문서 `상태`를 `승인됨`으로 바꾼다.
- auto dev: 승인 ①에서 멈추지 않고 문서 `상태`를 `자동 진행(auto dev)`으로 바꾼 뒤 진행한다. 넘긴 근거는 `docs/auto-dev-log.md`에 남긴다.
- 승인 후 설계가 바뀌면 문서를 먼저 고치고 변경 이력을 남긴다.
- 각 에이전트는 반환 시 문서 경로, 핵심 요약, 열린 질문(auto dev면 가정 목록)을 준다.
- 같은 파일을 두 에이전트가 동시에 수정하지 않는다.
- 백엔드와 모든 클라이언트는 `docs/api/openapi.yaml`을 계약으로 삼는다.
- 각 에이전트의 반환은 40줄 이내로 한다(경로·결과·열린 질문/가정). 상세는 파일에 쓴다. 위임은 읽을 절 번호를 지정한다(`docs/doc-map.md`).
- "사람이 확인할 항목"의 원본은 `docs/handoff.md` 8절. 다른 문서는 링크만 둔다.

## 경량 경로 (작은 변경)
다음을 **모두** 만족하면 전체 단계 대신 경량 경로로 진행한다.
- 새 화면·새 대화상자·새 Core 계약(공개 API)·파일 형식·저장 정책 변경이 없다.
- 변경 파일이 대략 10개 이하이고, 기존 명령·키·문구의 연결·정정·소규모 동작 추가다.
- 요구사항의 기존 인수 조건 안에서 해결된다(아니면 인수 조건 한두 줄만 `docs/requirements.md`에 추가).

```
1. 팀장(또는 pm)이 변경 내용과 인수 조건 한두 줄을 정리 (필요 시 requirements에 추가, 변경 이력)
2. 담당 개발 에이전트가 구현 + 관련 시험 추가 (설계·UI 문서 변경이 필요하면 해당 절만 직접 고침)
3. 팀장이 lint·build·test를 실행해 확인
4. code-reviewer는 변경분(diff)만 리뷰, 차단이 있으면 2로
5. README·CHANGELOG·사용자 매뉴얼 해당 부분만 갱신 → PR
   (경량 경로가 아니어도) 새 기능은 앱 내 HTML 설명서(src/IdpDrawingTool.Desktop/Manual/)도 갱신한다. 화면이 바뀌면 scripts/manual.sh 로 그림을 다시 만든다.
```
- architect·ui-designer·qa-tester(계획)·devops는 위 조건에서 벗어나는 변경이 있을 때만 호출한다.
- 경량 경로로 진행했다는 사실과 이유를 `docs/auto-dev-log.md`(auto dev) 또는 PR 본문에 한 줄 남긴다.
- 대규모(새 편집 명령 종류, 새 화면, 새 파일 형식, 저장 형식 변경, 성능·메모리 구조 변경)는 위 전체 흐름을 따르고, 필요하면 스파이크를 먼저 한다.

