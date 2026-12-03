using System;
using Dakgg.UI;
using UnityEditor;
using UnityEngine;

public static partial class PlayPagePrefabBuilder
{
    private const string AnimationDirectory = "Assets/Graphic/UI/Animation/";

    private static AnimationClip MotionClip(string name)
    {
        var path = AnimationDirectory + name + ".anim";
        var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
        if (clip == null)
        {
            clip = new AnimationClip();
            AssetDatabase.CreateAsset(clip, path);
        }

        clip.ClearCurves();
        clip.name = name;
        clip.legacy = true;
        clip.frameRate = 60f;
        clip.wrapMode = WrapMode.ClampForever;
        EditorUtility.SetDirty(clip);
        return clip;
    }

    private static void Ease(AnimationClip clip, string path, Type type, string property,
        float from, float to, float duration)
    {
        var curve = new AnimationCurve(
            new Keyframe(0f, from, 0f, 3f * (to - from) / duration),
            new Keyframe(duration, to, 0f, 0f));
        clip.SetCurve(path, type, property, curve);
    }

    private static UIAnimation Animate(GameObject target, AnimationClip clip)
    {
        var animation = target.AddComponent<UIAnimation>();
        animation.AnimationToPlay = clip;
        animation.AutoPlay = false;
        animation.AutoPlayOnlyVisible = false;
        animation.DelayOnFirstFrame = 0f;
        return animation;
    }

    private static UIAnimation StageEntry(GameObject root, RectTransform layout)
    {
        layout.gameObject.AddComponent<CanvasGroup>();
        var clip = MotionClip("GamePageEnter");
        Ease(clip, "SafeArea/StagesLayout", typeof(CanvasGroup), "m_Alpha", 0f, 1f, 0.18f);
        Ease(clip, "SafeArea/StagesLayout", typeof(RectTransform), "m_AnchoredPosition.y", -4f * UiScale, 0f, 0.18f);
        var animation = Animate(root, clip);
        animation.AutoPlay = true;
        animation.AutoPlayOnlyVisible = true;
        return animation;
    }

    private static UIAnimation QuestionEntry(RectTransform layout)
    {
        var clip = MotionClip("PlayQuestionEnter");
        foreach (var path in new[] { "Question", "Answer1", "Answer2", "Answer3", "Answer4" })
        {
            layout.Find(path).gameObject.AddComponent<CanvasGroup>();
            Ease(clip, path, typeof(CanvasGroup), "m_Alpha", 0f, 1f, 0.14f);
        }

        return Animate(layout.gameObject, clip);
    }

    private static UIAnimation Reveal(GameObject target)
    {
        target.AddComponent<CanvasGroup>();
        var clip = MotionClip("FeedbackReveal");
        Ease(clip, string.Empty, typeof(CanvasGroup), "m_Alpha", 0f, 1f, 0.14f);

        return Animate(target, clip);
    }

    private static UIAnimation BookmarkPress(GameObject target)
    {
        var clip = MotionClip("BookmarkPress");
        foreach (var axis in new[] { "x", "y" })
        {
            clip.SetCurve(string.Empty, typeof(Transform), "m_LocalScale." + axis,
                new AnimationCurve(new Keyframe(0f, 1f), new Keyframe(0.04f, 0.98f), new Keyframe(0.12f, 1f)));
        }

        return Animate(target, clip);
    }

    private static UIAnimation ModalEntry(GameObject root, out AnimationClip close)
    {
        root.AddComponent<CanvasGroup>();
        var open = MotionClip("ConfirmEnter");
        Ease(open, string.Empty, typeof(CanvasGroup), "m_Alpha", 0f, 1f, 0.16f);
        close = MotionClip("ConfirmExit");
        Ease(close, string.Empty, typeof(CanvasGroup), "m_Alpha", 1f, 0f, 0.1f);
        foreach (var axis in new[] { "x", "y" })
        {
            const string panel = "SafeArea/ModalLayout/Panel";
            Ease(open, panel, typeof(Transform), "m_LocalScale." + axis, 0.98f, 1f, 0.16f);
            Ease(close, panel, typeof(Transform), "m_LocalScale." + axis, 1f, 0.985f, 0.1f);
        }

        return Animate(root, open);
    }
}
