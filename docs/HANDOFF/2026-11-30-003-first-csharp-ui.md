# 인수인계 #003 — 첫 C# 구현(UI 및 객체 탐색)

- 날짜: 2026-11-30
- 유형: C# 구현 1차
- 저장소: https://github.com/RimWorldLilly/RimWorldDebugTools
- 브랜치: main

## 요청

" C#구현 시작해. 구현할때마다 문서들 갱신."

기존 설계를 기준으로 모드의 첫 실행 가능한 UI 계층과 빌드 구조를 코드로 작성했다. 실제 배치/스폰 계층은 이번 묶음에 포함하지 않았다.

## 추가한 파일

- `About/About.xml`: 모드 메타데이터, Package ID `lilly.rimworlddebugtools`, 1.7
- `Defs/MainButtonDefs/Lilly_DebugTools.xml`: '디버그' 하단 메인 버튼 Def
- `Source/RimWorldDebugTools.csproj`: net10.0, Assembly-CSharp.dll/UnityStubs.dll 참조
- `Source/ModEntry.cs`: Mod entry point
- `Source/UI/MainButtonWorker_DebugTools.cs`: 플레이 중이며 CurrentMap이 존재하고 세계지도가 선택되지 않았을 때만 버튼 표시
- `Source/UI/MainTabWindow_DebugTools.cs`: 창 제목 없이 화면의 맵 작업 영역을 덮는 MainTabWindow
- `Source/UI/ObjectCreation/ObjectCategoryProvider.cs`: ThingDef에서 구조물/아이템/식물 카테고리 생성
- `Source/UI/ObjectCreation/ObjectEntry.cs`: 그리드의 ThingDef 항목 모델
- `Source/UI/ObjectCreation/ObjectGrid.cs`: 60×60px 타일 그리드, 너비에 따른 자동 줄바꿈, 내부 세로 ScrollView, 아이콘 없는 항목 처리
- `Source/UI/ObjectCreation/ObjectCreationPage.cs`: 20% 카테고리 패널, 80% 검색/그리드, 고정 하단 설정 바
- `Source/UI/ObjectCreation/ObjectSettingsBar.cs`: MadeFromStuff 객체의 허용 재료 FloatMenu, stackLimit > 1 아이템의 1~100,000,000 로그 스케일 슬라이더와 정수 입력
- `Build.bat`: .NET SDK 10 및 게임 DLL 경로 검증 후 Release 빌드

## 구현 세부 및 주의사항

1. 메인 버튼 Worker는 기본 Worker의 Visible 제한을 유지하면서 `Current.ProgramState == ProgramState.Playing`, `Find.CurrentMap != null`, `!WorldRendererUtility.WorldSelected`를 추가로 검사한다.
2. 전체화면 창은 `MainTabWindow`를 상속하고 `Margin = 0`, `RequestedTabSize = (UI.screenWidth, UI.screenHeight - 35)`를 사용한다.
3. 첫 카탈로그는 `ThingCategory.Building`, `ThingCategory.Item`, `ThingCategory.Plant`만 목록화한다. Pawn은 PawnKindDef/PawnGenerator 처리기 없이 일반 ThingDef로 취급하지 않는다.
4. 그리드의 검색창 및 설정 바는 ScrollView 밖에 두었다. 그리드 내부만 수직 스크롤된다.
5. 타일마다 60×60 크기를 쓰며 5px 간격으로 열 수를 계산한다. 타일은 왼쪽→오른쪽, 다음 행 순서다.
6. 재료 선택지는 `GenStuff.AllowedStuffsFor`에서 가져온다. 기본 재료는 `GenStuff.DefaultStuffFor`를 사용한다.
7. 아이템 수량 UI는 1~100,000,000이다. 로그 스케일 슬라이더를 사용한다.
8. 수량 입력은 UI만 구현되었다. 실제 지도 생성 코드는 아직 없다. 1억 개의 수량이 안전하게 생성된다고 표시하거나 주장하면 안 된다.
9. 사용자가 요청한 맵 배치 플로우 중 Designator/고스트/실제 스폰/대량 큐는 다음 작업이다.

## API 확인

RimWorldLib에서 다음 1.7 API를 확인했다.

- `MainButtonDef`: workerClass/tabWindowClass/validWithoutMap/closesWorldView
- `MainButtonWorker.Visible`, `Activate`
- `MainTabWindow.RequestedTabSize`, `Margin`, `DoWindowContents`
- `Widgets.BeginScrollView/EndScrollView`
- `Widgets.DefIcon`, `ButtonText`, `TextField`, `TextFieldNumeric<int>`, `HorizontalSlider`
- `BuildableDef.MadeFromStuff`
- `GenStuff.AllowedStuffsFor`, `DefaultStuffFor`

C# 소스는 게임 API 소스와 대조했지만 빌드는 실행하지 않았다.

## 문서 갱신

- `AI_CONTEXT.md`: 현재 구현 파일, 완료 범위, 미구현 범위, 다음 작업 갱신
- `docs/ARCHITECTURE.md`: 구현 파일 목록과 UI/카탈로그 동작, 테스트 상태 갱신
- `docs/HANDOFF/2026-11-30-003-first-csharp-ui.md`: 이 작업의 인수인계 기록

## 빌드 및 테스트 상태

- `Build.bat` 작성 완료
- .NET 10 확인 로직 포함
- Assembly-CSharp.dll/UnityStubs.dll 존재 확인 로직 포함
- 실제 dotnet build 실행: **미실행**
- 실제 RimWorld 1.7 구동: **미실행**
- 컴파일 및 게임 내 테스트 결과를 성공으로 보고하지 않는다.

## 다음 작업

1. `Designator_Place` 기반 `Designator_DebugPlace` 구현.
2. 건물은 회전/배치 검증 후 완성 Thing 직접 스폰, 아이템은 Near 배치/스택 병합.
3. `SpawnBatchQueue`를 구현해 수량을 stackLimit 이하 스택으로 분할하고 한 번에 처리하는 양을 제한.
4. 배치 실패·취소·부분 성공 수량을 보고.
5. 로컬 RimWorld 1.7에서 Build.bat을 실행해 실제 컴파일 오류를 정리.
