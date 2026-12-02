# 용어집 (Glossary)

> 기획·스펙·코드에서 같은 대상을 같은 이름으로 부르기 위한 사전입니다. 코드 이름은 영문 열을 따릅니다.

| 한글 | 영문 (코드) | 정의 |
|------|-------------|------|
| 플레이 평면 | Play Plane | 게임플레이가 일어나는 Z=0 평면 |
| 작은 상태 | Small | 마리오 기본 상태. 피격 시 사망 |
| 큰 상태 | Big | 슈퍼 버섯을 먹은 상태. 피격 시 Small로 돌아감 |
| 파워 상태 | Power State | Small / Big 구분 |
| 무적 시간 | Invulnerability (i-frames) | 피격 직후 다시 피격되지 않는 시간 (2초) |
| 별 무적 | Star Power | 별 아이템으로 얻는 공격형 무적 (8초) |
| 밟기 | Stomp | 위에서 적에 닿아 처치하는 행동 |
| 연속 밟기 | Stomp Chain | 착지 없이 이어지는 밟기. 점수가 배로 증가 |
| 가변 점프 | Variable Jump | 점프 키를 누른 시간에 따라 점프 높이가 달라지는 방식 |
| 코요테 타임 | Coyote Time | 발판에서 떨어진 직후에도 점프가 허용되는 짧은 시간 |
| 점프 버퍼 | Jump Buffer | 착지 직전에 누른 점프 입력을 기억했다가 착지 시 실행하는 시간 |
| 헤드 히트 | Head Bump | 블록을 아래에서 머리로 치는 행동 |
| 물음표 블록 | Question Block | 아이템이 들어 있는 블록 |
| 빈 블록 | Used Block | 아이템을 꺼낸 뒤의 블록 |
| 숨은 블록 | Hidden Block | 보이지 않다가 헤드 히트 시 나타나는 블록 |
| 체크포인트 | Checkpoint | 사망 시 재시작 위치가 되는 중간 깃발 |
| 골 / 깃대 | Goal / Flagpole | 스테이지 끝. 닿으면 클리어 |
| 활성화 범위 | Activation Range | 적이 움직이기 시작하는 카메라 기준 범위 |
| 스크롤 잠금 | Scroll Lock | 카메라가 왼쪽으로 되돌아가지 않는 규칙 |
| 낙사 | Pit Death | 화면 아래로 떨어져 죽는 것 |
| 게임 세션 | Game Session | 타이틀에서 시작해 게임 오버/엔딩까지의 한 판. 목숨·점수 보관 |
| 인수 조건 | Acceptance Criteria (AC) | 스펙이 완료되었는지 판단하는 Given/When/Then 조건 |
| 기능 요구사항 | Functional Requirement (FR) | 시스템이 해야 하는 일. ID로 추적 |
| 비기능 요구사항 | Non-Functional Requirement (NFR) | 성능, 품질 등 동작 방식에 대한 요구 |
