# HANDOFF 006 — 네임스페이스 및 확장 메서드 컴파일 오류 수정

- 날짜: 2026-11-30
- 저장소: `RimWorldLilly/RimWorldDebugTools`
- 브랜치: `main`

## 사용자 빌드 오류

두 번째 사용자 빌드에서 아래 9개 오류가 보고되었다.

1. `MainTabWindow_DebugTools.cs`에서 `UI.screenWidth`, `UI.screenHeight`가 현재 네임스페이스 `Lilly.RimWorldDebugTools.UI`로 해석됨 (CS0234)
2. `Designator_DebugPlace.cs`에서 `ThingSpawnHandler`를 찾을 수 없음 (CS0103) — 클래스는 `Lilly.RimWorldDebugTools.Objects` 네임스페이스에 있음
3. `MainTabWindow_DebugTools.cs`에서 모드 `SpawnRequest`와 `RimWorld.SpawnRequest`가 충돌함 (CS0104)
4. `Designator_DebugPlace.cs`에서 `UI.MouseCell()`가 모드의 UI 네임스페이스로 해석됨 (CS0234)
5. `SoundDef.PlayOneShotOnCamera` 확장 메서드를 찾을 수 없음 (CS1061)

## 원인 및 수정

### UI 타입 이름 가림

모드의 UI 네임스페이스와 게임의 `Verse.UI` 타입 이름이 같아서 단순 `UI` 참조가 잘못 해석되었다.

- 창 크기: `Verse.UI.screenWidth`, `Verse.UI.screenHeight`
- 마우스 셀: `Verse.UI.MouseCell()`

### Handler 네임스페이스

`ThingSpawnHandler`는 `Lilly.RimWorldDebugTools.Objects`에 있으므로
`Designator_DebugPlace.cs`에 해당 namespace using을 추가했다.

### SpawnRequest 이름 충돌

`MainTabWindow_DebugTools.cs`도 아래 별칭을 사용하도록 변경했다.

```csharp
using ModSpawnRequest = Lilly.RimWorldDebugTools.Objects.SpawnRequest;
```

### 사운드 확장 메서드

RimWorld 1.7 기준 게임 소스의 `SoundStarter.cs`에서
`PlayOneShotOnCamera(this SoundDef soundDef, Map onlyThisMap = null)`는
`Verse.Sound` 네임스페이스의 확장 메서드다. 따라서
`Designator_DebugPlace.cs`에 다음 using을 추가했다.

```csharp
using Verse.Sound;
```

기준 소스: https://github.com/RimWorldLilly/RimWorldLib/blob/main/Assembly-CSharp/Verse/Sound/SoundStarter.cs

## 수정 파일

- `Source/UI/MainTabWindow_DebugTools.cs`
- `Source/Placement/Designator_DebugPlace.cs`
- `AI_CONTEXT.md`
- `docs/ARCHITECTURE.md`
- `docs/HANDOFF/2026-11-30-006-namespace-and-extension-errors.md`

## 검증 상태

- 각 API/타입의 namespace는 RimWorldLib 1.7 소스에서 확인했다.
- 수정 후 컴파일은 아직 실행하지 않았다. 현 작업 환경에는 .NET CLI와 RimWorld 1.7 DLL이 없다.
- 사용자 PC에서 재빌드한 결과를 확인해야 한다.
