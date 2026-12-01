# 스테이지 목록

`GamePage.prefab`은 기획의 STAGES 초안을 표시합니다. `StageScroller`는 `com.dakgg.ui` 0.4.0의 `ReuseScroller<StageListItem, StageCell>`을 상속하고, `StageCell.prefab`을 재사용합니다. 상단 요약·이어하기, 목록 하단 안내와 배너 자리는 고정되고 행만 세로 스크롤됩니다.

`GamePage`는 `TableData.Current.Questions`의 `stage`별 하위 사전을 사용해 스테이지를 번호순으로 표시합니다. 현재 데이터는 31개 스테이지에 문제 10개씩 배정되어 있습니다. 진행 데이터 연결 전 초기 상태는 모두 `NotStarted`입니다.

실제 진행 데이터가 준비되면 다음 API로 교체합니다. 빈 목록은 이어하기 버튼을 비활성화합니다.

```csharp
page.SetStages(stages);
page.StageSelected += stage => OpenStage(stage.Id);
```

행과 이어하기 버튼은 같은 `StageSelected` 이벤트를 전달합니다. 게임 규칙·플레이 화면 진입은 아직 정의되지 않아 이벤트 이후 동작은 소비자가 연결합니다. 홈 버튼은 현재 진입 화면인 `TitleScene`으로 돌아갑니다.

`StagePageLayout`은 현재 씬의 캔버스 인스턴스에 가로 390 기준 스케일을 적용해 글자를 선명하게 표시합니다. 공통 캔버스 프리팹은 변경하지 않습니다. 배너는 광고 SDK가 연결되지 않은 초안 자리이며, 하단 24 여백은 실제 기기 안전 영역을 계산한 값이 아닙니다.

UI 텍스트는 TextMeshPro를 사용합니다. 한글 UI에는 [Google Fonts의 Noto Sans KR](https://github.com/google/fonts/tree/main/ofl/notosanskr)의 굵기 400 정적 폰트와 동적 SDF 폰트 에셋을 사용하며, 추가 한글은 소스 폰트에서 아틀라스에 생성합니다. 배포 라이선스는 `Assets/Graphic/UI/Fonts/OFL.txt`에 포함합니다.

스프라이트는 3x 리소스만 사용합니다. `rounded-panel@3x.png`은 PPU 300과 9-slice 테두리를 유지하며, 1x·2x 리소스는 프로젝트에서 제거했습니다.

`Assets/TextMesh Pro`에는 TMP 설정, 줄바꿈 규칙 2개, 기본 스타일 시트, 사용 중인 `TMP_SDF-Mobile.shader`와 해당 셰이더의 `TMPro_Properties.cginc`만 유지합니다. 예제·Liberation Sans·EmojiOne·미사용 셰이더는 제거했으며 기본 스프라이트 에셋은 비워 둡니다. UI 폰트는 `Assets/Graphic/UI/Fonts`의 Noto Sans KR을 사용합니다.
