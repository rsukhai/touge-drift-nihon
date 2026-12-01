using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace TougeDrift.UI
{
    /// <summary>Code-built pixel UI helpers. Canvas reference 480x270 (integer-scaled), Nihon-8 / Nihon-16 bitmap fonts, 9-slice panels and buttons from Art/UI.</summary>
    public static class UIFactory
    {
        public static readonly Color Ink = new Color32(0x14, 0x12, 0x24, 0xFF), White = new Color32(0xF2, 0xF2, 0xEE, 0xFF), Pink = new Color32(0xFF, 0x4F, 0x9A, 0xFF),
            Gold = new Color32(0xF2, 0xC1, 0x4E, 0xFF), Dim = new Color32(0x7C, 0x7A, 0x9A, 0xFF), Green = new Color32(0x6C, 0xD9, 0x5A, 0xFF),
            Red = new Color32(0xD8, 0x2E, 0x3A, 0xFF), Cyan = new Color32(0x4F, 0xE3, 0xF2, 0xFF), Orange = new Color32(0xF2, 0x8A, 0x2E, 0xFF);
        public static readonly Color Dark = new Color32(0x24, 0x20, 0x3C, 0xF2);

        public static Canvas CreateCanvas(string name, int order = 0)
        {
            var go = new GameObject(name);
            var c = go.AddComponent<Canvas>(); c.renderMode = RenderMode.ScreenSpaceOverlay; c.sortingOrder = order;
            var sc = go.AddComponent<CanvasScaler>();
            sc.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; sc.referenceResolution = new Vector2(480, 270); sc.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            go.AddComponent<GraphicRaycaster>();
            EnsureEventSystem();
            return c;
        }

        public static void EnsureEventSystem()
        {
            if (Object.FindFirstObjectByType<EventSystem>() != null) return;
            var go = new GameObject("EventSystem");
            go.AddComponent<EventSystem>();
            go.AddComponent<InputSystemUIInputModule>().AssignDefaultActions();
        }

        public static RectTransform Rect(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform)); go.transform.SetParent(parent, false);
            return (RectTransform)go.transform;
        }

        public static RectTransform Stretch(RectTransform r) { r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one; r.offsetMin = r.offsetMax = Vector2.zero; return r; }

        /// <summary>Top-left based placement in 480x270 canvas pixels: (x, y) from the top-left corner, size in px.</summary>
        public static T At<T>(T c, float x, float y, float w, float h) where T : Component
        {
            var r = (RectTransform)c.transform; r.anchorMin = r.anchorMax = new Vector2(0, 1); r.pivot = new Vector2(0, 1);
            r.anchoredPosition = new Vector2(x, -y); r.sizeDelta = new Vector2(w, h); return c;
        }

        public static RectTransform At(RectTransform r, float x, float y, float w, float h) { return At<RectTransform>(r, x, y, w, h); }

        public static Image Box(Transform parent, Color color, string name = "box")
        {
            var r = Rect(name, parent); var img = r.gameObject.AddComponent<Image>(); img.color = color; return img;
        }

        public static Image Panel(Transform parent, string sprite = "panel_dark", string name = "panel")
        {
            var img = Box(parent, Color.white, name); var sp = UIAssets.Sprite(sprite);
            if (sp != null) { img.sprite = sp; img.type = Image.Type.Sliced; img.pixelsPerUnitMultiplier = 1f; } else img.color = Dark;
            return img;
        }

        public static PixelText Label(Transform parent, string text, int scale = 1, TextAnchor anchor = TextAnchor.UpperLeft, Color? color = null, bool tall = false, string name = "text")
        {
            var r = Rect(name, parent); r.gameObject.AddComponent<CanvasRenderer>(); var t = r.gameObject.AddComponent<PixelText>();
            t.Text = text; t.scale = scale; t.anchor = anchor; t.color = color ?? White; t.face = tall ? PixelText.Face.Tall : PixelText.Face.Small; t.raycastTarget = false;
            return t;
        }

        public static Button MakeButton(Transform parent, string text, UnityEngine.Events.UnityAction onClick, float w = 112, float h = 16, bool primary = false)
        {
            string pre = primary ? "button_primary_" : "button_";
            var img = Box(parent, Color.white, "btn_" + text); var n = UIAssets.Sprite(pre + "normal");
            if (n != null) { img.sprite = n; img.type = Image.Type.Sliced; } else img.color = new Color32(0x3A, 0x34, 0x5E, 255);
            var b = img.gameObject.AddComponent<Button>(); b.targetGraphic = img;
            if (n != null)
            {
                b.transition = Selectable.Transition.SpriteSwap;
                b.spriteState = new SpriteState { highlightedSprite = UIAssets.Sprite(pre + "hover"), selectedSprite = UIAssets.Sprite(pre + "hover"), pressedSprite = UIAssets.Sprite(pre + "pressed"), disabledSprite = UIAssets.Sprite(pre + "disabled") };
            }
            img.rectTransform.sizeDelta = new Vector2(w, h);
            var le = img.gameObject.AddComponent<LayoutElement>(); le.preferredWidth = w; le.preferredHeight = h;
            var l = Label(img.transform, text, 1, TextAnchor.MiddleCenter); Stretch(l.rectTransform); l.wrap = false;
            if (onClick != null) b.onClick.AddListener(onClick);
            return b;
        }

        public static void SetButtonText(Button b, string text) { var l = b.GetComponentInChildren<PixelText>(); if (l != null) l.Text = text; }

        public static VerticalLayoutGroup VList(Transform parent, float spacing = 4f, TextAnchor align = TextAnchor.UpperCenter)
        {
            var v = parent.gameObject.GetComponent<VerticalLayoutGroup>() ?? parent.gameObject.AddComponent<VerticalLayoutGroup>();
            v.spacing = spacing; v.childAlignment = align; v.childControlWidth = false; v.childControlHeight = false; v.childForceExpandWidth = false; v.childForceExpandHeight = false;
            return v;
        }

        public static HorizontalLayoutGroup HList(Transform parent, float spacing = 4f, TextAnchor align = TextAnchor.MiddleLeft)
        {
            var h = parent.gameObject.AddComponent<HorizontalLayoutGroup>();
            h.spacing = spacing; h.childAlignment = align; h.childControlWidth = false; h.childControlHeight = false; h.childForceExpandWidth = false; h.childForceExpandHeight = false;
            return h;
        }

        public static Slider MakeSlider(Transform parent, float min, float max, float value, float w, UnityEngine.Events.UnityAction<float> onChange)
        {
            var bg = Box(parent, new Color32(0x24, 0x20, 0x3C, 255), "slider"); bg.rectTransform.sizeDelta = new Vector2(w, 10);
            var s = bg.gameObject.AddComponent<Slider>();
            var fillArea = Rect("fill", bg.transform); Stretch(fillArea); fillArea.offsetMin = new Vector2(1, 1); fillArea.offsetMax = new Vector2(-1, -1);
            var fill = Box(fillArea, Pink, "f"); Stretch(fill.rectTransform);
            s.fillRect = fill.rectTransform; s.minValue = min; s.maxValue = max; s.value = value; s.targetGraphic = bg;
            var le = bg.gameObject.AddComponent<LayoutElement>(); le.preferredWidth = w; le.preferredHeight = 10;
            s.onValueChanged.AddListener(onChange);
            return s;
        }

        public static void Select(Selectable s) { if (EventSystem.current != null && s != null) EventSystem.current.SetSelectedGameObject(s.gameObject); }
    }
}
