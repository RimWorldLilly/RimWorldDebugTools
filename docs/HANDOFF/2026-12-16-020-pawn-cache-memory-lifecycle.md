# 2026-12-16-020 — 폰 타일 캐시 메모리 수명 관리

## 요청

폰 생성 페이지에는 화면에 보이는 타일이 약 66개 있다. 기존 메모리 LRU 상한이 64개라 스크롤로 왕복할 때 이미 로드했던 PNG 썸네일이 퇴출되어 디스크에서 반복 로드되는 문제가 있었다.

요구한 동작:
- 폰 생성 페이지를 열면 전체 폰 타일 PNG를 프리로드.
- 폰 페이지 또는 디버그 창을 사용하는 동안 로드한 썸네일을 메모리에 유지. 고정 수량 제한은 두지 않는다.
- 디버그 창 자체를 닫은 뒤 일정 시간 기다린 후 메모리를 비운다.
- 상위 창이 열린 상태에서 내부 페이지 탭만 이동한 경우에는 메모리를 해제하지 않는다.

## 구현 요약

- 버전: 0.2.159 (RimWorld 1.7 전용).
- 기존 PawnTileImageCache의 최대 64개 LRU 제한과 LRU 목록을 제거했다. 메모리 Dictionary는 현재 세션에 로드된 모든 썸네일 Texture2D를 유지한다.
- 폰 페이지를 열면 현재 allEntries 전체를 pendingTileImageEntries에 큐잉한다. 기존 디스크 PNG가 존재하는지/서명이 유효한지 확인하고, 유효한 항목은 재사용한다.
- 캐시 적중/디스크 PNG 로드는 Repaint당 최대 8개씩 처리한다. 캐시 미스 또는 무효 항목은 실제 Pawn 초상화 렌더링과 PNG 인코딩이 필요하므로 최소 0.08초 간격으로 한 항목씩 처리한다.
- 현재 프리로드 큐에서 서명을 확인해 성공한 항목만 validatedTileImageKeys에 등록한다. 이전 세션의 stale Texture2D를 검증 전에 타일에 노출하지 않는다.
- 타일과 하단 선택 미리보기는 동일한 Texture2D 메모리 캐시를 공유한다.
- 폰 페이지에서 객체 생성/텍스처 추출 페이지로 이동하면 프리로드 큐를 지우고 처리를 중지하지만 메모리 캐시는 유지한다. 다시 폰 페이지에 진입하면 전체 카탈로그를 다시 큐에 넣어 캐시를 검증한다.
- 디버그 창의 PostClose에서 60초 유예 타이머를 시작한다. 60초 내 재개방 시 타이머를 취소한다.
- PawnTileImageCacheCleanupComponent : GameComponent가 GameComponentUpdate에서 만료 시간을 검사한다. 만료되면 모든 Texture2D에 UnityEngine.Object.Destroy를 호출하고 메모리 Dictionary를 비운다. RimWorld 1.7의 Game.FillComponents가 GameComponent 하위 클래스를 자동으로 발견하므로 별도 XML 등록은 없다.
- Def/원본 PNG 서명 검증은 메모리 적중에도 수행한다. 외형/Def/원본 텍스처 파일 상태가 변했으면 메모리의 이전 Texture2D를 제거한 뒤 디스크 PNG 또는 새 Pawn 렌더링으로 갱신한다.

## 변경 파일

- Source/UI/MainTabWindow_DebugTools.cs
- Source/UI/PawnGeneration/PawnGenerationPage.cs
- Source/UI/PawnGeneration/PawnTileImageCache.cs
- CHANGELOG.txt
- AI_CONTEXT.md
- docs/ARCHITECTURE.md
- docs/HANDOFF/2026-12-16-020-pawn-cache-memory-lifecycle.md (신규)
- About/About.xml

## 검증 상태

- GitHub 소스 정적 확인을 수행했다. 고정 LRU 상한, LRU 링크드 리스트, visible-only 캐시 큐는 제거했다.
- 전체 allEntries 큐잉, Repaint당 최대 8개 캐시 적중 처리, 실제 렌더 캐시 미스당 0.08초 제한, 페이지/창 수명 콜백, 60초 후 GameComponent 업데이트를 반영했다.
- RimWorld 1.7 DLL과 dotnet CLI가 이 실행 환경에 없어 컴파일/인게임 실행은 검증하지 못했다. 사용자 환경의 Build.bat 재빌드가 필요하다.

## 사용자 환경 테스트 순서

1. 폰 생성 페이지 첫 진입에서 전체 카탈로그가 순차적으로 프리로드되는지 확인한다.
2. 화면 아래로 스크롤한 뒤 맨 위로 돌아왔을 때 이미 로드한 PNG가 즉시 표시되는지 확인한다.
3. 폰 탭에서 객체 생성/텍스처 추출 탭으로 이동하고 다시 돌아왔을 때 메모리 캐시가 유지되는지 확인한다.
4. 디버그 창 전체를 닫고 60초 이내 다시 열어 캐시가 유지되는지 확인한다.
5. 디버그 창을 닫고 60초 이상 지난 뒤 다시 열어 Texture2D가 해제된 후 디스크 PNG에서 재로드되는지 확인한다.
6. 프리로드 중 FPS, VRAM, 메모리 사용량과 폰/Def/원본 PNG 변경 시 해당 썸네일만 갱신되는지 확인한다.

## 주의점

- 메모리 캐시는 폰 페이지 사용 중 개수 제한 없이 유지하므로 폰 항목이 수천 개 이상인 모드팩에서는 Texture2D 메모리 사용량이 증가할 수 있다. 대신 이 메모리는 디버그 창 종료 60초 후 해제된다.
- 디스크 PNG와 .meta 파일은 세션 메모리 해제와 무관하게 보존한다.
