# RimWorld Debug Tools — 아키텍처 초안

## 1. 전체 구성

이 모드는 게임의 Def 목록을 읽는 **객체 카탈로그**, 이를 보여 주는 **객체 생성 UI**, 실제 지도 생성과 입력을 처리하는 **배치/생성 계층**을 분리한다.

```text
MainButtonDef (하단 '디버그' 버튼)
  └─ MainButtonWorker_DebugTools
       └─ MainTabWindow_DebugTools (맵 작업 영역 전체)
            ├─ 내부 페이지 탭: 객체 생성
            └─ ObjectCreationPage
                 ├─ 카테고리 패널 (약 13.3%)
                 │    ├─ 카테고리 전용 검색
                 │    ├─ ★ 즐겨찾기 필터
                 │    └─ 계층형 카테고리 트리
                 ├─ 객체 전용 검색 + 60×60 ObjectGrid (약 86.7%)
                 │    └─ 타일별 ★/☆ 즐겨찾기 토글
                 └─ ObjectSettingsBar (하단 한 줄)
                      └─ 배치 요청 → Designator_DebugPlace
                                      └─ SpawnRequest
                                           ├─ ThingSpawnHandler
                                           ├─ PawnSpawnHandler
                                           └─ SpawnBatchQueue
```

## 2. 게임 UI에 연결하는 방법

### 하단 버튼

XML `MainButtonDef`를 추가한다. 기본 Worker의 `Visible`만으로는 맵이 없는 화면에서 버튼을 숨길 수 없다. 사용자 정의 `MainButtonWorker_DebugTools`를 사용하고 다음 조건을 만족할 때만 표시한다.

- `Current.ProgramState == ProgramState.Playing`
- `Find.CurrentMap != null`
- `!WorldRendererUtility.WorldSelected`
- 기본 `Visible` 조건도 유지한다.

이로써 메인 메뉴와 세계지도 상태에서는 버튼이 보이지 않고, 플레이 중인 실제 맵에서만 표시된다.

### 전체화면 창

게임 소스의 `MainTabWindow`는 `Window`를 상속하며 기본 배치가 화면 아래쪽의 35px 메인 버튼 바 위에 정렬된다. 따라서 `RequestedTabSize`를 다음 크기로 반환한다.

- Width: `UI.screenWidth`
- Height: `UI.screenHeight - 35f`

이 경우 창은 x=0, y=0에서 시작하며 하단 메인 버튼 바를 가리지 않는다. 메인 탭 기본 설정을 사용하므로 별도 창 제목과 닫기 버튼은 표시하지 않는다.

창의 `DoWindowContents` 내부에서 직접 그리는 상단 페이지 탭과 페이지 본문은 모드 전용 UI다. 게임의 기존 Architect/Work 탭을 추가로 생성하거나 월드맵 UI를 수정하지 않는다.

## 3. 객체 생성 페이지 레이아웃

페이지 영역을 다음처럼 나눈다.

| 영역 | 배치 |
|---|---|
| 상단 내부 탭 바 | 높이 약 36px, 현재 '객체 생성' 하나 |
| 왼쪽 카테고리 패널 | 페이지 콘텐츠 너비의 약 13.3% (기존 폭의 2/3) |
| 오른쪽 객체 영역 | 나머지 약 86.7% |
| 카테고리 검색 입력 | 왼쪽 카테고리 패널 상단, 카테고리 Label만 검색 |
| 객체 검색 입력 | 오른쪽 객체 영역 상단, 객체 Label/DefName만 검색 |
| 객체 그리드 | 60×60px 타일, 화면 너비에 따라 열 수 자동 계산 |
| 하단 속성 바 | 선택 객체 설정과 '배치' 버튼 |

객체 목록은 바둑판형 행·열 그리드로 배치한다. 각 타일은 60×60px 정사각형이며 왼쪽에서 오른쪽으로 채운 뒤 오른쪽 끝에 도달하면 다음 행으로 자동 줄바꿈한다. 열 수는 객체 영역의 실제 가용 너비를 기준으로 계산한다. 고정 너비의 단일 세로 목록이나 가로 스크롤 목록으로 구현하지 않는다.

타일은 아이콘과 이름을 함께 표시한다. 아이콘이 `null`이거나 `BaseContent.BadTex`인 경우 아이콘을 그리지 않고 이름만 표시한다. 긴 이름은 두 줄/말줄임 처리한다. 마우스 오버 시 DefName과 설명을 툴팁으로 제공할 수 있다.

그리드의 타일 콘텐츠 영역만 세로 ScrollView로 만든다. 검색 입력란과 페이지 하단 속성 바는 스크롤 영역 밖에 두어 스크롤 중에도 고정한다. 세로 스크롤로 그리드의 다음 행들을 볼 수 있어야 하며 가로 스크롤은 제공하지 않는다. 스크롤 콘텐츠 높이는 현재 검색 결과 개수와 계산된 열 수에 따라 동적으로 계산한다. 화면 너비가 변하면 열 수와 행 배치를 다시 계산한다.

왼쪽 카테고리 영역은 페이지 콘텐츠 너비의 약 13.3%를 사용하고 독립 세로 ScrollView를 사용하며, 각 노드는 접고 펼칠 수 있다. 맨 위 ★ 즐겨찾기 노드는 모드 전역 설정에 저장된 ThingDef 목록만 필터링한다. 타일 우측 상단 ★/☆로 등록/해제하며 변경 즉시 전역 설정 파일에 저장한다. 패널 상단에는 `카테고리` 제목과 카테고리 Label만 검색하는 전용 검색 입력란을 두고, 그 아래에 모든 노드를 한 번에 펼치는 `모두 펼치기`와 모두 접는 `모두 접기` 조작을 둔다. 전체 접기 시 현재 선택 노드가 숨겨지지 않도록 해당 상위 그룹을 선택한다. 들여쓰기 깊이로 상하위 관계를 표시하고, 카테고리명 오른쪽에 해당 노드와 모든 하위 분류에 속한 객체 수를 표시한다. 부모 노드를 선택하면 하위 분류 객체가 모두 그리드에 나타난다. 카테고리 검색은 노드 Label을 대소문자 구분 없이 부분 일치 검색한다. 일치 노드와 그 상위 경로만 표시하며, 검색 중에는 기존 펼침 상태를 변경하지 않는다. 검색 결과의 카테고리를 클릭하면 해당 노드가 선택되고 오른쪽 객체 목록이 그 노드 기준으로 갱신된다. 오른쪽 객체 패널의 별도 `항목 검색` 입력은 객체 Label/DefName만 검색하며 카테고리명은 검색하지 않는다. 검색어가 입력되면 현재 선택 카테고리 조건을 해제하고 구조물/아이템/식물의 모든 루트 항목을 대상으로 검색한다. 검색어가 비어 있을 때는 선택 노드와 하위 노드의 항목만 표시한다. 두 검색 입력과 검색 상태는 서로 독립적이다.

## 4. 카테고리 데이터

UI가 DefDatabase를 직접 순회하지 않도록 `ObjectCatalog`가 검색 가능한 `ObjectEntry` 목록을 만든다.

| 상위 카테고리 | 데이터 소스 | 세부 분류 |
|---|---|---|
| 구조물 | `ThingDef` + `ThingCategory.Building` | `BuildableDef.designationCategory` → `DesignationCategoryDef` (구현 완료) |
| 아이템 | `ThingDef` + `ThingCategory.Item` | `ThingCategoryDef` 부모/자식 트리 (구현 완료) |
| 생명체 | `PawnKindDef` | 종족/종류 등 |
| 식물 | `ThingDef` + `ThingCategory.Plant` | `ThingCategoryDef` 부모/자식 트리 (없으면 미분류 노드) |
| 기타 | 지도에 생성 가능한 나머지 `ThingDef` | ThingCategory별 |

각 목록은 로드된 DefDatabase를 조회하므로 다른 모드가 추가한 객체도 포함한다. 단, 투사체/모트/일시적 시각효과처럼 일반 맵 객체로 직접 배치하면 안 되는 Def는 기본 목록에서 제외하거나 전용 처리기가 있을 때만 노출한다. 지형(`TerrainDef`)은 별도 생성 경로가 필요하므로 후속 ObjectProvider로 확장한다.

`ObjectEntry`는 원본 ThingDef와 표시 이름/DefName을 보관한다. `ObjectCategoryNode`는 카테고리 키, 표시 이름, 해당 노드와 하위 노드에 포함된 객체 목록, 자식 노드를 보관한다. 왼쪽 트리는 구조물의 `DesignationCategoryDef`와 아이템/식물의 `ThingCategoryDef` 트리를 조립해 표시한다.

## 5. 하단 속성 바

### 재료 선택

`BuildableDef.MadeFromStuff`가 true인 경우에만 재료 선택기를 표시한다. 선택 가능한 값은 `GenStuff.AllowedStuffsFor(buildableDef, TechLevel.Undefined, false)`로 얻는다. 기본 선택은 `GenStuff.DefaultStuffFor(buildableDef)`를 사용한다.

재료 선택은 실제로 해당 객체에 허용된 `ThingDef`만 포함해야 한다. 이름이 철/은인 모든 Def를 무조건 넣지 않는다.

### 품질 선택

`ThingDef.HasComp(typeof(CompQuality))`가 true인 경우에만 품질 선택기를 표시한다. RimWorld 1.7의 `QualityCategory` 7단계(Awful, Poor, Normal, Good, Excellent, Masterwork, Legendary)를 제공하며 기본값은 Normal이다. `SpawnRequest`에 nullable 품질값을 담아 배치 계층에 전달하고, 생성 직후 `CompQuality.SetQuality`를 호출한다. 아이템 대량 생성에서는 각 스택에 품질을 먼저 적용해 품질이 다른 기존 스택과 잘못 합쳐지지 않도록 한다.

### 수량 선택

`ThingDef.category == ThingCategory.Item`이고 `stackLimit > 1`인 경우만 수량 설정을 표시한다.

- 최소: 1
- 최대: 100,000,000
- 숫자 입력: 정수 입력, 범위 밖 값은 보정
- 슬라이더: 로그 스케일로 매핑한다. 선형 1~100,000,000 슬라이더는 작은 수량 조절이 사실상 불가능하기 때문이다.
- 내부 값은 총 아이템 단위 수다.
- 선택한 객체나 카테고리가 바뀌어도 수량을 초기화하지 않는다. 수량 및 숫자 입력 버퍼는 UI 인스턴스가 아닌 `ObjectCreationPage`의 static 세션 상태로 유지해 디버그 창을 닫았다 다시 열어도 게임 프로세스가 종료되기 전까지 보존한다.
- 재료/품질은 객체별 호환성이 다르므로 새 객체 선택 시 해당 객체에 맞춰 별도로 초기화하거나 기본값을 다시 선택한다.

맵에 생성하는 Thing 하나의 `stackCount`는 `def.stackLimit`을 넘지 않도록 분리한다. Thing을 맵에 스폰할 때 초과 stackCount는 잘리므로 단일 스택에 1억을 넣지 않는다.

대량 수량은 스택 수가 급격히 증가할 수 있다. 예상 스택 수를 사전에 계산해 대량 실행 확인을 받고, `SpawnBatchQueue`가 제한된 수량씩 생성한다. UI에는 진행/취소를 표시하고, 공간이 부족하면 실제 생성량과 남은 양을 알려 준다.

## 6. 배치 동작

1. 선택된 Entry와 재료/수량을 `SpawnRequest`로 만든다.
2. 하단 '배치' 클릭 시 디버그 메인 탭을 닫는다.
3. `Find.DesignatorManager.Select`로 `Designator_DebugPlace`를 선택한다.
4. Designator는 `Designator_Place` 계열을 상속하지만 ThingDef 공통 `GhostDrawer.DrawGhostThing` 프리뷰를 직접 그려 구조물/아이템/식물에 모두 대응한다.
5. `CanDesignateCell`에서 지도 범위/안개 상태, `GenSpawn.CanSpawnAt`, PlaceWorker 조건을 검사한다.
6. 구조물/식물은 `ThingMaker.MakeThing`과 `GenSpawn.Spawn`으로 완성 Thing을 직접 생성한다. 건설 청사진/프레임은 생성하지 않는다.
7. 아이템은 `SpawnBatchQueue`에서 stackLimit 이하의 스택으로 나누고 `GenPlace.TryPlaceThing`의 Near 배치를 호출한다.
8. 반복 배치를 허용하고 우클릭/Escape로 배치 모드를 종료한다. 진행 중 큐가 있으면 취소 결과를 보고한다.

### 생성 처리 분리

- `ThingSpawnHandler`: 구조물/식물의 셀 검증, 재료 검증, PlaceWorker 검사, 완성 Thing 직접 스폰 및 PostPlace 호출.
- `PawnSpawnHandler`: 아직 미구현. PawnKindDef에 대해 `PawnGenerator`를 사용한다. Pawn을 일반 `ThingMaker.MakeThing`으로 생성하지 않는다.
- `SpawnBatchQueue`: 구현 완료. 아이템을 stackLimit 이하의 스택으로 나누고 프레임당 최대 8개 스택을 처리한다. `placedAction` 콜백으로 실제 배치/병합 수량을 집계한다.
- `SpawnValidation`: 아직 별도 파일로 분리하지 않았다. 현재 검증은 `ThingSpawnHandler.CanPlace` 및 `Designator_DebugPlace.CanDesignateCell`에 있다.

구조물은 회전과 PlaceWorker 검증을 적용하고 완성된 Thing을 직접 스폰한다. 식물도 ThingDef의 GenSpawn 경로로 직접 스폰한다. 아이템은 지정한 셀 주변으로 `GenPlace.TryPlaceThing`을 사용해 배치·스택 병합을 시도한다. 공간이 부족하면 큐가 중단되고 실제 생성량/남은 양을 알린다.

## 7. 예상 코드 폴더

```
About/About.xml
1.7/Assemblies/
Source/
  RimWorldDebugTools.csproj
  ModEntry.cs
  DebugToolsSettings.cs
  UI/
    MainButtonWorker_DebugTools.cs
    MainTabWindow_DebugTools.cs
    PawnGeneration/
      PawnGenerationPage.cs
      FixedPawnOptionalApi (리플렉션 어댑터)
    ObjectCreation/
      ObjectCreationPage.cs
      ObjectCategoryProvider.cs
      ObjectEntry.cs
      ObjectGrid.cs
      ObjectSettingsBar.cs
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
Build.bat
AI_CONTEXT.md
```

필요에 따라 파일 단위는 변경할 수 있다. 다만 UI에서 객체 생성 API를 직접 호출하지 않고, 카탈로그/요청/핸들러/배치 입력을 분리하는 원칙을 유지한다.

## 8. 빌드 기준

- `net10.0`
- 참조: 게임 설치 폴더의 `Assembly-CSharp.dll`, `UnityStubs.dll`
- 출력: `1.7/Assemblies/RimWorldDebugTools.dll`
- `UnityEngine.CoreModule.dll` 참조 금지 (1.7 대상)
- 게임 DLL은 Copy Local=false이며 모드 출력에 복사하지 않는다.
- 첫 기능에는 Harmony 패치가 필요하지 않으므로 Harmony를 필수 모드 의존성으로 넣지 않는다.
- Build.bat은 .NET 10 SDK와 게임 DLL 존재 여부를 검사한 뒤 `dotnet build`를 실행한다.

## 9. 현재 구현 상태 (2026-11-30)

### 구현된 파일

- `About/About.xml`: RimWorld 1.7 모드 메타데이터
- `Defs/MainButtonDefs/Lilly_DebugTools.xml`: 하단 '디버그' MainButtonDef
- `Source/RimWorldDebugTools.csproj`: net10.0 및 Assembly-CSharp/UnityStubs 참조
- `Source/ModEntry.cs`: 모드 진입점 및 전역 설정 인스턴스 보유
- `Source/DebugToolsSettings.cs`: ThingDef.defName 기반 즐겨찾기를 ModSettings에 저장/복원
- `Source/UI/MainButtonWorker_DebugTools.cs`: 플레이 중 맵 뷰에서만 버튼 표시. `ProgramState.Playing`, `Find.CurrentMap`, `!WorldRendererUtility.WorldSelected` 검사
- `Source/UI/MainTabWindow_DebugTools.cs`: 창 제목 없이 맵 작업 영역 전체를 덮는 MainTabWindow. '배치'를 누르면 창을 닫고 DebugPlace Designator를 선택
  - 화면 크기는 `Verse.UI.screenWidth/screenHeight`로 접근하고 모드 `SpawnRequest`는 `ModSpawnRequest` 별칭으로 접근
- `Source/UI/ObjectCreation/ObjectCategoryProvider.cs`: 구조물은 `DesignationCategoryDef`, 아이템/식물은 `ThingCategoryDef` 계층을 사용해 트리 구축. 추상 Thing 클래스 제외
- `Source/UI/ObjectCreation/ObjectCategoryNode.cs`: 카테고리 노드 모델 및 하위 항목 개수
- `Source/UI/ObjectCreation/ObjectCategoryTree.cs`: 들여쓰기, 접기/펼치기, 노드별 개수, 독립 세로 ScrollView를 제공하는 왼쪽 트리. 별도 카테고리 검색어로 노드명을 필터링하며 일치 노드의 상위 경로를 유지
  - 전체 하위 노드 펼침/접힘을 수행하는 `ExpandAll`/`CollapseAll` 메서드 제공
  - Text.Font/Text.Anchor 원복용 지역변수는 각 행 렌더링 범위에서 선언해 화살표/라벨 블록 모두에서 사용
- `Source/UI/ObjectCreation/ObjectEntry.cs`: 그리드 항목 모델
- `Source/UI/ObjectCreation/ObjectGrid.cs`: 60×60px 자동 줄바꿈 그리드 및 그리드 내부 세로 ScrollView
- `Source/UI/ObjectCreation/ObjectCreationPage.cs`: 13.3% 계층형 카테고리 트리와 전용 카테고리 검색, `모두 펼치기`/`모두 접기` 버튼, 86.7% 독립 객체 검색/그리드, 하단 설정 바 조립
- `Source/UI/ObjectCreation/ObjectSettingsBar.cs`: MadeFromStuff 재료 선택, `CompQuality` 존재 시 7단계 품질 선택, 스택 가능한 아이템 수량 UI, '배치' 버튼
- `Source/Objects/SpawnRequest.cs`: 선택 Def/재료/수량/선택적 품질 캡처
- `Source/Objects/ThingSpawnHandler.cs`: 구조물/식물의 생성 유효성 검사, PlaceWorker 검사, CompQuality 적용 및 완성 Thing 직접 스폰
- `Source/Placement/Designator_DebugPlace.cs`: 프리뷰, 셀 클릭, 구조물 회전, PlaceWorker 프리뷰/검사, 반복 배치
  - 모드 요청 타입은 `ModSpawnRequest` 별칭 사용, 마우스 셀 API는 `Verse.UI.MouseCell()`, 회전 사운드는 `Verse.Sound` 확장 메서드를 import
- `Designator_DebugPlace`는 게임의 `RimWorld.SpawnRequest`와 이름이 충돌하지 않도록 모드 요청 타입을 `ModSpawnRequest` 별칭으로 참조한다.
- `Source/Placement/SpawnBatchQueue.cs`: 아이템을 stackLimit 이하 스택으로 분할하고 품질을 각 스택에 적용한 뒤 프레임당 최대 8개 스택을 Near 배치. 진행/취소/공간 부족/부분 병합 수량 보고
- `Build.bat`: .NET SDK 10, Assembly-CSharp.dll, UnityStubs.dll 확인 후 Release 빌드

### 실제 배치 동작

- 구조물/식물: `GenSpawn.CanSpawnAt` 및 PlaceWorker의 `AllowsPlacing` 통과 후 ThingMaker로 객체를 만들고 `GenSpawn.Spawn` 실행. 생성 후 PlaceWorker의 `PostPlace` 호출
- 아이템: `GenPlace.TryPlaceThing` Near 모드 사용. 큐가 `min(남은 수량, stackLimit)`씩 만들고 프레임당 최대 8개 스택 시도
- 배치 중 우클릭/Escape로 Designator를 해제하면 큐 취소
- 아이템 배치 공간이 부족하면 큐 중단 후 실제 생성량과 남은 수량 알림

### 아직 구현하지 않은 범위

- PawnKindDef 생명체, TerrainDef 지형, 기타 특수 객체
- 대량 생성 예상 스택 수 확인 대화상자
- 언어 키 기반 다국어 번역
- 실제 게임 내 UI/생성 테스트

### 빌드/테스트 상태

- C# 컴파일: 미실행 (현재 실행 환경에 dotnet CLI 및 RimWorld 1.7 DLL이 없음)
- 사용자 환경에서 보고된 `CS0104 SpawnRequest` 충돌은 `ModSpawnRequest` 별칭으로 수정했으나, 수정 후 재빌드는 아직 확인되지 않았다.
- Build.bat: 작성 완료, 사용자 게임 설치 환경에서 실행 필요
- 게임 내 버튼/전체화면/프리뷰/생성/취소 테스트: 미실행

## 10. 검증 단계

- 메인 메뉴/세계지도에서 버튼이 숨겨지는지
- 플레이 중인 맵에서만 버튼이 표시되는지
- 창 크기가 화면 전체 맵 작업 영역과 일치하고 하단 버튼 바를 덮지 않는지
- 화면 크기 변경/다른 해상도에서도 레이아웃이 유지되는지
- 아이콘 있는 Def와 없는 Def 모두 정상 표시되는지
- 다른 모드가 추가한 Def가 검색되는지
- `MadeFromStuff`인 구조물에 허용된 재료만 표시되는지
- 1/정확한 큰 수량/stackLimit 경계에서 아이템이 손실되지 않는지
- 배치 불가 셀, PlaceWorker 불가 위치에서 잘못 스폰되지 않는지
- 대량 생성 중 취소/저장/맵 공간 부족 처리가 안전한지


## 11. 카테고리/객체 독립 검색

- 오른쪽 객체 패널 상단에 `항목 검색` 입력을 둔다. Label 또는 DefName으로 검색하며 카테고리명은 검색하지 않는다. 검색어가 있으면 현재 선택 카테고리를 무시하고 모든 루트 카테고리의 항목을 검색한다. 검색어가 비어 있을 때만 현재 선택 노드의 하위 `ObjectEntry`를 표시한다.
- 왼쪽 카테고리 패널에는 카테고리 전용 검색 입력을 별도로 둔다. 트리 노드 Label을 대소문자 구분 없이 부분 일치 검색하고, 일치한 노드와 그 조상 노드만 표시해 깊은 분류도 경로를 잃지 않고 찾을 수 있게 한다.
- 두 입력은 각각 별도의 검색 문자열과 필터 상태를 사용하며 서로의 검색 결과나 스크롤 위치에 영향을 주지 않는다.
- 카테고리 검색은 트리의 펼침 상태를 영구 변경하지 않으며, 검색어를 지우면 기존 접힘/펼침 상태가 복원된다.
- 카테고리 검색어 변경 시에만 카테고리 스크롤을 위로 초기화한다.


## 12. 전역 즐겨찾기

- 식별자는 ThingDef.defName 문자열이며 세이브별 Thing 참조는 저장하지 않는다.
- DebugToolsSettings : ModSettings가 favoriteDefNames를 Scribe_Collections.Look(..., LookMode.Value)로 직렬화한다. ModEntry는 GetSettings<DebugToolsSettings>()로 설정을 얻고, 변경 직후 WriteSettings()로 저장한다.
- ModSettings는 모드 설정 파일에 기록되므로 월드/세이브가 바뀌어도 같은 목록을 사용한다.
- 가상 최상위 노드 favorites에는 기존 카탈로그에 존재하고 현재 로드된 즐겨찾기 Def만 표시한다. 비활성화된 모드의 defName은 설정에 유지되어 다시 로드될 때 재표시된다.
- 타일 별표 클릭은 전체 타일 선택보다 먼저 판정한다.


## 13. 텍스처 검색 및 PNG 추출

- MainTabWindow_DebugTools 상단 탭에 객체 생성과 텍스처 추출을 둔다. 두 페이지는 같은 전체화면 창을 공유하며 선택된 페이지만 그린다.
- TextureCatalog는 활성 ModContentPack의 Texture2D contentList, 로드된 AssetBundle의 Textures 경로 에셋 이름, Resources.FindObjectsOfTypeAll<Texture2D>()의 미등록 런타임 텍스처를 수집한다.
- contentList 텍스처는 패키지 ID와 원본 상대 경로를 기록한다. AssetBundle 텍스처는 이름만 먼저 수집하고, 타일이 보이거나 내보낼 때 LoadAsset으로 가져와 초기 검색 시 메모리 사용량을 억제한다.
- 검색 대상은 텍스처 이름, 원본 에셋 경로, 모드 이름, PackageId다. 선택 상태는 항목 키로 유지하며 필터된 항목만 일괄 체크/해제할 수 있다.
- 폴더 선택은 System.IO 기반의 게임 내 탐색 창이다. OS별 Forms 의존성을 추가하지 않고 경로 입력, 상위 이동, 하위 폴더 탐색, 현재 폴더 선택을 제공한다.
- 출력은 선택한 폴더 아래 PackageId 폴더와 텍스처 상대 경로를 유지한다. 모든 경로 구성요소의 파일명 금지 문자를 치환한다.
- PNG 변환은 Graphics.Blit으로 임시 RenderTexture에 복사하고 ReadPixels/EncodeToPNG로 읽어낸다. 따라서 Texture2D.isReadable에 의존하지 않는다. 임시 RenderTexture와 CPU Texture2D는 finally에서 반환/파괴한다.
- 많은 이미지가 한 번에 동기 처리되어 게임이 멈추지 않도록 진행 창이 프레임당 한 이미지를 변환한다. 성공/실패 숫자와 일부 오류 메시지를 보여 준다.
- 범위 제한: 활성 모드의 등록 텍스처, 로드된 모드 AssetBundle의 Textures 경로 항목, 현재 Unity Resources에 존재하는 런타임 텍스처다. 비활성/미로드 콘텐츠의 원본 파일을 무조건 검색하지 않는다. 런타임 fallback 텍스처는 알려진 원본 경로가 없을 수 있다.
- 검증 상태: 컴파일과 실제 게임 테스트는 실행되지 않았다. 사용자 RimWorld 1.7 환경에서 Build.bat, 목록 크기/검색 성능, AssetBundle 접근, 알파 채널/색상/상하 방향, 대형 텍스처 및 실패 복구 테스트가 필요하다.


## 13. 폰 생성 페이지

상단 내부 탭은 객체 생성, 폰 생성, 텍스처 추출 세 개다. 폰 생성 페이지는 객체 생성의 ThingDef 배치 파이프라인과 분리한다.

- 왼쪽 패널은 전체 폰을 소속 모드별로 묶고 모드 이름/PackageId 검색을 제공한다. 월드 폰의 출처는 PawnKindDef의 modContentPack을 우선 사용하고 없으면 종족 ThingDef의 modContentPack을 사용한다. 고정 폰은 FixedPawnDef.modContentPack을 사용한다.
- 오른쪽은 폰 Label/DefName 검색, 전체/월드 폰/고정 폰 필터, 정사각형 타일 그리드와 독립 스크롤을 제공한다.
- 월드 폰 원본은 Find.WorldPawns.AllPawnsAlive이다. 선택 후 같은 race를 가진 PawnKindDef 중 생성 종류를 선택하고 PawnGenerator.RedressPawn 및 GenSpawn.Spawn으로 기존 Pawn을 현재 지도에 배치한다.
- 미리보기는 PortraitsCache.Get(pawn, size, Rot4.South, ...)로 제공한다. 폰 목록을 만들기 위해 모든 Def에 대해 Pawn을 생성하지 않는다. 그리드는 화면에 보이는 행만 그려 초상화 렌더링을 지연한다.
- Fixed Pawn Generate는 선택 기능이다. About.xml에는 loadAfter만 선언하고 modDependencies 또는 csproj Assembly Reference를 선언하지 않는다. FixedPawnOptionalApi가 AppDomain.CurrentDomain.GetAssemblies()에서 FixedPawnGenerate.FixedPawnDef와 FixedPawnGenerate.FixedPawnUtility를 검색하고, 활성 ModContentPack의 AllDefs에서 고정 폰 항목을 가져온다.
- 고정 폰 미리보기는 GenerateFixedPawnWithDef(def, false)를 호출한다. Unique Def에 이미 관리 대상 Pawn이 있으면 해당 Pawn을 재사용한다. 리플렉션 생성 중 Fixed Pawn Generate가 설정하는 CurPawnDef 값을 호출 이전 값으로 복원한다. 직접 생성한 미리보기 Pawn만 제한된 캐시에서 제거한다.
- 고정 폰 실제 생성은 원본 GenerateFixedPawnWithDef(def, true)를 호출하고 GenPlace.TryPlaceThing(..., ThingPlaceMode.Near)로 마우스 셀 근처에 배치한다.
- Fixed Pawn Generate가 없으면 고정 폰 Def를 표시하지 않고 안내 문구만 제공한다. 월드 폰 브라우징/생성은 계속 작동한다.
- 검증 미완료: 사용자 RimWorld 1.7 설치 환경에서 빌드 및 게임 테스트가 필요하다. 모드 미설치/설치 상태, 초상화 렌더링, 미리보기 Pawn 정리, 고유 폰 재사용/배치를 확인한다.


## 14. 폰 생성 UI 성능 안전 기준 (2026-12-16)

- 폰 목록 타일에서는 PawnGenerator 및 PortraitsCache.Get을 호출하지 않는다. 기본 상태는 Def 기반 정적 종족/종류 아이콘만 사용한다.
- 실물 Pawn 초상화는 사용자가 명시적으로 선택 폰 초상화 옵션을 켠 경우 한 개의 선택된 폰에 한해 렌더링한다.
- Fixed Pawn Generate의 실제 preview pawn 생성은 선택된 Def에 대해서만 수행하고 캐시 상한은 1개다. 새 선택이나 기능 비활성화 시 임시 미리보기 Pawn을 정리한다.
- 매 GUI Repaint에서 전체 Pawn 카탈로그를 선형 검색하지 않는다. 선택 항목은 참조로 유지하고, 모드 그룹별 합계는 이미 만들어진 카운트에서 계산한다.
- 수천 개가 넘는 Pawn 목록에서 여전히 초기 목록 구축이 느리면 다음 단계로 가시 범위 기반 또는 페이지 단위 목록 구축을 추가한다.


## 15. 폰 타일 영구 PNG 썸네일 및 세션 메모리 캐시 (v0.2.159)

- 구현 파일은 `Source/UI/PawnGeneration/PawnTileImageCache.cs`이며, 폰 브라우저에서만 사용한다. 디스크 캐시 루트는 `GenFilePaths.ConfigFolderPath/RimWorldDebugTools/PawnTileCache`다.
- 각 폰 Entry 키를 SHA-256으로 해시한 파일명에 `.png`와 `.meta`를 저장한다. 디스크 PNG는 게임 재실행 후에도 유지한다.
- **메모리 캐시는 고정 개수/LRU 제한이 없다.** 폰 페이지가 열린 세션에서는 이미 읽거나 생성한 Texture2D를 모두 보유한다. 66개 타일을 넘나들어도 이전 타일 PNG가 메모리에서 퇴출되어 다시 로드되지 않는다.
- 폰 생성 페이지 진입 시 현재 카탈로그의 `allEntries` 전체를 프리로드 큐에 넣는다. 디스크 PNG/메모리 캐시 적중은 GUI Repaint당 최대 8개씩 검사/로드하며, 유효 PNG가 없거나 서명이 바뀐 항목의 새 Pawn 렌더링/PNG 생성은 최소 0.08초 간격으로 한 항목씩 처리한다. 따라서 캐시 적중 이미지는 빠르게 채우면서 초기 캐시 미스가 한 프레임에 몰리는 것을 방지한다.
- 메타데이터는 버전, 합성 서명, 렌더 트리에서 수집한 Graphic.path/maskPath 목록을 보유한다. 합성 서명은 현재 Pawn/Def 외형 서명과 그래픽 경로별 활성 모드 텍스처 출처의 파일 크기 및 UTC 수정 시각을 해시한 값이다.
- 월드 Pawn 서명에는 고유 ThingID, pawn/race/kind Def, body/head/hair/beard/tattoo Def, 헤어/피부/개체 색상, apparel/stuff/색상, genes, hediffs, rot draw mode를 포함한다. Def 반사 서명은 tex/graphic/path/color/body/head 등 시각 관련 필드와 GraphicData 같은 중첩 렌더 설정을 포함한다.
- Fixed Pawn 서명에는 FixedPawnDef와 연결된 PawnKindDef/race Def를 포함한다. 디스크 캐시가 유효하면 미리보기 Pawn을 생성하지 않는다. 캐시 미스일 때만 원본 Fixed Pawn Generate 유틸리티를 통해 미리보기 Pawn을 요청하며 임시 Pawn 캐시는 최대 1개다.
- 타일과 하단 선택 미리보기는 같은 메모리 Texture2D를 공유한다. 프리로드가 아직 도달하지 않은 항목은 이전과 같이 Def 아이콘을 표시한다. 검색/필터/스크롤은 이미 큐에 등록된 전체 카탈로그 캐시를 사용한다.
- 폰 탭에서 객체 생성/텍스처 추출 탭으로 전환하면 프리로드 큐를 일시 중지하지만 디버그 창이 열린 동안 메모리는 유지한다. 다시 폰 탭으로 돌아오면 전체 항목의 캐시 서명을 다시 검증한다.
- 디버그 창 전체가 닫히면 60초 유예시간을 시작한다. 60초 내 재개방 시 해제 타이머를 취소한다. 만료 시 `PawnTileImageCacheCleanupComponent.GameComponentUpdate`가 모든 썸네일 Texture2D를 파괴하고 메모리 캐시를 비운다. 이 GameComponent는 RimWorld 1.7 `Game.FillComponents`의 자동 하위 클래스 탐색으로 등록된다.
- 메모리 캐시 유효성도 `TryLoad`에서 재검증한다. 외형 서명 또는 기록된 원본 텍스처 파일의 크기/수정 시각이 달라지면 기존 메모리 Texture2D를 파괴하고 디스크 PNG/새 렌더를 확인한다.
- AssetBundle 전용 텍스처는 loose PNG 파일 타임스탬프를 직접 확인할 수 없으며 로드된 에셋 경로 상태를 메타데이터에 반영한다.
- 사용자 환경 Build.bat 컴파일, 게임 내 FPS/VRAM, 전체 카탈로그 프리로드, 스크롤 왕복 캐시 적중, 디버그 창 종료 후 60초 해제, 60초 이내 재개방 검증은 아직 필요하다.
