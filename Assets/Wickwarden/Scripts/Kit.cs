using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

public static class Theme
{
    public static readonly Color Paper = C(0xE9DCC0), Night = C(0x0F0C12), Ink = C(0x221812), Wax = C(0xF0C070), Blood = C(0xD8604A), Mute = C(0xA3968A), Dim = C(0x5E5450), Moss = C(0x9CCFB4), Moon = C(0xA8B7D4), Royal = C(0xC79BFF);
    static Color C(int v) => new Color32((byte)(v >> 16), (byte)(v >> 8), (byte)v, 255);
}

public static class Kit
{
    public static readonly Vector2 TL = new(0f, 1f), TR = Vector2.one, TC = new(0.5f, 1f), BL = Vector2.zero, BR = new(1f, 0f), BC = new(0.5f, 0f), CC = new(0.5f, 0.5f), CL = new(0f, 0.5f), CR = new(1f, 0.5f);
    static readonly Dictionary<string, Sprite> sprites = new();
    static Font title, body, figures;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Clean() => sprites.Clear();

    public static Sprite Sprite(string name)
    {
        if (!sprites.TryGetValue(name, out var s) || !s)
        {
            s = Resources.Load<Sprite>("UI/" + name);
            if (!s) s = Resources.Load<Sprite>("Icons/" + name);
            if (!s) Debug.LogWarning("Missing sprite " + name);
            sprites[name] = s;
        }
        return s;
    }

    public static RectTransform Canvas(string name, int order)
    {
        if (!UnityEngine.Object.FindAnyObjectByType<EventSystem>()) new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
        var go = new GameObject(name, typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        var canvas = go.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = order;
        var scaler = go.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
        return (RectTransform)go.transform;
    }

    public static RectTransform Rect(Transform parent, string name, Vector2 anchor, float x, float y, float w, float h, params Type[] parts)
    {
        var go = new GameObject(name, typeof(RectTransform));
        foreach (var t in parts) go.AddComponent(t);
        var r = (RectTransform)go.transform;
        r.SetParent(parent, false);
        r.anchorMin = r.anchorMax = r.pivot = anchor;
        r.anchoredPosition = new Vector2(x, y);
        r.sizeDelta = new Vector2(w, h);
        return r;
    }

    /// A dark strip behind text that sits on top of the world.
    public static RectTransform Strip(Transform parent, Vector2 anchor, float x, float y, float w, float h) => Box(parent, "strip", anchor, x, y, w, h).rectTransform;

    public static RectTransform Fill(Transform parent, string name)
    {
        var r = Rect(parent, name, CC, 0f, 0f, 0f, 0f);
        r.anchorMin = Vector2.zero;
        r.anchorMax = Vector2.one;
        r.offsetMin = r.offsetMax = Vector2.zero;
        return r;
    }

    public static Image Box(Transform parent, string sprite, Vector2 anchor, float x, float y, float w, float h, bool blocks = false)
    {
        var i = Rect(parent, sprite, anchor, x, y, w, h, typeof(Image)).GetComponent<Image>();
        i.sprite = Sprite(sprite);
        i.type = i.sprite && i.sprite.border.sqrMagnitude > 0f ? Image.Type.Sliced : Image.Type.Simple;
        i.raycastTarget = blocks;
        return i;
    }

    public static Image Icon(Transform parent, string sprite, Vector2 anchor, float x, float y, float size, Color? tint = null)
    {
        var i = Box(parent, sprite, anchor, x, y, size, size);
        i.type = Image.Type.Simple;
        i.preserveAspect = true;
        if (tint.HasValue) i.color = tint.Value;
        return i;
    }

    public static Image Shade(Transform parent, float alpha)
    {
        var r = Fill(parent, "Shade");
        var i = r.gameObject.AddComponent<Image>();
        i.color = new Color(Theme.Night.r, Theme.Night.g, Theme.Night.b, alpha);
        return i;
    }

    public static Text Label(Transform parent, string text, int size, Vector2 anchor, float x, float y, Color color, TextAnchor align = TextAnchor.UpperLeft, float w = 0f, float h = 0f, bool head = false, bool outline = false)
    {
        size = Mathf.RoundToInt(Mathf.Max(size, 20) * (Options.Contrast && !head ? 1.1f : 1f));
        if (!title) title = Resources.Load<Font>("Fonts/IMFellDoublePicaSC");
        if (!body) body = Resources.Load<Font>("Fonts/AlegreyaSans-Bold");
        var t = Rect(parent, "Label", anchor, x, y, w > 0f ? w : 600f, h > 0f ? h : size * 1.3f, typeof(Text)).GetComponent<Text>();
        t.font = head ? title : body;
        t.text = Loc.T(text);
        t.fontSize = size;
        t.color = color;
        t.alignment = align;
        t.raycastTarget = false;
        t.horizontalOverflow = h > 0f ? HorizontalWrapMode.Wrap : HorizontalWrapMode.Overflow;
        t.verticalOverflow = VerticalWrapMode.Overflow;
        t.lineSpacing = 0.95f;
        if (outline || Options.Contrast && !head)
        {
            var o = t.gameObject.AddComponent<Outline>();
            o.effectColor = Theme.Night;
            o.effectDistance = Vector2.one * Mathf.Clamp(size * 0.06f, 1.5f, 5f);
            o.useGraphicAlpha = true;
        }
        if (w > 0f) t.gameObject.AddComponent<Snug>();
        return t;
    }

    /// Numbers use letters of one height, so 100 never reads as a word.
    public static Text Number(Transform parent, string text, int size, Vector2 anchor, float x, float y, Color color, TextAnchor align = TextAnchor.UpperLeft, float w = 0f, bool outline = false)
    {
        if (!figures) figures = Resources.Load<Font>("Fonts/Cinzel-Bold");
        var t = Label(parent, text, size, anchor, x, y, color, align, w, 0f, true, outline);
        t.font = figures;
        return t;
    }

    public static Text Head(Transform parent, string text, int size, Vector2 anchor, float x, float y, Color color, TextAnchor align = TextAnchor.UpperLeft, float w = 0f, bool outline = false)
        => Label(parent, text, size, anchor, x, y, color, align, w, 0f, true, outline);

    public static Press Button(Transform parent, string style, Vector2 anchor, float x, float y, float w, float h, Action act, string text = null, int size = 34, string icon = null)
    {
        var img = Box(parent, style, anchor, x, y, w, h, true);
        var b = img.gameObject.AddComponent<Button>();
        b.transition = Selectable.Transition.None;
        var p = img.gameObject.AddComponent<Press>();
        p.act = act;
        p.plate = img;
        p.style = style;
        bool light = style == "btn_on";
        var ink = light ? Theme.Ink : style is "btn_off" or "card_off" ? Theme.Mute : Theme.Paper;
        p.ink = ink;
        if (text != null) p.label = Head(img.transform, text, size, CC, icon != null ? h * 0.32f : 0f, 2f, ink, TextAnchor.MiddleCenter, w - 24f);
        if (icon != null) p.icon = Icon(img.transform, icon, text != null ? CL : CC, text != null ? h * 0.26f : 0f, 4f, text != null ? h * 0.5f : Mathf.Min(w, h) * 0.52f, icon.StartsWith("i_") ? ink : null);
        return p;
    }

    public static (Image back, Image fill) Bar(Transform parent, string fill, Vector2 anchor, float x, float y, float w, float h)
    {
        var back = Box(parent, "trough", anchor, x, y, w, h);
        var f = Box(back.transform, fill, CL, 3f, 0f, w - 6f, h - 6f);
        return (back, f);
    }

    public static void Level(Image fill, float v)
    {
        var r = fill.rectTransform;
        float full = ((RectTransform)r.parent).sizeDelta.x - 6f;
        r.sizeDelta = new Vector2(Mathf.Max(0f, full * Mathf.Clamp01(v)), r.sizeDelta.y);
        fill.enabled = v > 0.004f;
    }

    public static (ScrollRect scroll, RectTransform content) Scroll(Transform parent, Vector2 anchor, float x, float y, float w, float h)
    {
        var view = Rect(parent, "View", anchor, x, y, w, h, typeof(Image), typeof(RectMask2D), typeof(ScrollRect));
        view.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0.001f);
        var content = Rect(view, "Content", TL, 0f, 0f, w, h);
        var s = view.GetComponent<ScrollRect>();
        s.content = content;
        s.viewport = view;
        s.horizontal = false;
        s.scrollSensitivity = 42f;
        s.movementType = ScrollRect.MovementType.Elastic;
        s.elasticity = 0.08f;
        return (s, content);
    }

    public static Slider Slider(Transform parent, Vector2 anchor, float x, float y, float w, float value, Action<float> set)
    {
        var root = Rect(parent, "Slider", anchor, x, y, w, 60f, typeof(Slider), typeof(Press));
        var back = Box(root, "trough", CC, 0f, 0f, w, 26f, true);
        var area = Fill(root, "Area");
        area.offsetMin = new Vector2(3f, 20f);
        area.offsetMax = new Vector2(-3f, -20f);
        var fill = Box(area, "fill_wax", CL, 0f, 0f, 10f, 0f);
        var slide = Fill(root, "Slide");
        slide.offsetMin = new Vector2(28f, 0f);
        slide.offsetMax = new Vector2(-28f, 0f);
        var knob = Box(slide, "knob", CC, 0f, 0f, 56f, 0f, true);
        var s = root.GetComponent<Slider>();
        s.transition = Selectable.Transition.None;
        s.fillRect = fill.rectTransform;
        s.handleRect = knob.rectTransform;
        s.targetGraphic = knob;
        s.SetValueWithoutNotify(value);
        s.onValueChanged.AddListener(v => set(v));
        back.raycastTarget = true;
        return s;
    }

    public static void Wipe(Transform t)
    {
        for (int i = t.childCount - 1; i >= 0; i--)
        {
            t.GetChild(i).gameObject.SetActive(false);
            UnityEngine.Object.Destroy(t.GetChild(i).gameObject);
        }
    }

    /// Moves a long list until the control in it can be seen. The mouse has its wheel for that.
    public static void Reveal(RectTransform r)
    {
        var s = r.GetComponentInParent<ScrollRect>();
        if (!s) return;
        float over = s.content.rect.height - s.viewport.rect.height, top = -s.content.InverseTransformPoint(r.TransformPoint(new Vector3(0f, r.rect.yMax))).y, low = top + r.rect.height, y = s.content.anchoredPosition.y;
        if (over <= 0f) return;
        s.content.anchoredPosition = new Vector2(0f, Mathf.Clamp(Mathf.Clamp(y, low + 12f - s.viewport.rect.height, top - 12f), 0f, over));
    }

    public static void Focus(Component c)
    {
        if (c && EventSystem.current) EventSystem.current.SetSelectedGameObject(c.gameObject);
    }
}

/// One feel for every control: grows when lit, dips when pressed, shakes its head when it cannot.
public class Press : MonoBehaviour, ISelectHandler, IDeselectHandler, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler, IPointerClickHandler, ISubmitHandler
{
    public Action act, lit;
    public Text label;
    public Image icon;
    public bool quiet;
    public float grow = 1.03f;
    public Image plate;
    public string style;
    public Color ink;
    bool on, down;
    float no, size = 1f;
    Vector2 home;
    bool placed;

    public void Refuse() { no = 1f; Sound.Play("no", 0.5f); }

    void Light(bool v)
    {
        if (v == on) return;
        on = v;
        if (v) { if (!quiet) Sound.Play("click", 0.12f, 1.5f); lit?.Invoke(); }
        if (!plate || style is not ("btn" or "card" or "tab")) return;
        plate.sprite = Kit.Sprite(v ? style + "_on" : style);
        if (style != "btn") return;
        if (label) label.color = v ? Theme.Ink : ink;
        if (icon && icon.sprite && icon.sprite.name.StartsWith("i_")) icon.color = v ? Theme.Ink : ink;
    }

    void Fire()
    {
        if (TryGetComponent(out Selectable s) && !s.interactable) { Refuse(); return; }
        if (!quiet) Sound.Play("click", 0.5f);
        size = 0.96f;
        act?.Invoke();
    }

    public void OnSelect(BaseEventData e) { Light(true); if (!hover) Kit.Reveal((RectTransform)transform); }
    public void OnDeselect(BaseEventData e) => Light(false);
    bool hover;

    // the mouse moves the same light the keys and the gamepad move, so there is never more than one
    public void OnPointerEnter(PointerEventData e) { if (Controls.OnPad) return; hover = true; EventSystem.current.SetSelectedGameObject(gameObject); hover = false; }
    public void OnPointerExit(PointerEventData e) => down = false;
    public void OnPointerDown(PointerEventData e) => down = true;
    public void OnPointerUp(PointerEventData e) => down = false;
    public void OnPointerClick(PointerEventData e) { if (e.button == PointerEventData.InputButton.Left) Fire(); }
    public void OnSubmit(BaseEventData e) => Fire();
    void OnDisable() { on = down = false; if (placed && no > 0f) { ((RectTransform)transform).anchoredPosition = home; no = 0f; } }

    void Update()
    {
        size = Mathf.Lerp(size, down ? 0.96f : on ? grow : 1f, 1f - Mathf.Exp(-18f * Time.unscaledDeltaTime));
        transform.localScale = Vector3.one * size;
        if (no <= 0f) return;
        var r = (RectTransform)transform;
        if (!placed) { home = r.anchoredPosition; placed = true; }
        no = Mathf.MoveTowards(no, 0f, Time.unscaledDeltaTime * 3f);
        r.anchoredPosition = home + Vector2.right * (Mathf.Sin(no * 26f) * 7f * no);
        if (no <= 0f) placed = false;
    }
}

public class Float : MonoBehaviour
{
    public Vector2 speed = new(0f, 130f);
    public float life = 0.9f;
    float t;
    Graphic g;
    Color c;

    void Start() { g = GetComponent<Graphic>(); c = g.color; }

    void Update()
    {
        t += Time.unscaledDeltaTime / life;
        ((RectTransform)transform).anchoredPosition += speed * ((1f - t * 0.7f) * Time.unscaledDeltaTime);
        transform.localScale = Vector3.one * (t < 0.12f ? Mathf.Lerp(0.5f, 1.15f, t / 0.12f) : Mathf.Lerp(1.15f, 1f, (t - 0.12f) * 6f));
        g.color = new Color(c.r, c.g, c.b, c.a * Mathf.Clamp01((1f - t) * 2.5f));
        if (t >= 1f) Destroy(gameObject);
    }
}

/// Shrinks a line that is longer than its box, so every language and every number fits.
public class Snug : MonoBehaviour
{
    Text label;
    string seen;
    int full;

    void LateUpdate()
    {
        if (!label) { label = GetComponent<Text>(); full = label.fontSize; }
        if (ReferenceEquals(seen, label.text)) return;
        seen = label.text;
        var box = label.rectTransform.sizeDelta;
        bool wrap = label.horizontalOverflow == HorizontalWrapMode.Wrap;
        int size = full;
        label.fontSize = size;
        while (size > full * 0.6f && (wrap ? label.preferredHeight > box.y : label.preferredWidth > box.x)) label.fontSize = --size;
    }
}

/// Slides and fades a panel in when it appears.
public class Enter : MonoBehaviour
{
    public Vector2 from = new(0f, -40f);
    float t;
    Vector2 home;
    CanvasGroup g;

    void Awake()
    {
        g = gameObject.AddComponent<CanvasGroup>();
        g.alpha = 0f;
    }

    void Start() => home = ((RectTransform)transform).anchoredPosition;

    void Update()
    {
        t = Mathf.Min(1f, t + Time.unscaledDeltaTime * 5f);
        float e = 1f - Mathf.Pow(1f - t, 3f);
        g.alpha = e;
        ((RectTransform)transform).anchoredPosition = home + from * (1f - e);
        if (t >= 1f) { Destroy(this); }
    }
}
