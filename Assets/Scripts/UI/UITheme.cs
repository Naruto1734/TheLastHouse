using UnityEngine;
using UnityEngine.UI;
using TheLastHouse.Data;

namespace TheLastHouse.UI
{
    /// <summary>
    /// Shared horror visual language and runtime uGUI construction helpers.
    /// All screens use scratched charcoal panels, muted blood red accents and off-white text,
    /// matching the attached concept art. Concept/portrait/icon PNGs are loaded from Resources.
    /// </summary>
    public static class UITheme
    {
        public static readonly Color PanelBg = new Color(0.055f, 0.052f, 0.055f, 0.92f);
        public static readonly Color PanelTransparent = new Color(0.045f, 0.043f, 0.046f, 0.42f);
        public static readonly Color PanelSolid = new Color(0.075f, 0.070f, 0.072f, 1f);
        public static readonly Color Red = new Color(0.72f, 0.10f, 0.13f, 1f);
        public static readonly Color RedDark = new Color(0.36f, 0.05f, 0.07f, 1f);
        public static readonly Color Text = new Color(0.88f, 0.85f, 0.81f, 1f);
        public static readonly Color TextMuted = new Color(0.55f, 0.52f, 0.50f, 1f);
        public static readonly Color Gold = new Color(0.88f, 0.70f, 0.30f, 1f);
        public static readonly Color Green = new Color(0.32f, 0.78f, 0.42f, 1f);

        public static Font UiFont()
        {
            Font f = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (f == null) f = Resources.GetBuiltinResource<Font>("Arial.ttf");
            return f;
        }

        public static Sprite Concept(string name)
        {
            return Resources.Load<Sprite>("Art/Concepts/" + name);
        }

        public static Sprite Ui(string name)
        {
            return Resources.Load<Sprite>("Art/UI/" + name);
        }

        public static Sprite Icon(string id)
        {
            return Resources.Load<Sprite>("Art/UI/Icons/" + id);
        }

        public static Sprite GhostPortrait(GhostType type)
        {
            string[] names = { "ghost_stalker", "ghost_shadow", "ghost_crawler", "ghost_mimic", "ghost_phantom_placeholder" };
            int i = (int)type;
            if (i < 0 || i >= names.Length) i = 0;
            return Resources.Load<Sprite>("Art/Ghosts/" + names[i]);
        }

        public static GameObject Canvas(string name, int sortingOrder)
        {
            GameObject go = new GameObject(name);
            Canvas c = go.AddComponent<Canvas>();
            c.renderMode = RenderMode.ScreenSpaceOverlay;
            c.sortingOrder = sortingOrder;
            CanvasScaler scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080f, 1920f);
            scaler.matchWidthOrHeight = 0.5f;
            go.AddComponent<GraphicRaycaster>();
            return go;
        }

        public static RectTransform Root(GameObject canvas)
        {
            return (RectTransform)canvas.transform;
        }

        public static GameObject Panel(string name, Transform parent, Color color,
            Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax)
        {
            GameObject go = new GameObject(name);
            go.AddComponent<RectTransform>();
            go.transform.SetParent(parent, false);
            RectTransform r = (RectTransform)go.transform;
            r.anchorMin = anchorMin;
            r.anchorMax = anchorMax;
            r.offsetMin = offsetMin;
            r.offsetMax = offsetMax;
            Image img = go.AddComponent<Image>();
            img.color = color;
            img.raycastTarget = color.a > 0.05f;
            return go;
        }

        public static GameObject FullBackground(string name, Transform parent, Sprite sprite, Color tint)
        {
            GameObject go = Panel(name, parent, tint, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            if (sprite != null)
            {
                Image img = go.GetComponent<Image>();
                img.sprite = sprite;
                img.color = Color.white;
                img.type = Image.Type.Simple;
            }
            return go;
        }

        public static Text Label(string name, Transform parent, string content, int size, Color color,
            Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax,
            TextAnchor alignment = TextAnchor.MiddleCenter)
        {
            GameObject go = new GameObject(name);
            go.AddComponent<RectTransform>();
            go.transform.SetParent(parent, false);
            RectTransform r = (RectTransform)go.transform;
            r.anchorMin = anchorMin;
            r.anchorMax = anchorMax;
            r.offsetMin = offsetMin;
            r.offsetMax = offsetMax;
            Text t = go.AddComponent<Text>();
            t.text = content;
            t.font = UiFont();
            t.fontSize = size;
            t.color = color;
            t.alignment = alignment;
            t.supportRichText = true;
            t.raycastTarget = false;
            return t;
        }

        public static Button Button(string name, Transform parent, string caption, Color fill,
            Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax, int fontSize = 42)
        {
            GameObject go = Panel(name, parent, fill, anchorMin, anchorMax, offsetMin, offsetMax);
            Button btn = go.AddComponent<Button>();
            btn.targetGraphic = go.GetComponent<Image>();
            Label(name + "_Caption", go.transform, caption, fontSize, Text,
                Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            return btn;
        }

        public static Button IconButton(string name, Transform parent, string iconId, Color tint,
            Vector2 anchorMin, Vector2 anchorMax, Vector2 size)
        {
            GameObject go = Panel(name, parent, PanelTransparent, anchorMin, anchorMax,
                new Vector2(-size.x * 0.5f, -size.y * 0.5f), new Vector2(size.x * 0.5f, size.y * 0.5f));
            Button btn = go.AddComponent<Button>();
            btn.targetGraphic = go.GetComponent<Image>();
            GameObject icon = new GameObject(name + "_Icon");
            icon.AddComponent<RectTransform>();
            icon.transform.SetParent(go.transform, false);
            RectTransform ir = (RectTransform)icon.transform;
            ir.anchorMin = new Vector2(0.12f, 0.12f);
            ir.anchorMax = new Vector2(0.88f, 0.88f);
            ir.offsetMin = Vector2.zero;
            ir.offsetMax = Vector2.zero;
            Image img = icon.AddComponent<Image>();
            img.sprite = Icon(iconId);
            img.color = tint;
            img.raycastTarget = false;
            return btn;
        }

        public static void Show(GameObject go, bool visible)
        {
            if (go != null) go.SetActive(visible);
        }
    }
}
