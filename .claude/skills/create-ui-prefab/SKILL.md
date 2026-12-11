---
name: create-ui-prefab
description: Unity 클라이언트(client/)에서 새 Page 또는 Modal UI 프리팹을 만들거나 기존 것을 같은 구조로 다시 생성할 때 사용. Background + SafeArea 계층, 빌더 등록, Addressables 등록까지의 절차를 안내한다.
---

# Page / Modal 프리팹 생성

구조 규칙은 `client/AGENTS.md`의 "Page·Modal 프리팹 구조"가 기준입니다. 이 skill은 만드는 절차만 다룹니다. 규칙을 여기에 복사하지 않습니다.

## 절차

1. **규칙 확인**: `client/AGENTS.md`를 읽고 `루트 > Background, SafeArea(SafeArea.cs) > Layout` 구조를 확인합니다.
2. **스크립트 작성**: `client/Assets/Scripts/Scene/`에 `PageView`(Page) 또는 `ModalView`(Modal)를 상속하는 클래스를 만듭니다. `GamePage.cs`, `ConfirmModal.cs`를 참고합니다. 안전 영역 처리는 스크립트에 넣지 않고 `SafeArea.cs`에 맡깁니다.
3. **빌더 추가**: `client/Assets/Editor/PlayPagePrefabBuilder.Design.cs`에 `Build<Name>` 메서드를 추가합니다. `BuildConfirmModal`을 본보기로 삼습니다.
   - 루트 생성: `PageRoot("<Name>")`
   - 콘텐츠: `DesignContent(root, "<Name>Layout")`
   - `Background`와 `SafeArea` 구성은 공통 헬퍼에서 처리합니다. 구조가 어긋나면 개별 빌더가 아니라 헬퍼를 고칩니다.
   - 저장: `PrefabUtility.SaveAsPrefabAsset(root, path)`, 경로는 `Assets/Graphic/UI/Prefab/View/<Name>.prefab`
   - 등록: `RegisterView(path, "<Name>@View")`
   - 루트 오브젝트는 `try/finally`로 `DestroyImmediate` 처리합니다.
4. **메뉴 연결**: `Word/UI/Rebuild Design Prefabs`에서 새 빌더가 호출되게 합니다.
5. **재생성**: Unity MCP의 `execute_menu_item`으로 `Word/UI/Rebuild Design Prefabs`를 실행합니다. Play 모드에서는 실행하지 않습니다.
6. **검증**
   - `read_console`로 컴파일·빌드 오류가 없는지 확인합니다.
   - `manage_prefabs`로 프리팹 계층이 `루트 > Background, SafeArea > Layout`인지 확인합니다.
   - 새 Page·Modal을 여는 코드가 있으면 `ViewRequest.Open<T>()`로 열리는지 PlayMode 테스트(`Assets/Tests/PlayMode`)에 추가하거나 갱신합니다.
7. **문서**: 새 화면이 README의 설명과 어긋나면 `Assets/Scripts/Scene/README.md`를 갱신합니다.

## 주의

- 프리팹을 직접 편집하지 않습니다. 빌더 정의가 정답이며, 재생성하면 수동 편집은 사라집니다.
- 텍스트는 TextMeshPro와 `NotoSansKR-Regular SDF`를 사용합니다. 스프라이트는 `@3x`만 사용합니다.
- 팝업 진입·종료 애니메이션은 `PlayPagePrefabBuilder.Motion.cs`의 `ModalEntry`를 사용합니다.
