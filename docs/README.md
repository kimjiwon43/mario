# Mario 문서 (SDD)

스펙 주도 개발(Spec-Driven Development) 방식으로 진행합니다.
**문서가 먼저, 코드는 문서를 따른다.** 코드와 문서가 다르면 문서를 먼저 고칩니다.

## 작업 흐름

```
game-design.md (기획) → spec.md (무엇을) → plan.md (어떻게) → tasks.md (순서) → 구현 + 테스트 → 인수 조건 검증
```

각 단계 문서는 검토·승인 후 다음 단계로 넘어갑니다. 새 스펙은 [templates/](templates/)를 복사해서 만듭니다.

## 문서 목록

### 기반
| 문서 | 내용 |
|------|------|
| [constitution.md](constitution.md) | 프로젝트 헌장: 바꾸지 않는 원칙 |
| [architecture.md](architecture.md) | 씬, 계층, 핵심 객체, 폴더 규칙 |
| [glossary.md](glossary.md) | 용어집 |

### 기획 (원천 자료)
| 문서 | 내용 |
|------|------|
| [game-design/game-design.md](game-design/game-design.md) | 게임 기획서 |
| [game-design/asset-list.md](game-design/asset-list.md) | 3D 에셋 목록 (VARCO 3D) |

### 기능 스펙
| 번호 | 기능 | 마일스톤 | spec | plan | tasks |
|------|------|----------|------|------|-------|
| 001 | 플레이어 이동 | M1 | [구현 중](specs/001-player-movement/spec.md) | [초안](specs/001-player-movement/plan.md) | [자동 테스트 통과, 수동 검증 남음](specs/001-player-movement/tasks.md) |
| 002 | 적 AI | M2 / M4 | [초안](specs/002-enemy-ai/spec.md) | - | - |
| 003 | 블록과 아이템 | M2 | [초안](specs/003-blocks-items/spec.md) | - | - |
| 004 | 게임 규칙 | M2 | [초안](specs/004-game-rules/spec.md) | - | - |
| 005 | 스테이지 1-1 | M3 | [초안](specs/005-stage-1-1/spec.md) | - | - |
| 006 | HUD와 화면 흐름 | M5 | [초안](specs/006-hud-ui/spec.md) | - | - |
| 007 | 보스 | M4 | [초안](specs/007-boss/spec.md) | - | - |
| 008 | 3D 에셋 파이프라인 | M2~ | [초안](specs/008-asset-pipeline/spec.md) | - | - |
| 009 | 스테이지 1-2 | M4 | 예정 | - | - |
| 010 | 스테이지 1-3 | M4 | 예정 | - | - |

### 결정 기록 (ADR)
| 번호 | 결정 | 상태 |
|------|------|------|
| [0001](decisions/0001-use-urp.md) | URP 사용 | 제안 |
| [0002](decisions/0002-2d-plane-on-3d-physics.md) | 3D 물리 + Z축 고정 | 제안 |
| [0003](decisions/0003-input-system.md) | Input System 사용 | 제안 |

### 템플릿
[spec](templates/spec-template.md) · [plan](templates/plan-template.md) · [tasks](templates/tasks-template.md)

## 진행 순서
1. 기반 문서와 ADR 검토·승인
2. 001 spec → plan → tasks 승인 후 구현 (흐름 검증용 시범 기능)
3. 002·003·004 plan/tasks 작성 → 구현 (M2)
4. 005 → 007 → 006 순서로 진행, 008은 에셋이 나오는 대로 병행

## 모든 스펙의 미해결 질문
구현 전에 결정해야 할 항목은 각 spec.md §8에 있습니다. 결정되면 스펙을 고치고 체크합니다.
