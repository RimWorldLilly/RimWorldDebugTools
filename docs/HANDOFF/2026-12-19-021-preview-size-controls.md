# 미리보기 크기 조절 UI

날짜: 2026-12-19
대상: RimWorld 1.7 / RimWorld Debug Tools

## 요구사항 및 배치
- 폰 생성 탭과 텍스처 추출 탭에서 미리보기 아이콘 크기를 사용자가 조절한다.
- 크기 조절 UI는 검색 텍스트박스 바로 오른쪽에 위치한다.
- 구성: `−` 버튼, 슬라이더, `+` 버튼, 현재 크기(px) 표시.
- 크기 조절 범위는 48~160px다. `− / +` 버튼은 8px 단위, 슬라이더는 1px 단위다.
- 폰과 텍스처 크기 설정은 독립적으로 유지하고, ModSettings에 전역 저장한다. 기본값은 모두 96px다.

## 구현
- `DebugToolsSettings`에 `pawnPreviewSize`와 `texturePreviewSize` 저장 필드 및 범위 제한 속성을 추가한다.
- 폰 생성/텍스처 추출 페이지 각각의 검색행 오른쪽에 크기 조절 UI를 배치한다.
- 선택된 크기에 맞춰 폰/텍스처 타일의 미리보기 영역을 정사각형으로 그린다.
- 타일 너비/높이와 그리드 열 수를 런타임에 계산한다. 크기 변경 시 스크롤 위치는 맨 위로 이동한다.
- 크기 변경은 표시용 Rect와 열 배치만 변경한다. 폰 PNG 디스크/메모리 캐시 및 Texture2D 원본은 크기 변경으로 무효화하지 않는다.

## 변경 파일
- `Source/DebugToolsSettings.cs`
- `Source/UI/PawnGeneration/PawnGenerationPage.cs`
- `Source/UI/TextureExtraction/TextureExtractionPage.cs`
- `About/About.xml`
- `CHANGELOG.txt`
- `AI_CONTEXT.md`
- `docs/HANDOFF/2026-12-19-021-preview-size-controls.md`

## 검증 상태
- RimWorldLib의 `Verse.Widgets.HorizontalSlider(Rect, float, float, float, bool, string, string, string, float)` 시그니처를 확인했다.
- 이 작업 실행 환경에서는 RimWorld 1.7 설치 DLL/.NET SDK를 사용한 컴파일 및 실제 게임 내 테스트를 수행하지 않았다.
- 사용자 환경에서 Build.bat 실행 후 검색창과 컨트롤의 겹침, 48/96/160px 설정, 열 수 자동 변경, 캐시 재사용, 모드 재실행 후 설정 저장 상태를 확인해야 한다.
