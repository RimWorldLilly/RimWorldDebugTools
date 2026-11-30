# HANDOFF 005 — SpawnRequest 이름 충돌 수정

- 날짜: 2026-11-30
- 저장소: `RimWorldLilly/RimWorldDebugTools`
- 브랜치: `main`

## 사용자 빌드 오류

사용자가 RimWorldDebugTools의 net10.0 빌드에서 다음 두 오류를 보고했다.

```
Designator_DebugPlace.cs(13,26): error CS0104:
'SpawnRequest'은(는) 'Lilly.RimWorldDebugTools.Objects.SpawnRequest' 및
'RimWorld.SpawnRequest' 사이에 모호한 참조입니다.

Designator_DebugPlace.cs(27,38): error CS0104:
'SpawnRequest'은(는) 'Lilly.RimWorldDebugTools.Objects.SpawnRequest' 및
'RimWorld.SpawnRequest' 사이에 모호한 참조입니다.
```

## 원인

파일에서 `using RimWorld;`와 `using Verse;`를 사용하고, 여기에 모드의
`Lilly.RimWorldDebugTools.Objects` 네임스페이스까지 가져와 게임 API의
`RimWorld.SpawnRequest`와 모드 클래스 `Objects.SpawnRequest`가
동시에 단순 이름 `SpawnRequest`로 보였다.

## 수정

`Designator_DebugPlace.cs`에서 네임스페이스 전체 가져오기를 타입 별칭으로 변경했다.

```csharp
using ModSpawnRequest = Lilly.RimWorldDebugTools.Objects.SpawnRequest;
```

필드 및 생성자 매개변수의 타입도 `SpawnRequest` 대신 `ModSpawnRequest`를
사용하도록 변경했다. 런타임 동작과 실제 요청 클래스는 바뀌지 않는다.

## 변경 파일

- `Source/Placement/Designator_DebugPlace.cs`
- `AI_CONTEXT.md`
- `docs/ARCHITECTURE.md`
- `docs/HANDOFF/2026-11-30-005-spawnrequest-name-collision.md`

## 검증 상태

- 수정 전 컴파일 오류는 사용자가 제공한 로그로 확인했다.
- 현재 작업 환경에는 .NET SDK CLI와 RimWorld 1.7 게임 DLL이 없어 수정 후 컴파일은 실행하지 못했다.
- 수정 후 사용자 PC에서 Build.bat 또는 기존 빌드 명령으로 재빌드가 필요하다.
