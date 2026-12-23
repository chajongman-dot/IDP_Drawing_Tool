## 요약
- 진행 모드: auto dev로 진행됨 (사람 승인 대기 중. 기록은 `docs/auto-dev-log.md`)
- 기준 브랜치: `main`
- 브랜치 `feature/layer-filter`, 버전 0.7.0 (`VERSION`, CHANGELOG `[0.7.0]`)
- 레이어 패널 필터 (F-47, US-46, AC-367~AC-389, 요구 가정 Q-38):
  - 이름 검색(부분 일치, 대소문자 무시, 즉시 거름), 검색 건수 안내와 0건 안내
  - **모두 켜기·모두 끄기**: 목록에 보이는 레이어에만 적용. 원래 꺼짐·동결 레이어는 켜지지 않음
  - **고른 레이어만 남기기**: 고른 레이어만 보이고 나머지는 화면에서 숨김. 검색으로 가려진 선택 레이어도 포함(안내 표시)
  - 화면 표시만 바꾼다. 저장 파일·저장 필요 표시·실행 취소는 바뀌지 않음(AC-381). 새로 열면 초기화(AC-382)
  - 비교 화면(S-6)에는 나타나지 않음(AC-383). 도면 객체 기준 필터는 범위 제외(AC-389)
- 우클릭 "이 레이어만 표시"는 같은 결과를 내면서 다시 그리기가 1회로 줄었다(AC-380)

## 인수 조건 대응
| 조건 ID | 구현 | 테스트 |
|---|---|---|
| AC-367~372 (검색·즉시 거름·기호 글자 그대로·0건 안내·지우기·건수 안내) | `LayerFilterViewModel`(검색어 해석, 목록 거름), S-4 입력칸·안내 줄 | Desktop `LayerFilterTests.cs` |
| AC-373~376 (모두 켜기·끄기, 원래 꺼짐·동결 제외, 검색과 조합, 잠긴 레이어) | Core `ViewVisibility` 일괄 변경(한 번 알림), 패널 단추 | Core `LayerVisibilityBatchTests.cs`, Desktop `LayerFilterTests.cs` |
| AC-377~379 (고른 레이어만 남기기, 목록 밖 선택 포함, 남길 수 없는 레이어 안내) | 선택 집합 증분 갱신(해시 기반), `SetLayersHidden` | Desktop `LayerFilterTests.cs` |
| AC-380 (모두 표시·이 레이어만 표시 기존 동작) | 우클릭 메뉴 경로 재사용, 알림 1회 | Desktop `LayerFilterTests.cs` |
| AC-381~383 (저장 파일 불변, 새로 열면 초기화, 비교·읽기 전용) | 화면 전용 상태(`ViewVisibility`만 변경) | Desktop `LayerFilterTests.cs` (AC-381은 재열기 시험 없음, 모델 불변으로 대체) |
| AC-384~389 (개별 조작 공존, 키보드, 일괄 결과 안내, 화면 언어, 패널 숨김·폭, 범위 제외) | 입력칸·단추 접근 이름·AutomationId, ko·en 사전 17키 대칭 | Desktop `LayerFilterTests.cs` (AC-385·387·388은 Headless 한계로 사람 확인 병행) |

## 테스트 결과
실행 기준(팀장 확인): `LOCKED_MODE=1 ./scripts/lint.sh` 서식·빌드 경고 0, `./scripts/build.sh`, `./scripts/test.sh`
- Core 559, Dwg 161, Desktop 623 통과 (Mac, .NET 10, Avalonia Headless). 합계 1343개
- 린트의 취약점 점검(NuGet 감사)은 건너뜀. 미확인이다.
- Windows에서는 아직 실행하지 않았다(`.\scripts\test.ps1`은 사람 절차, `docs/handoff.md` 3절).
- 실제 포인터 선택·Tab 이동은 헤드리스 시험으로만 확인했다.

## 화면 스크린샷
- 없음. 패널 최소 폭(200)의 줄바꿈과 안내 줄 잘림, 스크린 리더 낭독은 Windows 실제 창에서 사람이 확인한다(`docs/handoff.md` 8.11절 110번).

## 리뷰 의견
리뷰 r1 `docs/reviews/feature-layer-filter-r1.md` (code-reviewer, 차단 0)
- 차단: 0
- 권장 (반영 완료):
  - R1. 선택 변경마다 O(n·p) 계산(레이어 1,000개) → 해시 기반 집합과 선택 수 증분 갱신(커밋 fdb5694)
  - R2. 1,000개 레이어 검색·선택 시험 추가 → 시간 상한 시험(`LayerFilterTests.cs`)
- 참고:
  - N1 `SetLayersHidden`에서 같은 이름이 숨김·표시 양쪽에 있을 때 알림 횟수 → 반영(정확한 변경 알림)
  - N2 AC-381 재열기 시험 없음 → 미반영, `docs/handoff.md` 8.11절 109번으로 사람 확인
  - N3 비교 표시 영향의 직접 단언 없음 → 미반영, 8.11절 108번으로 사람 확인
  - N4 "이 레이어만 표시" 알림 1회 → 개선으로 확인, 조치 없음
  - N5 `ContainerFromIndex(0)` 중복 호출(취향) → 조치 여부 팀장 확인 필요(본문에 반영 근거 없음)
- 확인 필요 Q1: 항목 두 개를 Ctrl+클릭하고 검색으로 하나를 가렸다가 지운 뒤 선택 표시와 "고른 레이어만 남기기" 결과 → 자동 시험은 단일 항목만. **사람 확인 107번**
- **재리뷰(r2)는 하지 않았다.** r1은 차단 0이었으나 선택 집합 구조를 바꾸었으므로(R1), 사람이 한 번 더 확인하는 것을 권장한다.

## 의존성 변경
- 없음. 새 NuGet 패키지 없음, `packages.lock.json` 변경 없음. 사내 미러에 추가로 필요한 패키지 없음.

## 번호·병합 주의 (사람이 병합 순서를 정할 것)
- 이 브랜치는 요구 문서의 번호를 F-47·US-46·AC-367~389·Q-38부터 썼다. 건너뛴 F-45·F-46·US-44·US-45·AC-325~366·Q-36·Q-37은 `feature/point-solid` 등 다른 브랜치 예약이다.
- `feature/point-solid`의 PR(F-46·AC-366·Q-37 뒤 번호)이 먼저 머지되어야 번호가 맞는다.
- VERSION·CHANGELOG·`docs/handoff.md`·`docs/status.md`는 그 PR과 충돌할 수 있다. 충돌 시 버전을 다시 정하고 항목을 함께 정리한다.
- 기준 브랜치는 `main`이다. 앞 브랜치(0.1.0~0.6.0)가 main에 아직 머지되지 않았다면 diff에 그 변경도 함께 보인다.

## 사람 확인 항목
- 원본: `docs/handoff.md` 8.11절 (106~112번). 여기에는 링크만 둔다.
- 요약: 체감 속도, 선택 표시와 남기기 결과, 필터 후 비교, 숨긴 채 저장·재열기, 패널 최소 폭·낭독, 영어 문구, 정책 3가지(잠긴 레이어 포함, 가려진 선택 포함, 우클릭 메뉴 중복).

## 사내 정보 미포함 확인
- [x] 비밀값, 사내 스키마·시스템명·URL 없음 (도면·레이어 이름은 가상 예시)

🤖 Generated with [Claude Code](https://claude.com/claude-code)
