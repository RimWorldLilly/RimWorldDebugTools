# 객체 생성 미리보기 크기 조절

날짜: 2026-12-19
대상: RimWorld 1.7 / RimWorld Debug Tools

## 요구사항
- 객체 생성 탭에도 폰 생성/텍스처 추출 탭과 같은 미리보기 크기 조절 UI를 추가한다.
- 컨트롤은 오른쪽 객체 검색 텍스트박스 바로 오른쪽에 둔다.
- 구성은 `−` 버튼, 연속 슬라이더, `+` 버튼, 현재 px 표시다.
- 범위 48~160px, 버튼 조절은 8px, 슬라이더는 1px 단위다.
- 객체 생성용 크기는 폰/텍스처 미리보기 크기와 독립적으로 저장한다.

## 구현
- `DebugToolsSettings.ObjectPreviewSize` 및 `objectPreviewSize` Scribe 저장값을 추가했다.
- 기본값을 기존 객체 타일 크기인 60px로 지정하여 초기 UI의 크기를 유지한다.
- `ObjectCreationPage` 검색행 우측에 크기 컨트롤을 배치한다.
- `ObjectGrid.Draw`에 미리보기 크기를 전달하고, 타일의 너비/높이, 그리드 열 수, 아이콘 영역을 설정값에 맞춰 계산한다.
- 타일은 정사각형을 유지하고 이름은 타일 하단에 표시한다. 크기를 변경하면 스크롤을 맨 위로 초기화한다.

## 변경 파일
- `Source/DebugToolsSettings.cs`
- `Source/UI/ObjectCreation/ObjectCreationPage.cs`
- `Source/UI/ObjectCreation/ObjectGrid.cs`
- `About/About.xml`
- `CHANGELOG.txt`
- `AI_CONTEXT.md`
- `docs/HANDOFF/2026-12-19-022-object-preview-size-controls.md`

## 검증
- RimWorld 1.7 `Widgets.HorizontalSlider` 시그니처는 직전 미리보기 크기 조절 작업에서 확인했다.
- 실제 Build.bat 컴파일 및 인게임 UI 테스트는 아직 수행하지 않았다.
- 사용자 환경에서 48/60/96/160px, 아이콘과 항목명 간격, 열 수, 검색창과 컨트롤의 겹침, 설정 저장/독립 유지 여부를 검증해야 한다.
