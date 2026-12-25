# 코드 리뷰: feature/draw-tools (r1)

- 대상: origin/main...feature/draw-tools, 커밋 2aca850..abccfd1. 일시: 2026-12-24
- 관련: F-48~F-51, AC-390~424, S-4·S-14. 보안 점검: 미수행
- 결론: **차단 0, 권장 1, 참고 4**
- 실행(리뷰어): `LOCKED_MODE=1 lint → build → test` 종료 0, 빌드 경고 0. Core 657, Dwg 195, Desktop 712 통과.

## 권장
- R1. 사용자 문서·버전 미갱신(README "아직 없는 기능"에 폴리선, VERSION 0.7.0, CHANGELOG, user-guide, handoff 8절의 ZWCAD 확인). → 마무리(devops 2차)에서 처리.

## 참고
- N1. 원·호 방식을 바꿔 점을 버려도 `@` 상대좌표 기준(`_lastInput`)은 남는다(`EditController.Draw.cs` SetCircleMode/SetArcMode).
- N2. 입력 상자에서 Backspace를 길게 누르면 폴리선 점까지 지워진다(AC-397대로, 결함 아님).
- N3. 도움말 단축키 행(shortcut.32~34)이 ui-guide 9.1보다 적다(더블클릭·Ctrl+Z, 작업 도면 표기).
- N4. `DrawModeMemory.Shared` 정적 기본값: 주입 없는 시험은 순서에 좌우될 수 있다.

## 확인하지 못한 것
Windows 실행·`.ps1`, ZWCAD 2024 열림, 실제 창의 눈 확인(1024×680 막대 스크롤, 방식 패널 배치, 한글 IME 키).
