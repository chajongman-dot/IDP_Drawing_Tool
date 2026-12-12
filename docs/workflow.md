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
