# HANDOFF 009 — 품질 선택 및 생성 적용

- 날짜: 2026-11-30
- 저장소: `RimWorldLilly/RimWorldDebugTools`
- 브랜치: `main`

## 사용자 요청

기관단총이나 의류 등 품질이 있는 장비를 선택해도 하단 속성 바에 품질 선택기가 없어 생성 전에 품질을 지정할 수 없었다.

## RimWorld 1.7 API 확인

- `ThingDef.HasComp(typeof(CompQuality))`로 해당 Def의 품질 컴포넌트 지원 여부를 확인한다.
- `CompQuality.SetQuality(QualityCategory, ArtGenerationContext?)`로 실제 품질을 설정한다.
- `QualityCategory` enum 값은 Awful, Poor, Normal, Good, Excellent, Masterwork, Legendary의 7단계다.
- `QualityCategory.GetLabel()` 확장 메서드로 현지화된 품질명을 표시한다.
- 기준 소스:
  - https://github.com/RimWorldLilly/RimWorldLib/blob/main/Assembly-CSharp/RimWorld/CompQuality.cs
  - https://github.com/RimWorldLilly/RimWorldLib/blob/main/Assembly-CSharp/RimWorld/QualityCategory.cs
  - https://github.com/RimWorldLilly/RimWorldLib/blob/main/Assembly-CSharp/RimWorld/QualityUtility.cs

## 구현

- 하단 설정 바에 품질 선택기를 추가했다. `ThingDef.HasComp(typeof(CompQuality))`가 true일 때만 보인다.
- 7단계 품질을 모두 선택할 수 있으며 기본 선택은 Normal이다.
- 다른 객체를 새로 선택하면 품질 설정을 Normal로 초기화한다.
- 품질은 nullable `QualityCategory?`로 `SpawnRequest`에 캡처한다.
- 구조물/식물 등 단일 객체 생성은 ThingMaker 직후, GenSpawn 전에 `CompQuality.SetQuality`를 호출한다.
- 아이템 대량 생성은 매 생성 스택마다 GenPlace 전에 품질을 적용한다. 이로써 품질이 서로 다른 기존 스택과 병합되는 문제를 피한다.
- CompQuality가 없는 Def에는 품질 메뉴가 나타나지 않고 품질값도 전달하지 않는다.

## 변경 파일

- `Source/UI/ObjectCreation/ObjectSettingsBar.cs`
- `Source/UI/ObjectCreation/ObjectCreationPage.cs`
- `Source/Objects/SpawnRequest.cs`
- `Source/Objects/ThingSpawnHandler.cs`
- `Source/Placement/SpawnBatchQueue.cs`
- `Source/Placement/Designator_DebugPlace.cs`
- `Source/UI/MainTabWindow_DebugTools.cs`
- `AI_CONTEXT.md`
- `docs/ARCHITECTURE.md`
- `docs/HANDOFF/2026-11-30-009-quality-selection.md`

## 검증 상태

- RimWorld 1.7 게임 소스에서 CompQuality, QualityCategory, QualityUtility API를 확인했다.
- 소스 호출 경로에 UI → Page → MainTabWindow → SpawnRequest → Designator → Handler/Queue로 품질값 전달을 추가했다.
- 실제 컴파일 및 게임 내 품질 표시/스택 병합 테스트는 아직 실행하지 않았다. 사용자 PC에서 Build.bat 재실행이 필요하다.
