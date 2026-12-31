using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using Wick.Core;

/// What you see while you play. Text is only rewritten when its number changes.
public class Hud
{
    public readonly RectTransform Root;
    readonly Main main;
    readonly Text title, left, wax, health, level, gun, mag, reserve, bombs, prompt, banner, sub, candle, boss, hint, hintKey;
    readonly Image healthFill, staminaFill, xpFill, candleFill, bossFill, bossBox, nightFill, cross, hit, hurt, gunIcon, face, pointer, hintBox, promptBox, candleIcon, reloadFill, reloadBox, low, bossPlate;
    readonly RectTransform slots;
    readonly List<Image> slotBox = new();
    readonly Text[] numbers = new Text[26];
    readonly float[] numberLife = new float[26];
    readonly Vector3[] numberAt = new Vector3[26];
    readonly Dictionary<string, int> seen = new();
    readonly Arc[] blows = new Arc[4];
    readonly Vector3[] blowAt = new Vector3[4];
    readonly float[] blowLife = new float[4];
    float bannerTime, hitTime, hurtShown, candlePulse;
    int nextNumber, arms = -1, slot = -1;
    string promptText;

    public Hud(Main main)
    {
        this.main = main;
        Root = Kit.Canvas("Hud", 5);
        low = Edge(new Color(0.55f, 0.03f, 0.03f, 0f));
        hurt = Edge(new Color(0.8f, 0.08f, 0.05f, 0f));

        Kit.Strip(Root, Kit.TL, 28f, -26f, 430f, 92f);
        candleIcon = Kit.Icon(Root, "candle", Kit.TL, 34f, -30f, 84f);
        candle = Kit.Label(Root, "", 24, Kit.TL, 126f, -38f, Theme.Paper, TextAnchor.UpperLeft, 320f);
        candleFill = Kit.Bar(Root, "fill_wax", Kit.TL, 126f, -72f, 316f, 30f).fill;

        Kit.Strip(Root, Kit.TC, 0f, -22f, 480f, 88f);
        title = Kit.Head(Root, "", 42, Kit.TC, 0f, -22f, Theme.Paper, TextAnchor.UpperCenter, 460f);
        left = Kit.Label(Root, "", 23, Kit.TC, 0f, -72f, Theme.Mute, TextAnchor.UpperCenter, 440f);
        nightFill = Kit.Box(Root, "fill_wax", Kit.TC, 0f, -108f, 440f, 5f);
        nightFill.type = Image.Type.Simple;

        Kit.Strip(Root, Kit.TR, -28f, -26f, 230f, 76f);
        Kit.Icon(Root, "wax", Kit.TR, -190f, -32f, 62f);
        wax = Kit.Number(Root, "", 42, Kit.TR, -46f, -36f, Theme.Wax, TextAnchor.UpperRight, 150f);

        Kit.Strip(Root, Kit.BL, 28f, 28f, 480f, 132f);
        face = Kit.Icon(Root, "h_warden", Kit.BL, 34f, 32f, 122f);
        health = Kit.Number(Root, "", 40, Kit.BL, 166f, 104f, Theme.Paper, TextAnchor.LowerLeft, 300f);
        healthFill = Kit.Bar(Root, "fill_health", Kit.BL, 166f, 70f, 326f, 32f).fill;
        staminaFill = Kit.Bar(Root, "fill_stamina", Kit.BL, 166f, 48f, 326f, 18f).fill;
        level = Kit.Label(Root, "", 22, Kit.BL, 330f, 108f, Theme.Moss, TextAnchor.LowerRight, 160f);
        var xp = Kit.Box(Root, "trough", Kit.BC, 0f, 0f, 1920f, 14f);
        xp.rectTransform.anchorMin = Vector2.zero;
        xp.rectTransform.anchorMax = new Vector2(1f, 0f);
        xp.rectTransform.sizeDelta = new Vector2(0f, 12f);
        xpFill = Kit.Box(xp.transform, "fill_xp", Kit.CL, 0f, 0f, 0f, 8f);
        xpFill.rectTransform.anchorMin = Vector2.zero;
        xpFill.rectTransform.anchorMax = new Vector2(0f, 1f);

        Kit.Strip(Root, Kit.BR, -28f, 28f, 470f, 132f);
        gunIcon = Kit.Icon(Root, "w_pistol", Kit.BR, -290f, 30f, 196f);
        gun = Kit.Label(Root, "", 25, Kit.BR, -48f, 122f, Theme.Wax, TextAnchor.LowerRight, 330f);
        mag = Kit.Number(Root, "", 64, Kit.BR, -132f, 34f, Theme.Paper, TextAnchor.LowerRight, 160f);
        reserve = Kit.Number(Root, "", 34, Kit.BR, -48f, 46f, Theme.Mute, TextAnchor.LowerRight, 76f);
        slots = Kit.Rect(Root, "Slots", Kit.BR, -28f, 172f, 600f, 60f);
        bombs = Kit.Number(Root, "", 32, Kit.BR, -520f, 46f, Theme.Paper, TextAnchor.LowerRight, 70f);
        Kit.Icon(Root, "bomb", Kit.BR, -556f, 34f, 62f);

        for (int i = 0; i < blows.Length; i++) blows[i] = Arc.On(Root, Theme.Blood);
        cross = Kit.Icon(Root, "crosshair", Kit.CC, 0f, 0f, 46f, new Color(1f, 0.96f, 0.86f, 0.85f));
        hit = Kit.Icon(Root, "hit", Kit.CC, 0f, 0f, 54f, Color.clear);
        reloadBox = Kit.Box(Root, "trough", Kit.CC, 0f, -58f, 150f, 14f);
        reloadFill = Kit.Box(reloadBox.transform, "fill_wax", Kit.CL, 3f, 0f, 144f, 8f);
        pointer = Kit.Icon(Root, "i_arrow", Kit.CC, 0f, 0f, 54f, Theme.Wax);

        bossBox = Kit.Bar(Root, "fill_boss", Kit.TC, 0f, -172f, 900f, 30f).back;
        bossFill = bossBox.transform.GetChild(0).GetComponent<Image>();
        bossPlate = Kit.Box(Root, "strip", Kit.TC, 0f, -122f, 420f, 48f);
        boss = Kit.Head(Root, "", 32, Kit.TC, 0f, -130f, Theme.Royal, TextAnchor.UpperCenter, 800f, true);

        promptBox = Kit.Box(Root, "strip", Kit.CC, 0f, -190f, 620f, 62f);
        prompt = Kit.Label(promptBox.transform, "", 28, Kit.CC, 0f, 2f, Theme.Paper, TextAnchor.MiddleCenter, 590f);
        banner = Kit.Head(Root, "", 84, Kit.CC, 0f, 236f, Theme.Paper, TextAnchor.MiddleCenter, 1500f, true);
        sub = Kit.Label(Root, "", 32, Kit.CC, 0f, 166f, Theme.Wax, TextAnchor.MiddleCenter, 1400f, 0f, false, true);
        hintBox = Kit.Box(Root, "strip", Kit.CL, 28f, 90f, 460f, 128f);
        hintKey = Kit.Head(hintBox.transform, "", 30, Kit.TL, 26f, -14f, Theme.Wax, TextAnchor.UpperLeft, 410f);
        hint = Kit.Label(hintBox.transform, "", 25, Kit.TL, 26f, -52f, Theme.Paper, TextAnchor.UpperLeft, 410f, 66f);
        for (int i = 0; i < numbers.Length; i++)
        {
            numbers[i] = Kit.Number(Root, "", 30, Kit.BL, 0f, 0f, Theme.Paper, TextAnchor.MiddleCenter, 160f, true);
            numbers[i].rectTransform.pivot = Kit.CC;
            numbers[i].enabled = false;
        }
        Hint(null, null);
        Prompt(null);
        reloadBox.gameObject.SetActive(false);
        bossBox.gameObject.SetActive(false);
        boss.gameObject.SetActive(false);
        bossPlate.gameObject.SetActive(false);
        Root.gameObject.SetActive(false);
    }

    Image Edge(Color c)
    {
        var i = Kit.Fill(Root, "Edge").gameObject.AddComponent<Image>();
        i.sprite = Kit.Sprite("edge");
        i.color = c;
        i.raycastTarget = false;
        return i;
    }

    public void Show(bool on) => Root.gameObject.SetActive(on);

    /// True the first time a number is seen, so its label is written once and not every frame.
    bool New(string key, int value)
    {
        if (seen.TryGetValue(key, out int v) && v == value) return false;
        seen[key] = value;
        return true;
    }

    public void Say(string text, float time = 2f, string below = null)
    {
        banner.text = Loc.T(text);
        sub.text = Loc.T(below ?? "");
        bannerTime = time;
    }

    public void Hush()
    {
        bannerTime = 0f;
        Banner(0f);
    }

    public void Prompt(string text)
    {
        if (promptText == text && promptBox.gameObject.activeSelf == (text != null)) return;
        promptText = text;
        promptBox.gameObject.SetActive(text != null);
        if (text != null) prompt.text = text;
    }

    public void Hint(string key, string text)
    {
        hintBox.gameObject.SetActive(text != null);
        if (text == null) return;
        hintKey.text = Loc.T(key);
        hint.text = Loc.T(text);
    }

    public void Hit(bool strong, bool dead)
    {
        hitTime = 1f;
        hit.color = dead ? Theme.Blood : strong ? Theme.Wax : Theme.Paper;
        hit.rectTransform.sizeDelta = Vector2.one * (dead ? 78f : strong ? 66f : 54f);
    }

    /// Where the blow came from, drawn around the sight. Somebody who keeps hitting keeps the same mark.
    public void Struck(Vector3 from)
    {
        int to = 0;
        for (int i = 0; i < blows.Length; i++)
        {
            if (blowLife[i] > 0f && (blowAt[i] - from).sqrMagnitude < 4f) { to = i; break; }
            if (blowLife[i] < blowLife[to]) to = i;
        }
        blowAt[to] = from;
        blowLife[to] = 1.1f;
    }

    void Blows(float dt)
    {
        for (int i = 0; i < blows.Length; i++)
        {
            blowLife[i] = Mathf.MoveTowards(blowLife[i], 0f, dt);
            blows[i].enabled = blowLife[i] > 0f;
            if (blowLife[i] <= 0f) continue;
            var d = main.Warden.transform.InverseTransformPoint(blowAt[i]);
            blows[i].transform.localRotation = Quaternion.Euler(0f, 0f, -Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg);
            blows[i].transform.localScale = Vector3.one * (1f + 0.25f * Mathf.Clamp01((blowLife[i] - 0.9f) * 5f));
            blows[i].color = new Color(Theme.Blood.r, Theme.Blood.g, Theme.Blood.b, Mathf.Clamp01(blowLife[i] * 1.6f) * 0.95f);
        }
    }

    public void CandleHit() => candlePulse = 1f;

    public void Number(Vector3 at, float amount, bool head, bool crit)
    {
        if (!Options.Numbers || amount < 1f) return;
        int i = nextNumber++ % numbers.Length;
        numbers[i].text = Mathf.RoundToInt(amount).ToString();
        numbers[i].fontSize = crit ? 46 : head ? 40 : 28;
        numbers[i].color = crit ? Theme.Blood : head ? Theme.Wax : Theme.Paper;
        numberAt[i] = at + Random.insideUnitSphere * 0.25f;
        numberLife[i] = 0.75f;
    }

    public void Bind()
    {
        seen.Clear();
        arms = slot = -1;
        face.sprite = Kit.Sprite("h_" + main.Run.Hero.Key);
        bannerTime = 0f;
        banner.text = sub.text = "";
        foreach (var n in numbers) n.enabled = false;
        for (int i = 0; i < blows.Length; i++) { blowLife[i] = 0f; blows[i].enabled = false; }
    }

    void Slots()
    {
        int have = main.Run.S.arms.Count;
        if (have != arms)
        {
            arms = have;
            slot = -1;
            Kit.Wipe(slots);
            slotBox.Clear();
            for (int i = 0; i < have; i++)
            {
                var b = Kit.Box(slots, "card_off", Kit.BR, -(have - 1 - i) * 74f, 0f, 70f, 58f);
                Kit.Icon(b.transform, "w_" + main.Run.S.arms[i].key, Kit.CC, 0f, 0f, 58f);
                Kit.Label(b.transform, (i + 1).ToString(), 20, Kit.TL, 7f, -2f, Theme.Mute);
                slotBox.Add(b);
            }
        }
        if (slot == main.Arms.Slot) return;
        slot = main.Arms.Slot;
        for (int i = 0; i < slotBox.Count; i++) slotBox[i].sprite = Kit.Sprite(i == slot ? "card_on" : "card_off");
    }

    public void Tick(float dt)
    {
        var run = main.Run;
        var s = run.S;
        float hp = s.health / run.MaxHealth, cp = s.candle / run.MaxCandle;
        Kit.Level(healthFill, hp);
        Kit.Level(staminaFill, main.Warden.Stamina / run.MaxStamina);
        Kit.Level(candleFill, cp);
        if (New("hp", Mathf.CeilToInt(s.health) * 1000 + (int)run.MaxHealth)) health.text = $"{Mathf.CeilToInt(s.health)}<size=26><color=#A3968A> / {(int)run.MaxHealth}</color></size>";
        if (New("candle", Mathf.CeilToInt(s.candle) * 10000 + (int)run.MaxCandle)) candle.text = Loc.F("The Great Candle   {0}", Mathf.CeilToInt(s.candle).ToString());
        if (New("wax", s.wax)) wax.text = s.wax.ToString();
        if (New("level", s.level)) level.text = Loc.F("Level {0}", s.level);
        if (New("bombs", s.bombs)) bombs.text = s.bombs.ToString();
        float full = ((RectTransform)xpFill.transform.parent).rect.width;
        xpFill.rectTransform.sizeDelta = new Vector2(full * s.xp / Run.Need(s.level), 0f);
        Slots();

        var w = main.Arms.Weapon;
        var arm = main.Arms.Arm;
        if (New("gun", main.Arms.Slot * 100 + arm.upgrades)) { gun.text = Loc.T(w.Name); gunIcon.sprite = Kit.Sprite("w_" + w.Key); }
        if (New("mag", w.Melee ? -1 : arm.mag + main.Arms.Slot * 1000)) { mag.text = w.Melee ? "" : arm.mag.ToString(); mag.color = w.Melee ? Theme.Paper : arm.mag == 0 ? Theme.Blood : arm.mag * 4 <= run.MagSize(w) ? Theme.Wax : Theme.Paper; }
        if (New("reserve", w.Melee ? -2 : w.Reserve < 0 ? -1 : arm.reserve + main.Arms.Slot * 1000)) reserve.text = w.Melee ? "" : w.Reserve < 0 ? "" : arm.reserve.ToString();

        bool reloading = main.Arms.Reloading;
        if (reloadBox.gameObject.activeSelf != reloading) reloadBox.gameObject.SetActive(reloading);
        if (reloading) reloadFill.rectTransform.sizeDelta = new Vector2(144f * main.Arms.ReloadPart, 8f);
        cross.enabled = !main.Warden.Climbing && main.Yard.Building == null;
        float open = 40f + main.Arms.Bloom * 16f + main.Warden.Speed01 * 10f - main.Warden.Zoom * 12f;
        cross.rectTransform.sizeDelta = Vector2.one * Mathf.Lerp(cross.rectTransform.sizeDelta.x, open, 1f - Mathf.Exp(-16f * dt));

        hitTime = Mathf.MoveTowards(hitTime, 0f, dt * 5f);
        var hc = hit.color;
        hc.a = hitTime;
        hit.color = hc;
        hurtShown = Mathf.Max(main.Warden.Hurt, Mathf.MoveTowards(hurtShown, 0f, dt * 1.5f));
        hurt.color = new Color(0.8f, 0.08f, 0.05f, hurtShown * 0.75f);
        low.color = new Color(0.5f, 0.02f, 0.03f, hp < 0.33f ? (0.33f - hp) * 2.2f * (0.75f + 0.25f * Mathf.Sin(Time.time * 6f)) : 0f);

        candlePulse = Mathf.MoveTowards(candlePulse, 0f, dt * 1.4f);
        candleIcon.color = Color.Lerp(Color.white, Theme.Blood, candlePulse);
        candle.color = Color.Lerp(cp < 0.3f ? Theme.Blood : Theme.Paper, Theme.Blood, candlePulse);
        Blows(dt);
        Pointer();
        Night();
        Banner(dt);
        Numbers(dt);
    }

    /// An arrow around the crosshair: to the flag, to whoever hits the candle, or to the last of the night.
    void Pointer()
    {
        var goal = main.Pointing;
        pointer.enabled = goal.HasValue;
        if (!goal.HasValue) return;
        var d = main.Warden.transform.InverseTransformPoint(goal.Value);
        float a = Mathf.Atan2(d.x, d.z);
        pointer.rectTransform.anchoredPosition = new Vector2(Mathf.Sin(a), Mathf.Cos(a)) * 210f;
        pointer.rectTransform.localRotation = Quaternion.Euler(0f, 0f, -a * Mathf.Rad2Deg);
        pointer.color = new Color(main.PointColor.r, main.PointColor.g, main.PointColor.b, 0.55f + 0.35f * Mathf.Sin(Time.time * 7f));
    }

    void Night()
    {
        int n = main.Run.S.night, foes = main.Left;
        if (New("title", n * 10 + (int)main.Phase)) title.text = main.Mode switch { Wick.Core.Mode.Endless => Loc.F("Hour {0}", n), Wick.Core.Mode.Daily => Loc.T(Wick.Core.Mode.Twists[main.Run.S.twist].name), Wick.Core.Mode.Bosses => Loc.F("Boss {0} of {1}", main.Run.S.stage + 1, Land.All.Length), _ => Loc.F(main.Phase == Phase.Day ? "Day {0}" : "Night {0}", n) };
        if (New("left", main.Phase == Phase.Day ? -1 : foes)) left.text = main.Phase == Phase.Day ? Loc.T(Town.Land.Quiet) : foes == 1 ? Loc.T("One Hollow left") : Loc.F("{0} Hollow left", foes);
        nightFill.enabled = main.Phase == Phase.Night;
        nightFill.rectTransform.sizeDelta = new Vector2(440f * main.NightPart, 5f);
        var king = main.Horde.King;
        bool show = king != null;
        if (bossBox.gameObject.activeSelf != show) { bossBox.gameObject.SetActive(show); boss.gameObject.SetActive(show); bossPlate.gameObject.SetActive(show); if (show) boss.text = Loc.T(king.Foe.Name); }
        if (show) Kit.Level(bossFill, king.Health / king.Max);
    }

    void Banner(float dt)
    {
        bannerTime -= dt;
        float a = Mathf.Clamp01(bannerTime * 2f);
        var c = banner.color; c.a = a; banner.color = c;
        c = sub.color; c.a = a; sub.color = c;
    }

    void Numbers(float dt)
    {
        var cam = main.Warden.Cam;
        var size = Root.rect.size;
        for (int i = 0; i < numbers.Length; i++)
        {
            if (numberLife[i] <= 0f) continue;
            numberLife[i] -= dt;
            numberAt[i] += Vector3.up * dt * 1.1f;
            var p = cam.WorldToViewportPoint(numberAt[i]);
            bool on = numberLife[i] > 0f && p.z > 0.2f;
            numbers[i].enabled = on;
            if (!on) continue;
            numbers[i].rectTransform.anchoredPosition = new Vector2(p.x * size.x, p.y * size.y);
            var c = numbers[i].color;
            c.a = Mathf.Clamp01(numberLife[i] * 3f);
            numbers[i].color = c;
        }
    }
}
