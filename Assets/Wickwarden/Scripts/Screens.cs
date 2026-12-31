using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using Wick.Core;

/// Full pages: menus, the shop, cards, letters and the book. One is open at a time and Back always returns.
public class Screens
{
    readonly RectTransform root, toasts;
    readonly Main main;
    readonly List<(RectTransform box, float until)> shown = new();
    RectTransform page, sheet;
    string named;
    readonly List<int> kept = new();
    Component first;

    public bool Open => page;
    public Action OnBack { get; private set; }
    Run Run => main.Run;

    public Screens(Main main)
    {
        this.main = main;
        root = Kit.Canvas("Screens", 10);
        toasts = Kit.Canvas("Toasts", 20);
        root.gameObject.AddComponent<Beat>().act = Tick;
    }

    void Tick()
    {
        Listen();
        for (int i = shown.Count - 1; i >= 0; i--)
        {
            if (Time.unscaledTime < shown[i].until) continue;
            UnityEngine.Object.Destroy(shown[i].box.gameObject);
            shown.RemoveAt(i);
        }
    }

    public void Toast(string name, string text)
    {
        var b = Kit.Box(toasts, "card_on", Kit.TR, -28f, -120f - shown.Count * 126f, 430f, 118f);
        Kit.Icon(b.transform, "i_trophy", Kit.CL, 20f, 0f, 58f, Theme.Wax);
        Kit.Head(b.transform, name, 30, Kit.TL, 94f, -16f, Theme.Paper, TextAnchor.UpperLeft, 316f);
        Kit.Label(b.transform, text, 21, Kit.TL, 94f, -54f, Theme.Mute, TextAnchor.UpperLeft, 316f, 52f);
        b.gameObject.AddComponent<Enter>().from = new Vector2(60f, 0f);
        shown.Add((b.rectTransform, Time.unscaledTime + 4.5f));
        Sound.Play("relic", 0.4f, 1.3f);
    }

    public void Close()
    {
        if (page) { page.gameObject.SetActive(false); UnityEngine.Object.Destroy(page.gameObject); }
        page = null;
        OnBack = null;
        first = null;
    }

    RectTransform Fresh(float shade, Action back)
    {
        Close();
        page = Kit.Fill(root, "Page");
        if (shade > 0f) Kit.Shade(page, shade).raycastTarget = true;
        OnBack = back;
        return page;
    }

    RectTransform Page(string title, float w, float h, Action back, float shade = 0.72f)
    {
        // the same page written again stays where it was, with the light on the same control
        bool same = page && sheet && named == title;
        kept.Clear();
        var lit = same && UnityEngine.EventSystems.EventSystem.current ? UnityEngine.EventSystems.EventSystem.current.currentSelectedGameObject : null;
        if (lit && lit.transform.IsChildOf(sheet)) for (var t = lit.transform; t != sheet; t = t.parent) kept.Insert(0, t.GetSiblingIndex());
        Fresh(shade, back);
        var p = sheet = Kit.Box(page, "panel", Kit.CC, 0f, 0f, w, h, true).rectTransform;
        named = title;
        if (!same) p.gameObject.AddComponent<Enter>();
        Kit.Head(p, title, 58, Kit.TC, 0f, -30f, Theme.Paper, TextAnchor.UpperCenter, w - 300f);
        Kit.Box(p, "rule", Kit.TC, 0f, -96f, Mathf.Min(620f, w - 160f), 40f).color = Theme.Wax;
        if (back != null) Kit.Button(p, "btn", Kit.TR, -28f, -28f, 72f, 68f, back, null, 0, "i_cross");
        return p;
    }

    void Done(Component focus = null)
    {
        if (focus) first = focus;
        if (kept.Count > 0 && sheet)
        {
            Transform t = sheet;
            foreach (int i in kept) t = t && i < t.childCount ? t.GetChild(i) : null;
            kept.Clear();
            if (t && t.TryGetComponent(out Press p)) { Kit.Focus(p); return; }
        }
        if (first) Kit.Focus(first);
    }

    /// For the editor's autopilot: presses whatever is in focus.
    public void TestPress() { if (first && first is Press p) p.OnSubmit(null); }

    void First(Component c) { if (!first) first = c; }

    // ---- title -------------------------------------------------------------------------------------

    public void Title()
    {
        var p = Fresh(0f, null);
        var dark = Kit.Box(p, "strip", Kit.TL, 0f, 0f, 760f, 0f).rectTransform;
        dark.anchorMin = Vector2.zero;
        dark.anchorMax = new Vector2(0f, 1f);
        dark.offsetMin = new Vector2(-20f, -20f);
        dark.offsetMax = new Vector2(700f, 20f);
        Kit.Icon(p, "i_flame", Kit.TL, 88f, -56f, 74f, Theme.Wax);
        Kit.Head(p, "Wickwarden", 118, Kit.TL, 84f, -126f, Theme.Paper, TextAnchor.UpperLeft, 600f);
        Kit.Label(p, "Five candles. Thirty nights.", 32, Kit.TL, 92f, -262f, Theme.Wax, TextAnchor.UpperLeft, 560f);
        float y = -326f;
        void Item(string text, Action act, string note = null)
        {
            First(Kit.Button(p, "btn", Kit.TL, 84f, y, 520f, 70f, act, text, 34));
            if (note != null) Kit.Label(p, note, 22, Kit.TL, 92f, y - 72f, Theme.Mute, TextAnchor.UpperLeft, 500f);
            y -= note != null ? 106f : 77f;
        }
        var run = Save.Run;
        if (run.active) Item("Continue", () => { Close(); main.Continue(0); }, Loc.F("{0}   ·   day {1}   ·   level {2}", Land.Of(run.map).Name, run.night, run.level));
        Item(run.active ? "Start again" : "Begin", () => Lands(Title, 0));
        Item("Other nights", () => Modes(Title));
        Item("The Book", () => Almanac(0, Title));
        Item("Achievements", () => Record(0, Title));
        Item("Options", () => Settings(Title));
        Item("Credits", () => Credits(Title));
        Item("Quit", main.Quit);
        Kit.Label(p, "A game by Christian Xavier Nieto", 22, Kit.BL, 92f, 26f, Theme.Mute, TextAnchor.LowerLeft, 560f);
        Kit.Label(p, "v4.1", 20, Kit.BR, -30f, 26f, Theme.Dim, TextAnchor.LowerRight, 200f);
        Done();
    }

    int land, mode;

    /// The five places. The story opens them in order; the endless horde can only be played where you have been.
    public void Lands(Action back, int mode)
    {
        this.mode = mode;
        var p = Page(mode == Mode.Endless ? "Where will you hold on?" : "Which candle?", 1780f, 900f, back);
        for (int i = 0; i < Land.All.Length; i++)
        {
            var l = Land.All[i];
            var b = Save.Book;
            bool open = mode == Mode.Endless ? b.Won(i) > 0 : l.Open(b);
            int k = i;
            var c = Kit.Button(p, open ? "card" : "card_off", Kit.TL, 45f + i * 340f, -148f, 330f, 690f, () => { if (!open) { Sound.Play("no", 0.5f); return; } land = k; Heroes(() => Lands(back, mode)); });
            var view = Kit.Box(c.transform, "land_" + l.Key, Kit.TC, 0f, -14f, 302f, 400f);
            view.type = Image.Type.Simple;
            if (!open) view.color = new Color(0.3f, 0.3f, 0.36f);
            Kit.Head(c.transform, l.Name, 34, Kit.TC, 0f, -428f, open ? Theme.Paper : Theme.Mute, TextAnchor.UpperCenter, 306f);
            Kit.Label(c.transform, l.Text, 23, Kit.TC, 0f, -476f, Theme.Mute, TextAnchor.UpperCenter, 286f, 110f);
            if (open)
            {
                bool won = b.Won(i) > 0 && mode == Mode.Story;
                string note = mode == Mode.Endless ? Loc.T("You know this place") : won ? Loc.T("The flag is up") : b.Best(i) > 0 ? Loc.F("Best night: {0}", b.Best(i)) : Loc.T("Nobody has kept it yet");
                Kit.Label(c.transform, note, 24, Kit.BC, 0f, 30f, won ? Theme.Moss : Theme.Wax, TextAnchor.LowerCenter, 290f);
                First(c);
            }
            else
            {
                Kit.Icon(c.transform, "i_lock", Kit.TC, 0f, -172f, 78f, Theme.Mute);
                Kit.Label(c.transform, mode == Mode.Endless ? "Raise the flag here first" : l.Unlock, 24, Kit.BC, 0f, 30f, Theme.Wax, TextAnchor.LowerCenter, 290f);
            }
        }
        Done();
    }

    // ---- other ways to spend a night -----------------------------------------------------------------

    public void Modes(Action back)
    {
        var p = Page("Other nights", 1500f, 880f, back);
        var b = Save.Book;
        void Card(int i, string icon, string name, string text, bool open, string need, string best, Color tone, Action go)
        {
            var c = Kit.Button(p, open ? "card" : "card_off", Kit.TL, 45f + i * 474f, -148f, 460f, 560f, () => { if (open) go(); else Sound.Play("no", 0.5f); });
            Kit.Icon(c.transform, "glow", Kit.TC, 0f, 6f, 300f, new Color(tone.r, tone.g, tone.b, open ? 0.3f : 0.08f));
            Kit.Icon(c.transform, open ? icon : "i_lock", Kit.TC, 0f, -80f, 134f, open ? tone : Theme.Dim);
            Kit.Head(c.transform, name, 42, Kit.TC, 0f, -256f, open ? Theme.Paper : Theme.Mute, TextAnchor.UpperCenter, 420f);
            Kit.Label(c.transform, text, 26, Kit.TC, 0f, -318f, Theme.Mute, TextAnchor.UpperCenter, 396f, 130f);
            Kit.Label(c.transform, open ? best : need, 25, Kit.BC, 0f, 30f, Theme.Wax, TextAnchor.LowerCenter, 410f);
            if (open) First(c);
            int m = i == 0 ? Mode.Endless : i == 1 ? Mode.Daily : Mode.Bosses;
            var run = Save.Of(m);
            if (!run.active || m == Mode.Daily) return;
            Kit.Button(p, "btn", Kit.TL, 45f + i * 474f, -722f, 460f, 84f, () => { Close(); main.Continue(m); }, m == Mode.Endless ? Loc.F("Continue   ·   hour {0}", run.night) : Loc.F("Continue   ·   boss {0}", run.stage + 1), 30);
        }
        Card(0, "i_hour", "Endless Horde", "One night with no morning. The peddler stays open and it only gets worse.", b.wins > 0, "Raise the flag over the village", b.hours > 0 ? Loc.F("Longest: {0} hours", b.hours) : Loc.T("Nobody has tried yet"), Theme.Blood, () => Lands(() => Modes(back), Mode.Endless));
        Card(1, "i_moon", "Night of the Day", "One night, the same for everybody, and tomorrow it is gone.", b.Furthest >= 3, "Reach the third night anywhere", b.dailyWins > 0 ? Loc.F("Nights won: {0}", b.dailyWins) : Loc.T("Nobody has tried yet"), Theme.Moon, () => Daily(() => Modes(back)));
        Card(2, "i_crown", "Bosses Only", "Five of them, one after another, with a visit to the peddler in between.", b.wins > 0, "Raise the flag over the village", b.duelTime > 0f ? Loc.F("Best time: {0}", Clock(b.duelTime)) : Loc.T("Nobody has tried yet"), Theme.Royal, () => { mode = Mode.Bosses; land = 0; Heroes(() => Modes(back)); });
        Done();
    }

    static string Clock(float t) => $"{(int)t / 60}:{(int)t % 60:00}";

    public void Daily(Action back)
    {
        var s = Main.TodaysNight;
        var p = Page("Night of the Day", 1240f, 860f, back);
        var l = Land.Of(s.map);
        var h = Array.Find(Content.Heroes, q => q.Key == s.hero);
        var twist = Mode.Twists[s.twist];
        var view = Kit.Box(p, "land_" + l.Key, Kit.TL, 56f, -156f, 360f, 477f);
        view.type = Image.Type.Simple;
        Kit.Head(p, l.Name, 48, Kit.TL, 456f, -156f, Theme.Paper, TextAnchor.UpperLeft, 720f);
        Kit.Label(p, Loc.F("Night {0}", s.night), 28, Kit.TL, 458f, -218f, Theme.Mute, TextAnchor.UpperLeft, 700f);
        Kit.Head(p, twist.name, 38, Kit.TL, 456f, -272f, Theme.Wax, TextAnchor.UpperLeft, 720f);
        Kit.Label(p, twist.text, 27, Kit.TL, 458f, -322f, Theme.Paper, TextAnchor.UpperLeft, 720f);
        Kit.Icon(p, "h_" + h.Key, Kit.TL, 448f, -376f, 150f);
        Kit.Head(p, h.Name, 34, Kit.TL, 616f, -404f, Theme.Paper, TextAnchor.UpperLeft, 560f);
        Kit.Label(p, h.Text, 25, Kit.TL, 618f, -450f, Theme.Mute, TextAnchor.UpperLeft, 560f);
        float x = 458f;
        foreach (var a in s.arms) { Kit.Icon(p, "w_" + a.key, Kit.TL, x, -536f, 104f); x += 116f; }
        x += 20f;
        foreach (string r in s.relics) { Kit.Icon(p, Mods.RelicIcon(r), Kit.TL, x, -552f, 72f, Theme.Wax); x += 88f; }
        var b = Save.Book;
        bool today = b.dailyDay == s.seed && b.dailyBest > 0;
        Kit.Label(p, today ? Loc.F("Your best today: {0}", b.dailyBest) : Loc.T("You have not tried this one yet"), 28, Kit.BL, 60f, 74f, b.dailyWon == s.seed ? Theme.Moss : Theme.Wax, TextAnchor.LowerLeft, 560f);
        Done(Kit.Button(p, "btn", Kit.BR, -56f, 48f, 440f, 92f, () => { Close(); main.NewDaily(); }, today ? "Try again" : "Begin", 38));
    }

    public void DailyOver(bool won)
    {
        var p = Page(won ? "You made it to morning" : "Not this night", 1080f, 660f, null, 0.8f);
        var b = Save.Book;
        Kit.Number(p, main.DailyScore.ToString(), 96, Kit.TC, 0f, -146f, Theme.Wax, TextAnchor.UpperCenter, 700f);
        Kit.Label(p, main.DailyScore >= b.dailyBest ? Loc.T("Your best today") : Loc.F("Your best today: {0}", b.dailyBest), 27, Kit.TC, 0f, -266f, Theme.Mute, TextAnchor.UpperCenter, 700f);
        var rows = new (string, string)[] { ("Hollow", main.Log.kills.ToString()), ("Headshots", main.Log.heads.ToString()), ("Candle", won ? Mathf.RoundToInt(100f * Run.S.candle / Run.MaxCandle) + "%" : "-"), ("Time", Clock(main.Log.time)) };
        for (int i = 0; i < rows.Length; i++)
        {
            Kit.Number(p, rows[i].Item2, 46, Kit.TC, (i - 1.5f) * 220f, -336f, Theme.Paper, TextAnchor.UpperCenter, 210f);
            Kit.Label(p, rows[i].Item1, 24, Kit.TC, (i - 1.5f) * 220f, -394f, Theme.Mute, TextAnchor.UpperCenter, 210f);
        }
        Kit.Button(p, "btn", Kit.BC, 230f, 60f, 420f, 90f, main.ToTitle, "Leave", 38);
        Done(Kit.Button(p, "btn", Kit.BC, -230f, 60f, 420f, 90f, () => { Close(); main.NewDaily(); }, "Try again", 38));
    }

    public void DuelsWon()
    {
        var p = Page("All five of them", 1140f, 640f, null, 0.7f);
        Kit.Label(p, "They will not be coming back tonight.", 29, Kit.TC, 0f, -146f, Theme.Mute, TextAnchor.UpperCenter, 1000f);
        string[] all = { "king", "stag", "foreman", "sexton", "keeper" };
        for (int i = 0; i < all.Length; i++) Kit.Icon(p, "f_" + all[i], Kit.TC, (i - 2) * 190f, -196f, 176f);
        Kit.Number(p, Clock(Run.S.time), 60, Kit.TC, 0f, -396f, Theme.Wax, TextAnchor.UpperCenter, 400f);
        Done(Kit.Button(p, "btn", Kit.BC, 0f, 52f, 440f, 90f, main.ToTitle, "Leave", 38));
    }

    /// Relics outside of a morning: the start of a boss run and every second hour of the endless one.
    public void Gift(Action then)
    {
        var cards = Run.RelicCards();
        if (cards.Count == 0) { Run.S.relicsOwed = 0; then(); return; }
        var p = Fresh(0.8f, null);
        Kit.Head(p, "Take one", 70, Kit.TC, 0f, -120f, Theme.Paper, TextAnchor.UpperCenter, 1400f);
        Kit.Label(p, Run.S.relicsOwed > 1 ? Loc.F("{0} choices waiting", Run.S.relicsOwed) : Loc.T("The peddler owes you a favour"), 29, Kit.TC, 0f, -206f, Theme.Wax, TextAnchor.UpperCenter, 1200f);
        for (int i = 0; i < cards.Count; i++)
        {
            var r = cards[i];
            var c = Kit.Button(p, "card", Kit.CC, (i - (cards.Count - 1) * 0.5f) * 420f, -60f, 390f, 480f, () =>
            {
                Run.Take(r);
                if (!Save.Book.seenRelics.Contains(r.Key)) Save.Book.seenRelics.Add(r.Key);
                Save.Run = Run.S;
                Save.Write();
                Sound.Play("relic", 0.8f);
                then();
            });
            Face(c.transform, Mods.RelicIcon(r.Key), r.Name, r.Text, Theme.Wax);
            c.gameObject.AddComponent<Enter>().from = new Vector2(0f, -70f - i * 40f);
            First(c);
        }
        Done();
    }

    public void Heroes(Action back)
    {
        var p = Page("Who keeps the candle?", 1760f, 900f, back);
        for (int i = 0; i < Content.Heroes.Length; i++)
        {
            var h = Content.Heroes[i];
            bool open = Save.Book.Unlocked(h);
            var c = Kit.Button(p, open ? "card" : "card_off", Kit.TL, 50f + i * 334f, -148f, 324f, 650f, () => { if (!open) { Sound.Play("no", 0.5f); return; } Close(); main.NewRun(h.Key, land, mode); });
            Kit.Icon(c.transform, "h_" + h.Key, Kit.TC, 0f, -16f, 230f, open ? null : new Color(0.07f, 0.06f, 0.08f));
            Kit.Head(c.transform, h.Name, 36, Kit.TC, 0f, -254f, open ? Theme.Paper : Theme.Mute, TextAnchor.UpperCenter, 300f);
            Kit.Label(c.transform, h.Text, 23, Kit.TC, 0f, -302f, Theme.Mute, TextAnchor.UpperCenter, 280f, 62f);
            if (open)
            {
                Kit.Icon(c.transform, "w_" + h.Weapon, Kit.TL, 22f, -372f, 78f);
                Kit.Label(c.transform, Content.Weapons[Content.WeaponIndex(h.Weapon)].Name, 23, Kit.TL, 108f, -398f, Theme.Wax, TextAnchor.UpperLeft, 200f);
                for (int k = 0; k < h.Mods.Length; k++) Kit.Label(c.transform, Mods.Text(h.Mods[k]), 23, Kit.TC, 0f, -468f - k * 36f, h.Mods[k].Amount > 0f ? Theme.Moss : Theme.Blood, TextAnchor.UpperCenter, 290f);
                First(c);
            }
            else
            {
                Kit.Icon(c.transform, "i_lock", Kit.TC, 0f, -390f, 64f, Theme.Dim);
                Kit.Label(c.transform, h.Unlock, 25, Kit.TC, 0f, -472f, Theme.Wax, TextAnchor.UpperCenter, 280f, 70f);
            }
        }
        if (Save.Of(mode).active) Kit.Label(p, "Beginning again throws away the run you left open.", 23, Kit.BC, 0f, 40f, Theme.Blood, TextAnchor.LowerCenter, 1200f);
        Done();
    }

    // ---- the peddler ---------------------------------------------------------------------------------

    static readonly string[] tabs = { "Weapons", "Improvements", "Traps", "Supplies" };

    void Resume() { Close(); main.Unpause(); }

    public void Shop(int tab)
    {
        var p = Page("The Peddler", 1780f, 980f, Resume);
        Kit.Icon(p, "peddler", Kit.TL, 34f, -16f, 124f);
        Kit.Icon(p, "wax", Kit.TR, -270f, -30f, 58f);
        Kit.Number(p, Run.S.wax.ToString(), 44, Kit.TR, -122f, -34f, Theme.Wax, TextAnchor.UpperRight, 150f);
        for (int i = 0; i < tabs.Length; i++)
        {
            int k = i;
            Kit.Button(p, i == tab ? "tab_on" : "tab", Kit.TL, 50f + i * 424f, -148f, 410f, 64f, () => Shop(k), tabs[i], 29);
        }
        switch (tab)
        {
            case 0: ShopWeapons(p); break;
            case 1: ShopUpgrades(p); break;
            case 2: ShopTraps(p); break;
            default: ShopSupplies(p); break;
        }
        Done();
    }

    void Paid(bool ok, int tab)
    {
        Sound.Play(ok ? "buy" : "no", 0.6f);
        if (ok) Shop(tab);
    }

    void Price(Transform t, int full, bool have, string word = "Yours")
    {
        if (have) { Kit.Head(t, word, 28, Kit.BR, -26f, 18f, Theme.Moss, TextAnchor.LowerRight, 220f); return; }
        int p = Run.Price(full);
        Kit.Number(t, p.ToString(), 34, Kit.BR, -26f, 14f, Run.S.wax >= p ? Theme.Wax : Theme.Blood, TextAnchor.LowerRight, 140f);
    }

    void ShopWeapons(RectTransform p)
    {
        for (int i = 0; i < Content.Weapons.Length; i++)
        {
            var w = Content.Weapons[i];
            bool have = Run.Find(w.Key) != null;
            var c = Kit.Button(p, have ? "card_off" : "card", Kit.TL, 50f + i % 3 * 563f, -232f - i / 3 * 234f, 553f, 224f, () => { if (!have) Paid(Run.Buy(w), 0); });
            Kit.Icon(c.transform, "w_" + w.Key, Kit.TL, 10f, -8f, 150f);
            Kit.Head(c.transform, w.Name, 33, Kit.TL, 170f, -18f, Theme.Paper, TextAnchor.UpperLeft, 366f);
            Kit.Label(c.transform, w.Text, 22, Kit.TL, 170f, -58f, Theme.Mute, TextAnchor.UpperLeft, 360f, 60f);
            Gauge(c.transform, "Power", 28f, Mathf.Sqrt(w.Damage * w.Pellets / 200f));
            Gauge(c.transform, "Speed", 150f, Mathf.Sqrt(w.Rate / 12f));
            Gauge(c.transform, "Reach", 272f, Mathf.Sqrt(w.Range / 70f));
            Price(c.transform, w.Price, have);
            if (!have) First(c);
        }
    }

    static void Gauge(Transform t, string name, float x, float v)
    {
        Kit.Label(t, name, 20, Kit.BL, x, 40f, Theme.Mute, TextAnchor.LowerLeft, 110f);
        Kit.Level(Kit.Bar(t, "fill_wax", Kit.BL, x, 18f, 108f, 18f).fill, v);
    }

    void ShopUpgrades(RectTransform p)
    {
        var arms = Run.S.arms;
        var (_, list) = Kit.Scroll(p, Kit.TL, 50f, -232f, 1680f, 710f);
        for (int i = 0; i < arms.Count; i++)
        {
            var w = Content.Weapons[Content.WeaponIndex(arms[i].key)];
            float y = -i * 176f;
            Kit.Icon(list, "w_" + w.Key, Kit.TL, 60f, y, 130f);
            Kit.Head(list, w.Name, 28, Kit.TL, 0f, y - 126f, Theme.Paper, TextAnchor.UpperLeft, 270f);
            for (int k = 0; k < 3; k++)
            {
                int n = k;
                var u = w.Upgrades[k];
                bool have = (arms[i].upgrades & 1 << k) != 0;
                var c = Kit.Button(list, have ? "card_off" : "card", Kit.TL, 284f + k * 464f, y, 454f, 162f, () => { if (!have) Paid(Run.BuyUpgrade(w.Key, n), 1); });
                Kit.Head(c.transform, u.Name, 30, Kit.TL, 26f, -18f, have ? Theme.Mute : Theme.Paper, TextAnchor.UpperLeft, 400f);
                Kit.Label(c.transform, u.Text, 23, Kit.TL, 26f, -58f, Theme.Mute, TextAnchor.UpperLeft, 400f, 54f);
                Price(c.transform, u.Price, have, "Done");
                if (!have) First(c);
            }
        }
        list.sizeDelta = new Vector2(1680f, arms.Count * 176f);
    }

    void ShopTraps(RectTransform p)
    {
        for (int i = 0; i < Content.Traps.Length; i++)
        {
            var t = Content.Traps[i];
            var c = Kit.Button(p, "card", Kit.TL, 50f + i * 422f, -240f, 412f, 520f, () =>
            {
                if (Run.S.wax < Run.Price(t.Price) || Run.S.traps.Count >= Run.MaxTraps) { Sound.Play("no", 0.5f); return; }
                Resume();
                main.Yard.Plan(t);
            });
            Kit.Icon(c.transform, "t_" + t.Key, Kit.TC, 0f, -18f, 250f);
            Kit.Head(c.transform, t.Name, 36, Kit.TC, 0f, -286f, Theme.Paper, TextAnchor.UpperCenter, 380f);
            Kit.Label(c.transform, t.Text, 24, Kit.TC, 0f, -336f, Theme.Mute, TextAnchor.UpperCenter, 350f, 66f);
            Price(c.transform, t.Price, false);
            First(c);
        }
        Kit.Head(p, Loc.F("{0} of {1} built", Run.S.traps.Count, Run.MaxTraps), 32, Kit.BC, 0f, 126f, Run.S.traps.Count >= Run.MaxTraps ? Theme.Blood : Theme.Paper, TextAnchor.LowerCenter, 700f);
        Kit.Label(p, "Pick one and place it near the candle. Traps stay every night. Stand next to one by day to take it down.", 24, Kit.BC, 0f, 80f, Theme.Mute, TextAnchor.LowerCenter, 1500f);
    }

    void ShopSupplies(RectTransform p)
    {
        int n = 0;
        void Offer(string icon, string name, string text, int price, bool full, Func<bool> buy)
        {
            var c = Kit.Button(p, full ? "card_off" : "card", Kit.TL, 50f + n % 3 * 563f, -240f - n / 3 * 172f, 553f, 162f, () => { if (!full) Paid(buy(), 3); });
            Kit.Icon(c.transform, icon, Kit.CL, 16f, 0f, 122f);
            Kit.Head(c.transform, name, 30, Kit.TL, 152f, -20f, Theme.Paper, TextAnchor.UpperLeft, 384f);
            Kit.Label(c.transform, text, 23, Kit.TL, 152f, -62f, Theme.Mute, TextAnchor.UpperLeft, 384f);
            Price(c.transform, price, full, "Full");
            if (!full) First(c);
            n++;
        }
        var s = Run.S;
        Offer("bomb", "Bomb", Loc.F("You carry {0} of {1}", s.bombs, Run.MaxBombs), Run.BombPrice, s.bombs >= Run.MaxBombs, Run.BuyBomb);
        Offer("heal", "Bitter Tonic", "Gives back half your health", Run.HealPrice, s.health >= Run.MaxHealth - 0.5f, Run.BuyHeal);
        Offer("candle", "Fresh Wax", "Mends a third of the candle", Run.MendPrice, s.candle >= Run.MaxCandle - 0.5f, Run.BuyMend);
        foreach (var a in s.arms)
        {
            var w = Run.Weapon(a.key);
            if (w.Reserve > 0) Offer("w_" + w.Key, w.Name, Loc.F("Ammunition {0} of {1}", a.reserve, Run.ReserveSize(w)), w.AmmoPrice, a.reserve >= Run.ReserveSize(w), () => Run.BuyAmmo(w.Key));
        }
    }

    // ---- cards --------------------------------------------------------------------------------------------

    public void Skills(List<int> cards, Action done)
    {
        if (cards.Count == 0) { Run.S.points = 0; Close(); done(); return; }
        var p = Fresh(0.74f, null);
        Kit.Head(p, "Level up", 74, Kit.TC, 0f, -110f, Theme.Paper, TextAnchor.UpperCenter, 1200f);
        Kit.Label(p, Run.S.points > 1 ? Loc.F("{0} choices waiting", Run.S.points) : "Choose what the night taught you", 29, Kit.TC, 0f, -204f, Theme.Wax, TextAnchor.UpperCenter, 1200f);
        for (int i = 0; i < cards.Count; i++)
        {
            var s = Content.Skills[cards[i]];
            int have = Run.S.skills[cards[i]];
            var c = Kit.Button(p, "card", Kit.CC, (i - (cards.Count - 1) * 0.5f) * 408f, -20f, 380f, 520f, () =>
            {
                if (!Run.Learn(s)) return;
                Sound.Play("card", 0.8f);
                if (Run.S.points > 0) { Skills(Run.SkillCards(), done); return; }
                Close();
                done();
            });
            Face(c.transform, Mods.Icon(s.Key), s.Name, s.Text, Mods.Tone(s.Mods[0].Stat));
            for (int k = 0; k < s.Max; k++) Kit.Icon(c.transform, "i_dot", Kit.BC, (k - (s.Max - 1) * 0.5f) * 34f, 36f, 22f, k < have ? Theme.Wax : k == have ? Theme.Paper : Theme.Dim);
            c.gameObject.AddComponent<Enter>().from = new Vector2(0f, -70f - i * 40f);
            First(c);
        }
        Done();
    }

    static void Face(Transform c, string icon, string name, string text, Color tone)
    {
        Kit.Icon(c, "glow", Kit.TC, 0f, -4f, 280f, new Color(tone.r, tone.g, tone.b, 0.32f));
        Kit.Icon(c, icon, Kit.TC, 0f, -72f, 140f, tone);
        Kit.Head(c, name, 37, Kit.TC, 0f, -262f, Theme.Paper, TextAnchor.UpperCenter, 340f);
        Kit.Label(c, text, 26, Kit.TC, 0f, -318f, Theme.Mute, TextAnchor.UpperCenter, 312f, 110f);
    }

    public void Morning(int night)
    {
        var cards = Run.S.relicsOwed > 0 ? Run.RelicCards() : new List<Relic>();
        if (cards.Count == 0) { Next(night); return; }
        var p = Fresh(0.8f, null);
        var log = main.Log;
        Kit.Head(p, Loc.F("Night {0} is over", night), 70, Kit.TC, 0f, -58f, Theme.Paper, TextAnchor.UpperCenter, 1400f);
        var facts = new (string, string)[] { ("Hollow", log.kills.ToString()), ("Headshots", log.heads.ToString()), ("Wax", "+" + log.wax), ("Levels", "+" + log.levels), ("Candle", Mathf.RoundToInt(100f * Run.S.candle / Run.MaxCandle) + "%") };
        for (int i = 0; i < facts.Length; i++)
        {
            float x = (i - 2) * 230f;
            Kit.Number(p, facts[i].Item2, 46, Kit.TC, x, -160f, Theme.Wax, TextAnchor.UpperCenter, 220f);
            Kit.Label(p, facts[i].Item1, 24, Kit.TC, x, -216f, Theme.Mute, TextAnchor.UpperCenter, 220f);
        }
        Kit.Label(p, "They left something in the ashes. Take one.", 29, Kit.TC, 0f, -286f, Theme.Paper, TextAnchor.UpperCenter, 1200f);
        for (int i = 0; i < cards.Count; i++)
        {
            var r = cards[i];
            var c = Kit.Button(p, "card", Kit.CC, (i - (cards.Count - 1) * 0.5f) * 420f, -90f, 390f, 480f, () =>
            {
                Run.Take(r);
                if (!Save.Book.seenRelics.Contains(r.Key)) Save.Book.seenRelics.Add(r.Key);
                Save.Run = Run.S;
                Save.Write();
                Sound.Play("relic", 0.8f);
                Next(night);
            });
            Face(c.transform, Mods.RelicIcon(r.Key), r.Name, r.Text, Theme.Wax);
            c.gameObject.AddComponent<Enter>().from = new Vector2(0f, -70f - i * 40f);
            First(c);
        }
        if (Run.S.rerolls > 0) Kit.Button(p, "btn", Kit.BC, 0f, 60f, 420f, 72f, () => { Run.S.rerolls--; Sound.Play("card", 0.7f); Morning(night); }, "Look again", 30, "i_reload");
        Done();
    }

    void Next(int night)
    {
        Close();
        if (Run.S.mode == Mode.Bosses) { main.Resume(); return; }
        main.Day(false);
        if (Run.S.mode == Mode.Story && night < Nights.Final) Letter(night);
        else main.Unpause();
    }

    /// Counted from the first letter of the place you are in, or from the very first one when it comes from the book.
    public void Letter(int i, Action back = null, bool book = false)
    {
        if (!book) i += Town.Land.Index * 7;
        Action leave = back ?? Resume;
        if (back == null) main.Freeze();
        Fresh(0.72f, leave);
        var p = Kit.Box(page, "knob", Kit.CC, 0f, 0f, 900f, 860f, true).rectTransform;
        p.gameObject.AddComponent<Enter>();
        var (from, text) = Letters.All[Mathf.Clamp(i, 0, Letters.All.Length - 1)];
        Kit.Head(p, from, 46, Kit.TL, 76f, -64f, Theme.Ink, TextAnchor.UpperLeft, 740f);
        var body = Kit.Label(p, text, 31, Kit.TL, 76f, -146f, Theme.Ink, TextAnchor.UpperLeft, 748f, 560f);
        body.font = Resources.Load<Font>("Fonts/IMFellDoublePica-Italic");
        body.lineSpacing = 1.05f;
        Done(Kit.Button(p, "btn", Kit.BC, 0f, 48f, 340f, 78f, leave, back == null ? "Fold it" : "Back", 33));
        Sound.Play("card", 0.5f, 0.7f);
    }

    // ---- the end ---------------------------------------------------------------------------------------------

    void Sums(RectTransform p, float y)
    {
        var s = Run.S;
        var rows = new (string, string)[] { (s.mode == Mode.Endless ? "Hours" : s.mode == Mode.Bosses ? "Bosses" : "Night", s.mode == Mode.Bosses ? s.stage.ToString() : (main.Phase == Phase.Over ? s.night : s.night - 1).ToString()), ("Hollow", s.kills.ToString()), ("Level", s.level.ToString()), ("Relics", s.relics.Count.ToString()), ("Time", $"{(int)s.time / 60}:{(int)s.time % 60:00}") };
        for (int i = 0; i < rows.Length; i++)
        {
            float x = (i - 2) * 196f;
            Kit.Number(p, rows[i].Item2, 50, Kit.TC, x, y, Theme.Wax, TextAnchor.UpperCenter, 190f);
            Kit.Label(p, rows[i].Item1, 24, Kit.TC, x, y - 60f, Theme.Mute, TextAnchor.UpperCenter, 190f);
        }
        int n = Mathf.Min(12, s.relics.Count);
        for (int i = 0; i < n; i++) Kit.Icon(p, Mods.RelicIcon(s.relics[i]), Kit.TC, (i - (n - 1) * 0.5f) * 66f, y - 116f, 50f, Theme.Paper);
    }

    public void Over(bool candle)
    {
        var p = Page(candle ? "The candle went out" : "You fell", 1080f, 640f, null, 0.8f);
        Kit.Label(p, candle ? "The dark was waiting just outside." : "They walked past you, towards the light.", 28, Kit.TC, 0f, -146f, Theme.Mute, TextAnchor.UpperCenter, 900f);
        Sums(p, -216f);
        Kit.Button(p, "btn", Kit.BC, 230f, 60f, 420f, 90f, main.ToTitle, "Leave", 38);
        Done(Kit.Button(p, "btn", Kit.BC, -230f, 60f, 420f, 90f, () => { land = Run.S.map; mode = Run.S.mode; Heroes(main.ToTitle); }, "Try again", 38));
    }

    public void Won()
    {
        var p = Page(Town.Land.Saved, 1140f, 720f, null, 0.62f);
        Kit.Label(p, Town.Land.Flag, 29, Kit.TC, 0f, -146f, Theme.Mute, TextAnchor.UpperCenter, 1000f);
        Sums(p, -222f);
        Kit.Button(p, "btn", Kit.BC, -240f, 60f, 440f, 88f, () => { Close(); main.Day(true); main.Unpause(); }, "Stay for one more night", 30);
        Kit.Button(p, "btn", Kit.BC, 240f, 60f, 440f, 88f, main.ToTitle, "Leave", 34);
        Done(Kit.Button(p, "btn", Kit.BC, 0f, 168f, 620f, 88f, () => Letter(6, Won), "Read the letter at the gate", 34, "i_letter"));
    }

    // ---- pause and what you carry ------------------------------------------------------------------------------

    public void Pause()
    {
        bool day = main.Phase == Phase.Day;
        var p = Page("Paused", 640f, 720f, Resume);
        float y = -150f;
        Press Item(string t, Action a) { var b = Kit.Button(p, "btn", Kit.TC, 0f, y, 500f, 84f, a, t, 34); y -= 98f; return b; }
        var top = Item("Keep going", Resume);
        Item("What you carry", () => Sheet(Pause));
        Item("The Book", () => Almanac(0, Pause));
        Item("Options", () => Settings(Pause));
        Item(day ? "Save and leave" : "Leave", () => { if (day) { Save.Run = Run.S; Save.Write(); } main.ToTitle(); });
        if (!day) Kit.Label(p, Run.S.mode == Mode.Endless ? "If you leave now, you come back to the start of this hour." : "If you leave now, you come back to the start of this night.", 22, Kit.BC, 0f, 28f, Theme.Mute, TextAnchor.LowerCenter, 560f, 50f);
        Done(top);
    }

    public void Sheet(Action back)
    {
        var p = Page("What you carry", 1680f, 960f, back ?? Resume);
        var info = Kit.Label(p, "Point at something to read what it does.", 27, Kit.BC, 0f, 38f, Theme.Paper, TextAnchor.LowerCenter, 1500f);
        Kit.Icon(p, "h_" + Run.Hero.Key, Kit.TL, 50f, -130f, 200f);
        Kit.Head(p, Run.Hero.Name, 40, Kit.TL, 270f, -146f, Theme.Paper, TextAnchor.UpperLeft, 460f);
        Kit.Label(p, Loc.F("Level {0}   ·   {1} Hollow   ·   {2} wax", Run.S.level, Run.S.kills, Run.S.wax), 25, Kit.TL, 270f, -200f, Theme.Mute, TextAnchor.UpperLeft, 560f);
        var stats = new (string, string)[]
        {
            ("Damage", Percent(Run.Sheet[Stat.Damage])), ("Fire rate", Percent(Run.Sheet[Stat.FireRate])), ("Critical chance", Percent(0.04f + Run.Sheet[Stat.Crit])), ("Damage taken", Percent(-Mathf.Min(0.7f, Run.Sheet[Stat.Armor]))),
            ("Health", ((int)Run.MaxHealth).ToString()), ("Speed", Percent(Run.Sheet[Stat.Speed])), ("Candle", ((int)Run.MaxCandle).ToString()), ("Traps", $"{Run.S.traps.Count} / {Run.MaxTraps}")
        };
        for (int i = 0; i < stats.Length; i++)
        {
            float x = 50f + i % 2 * 390f, y = -352f - i / 2 * 58f;
            Kit.Label(p, stats[i].Item1, 26, Kit.TL, x, y, Theme.Mute, TextAnchor.UpperLeft, 220f);
            Kit.Number(p, stats[i].Item2, 30, Kit.TL, x + 220f, y + 2f, Theme.Paper, TextAnchor.UpperRight, 130f);
        }
        Kit.Head(p, "Relics", 32, Kit.TL, 50f, -606f, Theme.Wax);
        for (int i = 0; i < Run.S.relics.Count; i++)
        {
            var r = Array.Find(Content.Relics, q => q.Key == Run.S.relics[i]);
            Kit.Button(p, "card", Kit.TL, 50f + i % 9 * 84f, -652f - i / 9 * 84f, 78f, 78f, null, null, 0, Mods.RelicIcon(r.Key)).lit = () => info.text = Loc.T(r.Name) + "   ·   " + Loc.T(r.Text);
        }
        Kit.Head(p, "Skills", 32, Kit.TL, 860f, -140f, Theme.Wax);
        int n = 0;
        for (int i = 0; i < Content.Skills.Length; i++)
        {
            int have = Run.S.skills[i];
            if (have == 0) continue;
            var s = Content.Skills[i];
            var c = Kit.Button(p, "card", Kit.TL, 860f + n % 7 * 110f, -190f - n / 7 * 116f, 104f, 108f, null);
            Kit.Icon(c.transform, Mods.Icon(s.Key), Kit.TC, 0f, -12f, 56f, Mods.Tone(s.Mods[0].Stat));
            Kit.Label(c.transform, $"{have} / {s.Max}", 21, Kit.BC, 0f, 8f, Theme.Mute, TextAnchor.LowerCenter, 90f);
            c.lit = () => info.text = Loc.T(s.Name) + "   ·   " + Loc.T(s.Text);
            First(c);
            n++;
        }
        if (n == 0) Kit.Label(p, "Nothing yet. The night will teach you.", 26, Kit.TL, 860f, -196f, Theme.Mute);
        Done();
    }

    static string Percent(float v) => (v > 0f ? "+" : "") + Mathf.RoundToInt(v * 100f) + "%";

    // ---- the book ------------------------------------------------------------------------------------------------

    public void Almanac(int tab, Action back)
    {
        var p = Page("The Book", 1720f, 960f, back);
        string[] names = { "The Hollow", "Relics", "Letters" };
        for (int i = 0; i < 3; i++)
        {
            int k = i;
            Kit.Button(p, i == tab ? "tab_on" : "tab", Kit.TL, 50f + i * 546f, -148f, 530f, 64f, () => Almanac(k, back), names[i], 29);
        }
        if (tab == 0)
            for (int i = 0; i < Content.Foes.Length; i++)
            {
                var f = Content.Foes[i];
                bool met = Save.Book.seenFoes.Contains(f.Key);
                var c = Kit.Box(p, met ? "card" : "card_off", Kit.TL, 50f + i % 7 * 232f, -226f - i / 7 * 236f, 224f, 228f);
                Kit.Icon(c.transform, "f_" + f.Key, Kit.TC, 0f, -2f, 106f, met ? null : new Color(0.05f, 0.04f, 0.06f));
                Kit.Head(c.transform, met ? f.Name : "???", 25, Kit.TC, 0f, -108f, met ? Theme.Paper : Theme.Dim, TextAnchor.UpperCenter, 212f);
                Kit.Label(c.transform, met ? f.Text : f.Land < 0 ? Loc.F("Comes from night {0}", f.From) : Loc.T(Land.Of(f.Land).Name) + "\n" + Loc.F("Comes from night {0}", f.From), 20, Kit.TC, 0f, -140f, Theme.Mute, TextAnchor.UpperCenter, 208f, 84f);
            }
        else if (tab == 1)
        {
            var info = Kit.Label(p, Loc.F("{0} of {1} found", Save.Book.seenRelics.Count, Content.Relics.Length), 28, Kit.BC, 0f, 40f, Theme.Paper, TextAnchor.LowerCenter, 1500f);
            for (int i = 0; i < Content.Relics.Length; i++)
            {
                var r = Content.Relics[i];
                bool met = Save.Book.seenRelics.Contains(r.Key);
                var c = Kit.Button(p, met ? "card" : "card_off", Kit.TL, 50f + i % 8 * 203f, -236f - i / 8 * 208f, 193f, 198f, null);
                Kit.Icon(c.transform, met ? Mods.RelicIcon(r.Key) : "i_lock", Kit.TC, 0f, -24f, 88f, met ? Theme.Wax : Theme.Dim);
                Kit.Label(c.transform, met ? r.Name : "???", 22, Kit.BC, 0f, 14f, met ? Theme.Paper : Theme.Dim, TextAnchor.MiddleCenter, 174f, 56f);
                c.lit = () => info.text = met ? Loc.T(r.Name) + "   ·   " + Loc.T(r.Text) : Loc.T("Something the ashes have not given back yet");
                First(c);
            }
        }
        else
        {
            int Count(int best, int won) => won > 0 ? 7 : Mathf.Min(6, best);
            int Open(int l) => Mathf.Max(l == 0 ? 1 : 0, Count(Save.Book.Best(l), Save.Book.Won(l)));
            for (int i = 0; i < Letters.All.Length; i++)
            {
                int k = i;
                bool has = i % 7 < Open(i / 7);
                var c = Kit.Button(p, has ? "card" : "card_off", Kit.TL, 50f + i % 7 * 232f, -226f - i / 7 * 142f, 224f, 135f, () => { if (has) Letter(k, () => Almanac(2, back), true); else Sound.Play("no", 0.5f); });
                Kit.Icon(c.transform, has ? "i_letter" : "i_lock", Kit.TC, 0f, -10f, 50f, has ? Theme.Paper : Theme.Dim);
                Kit.Head(c.transform, has ? Letters.All[i].from : "???", 23, Kit.TC, 0f, -62f, has ? Theme.Paper : Theme.Dim, TextAnchor.UpperCenter, 208f);
                Kit.Label(c.transform, Loc.T(Land.All[i / 7].Name) + "   ·   " + (i % 7 == 6 ? Loc.T("the end") : (i % 7 + 1).ToString()), 20, Kit.BC, 0f, 12f, Theme.Mute, TextAnchor.LowerCenter, 208f);
                First(c);
            }
        }
        Done();
    }

    public void Record(int tab, Action back)
    {
        var p = Page("Achievements", 1760f, 960f, back);
        var b = Save.Book;
        Kit.Button(p, tab == 0 ? "tab_on" : "tab", Kit.TL, 50f, -148f, 820f, 64f, () => Record(0, back), Loc.F("Feats   {0} / {1}", b.feats.Count, Feats.All.Length), 29);
        Kit.Button(p, tab == 1 ? "tab_on" : "tab", Kit.TL, 890f, -148f, 820f, 64f, () => Record(1, back), "Numbers", 29);
        if (tab == 0)
        {
            for (int i = 0; i < Feats.All.Length; i++)
            {
                var f = Feats.All[i];
                bool have = b.feats.Contains(f.Name);
                var c = Kit.Box(p, have ? "card" : "card_off", Kit.TL, 50f + i % 4 * 417f, -226f - i / 4 * 70f, 409f, 65f);
                Kit.Icon(c.transform, have ? "i_trophy" : "i_lock", Kit.CL, 14f, 0f, 38f, have ? Theme.Wax : Theme.Dim);
                Kit.Head(c.transform, f.Name, 25, Kit.TL, 64f, -3f, have ? Theme.Paper : Theme.Mute, TextAnchor.UpperLeft, 336f);
                Kit.Label(c.transform, f.Text, 20, Kit.TL, 64f, -34f, Theme.Mute, TextAnchor.UpperLeft, 336f);
            }
            Done();
            return;
        }
        var rows = new (string, string)[]
        {
            ("Nights begun", b.runs.ToString()), ("Flags raised", (b.wins + b.woods + b.mines + b.graves + b.naves).ToString()), ("Best night", b.Furthest.ToString()), ("Best level", b.bestLevel.ToString()), ("Hollow snuffed out", b.kills.ToString()), ("Most in one run", b.bestKills.ToString()),
            ("Killing headshots", b.heads.ToString()), ("Burnt", b.burns.ToString()), ("Blown up", b.blasts.ToString()), ("Golden ones", b.elites.ToString()), ("Bosses beaten", (b.kings + b.stags + b.foremen + b.sextons + b.keepers).ToString()), ("Traps built", b.traps.ToString()),
            ("Wax earned", b.waxEarned.ToString()), ("Walls climbed", b.climbs.ToString()), ("Longest endless night", Loc.F("{0} hours", b.hours)), ("Nights of the Day", b.dailyWins.ToString()), ("Time awake", $"{(int)b.time / 3600}:{(int)b.time / 60 % 60:00}"), ("Fastest flag", b.bestTime > 0f ? $"{(int)b.bestTime / 60}:{(int)b.bestTime % 60:00}" : "-")
        };
        for (int i = 0; i < rows.Length; i++)
        {
            var c = Kit.Box(p, "card_off", Kit.TL, 50f + i % 2 * 838f, -232f - i / 2 * 78f, 822f, 70f);
            Kit.Label(c.transform, rows[i].Item1, 27, Kit.CL, 30f, 0f, Theme.Mute, TextAnchor.MiddleLeft, 480f);
            Kit.Number(c.transform, rows[i].Item2, 32, Kit.CR, -30f, 0f, Theme.Paper, TextAnchor.MiddleRight, 200f);
        }
        Done();
    }

    // ---- options ----------------------------------------------------------------------------------------------------

    public void Settings(Action back)
    {
        var p = Page("Options", 1560f, 900f, () => { PlayerPrefs.Save(); back(); });
        float x = 70f, y = -160f;
        void Bar(string name, float v, Action<float> set)
        {
            Kit.Label(p, name, 29, Kit.TL, x, y - 12f, Theme.Paper, TextAnchor.UpperLeft, 280f);
            Kit.Slider(p, Kit.TL, x + 290f, y + 2f, 380f, v, set);
            y -= 84f;
        }
        void Pick(string name, Func<string> value, Action next)
        {
            Kit.Label(p, name, 29, Kit.TL, x, y - 12f, Theme.Paper, TextAnchor.UpperLeft, 390f);
            Press b = null;
            b = Kit.Button(p, "btn", Kit.TL, x + 410f, y + 6f, 260f, 66f, () => { next(); if (b) b.label.text = Loc.T(value()); }, value(), 28);
            First(b);
            y -= 84f;
        }
        string On(bool v) => v ? "On" : "Off";
        Kit.Button(p, "btn", Kit.TL, 40f, -28f, 260f, 66f, () => KeysPage(back), "Keys", 30);
        Bar("Music", Options.Music, v => Options.Music = v);
        Bar("Effects", Options.Sfx, v => Options.Sfx = v);
        Bar("Look speed", Options.Look, v => Options.Look = v);
        Bar("Field of view", Options.Fov, v => Options.Fov = v);
        Bar("Brightness", Options.Bright, v => Options.Bright = v);
        Pick("Old screen look", () => new[] { "Strong", "Normal", "Light", "Off" }[Options.Pixels], () => Options.Pixels = (Options.Pixels + 1) % 4);
        Pick("Full screen", () => On(Options.Full), () => Options.Full = !Options.Full);
        Pick("Vertical sync", () => On(Options.Sync), () => Options.Sync = !Options.Sync);
        x = 830f;
        y = -160f;
        Pick("Language", () => Options.Spanish ? "Español" : "English", () => { Options.Spanish = !Options.Spanish; main.Retell(); Settings(back); });
        Pick("Turn look upside down", () => On(Options.Invert), () => Options.Invert = !Options.Invert);
        Pick("Run by pressing once", () => On(Options.Toggle), () => Options.Toggle = !Options.Toggle);
        Pick("Screen shake", () => On(Options.Shake), () => Options.Shake = !Options.Shake);
        Pick("Damage numbers", () => On(Options.Numbers), () => Options.Numbers = !Options.Numbers);
        Pick("Gamepad vibration", () => On(Options.Rumble), () => Options.Rumble = !Options.Rumble);
        Pick("Stronger text", () => On(Options.Contrast), () => { Options.Contrast = !Options.Contrast; main.Retell(); Settings(back); });
        Pick("Show the first steps", () => On(!Options.Taught), () => { Options.Taught = !Options.Taught; main.Relearn(); });
        Done();
    }

    static readonly string[] acts = { "Forward", "Backward", "Left", "Right", "Jump and climb", "Run", "Use", "Reload", "Throw a bomb", "Push back", "What you carry" };
    Act? asking;
    Action asked;
    int waited;
    float keyAt = -1f;

    void KeysPage(Action back)
    {
        var p = Page("Keys", 1560f, 860f, () => { asking = null; Settings(back); });
        for (int i = 0; i < acts.Length; i++)
        {
            var act = (Act)i;
            float x = 70f + i / 6 * 760f, y = -160f - i % 6 * 88f;
            Kit.Label(p, acts[i], 29, Kit.TL, x, y - 12f, Theme.Paper, TextAnchor.UpperLeft, 360f);
            First(Kit.Button(p, "btn", Kit.TL, x + 380f, y + 6f, 290f, 70f, () => { if (Time.unscaledTime < keyAt + 0.2f) return; asking = act; asked = () => KeysPage(back); waited = 0; KeysPage(back); }, asking == act ? "Press a key" : Controls.Name(act), 28));
        }
        Kit.Label(p, "The arrows, the mouse and a gamepad always work as well.", 25, Kit.BL, 70f, 70f, Theme.Mute, TextAnchor.LowerLeft, 900f);
        Kit.Button(p, "btn", Kit.BR, -70f, 48f, 380f, 78f, () => { asking = null; Controls.Usual(); KeysPage(back); }, "As they were", 30);
        Done();
    }

    void Listen()
    {
        // the press that chose the row is still going on in the first frames
        if (asking == null || ++waited < 3) return;
        var k = Controls.Pressed();
        if (k == UnityEngine.InputSystem.Key.None) return;
        Controls.Set(asking.Value, k);
        keyAt = Time.unscaledTime; // Space and Enter also press the row
        asking = null;
        asked();
    }

    public void Credits(Action back)
    {
        var p = Page("Credits", 980f, 700f, back);
        Kit.Icon(p, "i_flame", Kit.TC, 0f, -140f, 90f, Theme.Wax);
        Kit.Head(p, "A game by Christian Xavier Nieto", 42, Kit.TC, 0f, -250f, Theme.Paper, TextAnchor.UpperCenter, 880f);
        Kit.Label(p, "Letters set in IM Fell Double Pica, by Igino Marini, Alegreya Sans, by Juan Pablo del Peral, and Cinzel, by Natanael Gama. All free under the SIL Open Font License 1.1.", 26, Kit.TC, 0f, -330f, Theme.Mute, TextAnchor.UpperCenter, 800f, 140f);
        Done(Kit.Button(p, "btn", Kit.BC, 0f, 56f, 320f, 80f, back, "Back", 34));
    }
}

/// Calls something every frame, also while the game is paused.
public class Beat : MonoBehaviour
{
    public Action act;
    void Update() => act?.Invoke();
}
