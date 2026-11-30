# 인수인계 #004 — 실제 Thing 배치 및 아이템 대량 생성 큐

- 날짜: 2026-11-30
- 유형: C# 구현 2차 — 지도 배치 연결
- 저장소: https://github.com/RimWorldLilly/RimWorldDebugTools
- 브랜치: main

## 사용자 요청

"계속해"

기존 1차 UI 구현에 실제 지도 배치 흐름을 연결했다. 선택한 객체를 맵 위에서 미리보고, 셀을 클릭해 완성된 객체를 직접 생성하도록 구현했다.

## 새로 추가한 파일

- `Source/Objects/SpawnRequest.cs`
  - 선택한 ThingDef, 재료, 총 수량을 배치 모드로 전달하는 immutable request 객체.
- `Source/Objects/ThingSpawnHandler.cs`
  - 맵 범위/안개 검사, `GenSpawn.CanSpawnAt`, MadeFromStuff 재료 유효성, PlaceWorker `AllowsPlacing` 검사를 수행한다.
  - ThingMaker로 완성 Thing을 만들고, faction을 가질 수 있는 객체는 플레이어 faction을 지정한다.
  - GenSpawn.Spawn으로 직접 스폰하고 PlaceWorker `PostPlace`를 호출한다.
- `Source/Placement/Designator_DebugPlace.cs`
  - RimWorld의 `Designator_Place`를 상속하는 사용자 정의 배치 도구.
  - `GhostDrawer.DrawGhostThing`를 직접 호출하여 구조물/아이템/식물의 프리뷰를 그린다. 바닐라 Designator_Place의 SelectedUpdate에는 `building` 프로퍼티를 직접 참조하는 경로가 있어, 모든 ThingDef에 공통으로 사용하지 않는다.
  - 셀 유효성 검사, 구조물 회전 단축키, PlaceWorker 프리뷰/검사, 반복 배치를 처리한다.
  - 아이템을 선택하면 SpawnBatchQueue를 시작한다.
  - 우클릭/Escape에 의한 Deselected 시 대기 중인 아이템 큐를 취소한다.
- `Source/Placement/SpawnBatchQueue.cs`
  - 아이템 수량을 `stackLimit` 이하의 스택으로 분할한다.
  - 프레임당 최대 8개 스택만 배치 시도한다.
  - `GenPlace.TryPlaceThing` Near 모드로 생성 위치 주변에 배치/스택 병합한다.
  - placedAction 콜백을 이용해 기존 스택에 부분 병합된 수량과 새로 놓인 수량을 실제 배치량에 반영한다.
  - 배치 공간이 부족하면 중단하고 실제 생성량/남은 수량을 알린다.
  - 플레이어가 배치 모드를 취소하면 생성량/남은 수량을 알린다.

## 수정한 파일

- `Source/UI/ObjectCreation/ObjectSettingsBar.cs`
  - 하단에 '배치' 버튼 추가.
  - 선택된 ThingDef, 재료 및 요청 수량을 페이지의 배치 콜백으로 전달.
- `Source/UI/ObjectCreation/ObjectCreationPage.cs`
  - 배치 콜백 전달.
- `Source/UI/MainTabWindow_DebugTools.cs`
  - 배치 클릭 시 MainTabWindow를 닫고 SpawnRequest를 만들어 Designator_DebugPlace 선택.
  - WorldRendererUtility 네임스페이스 import 추가.
- `Source/UI/ObjectCreation/ObjectCategoryProvider.cs`
  - abstract Thing class는 카탈로그에서 제외.
- `Build.bat`
  - `RIMWORLD_DIR` 환경 변수를 지정하면 기본 상대경로 대신 사용하도록 지원.
- `AI_CONTEXT.md`
  - 실제 아이템 배치 큐 구현 상태와 남은 작업 갱신.
- `docs/ARCHITECTURE.md`
  - Designator, SpawnRequest, ThingSpawnHandler, SpawnBatchQueue 구현 흐름과 파일 상태 갱신.

## 동작 흐름

1. 객체 생성 페이지에서 ThingDef와 재료/수량을 선택한다.
2. 하단 '배치' 버튼으로 메인 탭을 닫고 Designator_DebugPlace를 활성화한다.
3. 마우스 셀 위에 프리뷰를 그린다. 구조물은 회전 키를 사용할 수 있다.
4. 셀 클릭 시 구조물/식물은 유효성 및 PlaceWorker 검사 후 ThingMaker + GenSpawn으로 직접 생성한다.
5. 아이템은 SpawnBatchQueue가 총 수량을 stackLimit 이하로 나눠 Near 배치한다.
6. 배치 도구는 반복해서 사용할 수 있다. 우클릭/Escape로 종료하면 아이템 큐가 취소된다.

## 주요 안전 결정

- 구조물은 `GenSpawn.CanSpawnAt(..., canWipeEdifices: false)`로 기존 edifices를 덮는 배치를 사전에 차단한다.
- 실제 스폰은 WipeMode.Vanish를 사용한다. 이 동작의 구체적인 맵 결과는 반드시 게임에서 확인해야 한다.
- PlaceWorker의 AllowsPlacing/PostPlace를 호출한다.
- 아이템 Thing 하나의 stackCount는 stackLimit을 넘지 않는다.
- 아이템 큐는 프레임당 최대 8개 스택만 생성해 한 번의 셀 클릭에서 대량 객체를 일시에 만들지 않는다.
- 큐의 배치 콜백으로 부분 병합까지 계산하므로, 공간 부족 시 실제 생성 수량을 과장하지 않는다.
- 재료를 요구하는 아이템도 배치 시작 전 StuffDef의 유효성을 검사한다.

## 아직 미구현

- PawnKindDef/PawnGenerator 생명체 생성.
- TerrainDef 지형 배치.
- 기타 특수 Def 전용 생성기.
- 매우 큰 요청의 예상 스택 수 확인 대화상자 및 추가 안전 정책.
- 구조물/아이템의 세부 카테고리 트리.
- 다국어 keyed 번역.
- 실제 게임 내 실행 검증.

## 테스트 상태

- RimWorldLib의 1.7 소스를 확인하며 API를 대조했다.
  - `Designator_Place`
  - `DesignatorManager.Select/Deselect`
  - `GenSpawn.CanSpawnAt/Spawn`
  - `PlaceWorker.AllowsPlacing/PostPlace/DrawGhost`
  - `GenPlace.TryPlaceThing`의 placedAction callback 및 stack 병합 동작
  - `Thing.TryAbsorbStack`
- 컴파일: **실행하지 못함**. 현재 작업 컨테이너에 .NET SDK와 게임 DLL이 없다.
- 게임 테스트: **미실행**.
- 따라서 컴파일 성공이나 게임 내 정상 동작을 확인했다고 보고하지 않는다.

## 다음 작업

1. 사용자의 RimWorld 1.7 게임 폴더에서 Build.bat 실행 후 실제 컴파일 오류 해결.
2. 구조물/식물 배치 프리뷰와 스폰 결과, 회전/PlaceWorker, WipeMode.Vanish의 영향 테스트.
3. 아이템 stackLimit 경계, 부분 스택 병합, 여러 스택, 배치 공간 부족 및 취소 동작 테스트.
4. 큰 요청에 대한 예상 스택 수 확인/경고를 추가하고 현실적인 대량 생성 안전 정책 확정.
5. PawnKindDef와 TerrainDef 지원을 별도 생성 경로로 확장.
6. 이후 모든 구현 요청 시 AI_CONTEXT.md와 새 HANDOFF 문서를 함께 갱신.
