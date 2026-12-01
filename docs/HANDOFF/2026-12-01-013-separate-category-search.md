# Handoff #013 — 객체/카테고리 검색 분리

- 날짜: 2026-12-01
- 저장소: https://github.com/RimWorldLilly/RimWorldDebugTools
- 브랜치: main

## 요청
- 오른쪽 객체 검색에서는 카테고리명을 검색하지 않는다.
- 왼쪽 카테고리 목록 위에 카테고리명 전용 검색 입력란을 별도로 추가한다.

## 구현
- `ObjectCreationPage`의 기존 `searchText`는 오른쪽 객체 검색 전용으로 유지한다.
- `categorySearchText` 상태를 별도로 추가하고 `ObjectCategoryTree.Draw`에는 이 값만 전달한다.
- 왼쪽 카테고리 패널은 제목 아래에 별도 검색 입력란을 표시하고, 그 아래에 `모두 펼치기`/`모두 접기` 버튼과 트리 목록을 배치한다.
- 카테고리 검색어가 바뀌면 카테고리 스크롤만 맨 위로 초기화한다.
- 오른쪽 객체 검색어가 바뀌면 객체 그리드 필터만 갱신하며 카테고리 검색 및 카테고리 스크롤에는 영향을 주지 않는다.
- 기존 `ObjectCategoryTree`의 카테고리 Label 부분 일치 및 상위 경로 표시 로직은 그대로 재사용한다.

## 변경 파일
- `Source/UI/ObjectCreation/ObjectCreationPage.cs`
- `AI_CONTEXT.md`
- `docs/ARCHITECTURE.md`
- `docs/HANDOFF/2026-12-01-013-separate-category-search.md`

## 검증
- GitHub의 기존 코드와 프로젝트 설정을 확인하고 검색 상태/입력 UI 연결을 정적 검토했다.
- C# 빌드와 게임 내 UI 확인은 실행하지 못했다. 따라서 컴파일 및 실제 표시 검증은 미완료다.

## 후속 확인
- 사용자 PC에서 `Build.bat`으로 빌드한다.
- 게임 내에서 오른쪽 검색어에 카테고리명을 입력해도 객체 결과가 이름/DefName 기준으로만 필터링되는지 확인한다.
- 왼쪽 카테고리 검색은 별도로 동작하고, 검색어를 지우면 기존 트리 접힘/펼침 상태가 복원되는지 확인한다.
