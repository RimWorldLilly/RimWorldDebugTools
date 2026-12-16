# 2026-12-16-018 — 폰 생성 페이지 긴급 성능 완화

## 사용자 증상
폰 생성 페이지에서 비정상적으로 심한 랙이 발생하여 게임을 플레이할 수 없다고 보고했다.

## 확인된 코드상 위험 요인
1. 각 보이는 폰 타일에서 PortraitsCache.Get을 호출해 Pawn의 실제 렌더 이미지를 가져왔다.
2. 고정 폰 타일은 목록을 그리는 시점에 GenerateFixedPawnWithDef(def, false)를 호출해 임시 Pawn을 생성할 수 있었다.
3. DrawSelectionFooter는 매 GUI Repaint에서 전체 폰 목록에 FirstOrDefault를 실행했다.
4. 모드 패널의 전체 폰 수 역시 매 GUI Repaint에서 전체 목록을 다시 순회했다.

## 수정
- 폰 타일의 실제 Pawn 렌더링과 고정 폰 미리보기 생성 제거. 기본 타일은 PawnKindDef/종족 ThingDef의 Def 아이콘만 표시.
- 실제 초상화는 기본 꺼짐인 "선택 폰 실물 초상화" 옵션을 켠 경우에만 선택 항목 한 개에 대해 수행.
- 고정 폰 미리보기 캐시 상한을 24개에서 1개로 줄이고 새 선택 시 기존 임시 미리보기 캐시 정리.
- 선택 항목을 selectedEntry 필드로 유지해 매 프레임 전체 목록 검색을 제거.
- 모드별 항목 수는 이미 계산한 ModGroup.Count 합계를 사용해 매 프레임 순회를 제거.

## 변경 파일
- Source/UI/PawnGeneration/PawnGenerationPage.cs
- About/About.xml (버전 0.2.119)
- CHANGELOG.txt
- AI_CONTEXT.md
- docs/ARCHITECTURE.md
- docs/HANDOFF/2026-12-16-018-pawn-page-performance-hotfix.md

## 빌드 및 테스트
- 이 실행 환경에서는 RimWorld 설치 DLL 및 dotnet CLI를 이용한 컴파일을 수행하지 못했다.
- 실제 게임 내 FPS/VRAM 비교는 사용자 모드팩에서 확인해야 한다.

## 다음 단계
1. Build.bat 실행 및 컴파일 오류 수정.
2. 폰 생성 탭 최초 진입 시 FPS/VRAM 확인.
3. 실물 초상화 옵션을 끈 상태에서 스크롤 성능 확인.
4. 옵션 활성화 시 선택 폰 한 개만 초상화가 생성되는지 확인.
5. 월드 폰 수가 매우 큰 세이브에서 초기 카탈로그 구성 시간이 허용 가능한지 확인.
