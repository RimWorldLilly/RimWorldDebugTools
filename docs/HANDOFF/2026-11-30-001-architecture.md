# 인수인계 #001 — 프로젝트 목표 및 아키텍처 초안

- 날짜: 2026-11-30
- 유형: 신규 모드 아키텍처 설계
- 저장소: https://github.com/RimWorldLilly/RimWorldDebugTools
- 기준 브랜치: main

## 사용자 요청 요약

RimWorld 1.7 전용 디버그/관리 모드. 플레이 중인 맵의 하단 메뉴에 '디버그' 버튼을 추가하고, 전체 맵 작업 영역을 덮는 창에서 객체 생성 페이지를 제공한다. 좌측 약 1/5은 카테고리, 우측 약 4/5는 60×60 객체 그리드. 아이콘이 없는 객체도 지원한다. 하단에는 필요한 경우 구조물 재료 선택, 스택 가능한 아이템의 1~1억 수량 슬라이더와 숫자 입력을 제공한다.

## 저장소 상태

GitHub API로 확인한 프로젝트 저장소는 2026-11-30에 생성된 빈 저장소(size 0)였다. 기존 소스/프로젝트 파일을 수정하거나 제거하지 않았다. 이번 요청에서는 구현보다 설계·인수인계 문서를 먼저 작성한다.

## 소스 확인 결과

다음 RimWorld 1.7 디컴파일 파일을 참고했다.

- `Assembly-CSharp/RimWorld/MainButtonDef.cs`
- `Assembly-CSharp/RimWorld/MainButtonWorker.cs`
- `Assembly-CSharp/RimWorld/MainTabWindow.cs`
- `Assembly-CSharp/RimWorld/MainTabsRoot.cs`
- `Assembly-CSharp/Verse/BuildableDef.cs`
- `Assembly-CSharp/RimWorld/GenStuff.cs`
- `Assembly-CSharp/Verse/ThingMaker.cs`
- `Assembly-CSharp/Verse/GenSpawn.cs`
- `Assembly-CSharp/Verse/GenPlace.cs`
- `Assembly-CSharp/Verse/Thing.cs`
- `Assembly-CSharp/Verse/Designator.cs`
- `Assembly-CSharp/Verse/DesignatorManager.cs`
- `Assembly-CSharp/RimWorld/Designator_Place.cs`

빌드 기준은 사용자가 링크한 Cheat Work 프로젝트다. 해당 프로젝트의 csproj는 net10.0을 사용하며 Assembly-CSharp.dll과 UnityStubs.dll을 참조한다. Build.bat은 dotnet build를 호출한다.

## 주요 설계 결정

1. 게임의 하단 메인 버튼은 XML `MainButtonDef`로 추가한다.
2. 기본 MainButtonWorker의 Visible 조건에는 CurrentMap 필터가 없으므로, 월드맵에서 버튼을 숨길 사용자 정의 Worker가 필요하다.
3. 전체화면 창은 `MainTabWindow`를 사용한다. 이 클래스는 하단 35px 버튼 바 위에 정렬되므로 RequestedTabSize를 screenWidth × (screenHeight - 35)로 설정한다.
4. 내부 페이지 탭은 현재 '객체 생성' 하나다. 별도 창 제목은 없다.
5. 구조물 하위 분류에는 DesignationCategoryDef, 아이템 하위 분류에는 ThingCategoryDef 트리를 활용한다.
6. Pawn은 ThingDef를 그대로 ThingMaker.MakeThing으로 만들면 안 되므로 PawnKindDef/PawnGenerator를 별도 처리기로 둔다.
7. 구조물 재료는 BuildableDef.MadeFromStuff와 GenStuff.AllowedStuffsFor를 기준으로 선택한다.
8. 아이템 수량은 총 단위 수이며, 1~100,000,000 범위를 UI에 제공한다.
9. Thing 스폰 시 stackCount가 stackLimit보다 크면 초과분이 잘린다. 따라서 stackLimit 이하의 여러 스택으로 분리한다.
10. 대량 수량은 한 번의 UI 이벤트에서 전부 생성하지 않는다. 진행/취소 가능한 SpawnBatchQueue로 제한된 양씩 생성한다.
11. 배치는 사용자 정의 Designator_Place 기반으로 구현해 맵 셀 입력, 고스트 프리뷰, 회전, 취소를 기존 게임 흐름에 맞춘다. 청사진이 아니라 완성된 객체를 직접 스폰한다.
12. 초기 기능에는 Harmony 패치가 필수적이지 않으므로 Harmony를 강제 의존성으로 추가하지 않는다.

## 이번 요청에서 만든 문서

- `AI_CONTEXT.md`: 다른 AI가 다음 작업을 바로 시작할 수 있도록 목적, 상태, 설계, API, 규칙을 정리한 최신 스냅샷.
- `docs/ARCHITECTURE.md`: UI 레이아웃, 카테고리, 생성 처리, 배치 흐름, 빌드 및 검증 기준.
- `docs/HANDOFF/2026-11-30-001-architecture.md`: 이번 요청의 변경·결정 기록.

## 구현 여부 및 테스트

- C# 소스 구현: 아직 없음
- About.xml / csproj / Build.bat: 아직 없음
- 컴파일: 실행하지 않음
- 게임 내 테스트: 실행하지 않음
- 이번 작업은 설계 문서화만 수행

## 다음 작업 시작 지점

1. 사용자가 아키텍처를 검토하고 바꾸길 원하는 항목을 반영한다.
2. About.xml, csproj, Build.bat 및 모드 디렉터리 뼈대를 만든다.
3. 사용자 정의 메인 버튼 Worker와 전체화면 MainTabWindow를 먼저 구현/빌드한다.
4. 객체 카탈로그 및 UI, 배치 Designator, 생성 처리기 순서로 진행한다.
5. 매 요청마다 AI_CONTEXT.md를 갱신하고 새로운 HANDOFF 파일을 추가한다.
