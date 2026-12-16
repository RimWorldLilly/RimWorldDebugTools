# 2026-12-16-019 — 폰 타일 영구 PNG 썸네일 캐시

## 요청

폰 타일 이미지가 Def 및 원본 PNG 파일에 변화가 없으면 기존 PNG 썸네일을 재사용하도록 개선.

## 변경 요약

- 버전: 0.2.120 (RimWorld 1.7 전용).
- 새 파일: Source/UI/PawnGeneration/PawnTileImageCache.cs.
- 폰 타일 미리보기는 실제 Pawn 초상화를 PNG로 저장한다. 저장 위치는 GenFilePaths.ConfigFolderPath/RimWorldDebugTools/PawnTileCache.
- 파일명은 폰 Entry 키를 SHA-256으로 해시해 구성하고, 썸네일 .png와 검증 정보 .meta를 함께 저장한다.
- 메타데이터 서명은 폰/Def 외형 설정과 렌더 트리의 Graphic.path/maskPath, 활성 모드에서 선택된 원본 텍스처 파일의 길이/UTC 수정 시각을 사용한다.
- 월드 폰은 ThingID, 종족/종류, 체형/머리/헤어/수염/문신, 색상, 의류/재료, 유전자, hediff 및 회전 모드 정보를 서명한다.
- 고정 폰은 FixedPawnDef와 PawnKindDef/race Def 정보를 서명한다. 유효 캐시가 있으면 미리보기 Pawn을 생성하지 않는다.
- 메모리 LRU는 최대 64개. 영구 디스크 캐시는 재실행 후에도 사용한다.
- 가시 타일만 큐에 등록하며 Repaint당 최대 한 건, 작업 사이 최소 0.08초 간격으로 캐시 로드 또는 생성한다. 처리 중에는 Def 아이콘을 표시한다.
- 타일 및 하단 선택 미리보기는 동일한 PNG 캐시를 공유한다. 기존 선택 초상화 체크박스는 제거했다.
- 고정 폰 임시 미리보기 Pawn 캐시 최대 수량은 1개다.

## 변경 파일

- Source/UI/PawnGeneration/PawnGenerationPage.cs
- Source/UI/PawnGeneration/PawnTileImageCache.cs (신규)
- About/About.xml
- CHANGELOG.txt
- AI_CONTEXT.md
- docs/ARCHITECTURE.md
- docs/HANDOFF/2026-12-16-019-pawn-tile-png-cache.md

## 구현 주의점

- 썸네일 PNG의 원본은 RimWorld PortraitsCache.Get 결과이며 PNG 변환은 RenderTexture → ReadPixels → EncodeToPNG 순서다.
- 원본 텍스처 변경 확인은 활성 ModContentPack의 Texture2D contentList에서 그래픽 경로를 찾고 해당 loose texture 파일 크기/수정 시각을 확인한다.
- AssetBundle 전용 텍스처는 loose PNG 파일 타임스탬프를 직접 확인할 수 없으며 현재 로드 경로 상태를 메타데이터에 반영한다.
- 캐시는 저장 설정 폴더 하위라 모드 폴더 업데이트/재빌드와 별개로 유지된다.
- RefreshCatalog는 메모리 썸네일을 해제해 Def/PNG 캐시 상태를 다시 확인하게 한다.

## 확인 결과 및 미완료

- 소스 정적 검사만 수행했다. showSelectedPawnPortrait 체크박스와 타일의 직접 DrawPawnPortrait 호출은 제거했다.
- 그리드에서 현재 보이는 항목만 이미지 요청하며 Repaint당 최대 한 항목, 작업 사이 최소 0.08초 간격으로 처리하도록 구성했다.
- 이 실행 환경에는 사용자 RimWorld 1.7 설치 DLL과 dotnet CLI가 없어 컴파일하지 못했다.
- 인게임 FPS/VRAM, 최초 PNG 생성, 게임 재시작 후 캐시 적중, Def/원본 PNG 변경 후 해당 캐시만 재생성 여부는 아직 테스트되지 않았다.
- 사용자 환경에서 모드 루트의 Build.bat을 실행해 새 RimWorldDebugTools.dll을 빌드해야 한다. GitHub 소스 커밋만으로 기존 1.7/Assemblies/RimWorldDebugTools.dll은 바뀌지 않는다.

## 다음 확인 순서

1. 첫 진입 시 화면에 보이는 타일만 순차적으로 PNG 생성되는지 확인한다.
2. 게임을 완전히 종료한 뒤 다시 실행해 동일 타일이 디스크 PNG를 재사용하는지 확인한다.
3. 원본 의상/몸체/머리 PNG의 파일 크기 또는 수정 시각을 바꾸고 해당 타일만 다시 생성되는지 확인한다.
4. Pawn의 외형/의류/유전자 또는 FixedPawnDef 설정을 바꾸었을 때 기존 썸네일이 무효화되는지 확인한다.
5. 큰 세이브에서 초기 생성 과정의 FPS와 VRAM을 비교한다.
