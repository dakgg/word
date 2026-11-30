# 스테이지 목록

`GamePage.prefab`은 기획의 STAGES 초안을 표시합니다. `StageScroller`는 `com.dakgg.ui` 0.4.0의 `ReuseScroller<StageListItem, StageCell>`을 상속하고, `StageCell.prefab`을 재사용합니다. 상단 요약·이어하기, 목록 하단 안내와 배너 자리는 고정되고 행만 세로 스크롤됩니다.

프리팹의 `_previewStages` 12개는 이미지와 같은 상태 비교용 예시입니다. 완료 2개와 진행 중 1개를 실제 사용자 진행으로 저장하지 않습니다. 기존 문제 테이블의 `group`을 스테이지로 해석하는 규칙도 추가하지 않았습니다.

실제 스테이지·진행 데이터를 준비한 후 다음 API로 교체합니다. 빈 목록은 안내 문구를 표시하고 이어하기 버튼을 비활성화합니다.

```csharp
page.SetStages(stages);
page.StageSelected += stage => OpenStage(stage.Id);
```

행과 이어하기 버튼은 같은 `StageSelected` 이벤트를 전달합니다. 게임 규칙·플레이 화면 진입은 아직 정의되지 않아 이벤트 이후 동작은 소비자가 연결합니다. 홈 버튼은 현재 진입 화면인 `TitleScene`으로 돌아갑니다.

`StagePageLayout`은 현재 씬의 캔버스 인스턴스에 가로 390 기준 스케일을 적용해 글자를 선명하게 표시합니다. 공통 캔버스 프리팹은 변경하지 않습니다. 배너는 광고 SDK가 연결되지 않은 초안 자리이며, 하단 24 여백은 실제 기기 안전 영역을 계산한 값이 아닙니다.

한글 UI에는 [Google Fonts의 Noto Sans KR](https://github.com/google/fonts/tree/main/ofl/notosanskr)을 사용합니다. 원본 가변 폰트에서 굵기 400의 정적 인스턴스를 생성했으며, 배포 라이선스는 `Assets/Graphic/UI/Fonts/OFL.txt`에 포함합니다.
