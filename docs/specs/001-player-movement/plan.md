# 001 - 플레이어 이동 (Plan)

| 항목 | 내용 |
|------|------|
| 스펙 | [spec.md](spec.md) |
| 상태 | 초안 |

## 1. 설계 요약
Rigidbody에 **속도를 직접 설정**하는 방식으로 움직인다 (힘을 가하지 않음). Unity 기본 중력은 끄고, 점프 높이와 정점 도달 시간으로 계산한 자체 중력을 쓴다. 그래서 점프 높이가 수치 설정과 정확히 일치한다. 입력은 인터페이스(`IPlayerInput`) 뒤에 숨겨 테스트에서 가짜 입력을 넣을 수 있게 한다. 물리 계산은 모두 `FixedUpdate`에서 하고, 입력은 `Update`에서 모아 둔다. 카메라는 원근(Perspective) 카메라로 3D 입체감을 살리되 X축만 따라간다.

## 2. 구성 요소
| 이름 | 종류 | 위치 | 책임 |
|------|------|------|------|
| `PlayerMovementSettings` | ScriptableObject | `Scripts/Data/` | spec §5의 모든 수치 |
| `JumpMath` | 순수 C# (static) | `Scripts/Gameplay/Player/` | 점프 높이·시간 → 중력, 초기 속도 계산 |
| `IPlayerInput` | 인터페이스 | `Scripts/Gameplay/Player/` | `MoveX`, `RunHeld`, `JumpPressed`, `JumpHeld`, `DownHeld` |
| `PlayerInputReader` | MonoBehaviour | `Scripts/Gameplay/Player/` | Input Actions → `IPlayerInput` 구현 |
| `GroundSensor` | MonoBehaviour | `Scripts/Gameplay/Player/` | 발 아래 BoxCast로 착지 판정, 머리 위 천장 판정 |
| `PlayerMotor` | MonoBehaviour | `Scripts/Gameplay/Player/` | 가속·감속, 점프, 코요테 타임, 점프 버퍼, 낙하 속도 제한 |
| `PlayerFacing` | MonoBehaviour | `Scripts/Gameplay/Player/` | 이동 방향에 따라 `Visual` 자식 회전 |
| `CameraFollow` | MonoBehaviour | `Scripts/Presentation/` | X 추적, 앞쪽 여유, 스크롤 잠금 |
| `ScreenLeftBound` | MonoBehaviour | `Scripts/Gameplay/Player/` | 플레이어가 카메라 왼쪽 끝을 넘지 못하게 막음 |
| `Player.prefab` | 프리팹 | `Prefabs/` | 루트(Rigidbody, CapsuleCollider, 위 컴포넌트) + `Visual`(Capsule 메쉬) |

## 3. 동작 흐름

### 3.1 프레임 순서
```
Update        PlayerInputReader가 입력을 읽음, JumpPressed 시 jumpBufferTimer = 버퍼 시간
FixedUpdate   GroundSensor 갱신 → PlayerMotor
                1) 착지 상태면 coyoteTimer = 코요테 시간, 아니면 감소
                2) 수평: 목표 속도 = MoveX × (RunHeld ? 달리기 : 걷기) 최고 속도
                         가속도 = 지상/공중(×0.6) 가속 또는 감속
                         vx = MoveTowards(vx, 목표, 가속도 × dt)
                3) 점프: jumpBufferTimer > 0 && coyoteTimer > 0 → vy = v0, 두 타이머 0
                4) 가변 점프: 상승 중 JumpHeld == false → vy = min(vy, JumpMath.CutVelocity(...)) (3.2 참고)
                5) 천장: 상승 중 머리 닿음 → vy = 0
                6) 중력: vy' = max(vy - g × dt, -최대 낙하 속도)
                7) rigidbody.linearVelocity = (vx, (vy + vy') / 2, 0)  ← 스텝 평균 속도로 이동
                   (착지 중이면 vy = 0, 남은 틈만큼 내려 붙인다)
LateUpdate    CameraFollow → ScreenLeftBound
```

### 3.2 점프 계산 (`JumpMath`)
- 정점 도달 시간 `t` (설정값, 기본 0.4초), 최대 높이 `H` = 4 m
- 중력 `g = 2H / t²` = 50 m/s²
- 초기 속도 `v0 = 2H / t` = 20 m/s
- 가변 점프: 점프 시작 높이 `y0`를 기억한다. 키를 뗀 순간 이미 오른 높이 `r = y - y0`일 때
  - `r < h_min`이면 `vy = min(vy, √(2g × (h_min - r)))` → 최고 높이가 정확히 h_min (1.5 m)
  - `r ≥ h_min`이면 `vy = min(vy, 0)` → 그 자리가 정점
- 수직 이동을 스텝의 처음·끝 속도 평균으로 적용하면 등가속도 운동이 정확히 적분되어, 0.02초 고정 스텝에서도 최고 높이가 4 m로 맞는다. (끝 속도만 쓰면 3.8 m, 처음 속도만 쓰면 4.2 m)
- 단순히 `vy = √(2g × h_min)`로 자르면 키를 떼기 전 이미 오른 높이(1프레임에 약 0.4 m)만큼 더 높아져 AC-3(±0.2 m)을 통과하지 못하므로 위 방식을 쓴다.

### 3.3 카메라
- `targetX = playerX + 앞쪽 여유 비율 × 화면 절반 너비 × 바라보는 방향`
- 카메라 Y와 거리는 고정 (y = 4, z = -15, FOV 50). Y축 추적은 spec 미해결 질문.
- `cameraX = max(cameraX, Lerp(cameraX, targetX, 추적 속도))` → 왼쪽으로 가지 않음 (FR-013)
- `cameraX ≤ 스테이지 오른쪽 경계 - 화면 절반 너비` (005 FR-007 대비)
- 원근 카메라이므로 화면 가로 너비는 Z=0 평면에서 `2 × 거리 × tan(FOV/2) × 화면비`로 계산

## 4. 데이터 (`PlayerMovementSettings`)
| 필드 | 타입 | 기본값 |
|------|------|--------|
| walkMaxSpeed | float | 6 |
| runMaxSpeed | float | 10 |
| groundAcceleration | float | 40 |
| groundDeceleration | float | 50 |
| airAccelerationRatio | float | 0.6 |
| maxJumpHeight | float | 4 |
| minJumpHeight | float | 1.5 |
| timeToApex | float | 0.4 |
| maxFallSpeed | float | 20 |
| coyoteTime | float | 0.1 |
| jumpBufferTime | float | 0.1 |
| cameraLookAheadRatio | float | 0.3 |
| cameraFollowSpeed | float | 8 |

## 5. 요구사항 매핑
| FR | 충족 방법 |
|----|-----------|
| FR-001~003 | PlayerMotor 수평 처리 (3.1-2) |
| FR-004 | 점프 처리 (3.1-3) |
| FR-005 | 가변 점프 (3.1-4, 3.2) |
| FR-006 | coyoteTimer |
| FR-007 | jumpBufferTimer |
| FR-008 | airAccelerationRatio |
| FR-009 | maxFallSpeed 제한 |
| FR-010 | PlayerFacing |
| FR-011 | GroundSensor 천장 판정 (3.1-5) |
| FR-012, FR-013 | CameraFollow, ScreenLeftBound |
| FR-014 | Rigidbody Constraints: Freeze Position Z, Freeze Rotation XYZ + 속도 Z = 0 |
| FR-015 | Input Actions에 키보드·게임패드 바인딩 |
| NFR-002 | 모든 계산을 FixedUpdate + 고정 시간 간격(0.02초)에서 수행 |

## 6. 테스트 전략
테스트에서는 `IPlayerInput`을 구현한 `FakePlayerInput`을 넣어 입력을 흉내 낸다.

| AC | 종류 | 테스트 이름 |
|----|------|-------------|
| - | EditMode | `JumpMathTests.Gravity_And_InitialVelocity_Match_Height` |
| AC-1 | PlayMode | `PlayerMotorTests.Walk_ReachesMaxSpeed_ThenStops` |
| AC-2 | PlayMode | `PlayerMotorTests.Run_DoesNotExceedRunMaxSpeed` |
| AC-3 | PlayMode | `PlayerMotorTests.Jump_Height_Full_And_Short` |
| AC-4 | PlayMode | `PlayerMotorTests.CoyoteTime_AllowsLateJump`, `CoyoteTime_Expired_NoJump` |
| AC-5 | PlayMode | `PlayerMotorTests.JumpBuffer_JumpsOnLanding` |
| AC-6 | PlayMode | `PlayerMotorTests.FallSpeed_IsClamped` |
| AC-7 | PlayMode | `PlayerMotorTests.Ceiling_StopsAscent` |
| AC-8 | PlayMode | `CameraFollowTests.Camera_FollowsRight_DoesNotScrollLeft_PlayerBlocked` |
| AC-9 | PlayMode | `PlayerMotorTests.ZPosition_AlwaysZero` |
| AC-10 | 수동 | 게임패드 연결 후 테스트 씬에서 확인 |
| NFR-002 | PlayMode | `PlayerMotorTests.Jump_Height_SameAcrossFrameRates` (Application.targetFrameRate 30/144) |

## 7. 위험과 대안
- **위험**: 원근 카메라에서 화면 왼쪽 끝 계산이 FOV·화면비에 따라 틀릴 수 있음.
  **대응**: 화면 끝 계산을 `CameraFollow`의 한 메서드로 모으고 테스트한다. 문제가 크면 직교(Orthographic) 카메라로 바꾸는 ADR 작성.
- **위험**: 블록 모서리에 걸리는 현상 (3D 콜라이더).
  **대응**: CapsuleCollider + 마찰 0인 Physics Material 사용.
- **위험**: 점프 감각이 기대와 다름.
  **대응**: 수치 조정으로 먼저 해결, 안 되면 ADR-0002 재검토.

## 8. 헌장 점검
- [x] G-1 플레이 평면 고정 (FR-014 매핑)
- [x] G-3 즉각 반응 (입력 Update 수집, 다음 FixedUpdate 반영)
- [x] D-3 수치는 ScriptableObject (`PlayerMovementSettings`)
- [x] D-4 한 컴포넌트 한 책임 (입력/센서/모터/방향/카메라 분리)
- [x] D-5 AC 테스트 계획 있음 (§6)
- [x] D-6 모델 없이 동작 (Visual = Capsule)
