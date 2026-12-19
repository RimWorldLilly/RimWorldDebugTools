# AI_CONTEXT — RimWorldDebugTools

> 이 문서는 다른 AI나 개발자가 대화 기록 없이도 프로젝트 목적, 현재 상태, 확정된 설계, 작업 규칙을 파악하고 이어서 작업하기 위한 최신 인수인계 문서다. **새 작업 요청을 완료할 때마다 이 파일을 갱신한다.** 요청별 상세 내역은 `docs/HANDOFF/`에 날짜·순번별로 보관한다.

## 1. 프로젝트 기본 정보

- 저장소: https://github.com/RimWorldLilly/RimWorldDebugTools
- 게임: RimWorld 1.7 전용
- 모드 표시명: RimWorld Debug Tools
- Package ID(제안): `lilly.rimworlddebugtools`
- Assembly: `RimWorldDebugTools.dll`
- C# Namespace(제안): `Lilly.RimWorldDebugTools`
- 대상 프레임워크: `.NET 10 / net10.0`
- 기준 게임 소스: https://github.com/RimWorldLilly/RimWorldLib/tree/main/Assembly-CSharp
- 빌드 스타일 기준: https://github.com/RimWorldLilly/Cheat-Work/blob/main/Build.bat 및 `Source/CheatWork.csproj`

## 2. 프로젝트 목적

플레이 중인 **실제 맵 화면**에서 객체를 빠르게 검색·선택하고, 배치 전 속성을 지정한 뒤, 지정한 위치에 즉시 생성하는 디버그/관리 모드.

주요 사용 흐름:

1. 현재 맵 하단의 메인 버튼에서 '디버그'를 연다.
2. 전체 맵 작업 영역을 덮는 디버그 창에서 '객체 생성' 페이지를 연다.
3. 왼쪽 카테고리에서 종류를 선택하고, 오른쪽 그리드에서 객체를 선택한다.
4. 하단 설정 영역에서 필요한 재료 또는 아이템 수량을 설정한다.
5. '배치'를 눌러 맵으로 돌아가고, 유효한 셀을 클릭해 객체를 즉시 생성한다.

디버그 도구이므로 건설 청사진/프레임을 만드는 것이 아니라 완성된 객체를 즉시 생성하는 것을 기본 동작으로 한다.

## 3. 현재 상태 (2026-12-14)

- 저장소는 2026-11-30에 생성된 신규 저장소였으며, 기존 구현을 유지할 필요가 없어 새 설계로 시작했다.
- **C# 구현 1차(UI) 완료:** 모드 메타데이터, 메인 버튼 Def/Worker, 전체화면 MainTabWindow, 객체 카탈로그, 검색/그리드, 하단 재료/수량 설정, net10.0 프로젝트와 Build.bat을 추가했다.
- **C# 구현 2차(지도 배치) 완료:** 하단 '배치' 버튼, SpawnRequest, Designator_DebugPlace, ThingSpawnHandler, SpawnBatchQueue를 추가했다. 선택 객체의 프리뷰, 셀 유효성 검사, 완성된 Thing 직접 생성 및 반복 배치가 연결되었다.
- 현재 상위 카테고리는 구조물(Building), 아이템(Item), 식물(Plant)이다. 왼쪽은 접고 펼치는 계층형 트리이며, 구조물은 `DesignationCategoryDef`, 아이템과 식물은 `ThingCategoryDef`의 실제 부모/자식 트리를 따라 하위 분류를 만든다. 모든 노드는 자신과 하위 노드에 포함된 객체 수를 표시한다. 분류가 없는 객체는 `분류되지 않음`에 모은다. 로드된 ThingDef를 기준으로 다른 모드의 Def도 포함하며 추상 Thing 클래스는 제외한다.
- 접기/펼치기와 들여쓰기가 적용된 왼쪽 카테고리 트리(별도 세로 스크롤, 카테고리별 개수), 카테고리 전용 검색, 객체 전용 이름/DefName 검색을 구현했다. 객체 검색어가 있으면 현재 선택된 카테고리와 무관하게 구조물/아이템/식물 전체를 검색하고, 검색어가 비어 있을 때만 선택 카테고리의 항목을 표시한다. 카테고리 검색 입력은 빈 상태에서도 안내 문구와 테두리를 표시한다. 객체 타일 선택, 자동 줄바꿈, 그리드 세로 ScrollView, MadeFromStuff 재료 선택, `CompQuality`가 있는 객체의 품질 선택, stackLimit이 1보다 큰 아이템의 1~100,000,000 수량 UI도 구현했다.
- 구조물/식물은 `GenSpawn.CanSpawnAt` 및 PlaceWorker 검증 후 완성된 Thing을 직접 스폰한다. 구조물은 기본 회전 키를 지원한다. 아이템은 Near 배치로 stackLimit 이하 스택을 처리한다.
- 아이템 생성 큐는 프레임당 최대 8개 스택을 시도하고, 배치된 실제 수량을 추적한다. 공간 부족 시 남은 수량과 함께 중단하며 우클릭/Escape로 취소하면 생성량/남은 양을 보고한다.
- 전역 즐겨찾기: ThingDef.defName 목록을 모드 전역 ModSettings에 저장한다. 계층형 트리 맨 위에 ★ 즐겨찾기 필터가 있고, 각 객체 타일 별표로 등록/해제한다. 클릭 즉시 WriteSettings()로 저장한다.
- **폰 생성 페이지 구현:** 상단 탭에 폰 생성을 추가했다. 좌측에는 출처 모드별 폰 목록과 모드 검색, 우측에는 폰 검색/전체·월드 폰·고정 폰 필터/정사각형 미리보기 그리드를 배치한다. 기존 객체 생성과 텍스처 추출 페이지는 유지한다.
- 월드 폰은 Find.WorldPawns.AllPawnsAlive에서 읽고, kindDef.modContentPack 또는 종족 Def 소속 모드로 분류한다. 타일을 선택하면 동일 종족의 PawnKindDef를 선택하고 기존 월드 폰을 PawnGenerator.RedressPawn으로 재정비한 뒤 마우스 셀에 배치한다.
- 폰 타일은 실제 Pawn 초상화를 96px 기준 PNG로 만들어 Config/RimWorldDebugTools/PawnTileCache에 저장한다. 이후 실행에서 디스크 PNG와 메타데이터가 유효하면 Pawn을 다시 렌더링하지 않는다.
- 폰 생성 페이지 진입 시 폰 카탈로그의 전체 항목을 프리로드 큐에 넣는다. 디스크 PNG 캐시 적중은 Repaint당 최대 8개씩 처리하고, 캐시 미스/무효 썸네일의 새 Pawn 렌더링/PNG 생성은 작업 간 최소 0.08초 간격으로 한 건씩 수행한다. 처리 전에는 Def 아이콘을 표시한다.
- 메모리 Texture2D는 폰 생성 페이지/디버그 창이 열려 있는 동안 개수 제한 없이 유지한다. Def/외형 서명 및 원본 텍스처 파일 길이/UTC 수정 시각을 재검증하고, 변경된 항목만 PNG를 다시 만든다.
- Fixed Pawn Generate는 선택 연동이다. About.xml에 loadAfter만 선언하며 필수 의존성이나 DLL 컴파일 참조는 추가하지 않았다. 런타임 리플렉션으로 FixedPawnDef를 탐색하고 원본 GenerateFixedPawnWithDef를 호출한다. 모드가 없으면 월드 폰 기능만 표시한다.
- 고정 폰 PNG 캐시가 없거나 무효할 때만 GenerateFixedPawnWithDef(def, false)를 호출한다. 임시 Pawn 캐시 상한은 1개이며 CurPawnDef의 이전 값을 복원한다. 모드에서 생성한 미리보기 Pawn만 캐시 제거 시 파괴하고 Unique 폰이 이미 등록되어 있으면 기존 폰을 사용한다.
- **미구현:** TerrainDef 지형, 기타 특수 생성기, 예상 스택 대량 확인 대화상자, 다국어 keyed 번역, 게임 내 UI/생성 테스트.
- 컴파일 및 게임 실행 검증은 아직 하지 않았다. 이 작업 환경에는 `dotnet` CLI와 RimWorld 설치 DLL이 없어 컴파일을 실행할 수 없었다. 사용자의 게임 환경에서 Build.bat 실행이 필요하다.
- 사용자 환경의 첫 빌드에서 `Designator_DebugPlace.cs`에 `CS0104` 이름 충돌 오류가 보고되었다. `Lilly.RimWorldDebugTools.Objects.SpawnRequest`와 `RimWorld.SpawnRequest`가 충돌한 것으로, 모드 타입을 `ModSpawnRequest` 별칭으로 명시해 수정했으며 수정 후 재빌드 결과는 아직 확인되지 않았다.
- 두 번째 사용자 빌드에서 확인된 9개 오류는 `Verse.UI`/모드 UI 네임스페이스 이름 가림, `ThingSpawnHandler` 네임스페이스 누락, MainTabWindow의 SpawnRequest 충돌, `Verse.Sound` 확장 메서드 네임스페이스 누락이었다. `Verse.UI` 완전 수식, `ModSpawnRequest` 별칭, Objects/Verse.Sound using을 반영했다. 수정 후 컴파일은 아직 확인되지 않았다.
- 이번 구현 기록: `docs/HANDOFF/2026-11-30-005-spawnrequest-name-collision.md`
- 이번 빌드 오류 수정 기록: `docs/HANDOFF/2026-11-30-006-namespace-and-extension-errors.md`
- 이번 카테고리 트리 구현 기록: `docs/HANDOFF/2026-11-30-007-hierarchical-category-tree.md`
- 카테고리 트리 첫 빌드에서 `ObjectCategoryTree.cs`의 `oldFont`/`oldAnchor` 지역변수 범위 오류(CS0103 4건)가 보고되었다. 두 변수를 행 단위 블록에서 선언하도록 옮겼으며, 수정 후 재빌드는 아직 확인되지 않았다.
- 이번 변수 범위 수정 기록: `docs/HANDOFF/2026-11-30-008-category-tree-variable-scope.md`
- 무기/의류 등 `CompQuality`가 있는 Def에 품질 선택 UI를 추가하고, 선택한 `QualityCategory`를 SpawnRequest에 담아 단일 객체/아이템 배치 큐의 모든 스택 생성 시 `CompQuality.SetQuality`로 적용했다. 품질 미지원 Def에는 품질 UI/값을 전달하지 않는다.
- 이번 품질 선택 구현 기록: `docs/HANDOFF/2026-11-30-009-quality-selection.md`
- 카테고리 패널 폭을 기존의 2/3(약 13.3%)로 줄이고 `모두 펼치기`/`모두 접기` 버튼을 추가했다. 모두 접을 때는 선택 노드가 숨겨지지 않도록 해당 상위 그룹을 선택한다.
- 이번 카테고리 패널 폭/전체 펼침·접힘 기록: `docs/HANDOFF/2026-11-30-010-category-panel-controls.md`
- 아이템 선택/카테고리 변경/검색 결과 변경 시 수량이 1로 초기화되던 동작을 제거했다. 수량과 숫자 입력 버퍼를 `ObjectCreationPage`의 static 세션 상태로 옮겨 객체 선택 변경 및 디버그 창 재개방 후에도 게임 프로세스가 실행 중인 동안 유지한다. 품질과 재료는 객체별 호환성이 달라 기존처럼 새 객체 선택 시 초기화/기본 재료 재선택한다.
- 이번 세션 수량 유지 수정 기록: `docs/HANDOFF/2026-11-30-012-session-stack-count-persistence.md`

## 4. 확정된 UI 요구사항

- 버튼은 플레이 중인 맵이 있을 때만 하단 메인 버튼 영역에 표시한다. 메인 메뉴·세계지도에는 표시하지 않는다.
- 버튼을 누르면 전체화면 디버그 창을 연다.
- 별도의 창 제목은 표시하지 않는다.
- 창 내부 상단에는 객체 생성, 폰 생성, 텍스처 추출 탭을 둔다. 기본 선택은 객체 생성이다.
- 텍스처 추출 탭은 상단 검색(텍스처 이름/경로/모드명), 가변 열 바둑판 목록, 항목별 체크박스, 필터된 항목 전체 체크/해제, 선택 항목 PNG 추출 버튼을 제공한다. 목록은 별도 세로 스크롤 영역이며 검색/하단 작업 바는 고정한다. 타일에는 미리보기, 이름, 해상도를 표시한다.
- 추출 경로는 게임 안의 폴더 탐색 창으로 지정한다. Windows Forms 등 OS 종속 UI 라이브러리를 추가하지 않는다. 추출은 선택 항목을 한 장씩 처리하고 진행률/성공/실패를 표시한다.
- 탭 아래는 페이지 영역이다.
- 객체 생성 페이지 왼쪽 카테고리 트리는 페이지 콘텐츠 너비의 약 2/15(13.3%, 기존 20% 폭의 2/3), 오른쪽 객체 영역은 약 13/15(86.7%)를 사용한다.
- 왼쪽은 접고 펼칠 수 있는 계층형 객체 카테고리 트리이며 `모두 펼치기`/`모두 접기` 조작을 제공한다. 최상단에는 ★ 즐겨찾기 필터를 두고, 객체 타일 별표로 등록/해제한다. 즐겨찾기는 모드 전역 설정에 저장한다. 오른쪽은 선택한 노드와 그 하위 분류에 속한 객체 그리드다. 각 카테고리 행에 포함 객체 수를 표시하고, 좌우 영역은 각각 독립적으로 세로 스크롤한다.
- 객체 생성 탭의 카테고리는 구조물/아이템/식물이다. 생명체는 별도의 폰 생성 탭에서 PawnKindDef 및 선택적 Fixed Pawn Generate 경로로 처리한다. 지형과 기타 특수 객체는 미구현이다.
- 객체 목록은 바둑판형(행·열) 그리드로 배치한다. 타일은 60×60 픽셀 정사각형이며, 왼쪽에서 오른쪽으로 채운 뒤 가용 너비 끝에 도달하면 다음 행으로 자동 줄바꿈한다. 아이콘과 이름을 표시하며 아이콘이 없으면 빈 아이콘 영역으로 처리한다.
- 객체 그리드 영역만 세로 스크롤 가능하게 한다. 검색 입력란은 그리드 위에 고정하고, 하단 설정 바도 고정한다. 스크롤하면 그리드 내부의 다음 행들을 볼 수 있어야 한다. 가로 스크롤은 사용하지 않고 현재 너비에 맞춰 열 수를 계산한다.
- 오른쪽 객체 패널 상단의 `항목 검색` 입력란은 객체 Label/DefName만 검색하고 카테고리명은 검색하지 않는다. 검색어가 있으면 현재 선택 카테고리 조건을 적용하지 않고 구조물/아이템/식물 전체의 항목을 검색한다. 검색어가 비어 있으면 선택한 카테고리와 하위 항목만 표시한다.
- 왼쪽 카테고리 목록 위에는 카테고리 Label만 검색하는 전용 입력란을 둔다. 두 검색 입력란과 검색 상태는 서로 독립적으로 유지한다.
- 페이지 맨 아래에는 선택 객체의 설정 한 줄을 둔다.
- 구조물 또는 기타 BuildableDef 중 `MadeFromStuff == true`인 객체만 재료 선택기를 표시한다.
- 아이템 중 `stackLimit > 1`인 객체만 수량 슬라이더와 숫자 입력을 표시한다. 범위는 1~100,000,000이다.
- 현재 수량 컨트롤은 UI와 ThingDef 아이템의 실제 대량 배치 큐까지 연결되어 있다. 요청 수량은 객체/카테고리 선택이 바뀌어도 유지되며, 게임 프로세스가 실행 중인 동안 static 세션 상태로 보존된다. 단, Pawn/지형/특수 객체는 별도 생성 처리기가 없어 아직 지원하지 않는다.

## 5. 게임 API에서 확인한 설계 근거

기준 소스는 위 RimWorldLib 저장소의 Assembly-CSharp 디컴파일 소스다.

- `RimWorld/MainButtonDef.cs`: `workerClass`, `tabWindowClass`, `order`, `buttonVisible`, `validWithoutMap` 등을 제공한다.
- `RimWorld/MainButtonWorker.cs`: 기본 `Visible`은 지도 존재 여부를 필터링하지 않는다. 따라서 월드맵에서 버튼 자체를 숨기려면 사용자 정의 Worker의 `Visible`에서 `Find.CurrentMap != null`, `ProgramState.Playing`, `!WorldRendererUtility.WorldSelected`를 확인한다.
- `RimWorld/MainTabWindow.cs`: 메인 탭 창은 하단 35px 메인 버튼 바 위에 배치된다. `RequestedTabSize`를 화면 크기에 맞추면 맵 작업 영역 전체를 덮을 수 있다.
- `Verse/BuildableDef.cs`: `MadeFromStuff`는 `stuffCategories`로 판단한다.
- `RimWorld/GenStuff.cs`: `AllowedStuffsFor`와 `DefaultStuffFor`를 통해 객체에 허용된 재료를 구할 수 있다.
- `Verse/ThingMaker.cs`: `ThingMaker.MakeThing(def, stuff)`로 Thing을 만들며, 필수 재료가 없으면 기본 재료를 대입한다.
- `Verse/GenSpawn.cs`: `GenSpawn.Spawn`으로 지도에 Thing을 즉시 스폰한다.
- `Verse/GenPlace.cs`: 아이템은 `GenPlace.TryPlaceThing`을 이용해 지정 위치 주변에 배치하고 기존 스택과 합칠 수 있다.
- `Verse/Thing.cs`: 맵 스폰 시 `stackCount > def.stackLimit`이면 초과분을 잘라낸다. 1억을 단일 Thing의 stackCount로 설정하면 안 된다.
- `Verse/ModContentPack.cs`와 `Verse/ModContentHolder.cs`: 활성 모드의 Texture2D contentList와 AssetBundle 목록/에셋 이름을 제공한다. 파일 기반 텍스처는 contentList에서 원본 상대 경로와 함께 수집하고, AssetBundle 항목은 Textures 경로 이름만 인덱싱한 뒤 실제 타일 표시/추출 시 지연 로드한다.
- Unity `Resources.FindObjectsOfTypeAll<Texture2D>()`: 모드 콘텐츠 목록에 연결되지 않았지만 현재 메모리에 올라온 런타임 텍스처를 보조적으로 수집한다. 이 항목은 원본 파일 경로를 복원할 수 없으므로 Runtime 출처로 표시한다.
- `Verse/Designator.cs`, `Verse/DesignatorManager.cs`, `RimWorld/Designator_Place.cs`: 선택된 배치 도구가 마우스 셀, 고스트 프리뷰, 셀 유효성 및 단일 셀 클릭을 처리하는 기본 구조다.

## 6. 목표 코드 구조

```
About/
  About.xml
Defs/
  MainButtonDefs/
    Lilly_DebugTools.xml
1.7/
  Assemblies/
Source/
  RimWorldDebugTools.csproj
  ModEntry.cs
  DebugToolsSettings.cs
  UI/
    MainButtonWorker_DebugTools.cs
    MainTabWindow_DebugTools.cs
    PawnGeneration/
      PawnGenerationPage.cs
      FixedPawnOptionalApi (PawnGenerationPage.cs 내부 리플렉션 어댑터)
    ObjectCreation/
      ObjectCreationPage.cs
      ObjectCategoryProvider.cs
      ObjectCategoryNode.cs
      ObjectCategoryTree.cs
      ObjectEntry.cs
      ObjectGrid.cs
      ObjectSettingsBar.cs
    TextureExtraction/
      TextureExtractionPage.cs
      TextureCatalog.cs
      TextureEntry.cs
      TextureFolderPickerWindow.cs
      TextureExportProgressWindow.cs
  Objects/
    IObjectProvider.cs
    ObjectCatalog.cs
    SpawnRequest.cs
    IObjectSpawnHandler.cs
    ThingSpawnHandler.cs
    PawnSpawnHandler.cs
  Placement/
    Designator_DebugPlace.cs
    SpawnBatchQueue.cs
    SpawnValidation.cs
Languages/
  English/Keyed/
  Korean/Keyed/
docs/
  ARCHITECTURE.md
  HANDOFF/
    YYYY-MM-DD-NNN-<topic>.md
Build.bat
AI_CONTEXT.md
```

이 구조는 설계 기준이다. 구현 중 실제 API와 필요성에 맞게 파일을 합치거나 분리할 수 있지만 UI, 객체 검색, 생성, 배치의 책임은 서로 분리한다.

## 7. 카테고리 및 객체 검색 기준

왼쪽 목록은 하드코딩된 객체 목록 대신 게임 Def 데이터에서 동적으로 구성한다.

- **현재 구현:** 상위 그룹은 구조물 `ThingDef.category == ThingCategory.Building`, 아이템 `ThingDef.category == ThingCategory.Item`, 식물 `ThingDef.category == ThingCategory.Plant`로 나눈다. 구조물 하위는 해당 ThingDef의 `designationCategory`를 기준으로 `DesignationCategoryDef` 목록을 만든다. 아이템과 식물 하위는 `ThingCategoryDef.parent`, `childCategories`, `childThingDefs`를 따라 실제 게임 카테고리 트리를 재귀 구성한다. 각 노드의 항목 수는 하위 카테고리를 포함한 고유 ThingDef 수이며, 미분류 항목은 `분류되지 않음` 노드에 둔다.
- 생명체: 아직 구현하지 않았다. `PawnKindDef`를 별도 객체 유형으로 취급하고 `PawnGenerator` 계열 API로 생성한다. 일반 `ThingMaker.MakeThing`으로 Pawn을 생성하지 않는다.
- 식물: 현재 구현되어 있으며 `ThingDef.category == ThingCategory.Plant`를 사용한다.
- 기타: 아직 구현하지 않았다. 맵에 안전하게 스폰할 수 있는 나머지 ThingDef를 전용 생성 처리기가 준비된 뒤 별도 그룹으로 제공한다.
- 지형(TerrainDef)은 ThingDef와 생성 방식이 다르므로 추후 별도 객체 유형/배치 처리기로 추가한다.

모드가 추가한 Def도 로드된 DefDatabase를 기준으로 자동 검색되도록 한다. 스폰할 수 없는 이펙트/투사체 등은 일반 지도 객체 목록에 무조건 노출하지 말고 타입별 생성 가능성을 검증한다.

## 8. 생성 및 수량 안전 규칙

- 재료가 필요한 객체는 `BuildableDef.MadeFromStuff`를 기준으로 판단하고 `GenStuff.AllowedStuffsFor` 결과만 선택지에 넣는다.
- 구조물은 배치 유효성 및 PlaceWorker 조건을 확인한 후 완성된 Thing을 직접 스폰한다. 청사진/건설 프레임으로 바꾸지 않는다.
- 아이템 수량 입력의 의미는 '이번 배치 작업으로 생성할 총 단위 수'다.
- 각 생성 Thing의 `stackCount`는 반드시 `ThingDef.stackLimit` 이하로 유지한다.
- 다량 생성은 단일 GUI 이벤트에서 수십만~백만 개 Thing을 생성하지 않는다. 스택 단위로 큐에 넣고 제한된 수량씩 처리하며 취소와 진행 상태를 제공한다.
- 주변에 배치 공간이 부족하면 생성 가능한 만큼만 완료하고 실제 생성량/남은 수량을 알려준다. 맵 수용량을 넘는다고 무한 반복하거나 게임을 정지시키지 않는다.
- 큰 수량을 실행하기 전 예상 스택 수를 알려주고, 대량 생성은 확인을 받는다.
- 현재 아이템 생성 큐는 프레임당 최대 8개 스택을 처리한다. 각 스택은 `min(remainingCount, stackLimit)`으로 만든다.
- `GenPlace.TryPlaceThing`의 placedAction 콜백으로 기존 스택에 병합된 수량까지 집계해 실제 생성량을 계산한다.
- 큐는 공간 부족 시 남은 수량을 보고하고 중단한다. 우클릭/Escape로 Designator가 해제되면 이미 생성한 수량과 남은 수량을 보고하고 취소한다.
- 큰 수량 생성 전 예상 스택 수를 보여 주는 확인 대화상자는 아직 구현하지 않았다.

## 9. 배치 UX

**구현 상태: 기본 ThingDef 배치 코드 완료, 실제 게임 검증 미완료.**

- '배치'를 누르면 디버그 메인 탭을 닫고 `Designator_DebugPlace`를 `Find.DesignatorManager.Select`로 선택한다.
- `Designator_DebugPlace`는 `Designator_Place`를 상속하고, 기본 구조물 전용 SelectedUpdate 프리뷰 대신 ThingDef 공통 `GhostDrawer.DrawGhostThing` 프리뷰를 직접 그린다.
- 유효한 셀을 클릭하면 구조물/식물을 ThingMaker + GenSpawn으로 즉시 생성한다. 청사진/건설 프레임은 생성하지 않는다.
- 구조물의 회전 단축키, GenSpawn.CanSpawnAt 및 PlaceWorker.AllowsPlacing/PostPlace 호출을 적용한다.
- 아이템은 SpawnBatchQueue가 GenPlace.TryPlaceThing(Near)으로 배치한다. 각 생성 스택의 수량은 stackLimit 이하이고, 프레임당 최대 8개 스택을 처리한다.
- 배치 모드는 반복 배치를 허용한다. 우클릭/Escape로 해제 시 진행 중인 아이템 큐를 취소하고 결과를 보고한다.
- 실제 맵에서 프리뷰, 회전, PlaceWorker, WipeMode 및 대량 스택 동작은 아직 테스트하지 않았다.

## 10. 빌드 원칙

- .NET SDK 10, `net10.0`.
- 출력: `1.7/Assemblies/RimWorldDebugTools.dll`.
- 프로젝트 파일: `Source/RimWorldDebugTools.csproj`; 빌드 스크립트: 저장소 루트의 `Build.bat`.
- 기본 게임 경로는 모드 폴더에서 두 단계 위(`RimWorld\Mods\<Mod>\..\..\`)로 찾고, 필요하면 `RIMWORLD_DIR` 또는 MSBuild `GameRoot` 속성으로 재정의한다.
- 기준 참조는 RimWorld 1.7의 `Assembly-CSharp.dll`, `UnityStubs.dll`. 1.7에서 존재하지 않는 `UnityEngine.CoreModule.dll`을 참조하지 않는다.
- 사용자가 제공한 Cheat Work 프로젝트는 `net10.0`, Assembly-CSharp + UnityStubs 참조, `dotnet build` 방식이다. 이 프로젝트는 초기 기능에 Harmony 패치가 필요하지 않으므로 Harmony를 필수 의존성으로 추가하지 않는다.
- 게임 DLL 및 Harmony DLL을 모드 폴더로 복사/배포하지 않는다.
- 빌드 스크립트는 빌드 전 필요한 DLL 경로를 확인하고, 실제 빌드 오류 코드를 반환한다.

## 11. 작업 규칙

1. 사용자의 요구사항을 우선한다. UI/동작을 임의로 바꾸기 전에 근거와 영향부터 설명한다.
2. RimWorld 1.7 API는 `RimWorldLilly/RimWorldLib` 소스 또는 설치된 1.7 DLL을 확인하고 사용한다. 구버전 Unity/1.6 API를 그대로 가져오지 않는다.
3. 빌드/실행 검증을 하지 않았다면 성공했다고 쓰지 않는다. 검증한 항목과 미검증 항목을 분리해 기록한다.
4. 각 요청 종료 시 `AI_CONTEXT.md`를 현재 상태로 갱신하고, `docs/HANDOFF/YYYY-MM-DD-NNN-<topic>.md` 파일을 추가한다.
5. 변경한 파일, 주요 설계 결정, 빌드/테스트 결과, 남은 작업을 인수인계 문서에 기록한다.
6. 코드 작업 전에는 관련 게임 소스의 실제 시그니처를 확인한다. API 추측으로 코드를 작성하지 않는다.

## 12. 다음 작업

1. 사용자 PC의 RimWorld 1.7 설치 환경에서 Build.bat을 실행해 컴파일 오류를 수정하고, 새 1.7/Assemblies/RimWorldDebugTools.dll을 생성한다.
2. 실제 게임에서 버튼 표시 조건, 전체화면 UI, 세 탭 전환, 폰 타일 초상화, 월드 폰 재정비/배치, FPG 설치/미설치 상태의 동작을 검증한다. 객체 생성 페이지의 아이콘 없는 Def, 재료 선택, 구조물/식물 프리뷰와 직접 생성, 회전, PlaceWorker도 검증한다.
3. 폰 미리보기 캐시의 상한/정리, Unique 고정 폰 재사용과 배치, 아이템 1개/stackLimit 경계/다중 스택/부분 병합/공간 부족/Escape 취소를 테스트한다.
4. 예상 스택 수가 큰 요청에 대한 확인 대화상자 및 안전 상한/경고 정책을 추가한다.
5. TerrainDef 지형과 기타 특수 객체의 전용 Provider/Handler를 추가한다. PawnKindDef 및 선택적 Fixed Pawn Generate 목록은 PawnGenerationPage에서 구현했다.
6. 다국어 keyed 번역과 독립된 객체/카테고리 검색 입력의 게임 내 표시·사용성을 검증한다. 카테고리 검색 결과에는 일치 노드와 상위 경로만 표시하고, 검색어 삭제 시 원래 트리 접힘/펼침 상태가 복원되는지 확인한다.
7. 이후 모든 구현 요청에서도 AI_CONTEXT.md와 새 HANDOFF 문서를 함께 갱신한다.


## 최근 변경 (2026-11-30)

- **이전 구현 기록(현재는 대체됨):** 처음에는 공용 검색 입력을 카테고리 트리에도 연결하고, 선택 카테고리 안에서 객체를 검색했다. 2026-12-01부터 입력칸을 분리했으며, 2026-12-02부터 객체 검색어가 있을 때는 카테고리 선택 조건을 무시하고 전체 루트 항목을 검색한다.
- 빌드 및 게임 내 검색 동작 검증은 아직 실행하지 않았다.


## 최근 변경 (2026-12-01)

- 오른쪽 객체 검색과 왼쪽 카테고리 검색을 분리했다. 오른쪽 검색은 객체 Label/DefName만 대상으로 하며, 검색어 입력 중에는 선택된 카테고리 조건을 해제하고 구조물/아이템/식물 전체에서 검색한다. 검색어가 비어 있으면 기존 카테고리 탐색 결과를 표시한다.
- 왼쪽 카테고리 패널의 제목 아래, 펼치기/접기 버튼과 트리 목록 위에 별도 검색 입력란을 추가했다. 이 입력란은 카테고리 Label만 필터링한다.
- 두 검색어를 별도 필드로 유지하며, 객체 검색 변경은 카테고리 스크롤 위치를 건드리지 않고 카테고리 검색 변경만 카테고리 스크롤을 맨 위로 이동시킨다.
- C# 빌드 및 게임 내 UI 검증은 아직 실행하지 않았다.


## 최근 변경 (2026-12-02)

- 객체 검색 결과가 현재 선택된 카테고리의 Entries에만 제한되던 문제를 수정했다. 객체 검색어가 비어 있지 않으면 RootNodes 전체의 항목을 모아 Label/DefName으로 검색한다. 카테고리 선택은 객체 검색 결과를 제한하지 않는다.
- 객체 검색어가 비어 있을 때만 현재 선택 카테고리와 하위 노드의 항목을 그리드에 표시한다.
- 왼쪽 카테고리 검색 입력에 별도 캡션, 어두운 배경, 테두리, 빈 상태 안내 문구를 추가하고 버튼/트리의 y 좌표를 아래로 조정했다.
- 빌드 및 실제 게임 UI 표시 검증은 아직 실행하지 않았다.


## 최근 변경 (2026-12-07)

- 전역 즐겨찾기를 추가했다. DebugToolsSettings : ModSettings가 ThingDef.defName 목록을 모드 설정에 보관하고, 각 변경 직후 Mod.WriteSettings()로 저장한다. 즐겨찾기는 월드/세이브 데이터가 아닌 모드 전역 설정이다.
- 계층형 카테고리 트리 최상단에 ★ 즐겨찾기 노드를 추가했다. 선택하면 등록된 로드된 객체만 그리드에 표시하며 기존 구조물/아이템/식물 계층은 유지한다.
- 객체 타일 오른쪽 위의 ★/☆ 토글은 타일 선택과 분리한다. 즐겨찾기 노드를 선택한 상태에서 토글하면 노드 항목과 개수를 즉시 갱신한다.
- 컴파일 및 게임 내 검증은 실행하지 않았다. 사용자 환경에서 Build.bat과 세이브/월드 간 유지 여부 확인이 필요하다.

- About.xml에는 modClass 필드를 추가하지 않는다. RimWorld 1.7의 LoadedModManager.CreateModClasses()가 로드된 모드 어셈블리에서 Verse.Mod 하위 클래스를 자동 검색하고 해당 ModContentPack으로 인스턴스화한다. ModSettings는 이 Mod 인스턴스의 GetSettings/WriteSettings 경로를 사용한다.


## 최근 변경 (2026-12-13)

- **텍스처 추출 탭 구현:** 상단에 객체 생성/텍스처 추출 페이지 탭을 추가했다. 기존 객체 생성 화면과 전체화면 레이아웃/탭 바를 공유한다.
- **텍스처 카탈로그:** 활성 ModContentPack의 Texture2D contentList, AssetBundle의 Textures 경로 에셋, Unity Resources에 현재 존재하는 나머지 Texture2D를 수집한다. AssetBundle 텍스처는 카탈로그 검색/정렬 중 메모리에 전부 올리지 않고, 화면에 보이는 타일이나 추출 시 지연 로드한다.
- **검색/선택 UI:** 이름·파일 경로·모드 이름·PackageId 부분 검색, 개별 타일 체크, 현재 필터 결과 전체 체크/해제, 선택 개수 표시, 검색 결과 개수, 목록 새로고침을 제공한다. 목록은 가변 열 그리드이며 보이는 행만 그린다.
- **PNG 추출:** 게임 내 폴더 탐색 창으로 저장 폴더를 선택한다. 모드별 하위 폴더와 텍스처 상대 경로를 보존한다. 읽기 불가능한 텍스처를 처리하기 위해 RenderTexture로 복사 후 ReadPixels/EncodeToPNG를 수행한다. 프레임당 한 장씩 처리하며 성공/실패 개수를 표시한다.
- **범위 및 제한:** 실제 게임에서 현재 활성 상태인 모드/번들과 Unity 메모리에 올라온 텍스처가 대상이다. 현재 로드되지 않은 비활성 모드의 파일이나 모든 원본 파일 시스템 텍스처를 목록화하는 기능은 아니다. Runtime 항목은 알려진 원본 파일 경로가 없을 수 있다.
- **검증 상태:** GitHub 소스 반영 완료 전/후 모두 이 실행 환경에서 RimWorld 1.7 DLL과 dotnet CLI를 이용한 컴파일 및 게임 내 실행 테스트는 수행하지 못했다. 사용자의 1.7 설치에서 Build.bat 빌드, 탭 전환, 검색/체크, PNG 출력/알파/색상/방향 확인이 필요하다.


## 최근 변경 (2026-12-14)

- 폰 생성 탭을 추가했다. 기존 객체 생성 및 텍스처 추출 탭을 유지하면서 세 페이지를 연결했다.
- 좌측 모드 목록은 월드 폰의 PawnKindDef/종족 ThingDef 소속 모드와 고정 폰 Def 소속 모드를 그룹화한다. 우측에는 폰 검색, 전체/월드/고정 필터, 정사각형 초상화 타일이 있다.
- 월드 폰은 Find.WorldPawns.AllPawnsAlive에서 읽는다. 선택 후 같은 race의 PawnKindDef를 선택할 수 있으며 PawnGenerator.RedressPawn과 GenSpawn.Spawn으로 기존 Pawn을 현재 맵에 배치한다.
- 0.2.140부터 폰 타일은 실제 초상화를 PNG로 디스크 캐시한다. 캐시 유효성은 Pawn/Def 외형 서명과 렌더 트리 그래픽 경로별 활성 모드 텍스처 파일 크기/수정 시각으로 확인한다. 메모리에는 최근 64개만 유지하고 화면에 보이는 타일을 Repaint당 최대 한 개, 작업 사이 최소 0.08초 간격으로 처리한다.
- Fixed Pawn Generate는 About.xml의 loadAfter만 사용한다. 필수 modDependencies와 csproj DLL 참조는 없다. 런타임 리플렉션으로 FPG Def와 생성 유틸리티를 조회한다.
- 고정 폰 미리보기 Pawn은 PNG 캐시 미스 시에만 생성하며 임시 Pawn 캐시 상한은 1개다. Unique 폰의 기존 등록 개체가 있으면 재사용하며, CurPawnDef의 이전 값을 복구한다.
- 빌드와 인게임 테스트는 수행하지 않았다. 기존 추적 DLL은 새 소스의 Build.bat 재실행 전까지 업데이트되지 않는다.


## 최근 변경 (2026-12-16) — 폰 생성 페이지 긴급 성능 완화

- 사용자가 폰 생성 페이지 진입 직후 게임을 플레이할 수 없을 정도의 랙을 보고했다.
- 모든 타일에서 동기식 PortraitsCache.Get과 고정 Pawn 생성이 반복되던 경로를 제거했다. 후속 0.2.140에서 실제 초상화를 영구 PNG 캐시로 저장하고, 가시 타일당 Repaint당 최대 한 개, 작업 사이 최소 0.08초 간격으로 순차 생성하도록 개선했다.
- 예전 "선택 폰 실물 초상화" 체크박스는 제거했으며, 타일과 하단 선택 미리보기가 같은 PNG 캐시를 공유한다.
- 고정 폰 임시 미리보기 캐시는 최대 1개로 낮췄다. 새 항목 선택 시 이전 임시 미리보기는 바로 정리한다.
- DrawSelectionFooter에서 매 Repaint마다 전체 폰 목록을 FirstOrDefault로 선형 탐색하던 부분을 selectedEntry 필드로 바꿨다. 모드 패널의 전체 항목 수도 매 Repaint 전체 순회 대신 사전 생성된 ModGroup.Count 합계를 사용한다.
- 나머지 객체 생성, 폰 검색/필터, 월드 폰 배치, 선택적 FPG 연결, 텍스처 추출 탭은 유지한다.
- 컴파일/인게임 검증은 아직 수행하지 않았다. 긴급 적용 후 사용자 환경에서 Build.bat 실행 및 프레임/VRAM 확인이 필요하다.


## 최근 변경 (2026-12-16) — 폰 타일 영구 PNG 캐시 (v0.2.140)

- 새 파일: `Source/UI/PawnGeneration/PawnTileImageCache.cs`.
- 캐시 위치: `GenFilePaths.ConfigFolderPath/RimWorldDebugTools/PawnTileCache`. 폰 Entry 키의 SHA-256 해시를 파일명으로 사용하고 `.png`와 `.meta`를 쌍으로 저장한다.
- 월드 폰 캐시 서명은 ThingID, 종족/종류 Def, 체형/머리/헤어/수염/문신, 헤어/피부/폰 색상, 착용 의류/재료/색상, 유전자, hediff와 회전 모드를 포함한다. Def의 시각 관련 필드와 중첩 GraphicData/RaceProperties 값도 서명에 포함한다.
- 고정 폰 캐시 서명은 FixedPawnDef, PawnKindDef, 종족 Def의 식별자와 시각 관련 필드를 포함한다. 캐시 미스에서만 임시 Pawn을 생성한다.
- 메타데이터에는 PawnRenderTree의 Graphic.path/maskPath 목록과 활성 모드에서 선택된 텍스처 파일의 길이/UTC 수정 시각을 기록한다. 캐시 읽을 때 현재 Def 서명과 파일 상태를 다시 계산하여 하나라도 바뀌면 새 PNG를 만든다.
- 기본 미리보기는 게임의 PortraitsCache 결과를 PNG로 인코딩한다. 디스크 PNG는 재실행 후에도 재사용하며, 메모리에는 폰 생성 페이지 세션 동안 전체 로드 항목을 유지한다.
- 폰 생성 페이지를 열면 전체 폰 카탈로그 항목을 큐에 넣는다. 캐시 적중 PNG는 Repaint당 최대 8개를 로드하고, 새 PNG 렌더링은 작업 간 최소 0.08초 간격으로 한 개씩 생성한다. 타일/하단 선택 미리보기는 같은 Texture2D를 공유한다.
- 폰 탭에서 다른 내부 탭으로 이동하면 큐 처리는 멈추지만 메모리는 유지한다. 디버그 창 자체가 닫힌 뒤 60초가 지나면 자동 발견되는 GameComponent가 GameComponentUpdate에서 전체 Texture2D를 파괴하고 메모리 맵을 비운다. 60초 이내 다시 폰 페이지를 열면 해제 타이머를 취소하고 저장된 PNG/Def 서명을 확인해 재사용한다.
- 컴파일 및 인게임 테스트는 아직 수행하지 않았다. 사용자 RimWorld 1.7 환경에서 Build.bat와 전체 카탈로그 프리로드/스크롤 왕복/디버그 창 닫기 후 60초 해제/60초 내 재개방/Def 및 원본 PNG 변경/FPS/VRAM을 확인해야 한다.


## 최근 변경 (2026-12-16) — 폰 타일 메모리 수명 관리 (v0.2.159)

- 사용자 요청에 따라 기존 메모리 LRU 최대 64개 제한을 제거했다. 같은 폰 페이지 세션에서 읽거나 생성한 모든 썸네일 Texture2D를 메모리에 유지한다.
- 폰 페이지에 진입하면 현재 allEntries 전체를 프리로드 큐에 등록한다. 재사용 가능한 PNG는 GUI Repaint당 최대 8개씩 디스크/메모리 캐시에서 검증/로드한다. 실제 Pawn 렌더링이 필요한 캐시 미스는 최소 0.08초 간격으로 한 항목씩 생성해 스크롤/프레임 정지를 제한한다.
- 폰 탭에서 객체 생성/텍스처 추출 탭으로 이동하면 프리로드 큐만 중지하고 캐시 메모리는 유지한다. 다시 폰 페이지로 돌아오면 전체 항목을 재검증한다.
- 디버그 창의 PostClose 후 60초 유예시간을 시작한다. 60초 이내 창/폰 페이지를 다시 열면 타이머가 취소된다. 유예시간 경과 시 GameComponentUpdate가 모든 썸네일 Texture2D를 Destroy하고 메모리 딕셔너리를 비운다.
- 수명 관리 컴포넌트: PawnTileImageCacheCleanupComponent. RimWorld 1.7의 Game.FillComponents가 GameComponent 하위 클래스를 자동 발견하므로 About.xml/수동 등록은 필요하지 않다.
- 구현 파일: Source/UI/MainTabWindow_DebugTools.cs, Source/UI/PawnGeneration/PawnGenerationPage.cs, Source/UI/PawnGeneration/PawnTileImageCache.cs.
- 새 인수인계: docs/HANDOFF/2026-12-16-020-pawn-cache-memory-lifecycle.md.


## 최근 변경 (2026-12-19) — 폰/텍스처 미리보기 크기 조절

- 폰 생성 탭과 텍스처 추출 탭의 검색 입력 오른쪽에 동일한 크기 조절 UI를 배치했다. 구성은 `−` 버튼, 연속 슬라이더, `+` 버튼, 현재 크기(px) 표시다.
- 크기 범위는 48~160px, 증감 버튼은 8px 단위다. 슬라이더는 1px 단위로 조절한다.
- 폰 생성과 텍스처 추출의 크기 설정은 서로 독립이며 `DebugToolsSettings`의 전역 ModSettings에 저장한다. 기본값은 각각 96px다.
- 폰 타일의 이미지 영역과 텍스처 타일의 이미지 영역은 선택 크기에 맞춘 정사각형이다. 그리드 열 수/타일 간격도 새 크기로 자동 계산한다.
- 폰 PNG 초상화 캐시와 TextureEntry 원본 Texture2D는 크기 변경 때문에 재생성하거나 다시 렌더링하지 않는다. UI에서 그려지는 사각형만 바뀐다.
- 크기를 바꾸면 해당 그리드의 스크롤 위치를 맨 위로 초기화한다. 크기 설정은 슬라이더 드래그 종료 또는 +/- 버튼 입력 후 저장한다.
- 변경 파일: `Source/DebugToolsSettings.cs`, `Source/UI/PawnGeneration/PawnGenerationPage.cs`, `Source/UI/TextureExtraction/TextureExtractionPage.cs`, `About/About.xml`, `CHANGELOG.txt`.
- 빌드와 게임 내 검증은 실행하지 않았다. 사용자 RimWorld 1.7 환경에서 Build.bat 컴파일, 각 페이지에서 48/96/160px 경계, 열 수 변경, 검색 입력 폭, 창 재개방 및 게임 재시작 후 설정 유지 여부를 확인해야 한다.


## 최근 변경 (2026-12-19) — 객체 생성 미리보기 크기 조절

- 객체 생성 탭의 오른쪽 항목 검색창 바로 오른쪽에 폰/텍스처 탭과 동일한 크기 조절 UI를 추가했다. 구성은 `−` 버튼, 연속 슬라이더, `+` 버튼, 현재 px 표시다.
- 객체 미리보기 크기는 48~160px 범위이며 버튼은 8px, 슬라이더는 1px 단위다. 기본값은 기존 객체 타일과 같은 60px로 설정해 기존 화면 크기를 유지한다.
- 크기 설정은 `DebugToolsSettings.ObjectPreviewSize`로 별도 저장하며 PawnPreviewSize/TexturePreviewSize와 독립적이다.
- ObjectGrid.Draw에 미리보기 크기를 전달한다. 선택 값에 따라 정사각형 타일 크기와 그리드 열 수가 자동 변경된다. 타일 안의 Def 아이콘 표시 영역도 확대/축소하고 항목명은 타일 하단에 유지한다.
- 크기 변경 시 객체 그리드 스크롤을 맨 위로 초기화한다. 설정은 +/- 버튼 입력 또는 슬라이더 드래그 종료 시 전역 ModSettings에 기록한다.
- 변경 파일: `Source/DebugToolsSettings.cs`, `Source/UI/ObjectCreation/ObjectCreationPage.cs`, `Source/UI/ObjectCreation/ObjectGrid.cs`, `About/About.xml`, `CHANGELOG.txt`.
- 빌드/게임 내 검증은 아직 수행하지 않았다. RimWorld 1.7에서 Build.bat 컴파일, 48/60/96/160px 경계, 아이콘과 항목명 겹침, 가로 열 수 자동 조정, 설정 저장 및 폰/텍스처 설정 독립성을 테스트해야 한다.
