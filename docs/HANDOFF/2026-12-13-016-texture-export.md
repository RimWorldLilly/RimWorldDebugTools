# 2026-12-13-016 — 텍스처 검색 및 PNG 추출 탭

## 요청
RimWorldDebugTools 전체화면 창 상단에 텍스처 추출 탭을 추가한다. 페이지 상단 검색, 텍스처 바둑판 목록/항목별 체크박스, 하단 필터 결과 전체 체크와 PNG 추출 버튼, 추출 전 저장 폴더 지정을 제공한다.

## 변경 파일
- Source/UI/MainTabWindow_DebugTools.cs
- Source/UI/TextureExtraction/TextureEntry.cs
- Source/UI/TextureExtraction/TextureCatalog.cs
- Source/UI/TextureExtraction/TextureExtractionPage.cs
- Source/UI/TextureExtraction/TextureFolderPickerWindow.cs
- Source/UI/TextureExtraction/TextureExportProgressWindow.cs
- AI_CONTEXT.md
- docs/ARCHITECTURE.md
- CHANGELOG.txt
- About/About.xml

## 구현 내용
1. 기존 탭 바에 객체 생성/텍스처 추출 탭을 배치했다. 기본 선택 탭은 객체 생성이다.
2. 텍스처 카탈로그는 활성 모드의 ModContentHolder<Texture2D>.contentList를 원본 경로와 함께 인덱싱한다.
3. 활성 모드 AssetBundle의 Textures 경로는 GetAllAssetNames로 이름만 수집한다. 실제 Texture2D LoadAsset은 타일 미리보기/추출 시 지연 수행한다.
4. Resources.FindObjectsOfTypeAll<Texture2D>()에서 카탈로그에 연결되지 않은 현재 런타임 텍스처도 추가한다. 출처/경로를 식별할 수 없는 항목은 Runtime으로 표시한다.
5. 검색은 표시 이름, 파일 경로, 모드 이름, PackageId를 대상으로 한다. 필터 결과 전체 체크/해제는 현재 검색 결과에 한정된다.
6. 폴더 선택은 System.IO 기반의 게임 내 폴더 브라우저다. OS별 WinForms 참조를 추가하지 않았다.
7. PNG 변환은 임시 RenderTexture -> Graphics.Blit -> ReadPixels -> EncodeToPNG 방식이다. 임시 객체는 finally에서 해제한다.
8. 추출 진행 창은 프레임당 최대 한 장을 처리하고 성공/실패 개수를 표시한다. 결과는 선택 폴더 아래 PackageId/텍스처 상대 경로에 저장한다.

## 범위/한계
- 활성 모드의 콘텐츠 홀더와 로드된 AssetBundle, 현재 메모리에 올라온 런타임 텍스처만 대상이다. 비활성/미로드 모드 파일 시스템 전체를 크롤링하지 않는다.
- Resources 런타임 항목은 원본 경로를 알 수 없어 Runtime 폴더에 이름/instance ID를 붙여 저장한다.
- AssetBundle의 경로가 Texture 폴더 구조를 따르지 않거나 표준 이미지 확장자를 사용하지 않으면 목록에서 빠질 수 있다.
- 실제 게임 UI/PNG 출력은 아직 검증되지 않았다. 알파, 색상 공간, 수직 방향, 대형 텍스처, bundle load 예외를 사용자 RimWorld 1.7 설치에서 확인해야 한다.

## 빌드/검증 상태
- 이 작업 세션에서 dotnet CLI 및 RimWorld 1.7 설치 DLL을 이용한 빌드는 실행하지 않았다.
- 게임 내 실행/추출 테스트도 실행하지 않았다.
- 사용자 환경에서 모드 루트의 Build.bat을 실행하고, 텍스처 추출 탭을 열어 검색/개별 체크/필터 전체 체크/폴더 선택/PNG 저장을 확인해야 한다.
