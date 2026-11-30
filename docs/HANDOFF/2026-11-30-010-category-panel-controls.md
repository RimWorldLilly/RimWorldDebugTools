# HANDOFF 010 — 카테고리 패널 폭 조정 및 전체 펼침/접힘

- 날짜: 2026-11-30
- 저장소: `RimWorldLilly/RimWorldDebugTools`
- 브랜치: `main`

## 사용자 요청

1. 왼쪽 카테고리 영역을 기존 폭의 약 2/3 수준으로 축소
2. 카테고리 전체 펼치기 / 전체 접기 조작 추가

## 구현

### 패널 너비

- 이전: 콘텐츠 너비의 20%
- 변경: 콘텐츠 너비의 약 13.333% (이전 폭의 2/3)
- 오른쪽 객체 영역은 패널 간격을 제외하고 약 86.667% 사용한다.

### 펼치기/접기

- 왼쪽 패널 상단에 `모두 펼치기`, `모두 접기` 버튼 추가
- `ObjectCategoryTree.ExpandAll`은 루트 아래의 모든 자식 노드 키를 expanded set에 추가한다.
- `ObjectCategoryTree.CollapseAll`은 expanded set을 비운다.
- 전체 접기 시 현재 선택한 하위 노드는 숨겨진다. 따라서 페이지는 선택 노드가 포함된 최상위 그룹을 새 선택으로 바꿔 현재 선택이 항상 화면에 보이도록 한다.
- 현재 선택한 객체가 그 최상위 그룹에 포함되어 있으므로 선택 객체 자체는 유지된다. 객체 그리드 스크롤은 맨 위로 초기화된다.
- 전체 펼치기/접기는 카테고리 데이터나 노드별 객체 수를 변경하지 않는다.

## 변경 파일

- `Source/UI/ObjectCreation/ObjectCreationPage.cs`
- `Source/UI/ObjectCreation/ObjectCategoryTree.cs`
- `AI_CONTEXT.md`
- `docs/ARCHITECTURE.md`
- `docs/HANDOFF/2026-11-30-010-category-panel-controls.md`

## 검증 상태

- 너비 비율, 버튼 배치 및 전체 노드 순회 코드를 정적 검토했다.
- 실제 RimWorld UI에서 축소된 패널에 버튼 글자가 맞는지, 깊은 카테고리 트리가 스크롤되는지 아직 확인하지 않았다.
- 현재 실행 환경에서는 .NET CLI와 게임 DLL이 없어 실제 컴파일은 실행하지 못했다.
- 사용자 PC에서 Build.bat 재실행 및 UI 확인이 필요하다.
