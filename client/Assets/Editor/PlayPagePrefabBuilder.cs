using System.Linq;
using Dakgg.UI;
using TMPro;
using UnityEditor;
using UnityEditor.AddressableAssets;
using UnityEngine;
using UnityEngine.UI;

public static partial class PlayPagePrefabBuilder
{
    // Layout values below are authored for a 360 x 640 design; the canvas reference is 1080 x 1920 (3x).
    private const float UiScale = 3f;
    private const string PrefabPath = "Assets/Graphic/UI/Prefab/View/PlayPage.prefab";
    private const string SpriteDirectory = "Assets/Graphic/UI/Sprite/";
    private static readonly Color s_canvas = new Color32(242, 242, 247, 255);
    private static readonly Color s_primary = new Color32(37, 99, 235, 255);
    private static readonly Color s_text = new Color32(28, 28, 30, 255);
    private static readonly Color s_muted = new Color32(99, 99, 102, 255);

    [MenuItem("Word/UI/Rebuild Play Page")]
    public static void Build()
    {
        if (Application.isPlaying)
        {
            throw new System.InvalidOperationException("Build the PlayPage prefab outside Play mode.");
        }

        var panel = ImportSprite("play-panel@3x.png", new Vector4(36f, 36f, 36f, 36f));
        var success = ImportSprite("play-success-panel@3x.png", new Vector4(36f, 36f, 36f, 36f));
        var failure = ImportSprite("play-failure-panel@3x.png", new Vector4(36f, 36f, 36f, 36f));
        var timer = ImportSprite("play-timer-fill@3x.png", Vector4.zero);
        var bookmarkSaved = ImportSprite("confirm-panel@3x.png", new Vector4(48f, 48f, 48f, 48f));
        var bookmarkOutline = AssetDatabase.LoadAssetAtPath<Sprite>(SpriteDirectory + "icon-bookmark@3x.png");
        var bookmarkFilled = AssetDatabase.LoadAssetAtPath<Sprite>(SpriteDirectory + "icon-bookmark-filled@3x.png");
        var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/Graphic/UI/Fonts/NotoSansKR-Regular SDF.asset");
        PrepareFont(font);
        var root = new GameObject("PlayPage", typeof(RectTransform), typeof(Image));
        try
        {
            root.layer = 5;
            Stretch((RectTransform)root.transform);
            root.GetComponent<Image>().color = s_canvas;
            var safeArea = Rect("SafeArea", root.transform, 0f, 0f, 0f, 0f);
            Stretch(safeArea);
            var layout = Rect("PlayLayout", safeArea, 0f, 0f, 0f, 0f);
            Stretch(layout);

            // Top bar (design/screens.md): options button on the left, stage label in the middle, coins on the right.
            var options = OptionsButton(layout, panel);
            Text("Heading", layout, font, "플레이", 24f, 46f, 160f, 36f, 24f, s_primary, true);
            var coins = CoinBalance(layout, font);
            var stage = Text("Stage", layout, font, "스테이지 01", 96f, 14f, 168f, 28f, 10f, s_muted, false, TextAlignmentOptions.Center);
            var progress = Text("Progress", layout, font, "문제 01 / 10", 24f, 70f, 120f, 24f, 12f, s_muted);
            var track = Rect("TimerTrack", layout, 24f, 100f, 312f, 4f);
            var trackImage = track.gameObject.AddComponent<Image>();
            trackImage.sprite = timer;
            trackImage.color = new Color32(198, 198, 200, 255);
            trackImage.raycastTarget = false;
            var fill = Rect("TimerFill", track, 0f, 0f, 312f, 4f).gameObject.AddComponent<Image>();
            fill.sprite = timer;
            fill.color = s_primary;
            fill.type = Image.Type.Filled;
            fill.fillMethod = Image.FillMethod.Horizontal;
            fill.fillOrigin = (int)Image.OriginHorizontal.Left;
            fill.fillAmount = 1f;
            fill.raycastTarget = false;

            Text("QuestionLabel", layout, font, "문제", 24f, 130f, 312f, 22f, 12f, s_muted, true);
            var bookmark = Button("BookmarkButton", layout, panel, 285.6f, 126.6f, 50.4f, 30.8f, Color.white, false);
            var bookmarkIcon = Icon(bookmark.transform, bookmarkOutline, 22f, s_primary);
            var question = Text("Question", layout, font, "대한민국의 국기 이름은 무엇일까요?", 24f, 160f, 312f, 68f, 22f, s_text, true, TextAlignmentOptions.TopLeft);
            question.enableAutoSizing = true;
            question.fontSizeMin = 15f * UiScale;
            question.fontSizeMax = 22f * UiScale;

            var answerButtons = new UIButton[4];
            var answerTexts = new TMP_Text[4];
            var answerStatuses = new TMP_Text[4];
            var examples = new[] { "태극기", "성조기", "일장기", "유니언잭" };
            for (var i = 0; i < answerButtons.Length; i++)
            {
                var x = i % 2 == 0 ? 24f : 186f;
                var y = i < 2 ? 244f : 308f;
                var button = Button($"Answer{i + 1}", layout, panel, x, y, 150f, 52f, Color.white, true, false);
                answerButtons[i] = button;
                var label = Text("Label", button.transform, font, examples[i], 10f, 6f, 130f, 40f, 14f, s_text, true, TextAlignmentOptions.Center);
                label.enableAutoSizing = true;
                label.fontSizeMin = 10f * UiScale;
                label.fontSizeMax = 14f * UiScale;
                answerTexts[i] = label;
                var status = Text("Status", button.transform, font, string.Empty, 10f, 4f, 130f, 18f, 10f, s_text, true, TextAlignmentOptions.Center);
                status.gameObject.SetActive(false);
                answerStatuses[i] = status;
            }

            var offer = Rect("HintOffer", layout, 24f, 380f, 312f, 146f);
            var offerImage = offer.gameObject.AddComponent<Image>();
            offerImage.sprite = panel;
            offerImage.type = Image.Type.Sliced;
            offerImage.raycastTarget = false;
            Text("Heading", offer, font, "힌트가 필요하신가요?", 16f, 13f, 280f, 30f, 15f, s_text, true);
            Text("Description", offer, font, "광고 버튼을 누르면 힌트를 볼 수 있어요.", 16f, 43f, 280f, 26f, 11f, s_muted);
            var adButton = Button("HintAdButton", offer, panel, 16f, 78f, 280f, 48f, s_primary);
            adButton.interactable = false;
            Text("Label", adButton.transform, font, "광고 보고 힌트 보기", 0f, 0f, 280f, 48f, 14f, Color.white, true, TextAlignmentOptions.Center);

            var help = Rect("HelpPanel", layout, 24f, 380f, 312f, 146f);
            var helpImage = help.gameObject.AddComponent<Image>();
            helpImage.sprite = panel;
            helpImage.type = Image.Type.Sliced;
            helpImage.raycastTarget = false;
            Text("Heading", help, font, "힌트", 16f, 13f, 280f, 30f, 15f, s_primary, true);
            var hint = Text("Hint", help, font, string.Empty, 16f, 47f, 280f, 52f, 16f, s_text, true, TextAlignmentOptions.TopLeft);
            hint.enableAutoSizing = true;
            hint.fontSizeMin = 11f * UiScale;
            hint.fontSizeMax = 16f * UiScale;
            Text("Description", help, font, "힌트를 참고해 답을 골라 보세요.", 16f, 98f, 280f, 28f, 11f, s_muted);
            help.gameObject.SetActive(false);

            var feedback = Rect("FeedbackPanel", layout, 24f, 380f, 312f, 172f);
            var feedbackImage = feedback.gameObject.AddComponent<Image>();
            feedbackImage.sprite = success;
            feedbackImage.type = Image.Type.Sliced;
            feedbackImage.raycastTarget = false;
            var feedbackHeading = Text("Heading", feedback, font, "문제 성공", 16f, 13f, 280f, 20f, 13f, s_text, true);
            var feedbackTitle = Text("Title", feedback, font, "정답이에요!", 16f, 36f, 280f, 32f, 22f, s_text, true);
            // Explanation after a correct answer, or the failure reason.
            var feedbackDetail = Text("Detail", feedback, font, string.Empty, 16f, 70f, 280f, 52f, 12f, s_text, false, TextAlignmentOptions.TopLeft);
            feedbackDetail.enableAutoSizing = true;
            feedbackDetail.fontSizeMin = 10f * UiScale;
            feedbackDetail.fontSizeMax = 12f * UiScale;
            var nextButton = Button("NextButton", feedback, panel, 16f, 124f, 280f, 40f, new Color32(24, 114, 61, 255));
            var nextButtonLabel = Text("Label", nextButton.transform, font, "다음 문제", 0f, 0f, 280f, 40f, 14f, Color.white, true, TextAlignmentOptions.Center);
            feedback.gameObject.SetActive(false);
            var banner = Rect("BannerPlaceholder", layout, 0f, 566f, 360f, 50f);
            var bannerImage = banner.gameObject.AddComponent<Image>();
            bannerImage.color = new Color32(230, 230, 235, 255);
            bannerImage.raycastTarget = false;
            Text("Label", banner, font, "광고 영역", 0f, 0f, 360f, 50f, 11f, s_muted, false, TextAlignmentOptions.Center);

            var page = root.AddComponent<PlayPage>();
            var serialized = new SerializedObject(page);
            Set(serialized, "_safeArea", safeArea);
            Set(serialized, "_stageText", stage);
            Set(serialized, "_progressText", progress);
            Set(serialized, "_coinText", coins);
            Set(serialized, "_optionsButton", options);
            Set(serialized, "_timerFill", fill);
            Set(serialized, "_questionText", question);
            Set(serialized, "_answerSprite", panel);
            Set(serialized, "_successSprite", success);
            Set(serialized, "_failureSprite", failure);
            Set(serialized, "_bookmarkButton", bookmark);
            Set(serialized, "_bookmarkIcon", bookmarkIcon);
            Set(serialized, "_bookmarkOutlineSprite", bookmarkOutline);
            Set(serialized, "_bookmarkFilledSprite", bookmarkFilled);
            Set(serialized, "_bookmarkSavedSprite", bookmarkSaved);
            Set(serialized, "_hintOffer", offer.gameObject);
            Set(serialized, "_hintAdButton", adButton);
            Set(serialized, "_helpPanel", help.gameObject);
            Set(serialized, "_hintText", hint);
            Set(serialized, "_feedbackPanel", feedbackImage);
            Set(serialized, "_feedbackHeading", feedbackHeading);
            Set(serialized, "_feedbackTitle", feedbackTitle);
            Set(serialized, "_feedbackDetail", feedbackDetail);
            Set(serialized, "_nextButton", nextButton);
            Set(serialized, "_nextButtonText", nextButtonLabel);
            Set(serialized, "_questionAnimation", QuestionEntry(layout));
            Set(serialized, "_feedbackAnimation", Reveal(feedback.gameObject));
            Set(serialized, "_hintAnimation", Reveal(help.gameObject));
            Set(serialized, "_bookmarkAnimation", BookmarkPress(bookmark.gameObject));
            var buttons = serialized.FindProperty("_answerButtons");
            var texts = serialized.FindProperty("_answerTexts");
            var statuses = serialized.FindProperty("_answerStatusTexts");
            buttons.arraySize = answerButtons.Length;
            texts.arraySize = answerButtons.Length;
            statuses.arraySize = answerButtons.Length;
            for (var i = 0; i < answerButtons.Length; i++)
            {
                buttons.GetArrayElementAtIndex(i).objectReferenceValue = answerButtons[i];
                texts.GetArrayElementAtIndex(i).objectReferenceValue = answerTexts[i];
                statuses.GetArrayElementAtIndex(i).objectReferenceValue = answerStatuses[i];
            }

            serialized.ApplyModifiedPropertiesWithoutUndo();
            PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            var settings = AddressableAssetSettingsDefaultObject.Settings;
            var group = settings.FindGroup("View");
            var entry = settings.CreateOrMoveEntry(AssetDatabase.AssetPathToGUID(PrefabPath), group);
            entry.address = "PlayPage@View";
            entry.SetLabel("$View", true);
            EditorUtility.SetDirty(settings);
            AssetDatabase.SaveAssets();
            Debug.Log($"Created {PrefabPath}");
        }
        finally
        {
            Object.DestroyImmediate(root);
        }
    }

    private static Sprite ImportSprite(string name, Vector4 border)
    {
        var path = SpriteDirectory + name;
        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
        var importer = (TextureImporter)AssetImporter.GetAtPath(path);
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.spritePixelsPerUnit = 100f;
        importer.spriteBorder = border;
        importer.mipmapEnabled = false;
        importer.alphaIsTransparency = true;
        importer.npotScale = TextureImporterNPOTScale.None;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }

    private static void PrepareFont(TMP_FontAsset font)
    {
        var data = TableLoader.LoadDirectory(Application.dataPath + "/Data", "ko");
        var text = string.Concat(data.Questions.Select(question =>
            question.Question + string.Concat(question.Answers) + question.Hint));
        text += "스테이지 플레이 목록으로 문제 남은 시간 힌트가 필요하신가요? "
            + "광고 버튼을 누르면 힌트를 볼 수 있어요. 광고 보고 힌트 보기 힌트를 참고해 답을 골라 보세요. "
            + "문제 성공 실패 정답이에요! 시간이 끝났어요! 아쉬워요! 다음 문제로 넘어갑니다. "
            + "제한 시간 15초가 지났어요. 선택한 답이 정답과 달라요. 스테이지를 마쳤어요. 정답 오답 광고 영역 0123456789:/ "
            + "북마크 저장됨 북마크한 문제 다시 풀기 나의 진행 스테이지 목록 완료 진행 중 시작 전 표시할 스테이지가 없습니다. 개 › Yes No 다시 풀까요? "
            + "광고를 보고 시작하시겠습니까? 코인이 없어요. 광고 시청을 완료하면 시작할 수 있어요. 광고를 완료하지 못했어요 광고를 이용할 수 없어요 잠시 후 다시 시도해 주세요. 닫기";
        var characters = new string(text.Where(character => !char.IsControl(character) && !font.HasCharacter(character))
            .Distinct().ToArray());
        if (characters.Length == 0)
        {
            return;
        }

        if (!font.TryAddCharacters(characters, out var missing))
        {
            throw new System.InvalidOperationException($"Play font is missing characters: {missing}");
        }

        EditorUtility.SetDirty(font);
    }

    private static RectTransform Rect(string name, Transform parent, float x, float y, float width, float height)
    {
        var gameObject = new GameObject(name, typeof(RectTransform));
        gameObject.layer = 5;
        var rect = (RectTransform)gameObject.transform;
        rect.SetParent(parent, false);
        rect.anchorMin = rect.anchorMax = new Vector2(0f, 1f);
        rect.pivot = new Vector2(0f, 1f);
        rect.anchoredPosition = new Vector2(x, -y) * UiScale;
        rect.sizeDelta = new Vector2(width, height) * UiScale;
        return rect;
    }

    private static void Stretch(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
    }

    private static UIButton OptionsButton(Transform parent, Sprite panel)
    {
        var button = Button("OptionsButton", parent, panel, 24f, 12f, 56f, 32f, Color.white);
        var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(SpriteDirectory + "icon-options@3x.png");
        Icon(button.transform, sprite, 22f, s_text);
        return button;
    }

    private static TMP_Text CoinBalance(Transform parent, TMP_FontAsset font)
    {
        var coins = Text("Coins", parent, font, UserData.StartingCoins.ToString(), 336f, 28f, 0f, 28f, 16f,
            s_text, true, TextAlignmentOptions.Right);
        coins.rectTransform.pivot = new Vector2(1f, 0.5f);
        coins.textWrappingMode = TextWrappingModes.NoWrap;
        coins.rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, coins.preferredWidth);
        coins.gameObject.AddComponent<ContentSizeFitter>().horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
        var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(SpriteDirectory + "icon-heart@3x.png");
        var icon = Icon(coins.transform, sprite, 20f, Color.white).rectTransform;
        icon.anchorMin = icon.anchorMax = new Vector2(0f, 0.5f);
        icon.pivot = new Vector2(1f, 0.5f);
        icon.anchoredPosition = new Vector2(-5f * UiScale, 0f);
        return coins;
    }

    private static Image Icon(Transform parent, Sprite sprite, float size, Color color)
    {
        var rect = Rect("Icon", parent, 0f, 0f, size, size);
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = Vector2.zero;
        var image = rect.gameObject.AddComponent<Image>();
        image.sprite = sprite;
        image.color = color;
        image.preserveAspect = true;
        image.raycastTarget = false;
        return image;
    }

    private static TMP_Text Text(string name, Transform parent, TMP_FontAsset font, string value,
        float x, float y, float width, float height, float size, Color color,
        bool bold = false, TextAlignmentOptions alignment = TextAlignmentOptions.Left)
    {
        var rect = Rect(name, parent, x, y, width, height);
        var text = rect.gameObject.AddComponent<TextMeshProUGUI>();
        text.font = font;
        text.text = value;
        text.fontSize = size * UiScale;
        text.fontStyle = bold ? FontStyles.Bold : FontStyles.Normal;
        text.color = color;
        text.alignment = alignment;
        text.textWrappingMode = TextWrappingModes.Normal;
        text.overflowMode = TextOverflowModes.Ellipsis;
        text.richText = false;
        text.raycastTarget = false;
        return text;
    }

    private static UIButton Button(string name, Transform parent, Sprite sprite,
        float x, float y, float width, float height, Color color,
        bool tint = true, bool dimWhenDisabled = true)
    {
        var rect = Rect(name, parent, x, y, width, height);
        var image = rect.gameObject.AddComponent<Image>();
        image.sprite = sprite;
        image.type = Image.Type.Sliced;
        image.color = color;
        var button = rect.gameObject.AddComponent<UIButton>();
        button.targetGraphic = image;
        button.transition = Selectable.Transition.None;
        if (tint)
        {
            var pressed = new Color(color.r * 0.86f, color.g * 0.9f, color.b, color.a);
            var disabled = dimWhenDisabled ? new Color(color.r, color.g, color.b, color.a * 0.4f) : color;
            button.SetTargetGraphicList(new System.Collections.Generic.List<UIButton.TargetGraphic>
            {
                new UIButton.TargetGraphic { Target = image, Normal = color, Pressed = pressed, Disabled = disabled, Special = color },
            });
        }

        return button;
    }

    private static void Set(SerializedObject target, string name, Object value)
    {
        target.FindProperty(name).objectReferenceValue = value;
    }
}
