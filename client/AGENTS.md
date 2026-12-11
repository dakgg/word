# AGENTS.md (client)

Unity 클라이언트 작업 규칙입니다.

## Page·Modal 프리팹 구조 (필수)

모든 Page(`PageView`)와 Modal(`ModalView`) 프리팹은 아래 계층을 따릅니다. 새로 만들거나 수정할 때 이 구조를 깨지 않습니다.

```
<Name>            ← 루트. 전체 화면 stretch, layer UI(5), Page/Modal 스크립트
├─ Background     ← 전체 화면 stretch Image. 안전 영역 밖까지 채움
└─ SafeArea       ← SafeArea.cs 컴포넌트. Screen.safeArea에 맞춰 앵커 조정
   └─ <Name>Layout ← 실제 콘텐츠
```

- 콘텐츠는 반드시 `SafeArea` 아래에 둡니다. `Background`는 안전 영역 밖(노치·홈 바)까지 채워야 하므로 `SafeArea` 밖에 둡니다.
- 안전 영역 계산은 `SafeArea.cs` 한 곳에서만 합니다. 페이지 스크립트에 `Screen.safeArea` 처리를 복사하지 않습니다.
- Modal은 `Background`를 반투명 딤으로 쓰고, 패널은 `SafeArea` 아래에 둡니다.
- 프리팹은 `Assets/Editor/PlayPagePrefabBuilder*.cs`로 생성합니다. 프리팹을 손으로 고치면 재생성 시 사라지므로 빌더도 함께 수정합니다.
- 생성 절차는 `create-ui-prefab` skill, 상세 배경은 [Scripts/Scene/README.md](Assets/Scripts/Scene/README.md)를 참고합니다.

> 현재 코드와의 차이: `ConfirmModal`만 이 구조(`Background`, `SafeArea.cs`)로 옮겼고, `GamePage`는 `SafeArea.cs`만 사용합니다. 나머지 Page는 아직 루트 `Image`를 배경으로 쓰고 `PlayPage.cs`에 안전 영역 로직이 따로 있습니다. `ConfirmModal`을 기준으로 순차적으로 옮깁니다.
