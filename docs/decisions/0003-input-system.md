# ADR-0003: 입력으로 Input System 패키지 사용

| 항목 | 내용 |
|------|------|
| 상태 | 제안 |
| 날짜 | 2026-12-02 |

## 맥락
키보드와 게임패드를 모두 지원해야 한다 (기획서 §2). 가변 점프를 위해 버튼을 누른 순간과 뗀 순간을 구분해야 한다.

## 결정
Unity Input System 패키지와 Input Actions 에셋(`Assets/_Project/Input/`)을 사용한다. 구 Input Manager는 쓰지 않는다.

## 결과
- 장점: 키보드·게임패드를 한 액션으로 묶을 수 있고, 키 재설정과 테스트용 가상 입력이 쉽다.
- 단점: 초기 설정이 구 Input Manager보다 복잡하다.
- 액션 목록: Move(Vector2), Jump(Button), Run(Button), Down(Button), Pause(Button)
