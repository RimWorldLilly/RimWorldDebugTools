# 2026-12-07-015 — 전역 즐겨찾기

## 요청
객체 생성 화면에 즐겨찾기를 추가하고 모든 월드/세이브에서 공유되는 전역 저장으로 구현한다.

## 구현
- DebugToolsSettings : ModSettings에 ThingDef.defName 목록을 저장한다.
- ModEntry가 설정 인스턴스를 보유하며 별표 토글 직후 Mod.WriteSettings()를 호출한다.
- 기존 계층형 트리 맨 위에 가상 ★ 즐겨찾기 노드를 추가한다.
- 객체 타일 우측 상단에 ★/☆ 토글을 추가하고 타일 선택 처리보다 먼저 클릭을 판정한다.
- 모드 비활성화로 Def가 로드되지 않아도 defName은 유지되며 재활성화 시 다시 표시된다.

## 변경 파일
Source/DebugToolsSettings.cs (신규), Source/ModEntry.cs, Source/UI/MainTabWindow_DebugTools.cs, Source/UI/ObjectCreation/ObjectCreationPage.cs, Source/UI/ObjectCreation/ObjectGrid.cs, AI_CONTEXT.md, docs/ARCHITECTURE.md, CHANGELOG.txt, About/About.xml.

## API 확인
RimWorldLib 1.7 소스에서 Mod.GetSettings<T>(), Mod.WriteSettings(), ModSettings.ExposeData(), Scribe_Collections.Look<T>(ref List<T>, string, LookMode, ...) 시그니처를 확인했다.

About.xml에는 modClass를 지정하지 않는다. RimWorld 1.7의 LoadedModManager.CreateModClasses()가 모드 어셈블리에 포함된 Verse.Mod 하위 클래스를 자동 검색해 Mod 인스턴스를 생성한다.

## 검증
컴파일 및 게임 내 테스트는 미실행이다. 사용자 환경에서 Build.bat, 즐겨찾기 추가/해제, 재시작 후 유지, 새 월드/다른 세이브 간 공유를 확인해야 한다.
