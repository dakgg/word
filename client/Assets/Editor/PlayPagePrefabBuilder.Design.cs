using Dakgg.UI;
using TMPro;
using UnityEditor;
using UnityEditor.AddressableAssets;
using UnityEngine;
using UnityEngine.UI;

public static partial class PlayPagePrefabBuilder
{
    private const string StageCellPath = "Assets/Graphic/UI/Prefab/StageCell.prefab";
    private const string GamePagePath = "Assets/Graphic/UI/Prefab/View/GamePage.prefab";
    private const string ConfirmModalPath = "Assets/Graphic/UI/Prefab/View/ConfirmModal.prefab";
    private const string OptionModalPath = "Assets/Graphic/UI/Prefab/View/OptionModal.prefab";

    [MenuItem("Word/UI/Rebuild Design Prefabs")]
    public static void BuildAll()
    {
        if (Application.isPlaying)
        {
            throw new System.InvalidOperationException("Rebuild design prefabs outside Play mode.");
        }

        var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/Graphic/UI/Fonts/NotoSansKR-Regular SDF.asset");
        PrepareFont(font);
        var panel = ImportSprite("play-panel@3x.png", new Vector4(36f, 36f, 36f, 36f));
        var surface = ImportSprite("confirm-panel@3x.png", new Vector4(48f, 48f, 48f, 48f));
        BuildStageCell(font, surface);
        BuildStages(font, panel, surface);
        BuildConfirmModal(font, panel, surface);
        BuildOptionModal(font, panel, surface);
        Build();
        AssetDatabase.SaveAssets();
    }

    private static GameObject PageRoot(string name)
    {
        var root = new GameObject(name, typeof(RectTransform), typeof(Image));
        root.layer = 5;
        Stretch((RectTransform)root.transform);
        root.GetComponent<Image>().color = s_canvas;
        return root;
    }

    private static RectTransform DesignContent(GameObject root, string name)
    {
        var safeArea = Rect("SafeArea", root.transform, 0f, 0f, 0f, 0f);
        Stretch(safeArea);
        safeArea.gameObject.AddComponent<SafeArea>();
        var layout = Rect(name, safeArea, 0f, 0f, 0f, 0f);
        Stretch(layout);
        return layout;
    }

    private static void BuildStageCell(TMP_FontAsset font, Sprite surface)
    {
        var root = new GameObject("StageCell", typeof(RectTransform), typeof(Image));
        try
        {
            root.layer = 5;
            var rect = (RectTransform)root.transform;
            rect.sizeDelta = new Vector2(312f, 44f) * UiScale;
            rect.pivot = new Vector2(0f, 1f);
            var border = root.GetComponent<Image>();
            border.sprite = surface;
            border.type = Image.Type.Sliced;
            border.pixelsPerUnitMultiplier = 16f / 12f;
            border.color = new Color32(198, 198, 200, 255);
            var inset = Rect("Surface", root.transform, 1f, 1f, 310f, 42f).gameObject.AddComponent<Image>();
            inset.sprite = surface;
            inset.type = Image.Type.Sliced;
            inset.pixelsPerUnitMultiplier = 16f / 11f;
            inset.raycastTarget = false;
            var number = Text("Number", root.transform, font, "01", 14f, 0f, 34f, 44f, 15f, s_muted, true);
            var title = Text("Title", root.transform, font, "스테이지 01", 52f, 0f, 142f, 44f, 13f, s_text, true);
            var state = Text("State", root.transform, font, "시작 전 ›", 194f, 0f, 102f, 44f, 11f, s_muted, false, TextAlignmentOptions.Right);
            var cell = root.AddComponent<StageCell>();
            var serialized = new SerializedObject(cell);
            Set(serialized, "_numberText", number);
            Set(serialized, "_titleText", title);
            Set(serialized, "_stateText", state);
            Set(serialized, "_border", border);
            serialized.ApplyModifiedPropertiesWithoutUndo();
            PrefabUtility.SaveAsPrefabAsset(root, StageCellPath);
        }
        finally
        {
            Object.DestroyImmediate(root);
        }
    }

    private static void BuildStages(TMP_FontAsset font, Sprite panel, Sprite surface)
    {
        var root = PageRoot("GamePage");
        try
        {
            var layout = DesignContent(root, "StagesLayout");
            var options = OptionsButton(layout, panel);
            var coins = CoinBalance(layout, font);
            var progressPanel = Rect("ProgressPanel", layout, 24f, 88f, 312f, 88f);
            var progressImage = progressPanel.gameObject.AddComponent<Image>();
            progressImage.sprite = panel;
            progressImage.type = Image.Type.Sliced;
            progressImage.raycastTarget = false;
            Text("Label", progressPanel, font, "나의 진행", 16f, 11f, 280f, 25f, 12f, s_muted);
            var progress = Text("Progress", progressPanel, font, "0 / 50 완료", 16f, 29f, 280f, 38f, 23f, s_text, true);
            var progressTrack = Rect("ProgressTrack", progressPanel, 16f, 69f, 280f, 4f);
            var trackImage = progressTrack.gameObject.AddComponent<Image>();
            trackImage.sprite = surface;
            trackImage.type = Image.Type.Sliced;
            trackImage.pixelsPerUnitMultiplier = 8f;
            trackImage.color = new Color32(198, 198, 200, 255);
            trackImage.raycastTarget = false;
            var fill = Rect("Fill", progressTrack, 0f, 0f, 280f, 4f).gameObject.AddComponent<Image>();
            fill.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(SpriteDirectory + "play-timer-fill@3x.png");
            fill.type = Image.Type.Filled;
            fill.fillMethod = Image.FillMethod.Horizontal;
            fill.fillOrigin = (int)Image.OriginHorizontal.Left;
            fill.fillAmount = 0f;
            fill.color = s_primary;
            fill.raycastTarget = false;

            var replay = Button("BookmarkReplayButton", layout, panel, 24f, 192f, 312f, 48f, s_primary);
            replay.interactable = false;
            Text("Label", replay.transform, font, "북마크한 문제 다시 풀기", 16f, 0f, 230f, 48f, 13f, Color.white, true);
            var count = Text("Count", replay.transform, font, "0개 ›", 246f, 0f, 50f, 48f, 12f, Color.white, true, TextAlignmentOptions.Right);
            Text("ListHeading", layout, font, "스테이지 목록", 24f, 250f, 312f, 30f, 15f, s_text, true);

            var scroll = Rect("StageScroller", layout, 24f, 286f, 312f, 268f);
            var scrollRect = scroll.gameObject.AddComponent<ScrollRect>();
            var viewport = Rect("Viewport", scroll, 0f, 0f, 312f, 268f);
            Stretch(viewport);
            viewport.gameObject.AddComponent<RectMask2D>();
            var viewportImage = viewport.gameObject.AddComponent<Image>();
            viewportImage.color = Color.clear;
            var content = Rect("Content", viewport, 0f, 0f, 312f, 0f);
            scrollRect.viewport = viewport;
            scrollRect.content = content;
            scrollRect.horizontal = false;
            scrollRect.vertical = true;
            scrollRect.movementType = ScrollRect.MovementType.Clamped;
            scrollRect.scrollSensitivity = 30f;
            var empty = Text("EmptyState", viewport, font, "표시할 스테이지가 없습니다.", 0f, 0f, 312f, 268f, 12f, s_muted, false, TextAlignmentOptions.Center);
            empty.gameObject.SetActive(false);
            var scroller = scroll.gameObject.AddComponent<StageScroller>();
            var serializedScroller = new SerializedObject(scroller);
            serializedScroller.FindProperty("_scrollDirection").enumValueIndex = (int)Direction.Vertical;
            serializedScroller.FindProperty("_startPoint").enumValueIndex = (int)StartPoint.TopLeft;
            serializedScroller.FindProperty("_defaultCellSize").vector2Value = new Vector2(312f, 44f) * UiScale;
            serializedScroller.FindProperty("_cellCountPerLine").intValue = 1;
            serializedScroller.FindProperty("_spacing").vector2Value = new Vector2(0f, 8f) * UiScale;
            serializedScroller.FindProperty("_centerAlign").boolValue = false;
            var padding = serializedScroller.FindProperty("_contentPadding");
            padding.FindPropertyRelative("m_Left").intValue = 0;
            padding.FindPropertyRelative("m_Right").intValue = 0;
            padding.FindPropertyRelative("m_Top").intValue = 0;
            padding.FindPropertyRelative("m_Bottom").intValue = 0;
            Set(serializedScroller, "_cellTemplate", AssetDatabase.LoadAssetAtPath<GameObject>(StageCellPath).GetComponent<StageCell>());
            serializedScroller.ApplyModifiedPropertiesWithoutUndo();
            Banner(layout, font);

            var page = root.AddComponent<GamePage>();
            var serialized = new SerializedObject(page);
            Set(serialized, "_stageScroller", scroller);
            Set(serialized, "_optionsButton", options);
            Set(serialized, "_coinText", coins);
            Set(serialized, "_progressText", progress);
            Set(serialized, "_progressFill", fill);
            Set(serialized, "_emptyState", empty.gameObject);
            Set(serialized, "_bookmarkReplayButton", replay);
            Set(serialized, "_bookmarkCountText", count);
            StageEntry(root, layout);
            serialized.ApplyModifiedPropertiesWithoutUndo();
            PrefabUtility.SaveAsPrefabAsset(root, GamePagePath);
            RegisterView(GamePagePath, "GamePage@View");
        }
        finally
        {
            Object.DestroyImmediate(root);
        }
    }

    private static void BuildConfirmModal(TMP_FontAsset font, Sprite panel, Sprite surface)
    {
        var root = new GameObject("ConfirmModal", typeof(RectTransform));
        root.layer = 5;
        Stretch((RectTransform)root.transform);
        try
        {
            var background = Rect("Background", root.transform, 0f, 0f, 0f, 0f);
            Stretch(background);
            var backgroundImage = background.gameObject.AddComponent<Image>();
            backgroundImage.color = new Color(28f / 255f, 28f / 255f, 30f / 255f, 0.44f);
            var safeArea = Rect("SafeArea", root.transform, 0f, 0f, 0f, 0f);
            Stretch(safeArea);
            safeArea.gameObject.AddComponent<SafeArea>();
            var layout = Rect("ModalLayout", safeArea, 0f, 0f, 0f, 0f);
            Stretch(layout);
            var dialog = Rect("Panel", layout, 0f, 0f, 312f, 224f);
            dialog.anchorMin = dialog.anchorMax = dialog.pivot = new Vector2(0.5f, 0.5f);
            dialog.anchoredPosition = Vector2.zero;
            var image = dialog.gameObject.AddComponent<Image>();
            image.sprite = surface;
            image.type = Image.Type.Sliced;
            var title = Text("Title", dialog, font, "북마크 다시 풀기", 20f, 15f, 272f, 36f, 20f, s_text, true);
            title.enableAutoSizing = true;
            title.fontSizeMin = 16f * UiScale;
            title.fontSizeMax = 20f * UiScale;
            title.textWrappingMode = TextWrappingModes.NoWrap;
            var body = Text("Body", dialog, font, "북마크한 문제 12개를\n다시 풀까요?", 20f, 61f, 272f, 72f, 15f, s_text, false, TextAlignmentOptions.TopLeft);
            var no = Button("NoButton", dialog, panel, 20f, 152f, 128f, 48f, Color.white);
            var noLabel = Text("Label", no.transform, font, "No", 0f, 0f, 128f, 48f, 15f, s_muted, true, TextAlignmentOptions.Center);
            var yes = Button("YesButton", dialog, surface, 164f, 152f, 128f, 48f, s_primary);
            yes.image.pixelsPerUnitMultiplier = 16f / 12f;
            var yesLabel = Text("Label", yes.transform, font, "Yes", 0f, 0f, 128f, 48f, 15f, Color.white, true, TextAlignmentOptions.Center);
            var modal = root.AddComponent<ConfirmModal>();
            var serialized = new SerializedObject(modal);
            Set(serialized, "_titleText", title);
            Set(serialized, "_bodyText", body);
            Set(serialized, "_noButton", no);
            Set(serialized, "_yesButton", yes);
            Set(serialized, "_noLabel", noLabel);
            Set(serialized, "_yesLabel", yesLabel);
            var entry = ModalEntry(root, out var close);
            Set(serialized, "_openAnimation", entry);
            Set(serialized, "_closeClip", close);
            serialized.ApplyModifiedPropertiesWithoutUndo();
            PrefabUtility.SaveAsPrefabAsset(root, ConfirmModalPath);
            RegisterView(ConfirmModalPath, "ConfirmModal@View");
        }
        finally
        {
            Object.DestroyImmediate(root);
        }
    }

    private static void BuildOptionModal(TMP_FontAsset font, Sprite panel, Sprite surface)
    {
        var root = new GameObject("OptionModal", typeof(RectTransform));
        root.layer = 5;
        Stretch((RectTransform)root.transform);
        try
        {
            var background = Rect("Background", root.transform, 0f, 0f, 0f, 0f);
            Stretch(background);
            background.gameObject.AddComponent<Image>().color = new Color(28f / 255f, 28f / 255f, 30f / 255f, 0.44f);
            var safeArea = Rect("SafeArea", root.transform, 0f, 0f, 0f, 0f);
            Stretch(safeArea);
            safeArea.gameObject.AddComponent<SafeArea>();
            var layout = Rect("ModalLayout", safeArea, 0f, 0f, 0f, 0f);
            Stretch(layout);
            var dialog = Rect("Panel", layout, 0f, 0f, 312f, 224f);
            dialog.anchorMin = dialog.anchorMax = dialog.pivot = new Vector2(0.5f, 0.5f);
            dialog.anchoredPosition = Vector2.zero;
            var image = dialog.gameObject.AddComponent<Image>();
            image.sprite = surface;
            image.type = Image.Type.Sliced;
            Text("Title", dialog, font, "옵션", 20f, 15f, 272f, 36f, 20f, s_text, true);
            var sound = Button("SoundButton", dialog, surface, 20f, 52f, 272f, 48f, new Color32(242, 242, 247, 255));
            sound.image.pixelsPerUnitMultiplier = 16f / 12f;
            Text("Label", sound.transform, font, "소리", 16f, 0f, 120f, 48f, 15f, s_text, true, TextAlignmentOptions.Left);
            var pill = Rect("Pill", sound.transform, 192f, 12f, 64f, 24f);
            var pillImage = pill.gameObject.AddComponent<Image>();
            pillImage.sprite = surface;
            pillImage.type = Image.Type.Sliced;
            pillImage.pixelsPerUnitMultiplier = 16f / 12f;
            pillImage.color = s_primary;
            pillImage.raycastTarget = false;
            var soundValue = Text("Value", pill, font, "켜짐", 0f, 0f, 64f, 24f, 13f, Color.white, true, TextAlignmentOptions.Center);
            var playBody = Text("Body", dialog, font, "플레이를 잠시 멈췄어요.\n나가면 처음부터 다시 풀어요.", 20f, 108f, 272f, 42f, 12f, s_muted, false, TextAlignmentOptions.TopLeft);
            var resume = Button("ResumeButton", dialog, panel, 20f, 152f, 128f, 48f, Color.white);
            Text("Label", resume.transform, font, "계속하기", 0f, 0f, 128f, 48f, 15f, s_muted, true, TextAlignmentOptions.Center);
            var leave = Button("LeaveButton", dialog, surface, 164f, 152f, 128f, 48f, s_primary);
            leave.image.pixelsPerUnitMultiplier = 16f / 12f;
            Text("Label", leave.transform, font, "나가기", 0f, 0f, 128f, 48f, 15f, Color.white, true, TextAlignmentOptions.Center);
            var close = Button("CloseButton", dialog, surface, 20f, 152f, 272f, 48f, s_primary);
            close.image.pixelsPerUnitMultiplier = 16f / 12f;
            Text("Label", close.transform, font, "닫기", 0f, 0f, 272f, 48f, 15f, Color.white, true, TextAlignmentOptions.Center);
            close.gameObject.SetActive(false);
            var modal = root.AddComponent<OptionModal>();
            var serialized = new SerializedObject(modal);
            Set(serialized, "_soundButton", sound);
            Set(serialized, "_soundValue", soundValue);
            Set(serialized, "_soundPill", pillImage);
            Set(serialized, "_resumeButton", resume);
            Set(serialized, "_leaveButton", leave);
            Set(serialized, "_playBody", playBody.gameObject);
            Set(serialized, "_closeButton", close);
            var entry = ModalEntry(root, out var closeClip);
            Set(serialized, "_openAnimation", entry);
            Set(serialized, "_closeClip", closeClip);
            serialized.ApplyModifiedPropertiesWithoutUndo();
            PrefabUtility.SaveAsPrefabAsset(root, OptionModalPath);
            RegisterView(OptionModalPath, "OptionModal@View");
        }
        finally
        {
            Object.DestroyImmediate(root);
        }
    }

    private static void Banner(Transform layout, TMP_FontAsset font)
    {
        var banner = Rect("BannerPlaceholder", layout, 0f, 566f, 360f, 50f);
        var image = banner.gameObject.AddComponent<Image>();
        image.color = new Color32(230, 230, 235, 255);
        image.raycastTarget = false;
        Text("Label", banner, font, "광고 영역", 0f, 0f, 360f, 50f, 11f, s_muted, false, TextAlignmentOptions.Center);
    }

    private static void RegisterView(string path, string address)
    {
        var settings = AddressableAssetSettingsDefaultObject.Settings;
        var entry = settings.CreateOrMoveEntry(AssetDatabase.AssetPathToGUID(path), settings.FindGroup("View"));
        entry.address = address;
        entry.SetLabel("$View", true);
        EditorUtility.SetDirty(settings);
    }
}
