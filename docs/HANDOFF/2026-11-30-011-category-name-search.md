# Handoff #011 — 카테고리명 검색

- 날짜: 2026-11-30
- 저장소: https://github.com/RimWorldLilly/RimWorldDebugTools
- 브랜치: main

## 요청
기존 객체 검색에 카테고리명 검색도 추가한다.

## 구현
- `ObjectCreationPage`의 기존 검색 입력을 카테고리 트리에도 전달한다. 별도 검색창은 추가하지 않는다.
- `ObjectCategoryTree.Draw`에 검색어 인자를 추가했다.
- 검색어가 비어 있으면 기존 접기/펼치기 상태를 그대로 사용한다.
- 검색어가 있으면 카테고리 Label을 대소문자 구분 없이 부분 문자열 검색한다.
- 일치한 노드와 그 조상 경로만 표시한다. 검색 때문에 expandedKeys를 변경하지 않으므로 검색어를 지우면 원래 트리 상태가 유지된다.
- 검색어 변경 시 카테고리 스크롤을 맨 위로 초기화한다.
- 객체 검색은 기존대로 현재 선택 카테고리의 객체 Label/DefName을 필터링한다. 카테고리 검색 결과를 클릭하면 해당 노드를 선택하고 오른쪽 그리드도 해당 노드 기준으로 바뀐다.

## 변경 파일
- `Source/UI/ObjectCreation/ObjectCategoryTree.cs`
- `Source/UI/ObjectCreation/ObjectCreationPage.cs`
- `AI_CONTEXT.md`
- `docs/ARCHITECTURE.md`

## 검증
- GitHub 파일 업데이트 완료.
- C# 빌드 및 게임 내 UI 검증은 실행하지 못했다. 사용자 PC에서 `Build.bat` 실행 후 검색 결과/상위 경로 표시/검색어 삭제 후 트리 복원을 확인해야 한다.

## 후속 확인
- 카테고리 검색과 객체 검색이 같은 검색어를 공유하는 것이 현재 요구에 맞는지 실제 사용성 확인.
- 좁은 카테고리 패널에서 긴 이름의 가독성 확인.
