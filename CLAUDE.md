# Mario (Unity 6000.6.9f1)

3D 모델을 쓰는 2D 횡스크롤 플랫포머. 스펙 주도 개발(SDD)로 진행한다.

## 문서 우선 규칙
- 작업 전에 [docs/README.md](docs/README.md)와 [docs/constitution.md](docs/constitution.md)를 읽는다.
- 기능 코드는 승인된 `docs/specs/NNN-*/tasks.md`의 작업 단위로만 작성한다. 해당 스펙이 없으면 코드보다 스펙을 먼저 제안한다.
- 커밋·작업 설명에 작업 ID(T0xx)와 요구사항 ID(FR-xxx)를 적는다.
- 구현 중 스펙과 다른 동작이 필요하면 코드를 바꾸기 전에 spec.md를 먼저 고치고 알린다.
- 용어는 [docs/glossary.md](docs/glossary.md)를 따른다.

## 코드 규칙
- 폴더·asmdef·네임스페이스: [docs/architecture.md](docs/architecture.md) §4
- 조정값은 ScriptableObject (`Assets/_Project/Settings/`)에 둔다. 코드에 숫자를 직접 쓰지 않는다.
- 게임플레이 오브젝트는 Z = 0 평면에서만 움직인다.
- 프리팹은 "로직 루트 + Visual 자식" 구조. 3D 모델은 Visual에만 둔다.

## 테스트
- 인수 조건(AC)은 `Assets/Tests/EditMode`, `Assets/Tests/PlayMode` 테스트로 검증한다.
- 배치 모드 실행 예:
  `"C:\Program Files\Unity\Hub\Editor\6000.6.9f1\Editor\Unity.exe" -batchmode -projectPath . -runTests -testPlatform PlayMode -testResults results.xml`
  (에디터가 같은 프로젝트를 열고 있으면 배치 모드 실행이 실패하므로 에디터를 닫거나 에디터의 Test Runner를 쓴다.)
