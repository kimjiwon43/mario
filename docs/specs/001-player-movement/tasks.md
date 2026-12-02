# 001 - 플레이어 이동 (Tasks)

| 항목 | 내용 |
|------|------|
| 스펙 | [spec.md](spec.md) |
| 설계 | [plan.md](plan.md) |
| 자동 테스트 | EditMode 6/6, PlayMode 11/11 통과 (2026-12-02) |

> 표기: `[P]` 다른 작업과 병렬 가능 · `→ T00x` 선행 작업 · `(FR-xxx)` 해당 요구사항
> 설정·프리팹·씬은 `Assets/_Project/Editor/MarioProjectSetup.cs`(메뉴 **Mario/Setup/001 Player Movement**)가 만든다. 다시 실행하면 프리팹과 씬을 새로 만든다.

## 1. 프로젝트 준비 (001 이전 공통 작업)
- [x] T001 URP 17.6.0 설치, `Settings/URP_Pipeline.asset`·`URP_Renderer.asset` 생성 후 Graphics·모든 Quality 레벨에 적용 ([ADR-0001](../../decisions/0001-use-urp.md))
- [x] T002 [P] Input System 1.20.1 설치, Active Input Handling = Input System ([ADR-0003](../../decisions/0003-input-system.md))
- [x] T003 [P] Test Framework 1.8.0, `Assets/Tests/EditMode`, `Assets/Tests/PlayMode` 폴더와 asmdef 생성
- [x] T004 [P] 폴더 구조와 asmdef(`Mario.Data`, `Mario.Gameplay`, `Mario.Presentation`, `Mario.Editor`) 생성. `Mario.Core`는 004에서 생성 ([architecture.md §4](../../architecture.md))
- [x] T005 [P] 물리 레이어 생성 (Player 6, Enemy 7, Ground 8, Item 9, Hazard 10), Fixed Timestep = 0.02 (기본값 확인)
- [x] T006 `Input/MarioControls.inputactions`: Move(방향키·WASD·왼쪽 스틱·D패드), Jump(Space·A), Run(왼쪽 Shift·B), Pause(Esc·Start) (FR-015)

## 2. 데이터와 순수 로직
- [x] T010 `PlayerMovementSettings` 클래스와 `Settings/PlayerMovementSettings.asset` (plan §4)
- [x] T011 [P] `JumpMathTests`, `PlayerMovementSettingsTests` 작성
- [x] T012 `JumpMath` 구현 (FR-004, FR-005)

## 3. 테스트 먼저 (PlayMode)
- [x] T020 테스트 장면 도우미 `TestStage` (땅·상자·플레이어·카메라를 코드로 생성)
- [x] T021 [P] `FakePlayerInput`
- [x] T022 [P] AC-1, AC-2 테스트 (FR-001~003)
- [x] T023 [P] AC-3 테스트 (FR-004, FR-005)
- [x] T024 [P] AC-4(성공·만료 2건), AC-5 테스트 (FR-006, FR-007)
- [x] T025 [P] AC-6, AC-7, AC-9 테스트 (FR-009, FR-011, FR-014)
- [x] T026 [P] AC-8 테스트 (FR-012, FR-013)

## 4. 구현
- [x] T030 `IPlayerInput`, `PlayerInputReader` (FR-015)
- [x] T031 `GroundSensor` (착지, 천장) (FR-011)
- [x] T032 `PlayerMotor` 수평 이동 (FR-001~003, FR-008)
- [x] T033 `PlayerMotor` 점프·가변 점프·중력·낙하 제한 (FR-004, FR-005, FR-009, FR-011)
- [x] T034 `PlayerMotor` 코요테 타임·점프 버퍼 (FR-006, FR-007)
- [x] T035 [P] `PlayerFacing` (FR-010)
- [x] T036 `Prefabs/Player.prefab`: Rigidbody(중력 끔, Z 위치·XYZ 회전 고정, Interpolate), CapsuleCollider(높이 1.6, 반지름 0.4, 마찰 0), Visual = 빨간 캡슐 + 얼굴 상자 (FR-014)
- [x] T037 `CameraFollow`, `ScreenLeftBound` (FR-012, FR-013)

## 5. 연결과 검증
- [x] T090 프레임레이트 테스트 30 / 144 FPS 점프 높이 차이 5% 이내 (NFR-002)
- [x] T091 EditMode·PlayMode 테스트 전체 통과
- [ ] T092 수동 검증: `Scenes/Sandbox_001.unity`를 열고 Play. 평지·구멍(30~33 m)·계단(40 m)·2 m 천장(50~56 m)·공중 발판(62~71 m)·벽(120 m)에서 키보드와 게임패드로 조작 (AC-10, 조작감)
- [ ] T093 조작감 확인 후 수치를 바꾸면 spec.md §5를 먼저 갱신 (헌장 D-2)
- [ ] T094 spec.md 미해결 질문 2건 결정 (달리기 점프 높이, 카메라 Y축 추적)
- [ ] T099 spec.md 상태를 "구현 완료"로 변경

## 6. 테스트 실행 방법
에디터: **Window > General > Test Runner**에서 EditMode / PlayMode 실행.
배치 모드 (에디터를 닫은 상태에서):
```
"C:\Program Files\Unity\Hub\Editor\6000.6.9f1\Editor\Unity.exe" -batchmode -projectPath . -runTests -testPlatform PlayMode -testResults Logs/results_playmode.xml
```
