# HANDOFF 008 — 카테고리 트리 지역변수 범위 오류 수정

- 날짜: 2026-11-30
- 저장소: `RimWorldLilly/RimWorldDebugTools`
- 브랜치: `main`

## 사용자 빌드 오류

`ObjectCategoryTree.cs`에서 다음 오류 4건이 보고되었다.

```
CS0103: 'oldFont' 이름이 현재 컨텍스트에 없습니다. (line 133)
CS0103: 'oldAnchor' 이름이 현재 컨텍스트에 없습니다. (line 134)
CS0103: 'oldFont' 이름이 현재 컨텍스트에 없습니다. (line 146)
CS0103: 'oldAnchor' 이름이 현재 컨텍스트에 없습니다. (line 147)
```

## 원인

`oldFont`와 `oldAnchor`를 `if (node.HasChildren)` 블록 내부에서 선언했지만,
이후 해당 if 블록 바깥에서 카테고리 라벨과 개수 텍스트의 상태를 저장/복구할 때
다시 사용했다. C# 지역변수의 lexical scope 때문에 바깥 블록에서는 식별할 수 없다.

## 수정

두 변수를 `if (node.HasChildren)` 이전, 행 렌더링을 담당하는 for-loop 블록 안으로 이동했다.

- 각 행 렌더링이 시작될 때 현재 `Text.Font` 및 `Text.Anchor`를 저장할 수 있게 했다.
- 펼침 화살표를 그린 뒤 원래 상태를 복원한다.
- 노드 이름/개수 텍스트 렌더링 전후에도 동일한 지역변수를 사용할 수 있게 했다.
- 카테고리 트리의 데이터/선택/접기 동작은 변경하지 않았다.

## 변경 파일

- `Source/UI/ObjectCreation/ObjectCategoryTree.cs`
- `AI_CONTEXT.md`
- `docs/ARCHITECTURE.md`
- `docs/HANDOFF/2026-11-30-008-category-tree-variable-scope.md`

## 검증 상태

- 오류 로그와 소스의 선언 위치를 대조해 원인을 확인했다.
- 변수 선언을 같은 for-loop 블록으로 이동해 네 사용 지점이 선언 범위 안에 있도록 수정했다.
- 이 환경에서는 .NET CLI와 RimWorld 1.7 DLL을 이용한 실제 컴파일을 수행하지 못했다.
- 사용자의 Build.bat 재실행 결과는 아직 확인되지 않았다.
