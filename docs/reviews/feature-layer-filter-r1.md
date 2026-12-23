# 코드 리뷰: feature/layer-filter (r1)

- 대상: main(245da4b)..57fdfe2 / 커밋 1개
- 변경 요약: F-47 레이어 패널 필터(이름 검색, 모두 켜기·끄기, 고른 레이어만 남기기)
- 관련 ID: F-47, AC-367~AC-389, S-4
- 보안 점검: 미수행
- 실행 결과: 린트·빌드·테스트는 팀장이 확인했고(Core 558, Dwg 161, Desktop 622 통과, 경고 0) 리뷰어는 다시 실행하지 않고 diff 읽기만 했다.
- 저장: 리뷰어 보고 본문을 팀장이 파일로 옮겨 적음(리뷰어가 파일을 쓰지 못함).

## 차단
없음.

확인한 범위:
- 화면 전용 규칙: `LayerFilterViewModel`은 `ViewVisibility`만 바꾸고 모델·`Session.Stack`은 건드리지 않는다(AC-381).
- 원래 꺼짐·동결 레이어: 모든 일괄 경로가 `CanToggle`로 걸러서 켜지지 않는다(AC-373, AC-379).
- `SetLayersHidden`: 변경이 있을 때만 `Changed`를 한 번 알린다. `HashSet` 기반 O(n).
- 검색 중 선택 유지(AC-378), 새로 열면 초기화(AC-382), Core 의존 방향(Core 변경은 `ViewVisibility.cs` 한 파일, Avalonia 비참조).
- UI: 고정 폭·높이 없음(`WrapPanel`), AutomationId·접근 이름, ko·en 키 각 17줄 대칭.

## 권장
### R1. 선택 변경마다 O(n·p) 계산 (1,000개 레이어)
- 위치: `LayerFilterViewModel.cs` — `OutsidePickedCount`, `NotifyList`, `Refilter`
- 문제: `OutsidePickedCount`가 선택된 항목마다 `VisibleLayers.Contains`를 선형 탐색한다. `NotifyList`는 `IsPicked`가 바뀔 때마다 호출되어 `OutsidePickedCount`를 두 번 계산하고 `PickedCount`도 매번 전체를 훑는다. `Refilter`도 키 입력마다 `List.Contains`로 O(n²).
- 영향(추정, 실측하지 않음): 1,000개에서 전부 고르면 `IsPicked` 변경이 1,000번이고 그때마다 최대 약 1M 비교 ×2 → 수십 초 가능성.
- 수정 방향: `HashSet<LayerItemViewModel>`로 `visible`·`picked` 집합을 두고 `Contains`를 O(1)로, 선택 수는 증분 갱신.
- 담당: frontend-dev

### R2. 1,000개 레이어에서 검색·선택 시험 추가
- 위치: `tests/IdpDrawingTool.Desktop.Tests/LayerFilterTests.cs:225`
- 문제: 1,000개 시험이 숨김 알림 횟수만 확인하고 검색 입력·전체 선택이 시간 안에 끝나는지는 확인하지 않는다.
- 수정 방향: R1과 함께 1,000개에서 검색어 입력·전체 선택 시험(느슨한 시간 상한)을 추가.

## 참고
- N1. `SetLayersHidden`에서 같은 이름이 `hide`와 `show` 양쪽에 있으면 `changed`가 2가 되어 최종 상태가 같아도 `Changed`가 발생하고 반환값이 부정확하다. 현재 호출부는 겹치지 않아 실제 영향 없음. `show`에서 `hide` 이름을 제외하거나 주석으로 명시.
- N2. AC-381 "저장 후 다시 열기" 시험이 없다(모델 불변·`IsDirty` false·실행 취소 비어 있음으로 대체). 필터 상태가 저장 경로에 닿지 않는 구조라 위험은 낮다. handoff 8절 수동 확인 목록에 올리거나 시험 1건 추가.
- N3. AC-383 시험은 비교 화면에서 필터 컨트롤이 보이지 않는 것만 확인한다. 비교 표시(F-15)가 영향받지 않는다는 직접 단언은 없다.
- N4. 우클릭 "이 레이어만 표시"의 `KeepOnly` 전환: 기존 동작과 같고 알림이 N번에서 1번으로 줄어드는 개선. 이상 없음.
- N5. `OnLayerSearchKeyDown`에서 `ContainerFromIndex(0)`를 두 번 호출(취향, 지역 변수로 한 번만).

## 기존 문제
없음.

## 확인 필요
- Q1. `Refilter`가 `_suspendPicked` 구간에서 `IsPicked`를 되돌리는 방식은 ListBox가 컨테이너를 제거할 때의 선택 해제 동작에 의존한다. AC-378 시험은 단일 항목 시나리오만 있고 `SelectedItems`와 `IsPicked` 동기화는 검증하지 않는다. 수동 확인: 항목 두 개를 Ctrl+클릭하고 검색으로 하나를 가렸다가 지운 뒤 파란 선택 표시와 "고른 레이어만 남기기" 결과가 맞는지 본다.

## 실행하지 못한 항목
린트·빌드·테스트는 다시 실행하지 않았다. Avalonia 실제 포인터 선택·Tab 이동은 헤드리스 시험으로만 확인되었고 직접 확인하지 못했다.
