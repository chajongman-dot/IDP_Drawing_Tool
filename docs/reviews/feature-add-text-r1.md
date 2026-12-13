# 코드 리뷰 r1: feature/add-text (문자 추가 F-31)

- 대상: 구현 커밋 0f4f430 (37개 파일). 린트·빌드·테스트 1067개 통과는 팀장이 확인, 리뷰어는 코드를 읽어 판단.
- 읽지 못한 범위: AddTextDialog.axaml, 렌더링(DisplayPainter·DisplayListBuilder·CanvasLayers), ui-guide, Strings*.axaml. Core·Desktop 시험은 일부만.
- 결과: **차단 0, 권장 3, 참고 2**

## 권장
- **R1** `tests/IdpDrawingTool.Dwg.Tests/AddTextTests.cs:200-212` AC-231 "CopiedTextWithMissingStyle" 시험이 스타일을 지우지 않아 복사본 동작 불변을 증명하지 못함. 스타일을 지운 뒤 저장 성공·Standard 단언으로 고친다.
- **R2** `EntityWriter.cs:93`, `ChangeApplier.cs:132-143` strict 판단이 "새로 추가한 문자인가"가 아니라 "복사 원본을 찾았는가"라서, 새 문자를 복사하거나 복사본을 다시 복사하면(원본이 저장 전) 스타일이 없는 도면에서 예전엔 Standard로 저장되던 것이 InvalidTarget으로 거절됨. 추가 문자를 명시적으로 구분하고 시험을 둔다.
- **R3** `AddTextTests.cs:196-198` AC-211 시험이 실패 사유(오류 코드)를 단언하지 않음.

## 참고
- N1 `TextAdd.cs:76` ValidateContent의 탭 검사는 도달하지 않는 분기(동작 문제 없음).
- N2 `TextAdd.cs:195-199` 범위 검사 오류 코드가 InvalidArgument로 섞여 tooLarge 문구에 연결됨(실제로는 드묾).

## 확인 필요
- Q1 언어 전환 때 한글 안내 유지: 정적 분석상 유지되나 시험 단정 여부 미확인.
- Q2 PROJECT.md·README·status 갱신은 마무리 단계에서.

문제 없음 확인: 입력 검증, 실행 취소·핸들 재매핑, 잠긴 레이어, 읽기 전용·저장 중 비활성, 언어 전환(AC-229).
