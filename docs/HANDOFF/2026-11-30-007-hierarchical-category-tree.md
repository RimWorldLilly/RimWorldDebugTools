# HANDOFF 007 — 계층형 객체 카테고리 트리

- 날짜: 2026-11-30
- 저장소: `RimWorldLilly/RimWorldDebugTools`
- 브랜치: `main`

## 사용자 요청

기존 왼쪽 카테고리 패널에는 구조물/아이템/식물 3개만 보여 단순했다.
첨부 스크린샷처럼 게임의 저장/필터 카테고리와 유사한 계층형 UI가 필요하다고 요청했다.

## 구현 방향

상위 카테고리 3개는 객체 생성 유형 구분으로 유지하고 하위 분류를 실제 RimWorld Def 트리에서 구성한다.

- 구조물: 각 `ThingDef.designationCategory`에 연결된 `DesignationCategoryDef`를 하위 노드로 표시. 실제 게임 Def에는 이 카테고리가 평면 목록이라, 하위 노드는 한 단계 구성.
- 아이템: `ThingCategoryDef.parent`, `childCategories`, `childThingDefs`를 순회해 게임의 실제 다단계 트리를 재귀 구성.
- 식물: 같은 `ThingCategoryDef` 계층을 사용하고, 카테고리 연결이 없는 Def는 미분류 노드에 표시.
- 각 노드는 자신과 모든 하위 노드의 고유 ThingDef 개수를 표시.
- 왼쪽 패널에 독립적인 세로 ScrollView, 들여쓰기, 접기/펼치기, 선택 강조를 추가.
- 부모 노드를 선택하면 하위 분류에 포함된 객체가 오른쪽 그리드에 모두 표시된다.
- 카테고리 선택 변경 시 객체 선택 및 재료/수량 설정을 초기화하고 그리드 스크롤을 맨 위로 되돌린다.

## 변경 파일

- `Source/UI/ObjectCreation/ObjectCategoryProvider.cs`
- `Source/UI/ObjectCreation/ObjectCategoryNode.cs` (신규)
- `Source/UI/ObjectCreation/ObjectCategoryTree.cs` (신규)
- `Source/UI/ObjectCreation/ObjectCreationPage.cs`
- `AI_CONTEXT.md`
- `docs/ARCHITECTURE.md`
- `docs/HANDOFF/2026-11-30-007-hierarchical-category-tree.md`

## RimWorld 1.7 API 확인

- `Verse/ThingCategoryDef.cs`: `parent`, `childCategories`, `childThingDefs`, `DescendantThingDefs` 등이 존재한다.
- `Verse/BuildableDef.cs`: `designationCategory` 참조가 존재한다.
- `Verse/DesignationCategoryDef.cs`: `order`가 존재하고 빌드 가능 Def는 해당 카테고리 참조로 연결된다.
- 참고 저장소: https://github.com/RimWorldLilly/RimWorldLib/tree/main/Assembly-CSharp

## 미검증 사항

- 현재 실행 환경에는 .NET CLI와 RimWorld 게임 DLL이 없어 컴파일은 실행하지 않았다.
- 게임 안에서 실제 카테고리 분포, 접기/펼치기, 깊은 트리의 스크롤 및 화면 폭이 좁을 때 라벨 잘림을 확인하지 않았다.
- 식물 Def는 대부분 전용 ThingCategoryDef 분류가 없을 수 있으며, 그런 경우 `분류되지 않음` 노드에 남는다.
- 사용자 PC에서 Build.bat을 재실행한 후 카테고리 패널을 확인해야 한다.
