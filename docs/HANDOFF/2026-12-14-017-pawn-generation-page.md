# 2026-12-14-017 — 폰 생성 페이지

## 요청

RimWorldDebugTools 상단에 폰 생성 탭을 추가한다. 좌측에 소속 모드 목록을 두고 우측에 폰 목록과 정사각형 초상화를 표시한다. Fixed Pawn Generate가 설치된 경우 고정 폰 Def도 포함하되, 해당 모드는 필수가 아니어야 한다.

## 구현

- MainTabWindow_DebugTools에 객체 생성, 폰 생성, 텍스처 추출 3개 탭을 연결했다. 기존 두 페이지의 렌더링 경로는 유지했다.
- PawnGenerationPage는 월드 폰과 선택적 고정 폰 Def를 단일 목록 모델로 구성한다.
- 좌측은 모드별 그룹 및 모드 검색, 우측은 폰 검색과 전체/월드/고정 유형 필터, 가변 열의 정사각형 초상화 타일이다.
- 월드 폰 목록은 Find.WorldPawns.AllPawnsAlive를 사용한다. 선택하면 해당 폰의 race와 연결된 PawnKindDef를 선택할 수 있고 PawnGenerator.RedressPawn으로 재정비한 뒤 현재 맵에 스폰한다.
- 초상화는 PortraitsCache.Get을 사용하고 보이는 타일만 그린다.
- Fixed Pawn Generate는 About.xml의 loadAfter만 사용한다. 필수 modDependencies와 csproj DLL 참조는 추가하지 않았다.
- FixedPawnOptionalApi는 리플렉션으로 FPG 타입을 찾고 활성 ModContentPack.AllDefs에서 FixedPawnDef를 수집한다. 미리보기는 GenerateFixedPawnWithDef(def, false), 실제 생성은 GenerateFixedPawnWithDef(def, true)를 호출한다.
- 고정 폰 미리보기는 최대 24개로 제한하며, 임시 생성한 미스폰 Pawn만 캐시 제거 때 파괴한다. Unique Def의 기존 관리 Pawn이 있으면 해당 Pawn을 미리보기로 재사용한다. CurPawnDef를 호출 전 값으로 복원한다.

## 변경 파일

- Source/UI/MainTabWindow_DebugTools.cs
- Source/UI/PawnGeneration/PawnGenerationPage.cs (신규)
- About/About.xml
- CHANGELOG.txt
- README.md
- docs/ARCHITECTURE.md
- AI_CONTEXT.md
- docs/HANDOFF/2026-12-14-017-pawn-generation-page.md (신규)

## 빌드 및 테스트

- RimWorld 1.7의 PawnGenerator, PortraitsCache, DebugTools 및 Fixed Pawn Generate의 FixedPawnDef/FixedPawnUtility API 시그니처를 확인했다.
- 컴파일 및 인게임 테스트는 실행하지 않았다. 사용자 설치 환경에서 Build.bat 실행이 필요하다.
- 기존 추적 바이너리 1.7/Assemblies/RimWorldDebugTools.dll은 재빌드하지 않았다. 새 소스를 사용하려면 모드 루트 Build.bat을 실행해야 한다.

## 다음 확인 항목

1. Build.bat의 컴파일 결과 확인.
2. Fixed Pawn Generate 미설치 상태에서 월드 폰 기능이 정상 작동하는지 확인.
3. FPG 설치 상태에서 FixedPawnDef 목록, 미리보기, Unique 폰 재사용 및 실제 배치를 확인.
4. 다수 폰이 있는 모드팩에서 스크롤/초상화 생성 성능과 임시 미리보기 Pawn 정리 여부를 확인.
