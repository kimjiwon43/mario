# 아키텍처 (Architecture)

> 시스템 전체 구조와 폴더 규칙입니다. 기능별 상세 설계는 각 `specs/NNN-*/plan.md`에 씁니다.

---

## 1. 씬 구성

| 씬 | 역할 |
|----|------|
| `Boot` | 매니저 초기화 후 Title로 이동 |
| `Title` | 타이틀, 시작 메뉴 |
| `StageSelect` | 스테이지 선택 |
| `Stage_1-1`, `Stage_1-2`, `Stage_1-3` | 게임 플레이 |
| `Result` | 클리어 / 게임 오버 결과 |

## 2. 계층 구조

```
┌───────────────────────────────────────────────┐
│ Presentation  HUD, 메뉴, 카메라, 이펙트, 사운드   │  ← 이벤트를 구독만 한다
├───────────────────────────────────────────────┤
│ Gameplay      Player, Enemy, Block, Item,      │  ← 게임 규칙을 실행한다
│               Stage, Checkpoint, Goal          │
├───────────────────────────────────────────────┤
│ Core          GameSession(목숨·점수·코인·시간),  │  ← 상태를 소유한다
│               SceneLoader, GameEvents          │
├───────────────────────────────────────────────┤
│ Data          ScriptableObject 설정값           │  ← 수치만 담는다
└───────────────────────────────────────────────┘
```

- 위 계층은 아래 계층을 참조할 수 있지만, 아래 계층은 위를 직접 참조하지 않는다.
- 계층 간 알림은 `GameEvents`(C# event 또는 ScriptableObject 이벤트 채널)로 전달한다.
  예: 적 처치 → `EnemyDefeated` 이벤트 → GameSession이 점수 가산 → `ScoreChanged` 이벤트 → HUD 갱신.

## 3. 핵심 객체

| 객체 | 계층 | 책임 | 관련 스펙 |
|------|------|------|-----------|
| GameSession | Core | 목숨, 점수, 코인, 남은 시간, 현재 스테이지, 체크포인트 상태 보관 | 004 |
| SceneLoader | Core | 씬 전환, 로딩 | 004, 006 |
| GameEvents | Core | 게임 이벤트 정의와 전달 | 전체 |
| Player | Gameplay | 입력 → 이동·점프, 파워 상태(Small/Big), 피격 처리 | 001, 004 |
| Enemy | Gameplay | 순찰, 활성화, 피격·사망 상태 머신 | 002 |
| Block / Item | Gameplay | 블록 반응, 아이템 생성과 효과 | 003 |
| StageController | Gameplay | 스테이지 시작, 체크포인트, 골 처리 | 004, 005 |
| Boss | Gameplay | 보스 패턴, 체력 | 007 |
| CameraFollow | Presentation | 측면 고정, X축 추적, 왼쪽 스크롤 잠금 | 001 |
| HUD / Menu | Presentation | 화면 표시, 메뉴 입력 | 006 |

## 4. 폴더 규칙

```
Assets/
├── _Project/
│   ├── Scripts/
│   │   ├── Core/
│   │   ├── Gameplay/
│   │   │   ├── Player/
│   │   │   ├── Enemies/
│   │   │   ├── Blocks/
│   │   │   ├── Items/
│   │   │   └── Stage/
│   │   ├── Presentation/
│   │   └── Data/              # ScriptableObject 클래스 정의
│   ├── Settings/              # ScriptableObject 인스턴스 (수치 파일)
│   ├── Prefabs/
│   ├── Scenes/
│   ├── Art/
│   │   ├── Models/<카테고리>/  # VARCO 3D 결과물 (asset-list.md 명명 규칙)
│   │   ├── Materials/
│   │   └── Textures/
│   ├── Audio/
│   └── Input/                 # Input Actions 에셋
└── Tests/
    ├── EditMode/
    └── PlayMode/
```

- 어셈블리 정의(asmdef): `Mario.Data`, `Mario.Core`, `Mario.Gameplay`, `Mario.Presentation`, `Mario.Editor`, `Mario.Tests.EditMode`, `Mario.Tests.PlayMode`
  - 참조 방향: Data ← Core ← Gameplay ← Presentation. Editor와 Tests는 필요한 것을 참조한다.
  - `Mario.Core`는 첫 코드가 생기는 004에서 만든다 (001에는 Core 코드 없음).
  - `Mario.Editor` (`Assets/_Project/Editor/`): 프로젝트 설정·프리팹·씬을 만드는 도구. 메뉴 **Mario/Setup**.
- 네임스페이스는 폴더 구조를 따른다: `Mario.Gameplay.Player` 등.

## 5. 물리 레이어

| 레이어 | 용도 |
|--------|------|
| Player | 플레이어 |
| Enemy | 적 |
| Ground | 땅, 블록, 파이프, 발판 |
| Item | 아이템 (트리거) |
| Hazard | 낭떠러지 판정, 가시, 용암 (트리거) |
