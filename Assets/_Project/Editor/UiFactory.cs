using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SliceRush.EditorTools
{
    /// <summary>
    /// Small helpers for building uGUI objects that may already exist. Each one finds the object by name or makes it,
    /// and sets every value it owns, so running a setup twice gives the same result.
    /// </summary>
    internal static class UiFactory
    {
        /// <summary>A child with a RectTransform, found by name or made.</summary>
        public static RectTransform Child(Transform parent, string name)
        {
            Transform child = parent.Find(name);
            if (child != null)
            {
                return (RectTransform)child;
            }

            var created = new GameObject(name, typeof(RectTransform));
            created.transform.SetParent(parent, false);
            return (RectTransform)created.transform;
        }

        /// <summary>Fills the parent, less a margin on every side.</summary>
        public static void Stretch(RectTransform target, float padding = 0f)
        {
            target.anchorMin = Vector2.zero;
            target.anchorMax = Vector2.one;
            target.pivot = new Vector2(0.5f, 0.5f);
            target.offsetMin = new Vector2(padding, padding);
            target.offsetMax = new Vector2(-padding, -padding);
        }

        /// <summary>Puts a rectangle at a point of its parent. The anchor is also where its pivot sits.</summary>
        public static void Place(RectTransform target, Vector2 anchor, Vector2 pivot, Vector2 position, Vector2 size)
        {
            target.anchorMin = anchor;
            target.anchorMax = anchor;
            target.pivot = pivot;
            target.anchoredPosition = position;
            target.sizeDelta = size;
        }

        /// <summary>Gives an object a picture. Only things that are pressed should block the pointer.</summary>
        public static Image Picture(RectTransform target, Sprite sprite, Color color, bool blocksPointer, Image.Type type = Image.Type.Simple)
        {
            Image image = target.gameObject.GetOrAdd<Image>();
            image.sprite = sprite;
            image.color = color;
            image.type = type;
            image.raycastTarget = blocksPointer;
            return image;
        }

        /// <summary>Gives an object a text. The text never blocks the pointer.</summary>
        public static TMP_Text Text(
            RectTransform target, string text, float size, TextAlignmentOptions alignment, Color color, FontStyles style = FontStyles.Normal)
        {
            TextMeshProUGUI label = target.gameObject.GetOrAdd<TextMeshProUGUI>();
            label.text = text;
            label.fontSize = size;
            label.fontStyle = style;
            label.alignment = alignment;
            label.color = color;
            label.raycastTarget = false;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.overflowMode = TextOverflowModes.Overflow;
            return label;
        }

        /// <summary>Makes a button: a coloured rounded picture with a caption.</summary>
        public static Button PushButton(
            RectTransform target, string caption, float captionSize, Sprite sprite, Color color)
        {
            Image image = Picture(target, sprite, color, true, Image.Type.Sliced);
            Button button = target.gameObject.GetOrAdd<Button>();
            button.targetGraphic = image;
            button.transition = Selectable.Transition.ColorTint;
            RectTransform label = Child(target, "Caption");
            Stretch(label);
            Text(label, caption, captionSize, TextAlignmentOptions.Center, Color.white, FontStyles.Bold);
            return button;
        }
    }
}
