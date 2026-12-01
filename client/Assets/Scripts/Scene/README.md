# 스테이지 목록

`GamePage.prefab`은 스테이지 목록을 표시합니다. `StageScroller`는 `com.dakgg.ui`의 `ReuseScroller<StageListItem, StageCell>`을 상속하고, `StageCell.prefab`을 재사용합니다.

`GamePage`는 `TableData.Current.Questions`의 `stage`별 하위 사전을 사용해 스테이지를 번호순으로 표시합니다. 현재 데이터는 50개 스테이지에 문제 10개씩, 총 500개를 배정합니다. 문제 ID와 번역 키는 유지하며 스테이지 내 `order` 값 1~10으로 출제 순서를 결정합니다. 기존 `order` 없는 데이터는 ID 순서로 처리합니다. 진행 데이터 연결 전 초기 상태는 모두 `NotStarted`입니다.

실제 진행 데이터가 준비되면 다음 API로 교체합니다. 빈 목록에서는 스테이지를 선택할 수 없습니다.

```csharp
page.SetStages(stages);
page.StageSelected += stage => Debug.Log($"Selected stage {stage.Id}");
```

행 선택과 `ContinueStage()`는 같은 `StageSelected` 이벤트를 전달하며, `GamePage`가 `ViewRequest.Open<PlayPage>()`로 플레이 화면을 엽니다. 중복 선택은 열린 요청이 끝날 때까지 무시합니다. 목록으로 돌아오면 기존 스크롤 위치를 유지합니다.

## 플레이 화면과 GameManager

`GamePage.prefab`, `StageCell.prefab`, `PlayPage.prefab`, `ConfirmModal.prefab`은 `word_design` 커밋 `df72240`의 스테이지·플레이·확인창 디자인을 따릅니다. 화면은 360 × 640 배치를 안전 영역에 맞춰 확대·축소하며, 스테이지 행은 312 × 44입니다. 목록의 홈·이어하기와 플레이의 목록 이동 버튼은 표시하지 않습니다. 시스템 뒤로 가기와 `ReturnToStages()`로 복귀할 수 있습니다. 배너는 광고 SDK 연결 전의 자리 표시입니다.

`GameManager.Instance`는 씬 전환 중 유지되는 싱글톤입니다. 선택한 스테이지의 문제를 `order`, ID 순으로 불러오고, 문제마다 보기 순서를 섞습니다. `order`가 없는 문제는 ID를 사용합니다. 시트의 첫 번째 답을 정답으로 사용하는 계약은 유지합니다.

- 문제 제한 시간은 `GameManager.QuestionDuration = 5f`입니다. 남은 시간과 막대는 실제 타이머 상태를 표시합니다.
- 답을 선택하거나 시간이 끝나면 입력을 잠그고 성공·실패를 표시합니다. 현재 기본 피드백 시간은 1.2초이며 이후 다음 문제로 이동합니다.
- 스테이지의 모든 문제를 지나면 목록으로 돌아갑니다. 점수·완료 상태의 영구 저장은 구현하지 않았습니다.
- 화면을 나가면 진행 중인 타이머를 중단합니다.

플레이의 북마크 버튼은 현재 문제 ID를 저장·해제하고 `북마크`/`저장됨` 상태를 표시합니다. 스테이지 화면의 다시 풀기 버튼은 실제 저장 개수를 표시하며 0개일 때 비활성화됩니다. 확인창의 아니오는 취소하고, 예는 유효한 저장 문제만 ID 순으로 다시 풉니다. 정답·오답·복습 완료로 북마크를 삭제하지 않습니다. 북마크는 현재 실행 세션 동안 유지되며 앱 재시작 후 복원은 아직 구현하지 않았습니다.

광고 SDK는 아직 연결하지 않았습니다. 힌트 내용은 프리팹에서도 비활성 상태이며, 광고 제안 패널만 표시합니다. 실제 광고가 준비되면 `SetHintAdAvailable(true)`를 호출하고 다음 연결 지점을 사용합니다.

```csharp
page.RewardedHintRequested += (questionId, questionVersion) =>
{
    // 성공 보상 콜백: page.ShowHintAfterReward(questionId, questionVersion);
    // 실패·중도 종료 콜백: page.HintAdFailed(questionVersion);
};
```

요청 중에는 타이머를 멈추며 완료·실패 콜백에서 재개합니다. 문제 ID와 실행 버전이 다른 늦은 콜백은 힌트를 공개하지 않습니다. 버튼 클릭만으로 힌트를 공개하거나 광고 보상을 모의 지급하지 않습니다.

`Word/UI/Rebuild Design Prefabs` 메뉴는 스테이지 행·목록·플레이·확인창과 View Addressables 등록을 다시 생성합니다. `Word/UI/Rebuild Play Page`는 플레이만 생성합니다. 관련 편집기 코드는 `Assets/Editor/PlayPagePrefabBuilder*.cs`에 있습니다. 재생성하면 프리팹 수동 편집 내용은 빌더 정의로 교체되므로 레이아웃 수정은 빌더에도 반영합니다.

## UI 애니메이션

`Dakgg.UI.UIAnimation`과 `Assets/Graphic/UI/Animation`의 클립을 사용합니다. 모두 unscaled time으로 실행하며 반복·반동 없이 종료합니다. 문제의 5초 제한 시간은 애니메이션 중에도 정상 진행합니다.

- 목록 진입: 180ms 페이드와 4px 이동. 화면이 보일 때 실행합니다.
- 문제·보기 전환, 결과·보상 후 도움말 공개: 140ms 페이드.
- 북마크: 120ms 동안 크기 100% → 98% → 100%의 클릭 반응.
- 확인창: 160ms 페이드와 98% → 100% 확대, 닫을 때 100ms 페이드. 닫는 동안 중복 응답을 막습니다.

애니메이션 클립과 연결도 위 프리팹 재생성 메뉴에서 함께 갱신합니다.

UI 텍스트는 TextMeshPro를 사용합니다. 한글 UI에는 [Google Fonts의 Noto Sans KR](https://github.com/google/fonts/tree/main/ofl/notosanskr)의 굵기 400 정적 폰트와 동적 SDF 폰트 에셋을 사용하며, 추가 한글은 소스 폰트에서 아틀라스에 생성합니다. 배포 라이선스는 `Assets/Graphic/UI/Fonts/OFL.txt`에 포함합니다.

스프라이트는 3x 리소스만 사용합니다. `rounded-panel@3x.png`은 PPU 300과 9-slice 테두리를 유지하며, 1x·2x 리소스는 프로젝트에서 제거했습니다.

`Assets/TextMesh Pro`에는 TMP 설정, 줄바꿈 규칙 2개, 기본 스타일 시트, 사용 중인 `TMP_SDF-Mobile.shader`와 해당 셰이더의 `TMPro_Properties.cginc`만 유지합니다. 예제·Liberation Sans·EmojiOne·미사용 셰이더는 제거했으며 기본 스프라이트 에셋은 비워 둡니다. UI 폰트는 `Assets/Graphic/UI/Fonts`의 Noto Sans KR을 사용합니다.
