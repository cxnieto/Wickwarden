using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

public class WardenGame : MonoBehaviour
{
    enum State { Menu, Day, Night, Shop, Paused, Over }

    public static WardenGame Instance { get; private set; }

    public Player player;
    public Arsenal arsenal;
    public Sky sky;
    public Transform candle, candleFlame, menuView;
    public Flicker candleGlow;
    public Transform[] gates;
    public Hollow[] templates;
    public Pickup waxTemplate, shotTemplate, healthTemplate;
    public float candleRadius = 1.9f;

    public bool Fighting => state == State.Night;
    public bool Playing => state is State.Day or State.Night;

    static readonly Ware[] Wares = { Ware.Shotgun, Ware.Damage, Ware.Ammo, Ware.Bombs, Ware.MaxHealth, Ware.Stamina, Ware.Mend };

    State state, pausedFrom;
    int night, wax, kills, best;
    bool endless;
    float candleHealth, spawnTimer, bannerTime, menuYaw, dawnTimer;
    readonly Queue<HollowKind> queue = new();
    readonly Dictionary<Ware, int> levels = new();
    Hollow king;

    Ui ui;
    RectTransform menu, hud, shop, pause, over;
    Text nightLabel, waxLabel, banner, sub, prompt, ammoLabel, weaponLabel, bestLabel, volumeLabel, shopTitle, shopWax, overTitle, overLine, overBest;
    Image healthBar, staminaBar, candleBar, kingBar, hurt;
    GameObject kingPanel, keepGoing, crosshair;
    Text[] wareLabels;
    Button[] wareButtons;
    Button beginNight;

    void Awake()
    {
        Instance = this;
        Time.timeScale = 1f;
        Sfx.Init();
        best = PlayerPrefs.GetInt("Wickwarden.BestNight", 0);
        player.died = () => Finish(false, "THE WARDEN FELL");
        BuildUi();
        ShowMenu();
    }

    void BuildUi()
    {
        if (!FindAnyObjectByType<EventSystem>())
            new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
        ui = new Ui("UI", 10);
        var dimColor = new Color(Ui.Ink.r, Ui.Ink.g, Ui.Ink.b, 0.88f);
        var grey = new Color(0.32f, 0.32f, 0.36f);

        var hurtGo = new GameObject("Hurt", typeof(RectTransform), typeof(Image));
        Ui.Place(hurtGo, ui.Root, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(4000f, 4000f));
        hurt = hurtGo.GetComponent<Image>();
        hurt.color = new Color(0.6f, 0.05f, 0.02f, 0f);
        hurt.raycastTarget = false;

        menu = ui.Group(ui.Root);
        var logoTex = Resources.Load<Texture2D>("UI/logo");
        var logo = new GameObject("Logo", typeof(RectTransform), typeof(RawImage));
        Ui.Place(logo, menu, new Vector2(0.5f, 1f), new Vector2(0f, -60f), new Vector2(900f, 900f * logoTex.height / logoTex.width));
        logo.GetComponent<RawImage>().texture = logoTex;
        logo.GetComponent<RawImage>().raycastTarget = false;
        logo.AddComponent<Bob>();
        var card = ui.Panel(menu, new Vector2(0.5f, 0f), new Vector2(0f, 120f), new Vector2(500f, 420f), dimColor);
        var play = ui.MakeButton(card, "LIGHT THE WICK", new Vector2(0.5f, 1f), new Vector2(0f, -40f), Ui.Coral, StartRun, 420f);
        volumeLabel = ui.MakeButton(card, "", new Vector2(0.5f, 1f), new Vector2(0f, -140f), Ui.Teal, CycleVolume, 420f).GetComponentInChildren<Text>();
        ui.MakeButton(card, "QUIT", new Vector2(0.5f, 1f), new Vector2(0f, -240f), grey, Quit, 420f);
        bestLabel = ui.Label(card, "", 30, new Vector2(0.5f, 0f), new Vector2(0f, 40f), Ui.Sun, true);
        ui.Label(menu, "WASD move   mouse look   click fire   R reload   1 2 3 weapons   G bomb   SHIFT sprint   SPACE jump   E shop   F begin the night", 22,
            new Vector2(0.5f, 0f), new Vector2(0f, 36f), new Color(1f, 1f, 1f, 0.75f));
        menu.gameObject.AddComponent<MenuFocus>().first = play.gameObject;

        hud = ui.Group(ui.Root);
        crosshair = ui.Label(hud, "+", 40, new Vector2(0.5f, 0.5f), new Vector2(0f, 2f), new Color(1f, 0.95f, 0.85f, 0.85f)).gameObject;
        var nightPanel = ui.Panel(hud, new Vector2(0f, 1f), new Vector2(30f, -24f), new Vector2(330f, 84f), dimColor);
        nightPanel.pivot = new Vector2(0f, 1f);
        nightLabel = ui.Label(nightPanel, "", 38, new Vector2(0.5f, 0.5f), new Vector2(0f, 2f), Ui.Sun, true);
        var waxPanel = ui.Panel(hud, new Vector2(1f, 1f), new Vector2(-30f, -24f), new Vector2(260f, 84f), dimColor);
        waxPanel.pivot = new Vector2(1f, 1f);
        waxLabel = ui.Label(waxPanel, "", 38, new Vector2(0.5f, 0.5f), new Vector2(0f, 2f), Color.white, true);
        healthBar = Bar(hud, new Vector2(0f, 0f), new Vector2(30f, 56f), 420f, "WARDEN", new Color(0.85f, 0.25f, 0.18f), true);
        staminaBar = Bar(hud, new Vector2(0f, 0f), new Vector2(30f, 26f), 260f, "", new Color(0.75f, 0.85f, 0.6f), true, 10f);
        candleBar = Bar(hud, new Vector2(0.5f, 1f), new Vector2(0f, -70f), 520f, "GREAT CANDLE", Ui.Sun, false, 18f);
        var ammoPanel = ui.Panel(hud, new Vector2(1f, 0f), new Vector2(-30f, 26f), new Vector2(340f, 120f), dimColor);
        ammoPanel.pivot = new Vector2(1f, 0f);
        ammoLabel = ui.Label(ammoPanel, "", 46, new Vector2(0.5f, 0.5f), new Vector2(0f, -14f), Color.white, true);
        weaponLabel = ui.Label(ammoPanel, "", 24, new Vector2(0.5f, 1f), new Vector2(0f, -22f), Ui.Sun);
        kingPanel = ui.Group(hud).gameObject;
        kingBar = Bar((RectTransform)kingPanel.transform, new Vector2(0.5f, 1f), new Vector2(0f, -170f), 760f, "THE GLOOM KING", new Color(0.6f, 0.35f, 0.85f), false);
        banner = ui.Label(hud, "", 96, new Vector2(0.5f, 0.5f), new Vector2(0f, 220f), Ui.Sun, true);
        sub = ui.Label(hud, "", 32, new Vector2(0.5f, 0.5f), new Vector2(0f, 140f), Color.white);
        prompt = ui.Label(hud, "", 30, new Vector2(0.5f, 0f), new Vector2(0f, 190f), new Color(1f, 0.95f, 0.85f));

        shop = ui.Group(ui.Root);
        var sc = ui.Panel(shop, new Vector2(0.5f, 0.5f), new Vector2(0f, 0f), new Vector2(900f, 940f), dimColor);
        shopTitle = ui.Label(sc, "THE CANDLE SHOP", 60, new Vector2(0.5f, 1f), new Vector2(0f, -28f), Ui.Sun, true);
        shopWax = ui.Label(sc, "", 30, new Vector2(0.5f, 1f), new Vector2(0f, -104f), new Color(1f, 1f, 1f, 0.8f));
        wareLabels = new Text[Wares.Length];
        wareButtons = new Button[Wares.Length];
        for (int i = 0; i < Wares.Length; i++)
        {
            var w = Wares[i];
            var b = ui.MakeButton(sc, "", new Vector2(0.5f, 1f), new Vector2(0f, -150f - i * 74f), Ui.Teal, () => Buy(w), 780f);
            b.GetComponent<RectTransform>().sizeDelta = new Vector2(780f, 66f);
            wareButtons[i] = b;
            wareLabels[i] = b.GetComponentInChildren<Text>();
            wareLabels[i].fontSize = 30;
        }
        beginNight = ui.MakeButton(sc, "", new Vector2(0.5f, 0f), new Vector2(-170f, 36f), Ui.Coral, BeginNight, 420f);
        ui.MakeButton(sc, "CLOSE", new Vector2(0.5f, 0f), new Vector2(240f, 36f), grey, CloseShop, 260f);
        shop.gameObject.AddComponent<MenuFocus>().first = beginNight.gameObject;

        pause = ui.Group(ui.Root);
        var dim = new GameObject("Dim", typeof(RectTransform), typeof(Image));
        Ui.Place(dim, pause, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(4000f, 4000f)).SetAsFirstSibling();
        dim.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0.6f);
        ui.Label(pause, "PAUSED", 120, new Vector2(0.5f, 0.5f), new Vector2(0f, 250f), Color.white, true);
        var resume = ui.MakeButton(pause, "RESUME", new Vector2(0.5f, 0.5f), new Vector2(0f, 90f), Ui.Coral, Resume, 420f);
        ui.MakeButton(pause, "RESTART", new Vector2(0.5f, 0.5f), new Vector2(0f, -10f), Ui.Teal, StartRun, 420f);
        ui.MakeButton(pause, "MENU", new Vector2(0.5f, 0.5f), new Vector2(0f, -110f), grey, ShowMenu, 420f);
        pause.gameObject.AddComponent<MenuFocus>().first = resume.gameObject;

        over = ui.Group(ui.Root);
        var oc = ui.Panel(over, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(800f, 560f), dimColor);
        overTitle = ui.Label(oc, "", 66, new Vector2(0.5f, 1f), new Vector2(0f, -40f), Ui.Sun, true);
        overLine = ui.Label(oc, "", 32, new Vector2(0.5f, 1f), new Vector2(0f, -170f), Color.white);
        overBest = ui.Label(oc, "", 32, new Vector2(0.5f, 1f), new Vector2(0f, -230f), Ui.Sun, true);
        keepGoing = ui.MakeButton(oc, "KEEP GOING", new Vector2(0.5f, 0f), new Vector2(0f, 150f), Ui.Coral, KeepGoing, 420f).gameObject;
        var retry = ui.MakeButton(oc, "TRY AGAIN", new Vector2(0.5f, 0f), new Vector2(-140f, 50f), Ui.Teal, StartRun, 260f);
        ui.MakeButton(oc, "MENU", new Vector2(0.5f, 0f), new Vector2(140f, 50f), grey, ShowMenu, 260f);
        over.gameObject.AddComponent<MenuFocus>().first = retry.gameObject;
    }

    Image Bar(RectTransform parent, Vector2 anchor, Vector2 position, float width, string title, Color color, bool left, float height = 26f)
    {
        var back = ui.Panel(parent, anchor, position, new Vector2(width + 12f, height + 12f), new Color(0f, 0f, 0f, 0.6f));
        if (left) back.pivot = new Vector2(0f, back.pivot.y);
        var fill = ui.Panel(back, new Vector2(0f, 0.5f), new Vector2(6f, 0f), new Vector2(width, height), color).GetComponent<Image>();
        fill.rectTransform.pivot = new Vector2(0f, 0.5f);
        if (title.Length > 0)
        {
            var label = ui.Label(back, title, 22, new Vector2(left ? 0f : 0.5f, 1f), new Vector2(left ? 10f : 0f, 26f), Color.white, true, left ? TextAnchor.MiddleLeft : TextAnchor.MiddleCenter);
            label.rectTransform.pivot = new Vector2(left ? 0f : 0.5f, 0f);
        }
        return fill;
    }

    void Show(RectTransform panel)
    {
        menu.gameObject.SetActive(panel == menu);
        hud.gameObject.SetActive(panel == hud || panel == shop || panel == pause);
        shop.gameObject.SetActive(panel == shop);
        pause.gameObject.SetActive(panel == pause);
        over.gameObject.SetActive(panel == over);
        bool free = panel != hud;
        Cursor.lockState = free ? CursorLockMode.None : CursorLockMode.Locked;
        Cursor.visible = free;
        player.InputEnabled = panel == hud;
        crosshair.SetActive(panel == hud);
        arsenal.rig.gameObject.SetActive(panel == hud || panel == shop || panel == pause);
    }

    void ShowMenu()
    {
        Time.timeScale = 1f;
        state = State.Menu;
        Clear();
        sky.target = 0.55f;
        player.Spawn(menuView.position, menuView.eulerAngles.y, 100f, 100f);
        menuYaw = menuView.eulerAngles.y;
        candleHealth = Waves.CandleHealth;
        volumeLabel.text = $"VOLUME {Mathf.RoundToInt(Sfx.Volume * 100f)}%";
        bestLabel.text = best > 0 ? $"best: {best} nights" : "survive ten nights";
        Show(menu);
    }

    void Clear()
    {
        foreach (var h in Hollow.All.ToArray()) Destroy(h.gameObject);
        foreach (var p in FindObjectsByType<Pickup>(FindObjectsSortMode.None)) Destroy(p.gameObject);
        foreach (var s in FindObjectsByType<Spittle>(FindObjectsSortMode.None)) Destroy(s.gameObject);
        foreach (var b in FindObjectsByType<Bomb>(FindObjectsSortMode.None)) Destroy(b.gameObject);
        queue.Clear();
        king = null;
    }

    void StartRun()
    {
        Time.timeScale = 1f;
        Clear();
        night = 0;
        wax = 15;
        kills = 0;
        endless = false;
        levels.Clear();
        candleHealth = Waves.CandleHealth;
        player.Spawn(new Vector3(0f, 0.2f, -5f), 180f, Waves.MaxHealth(0), Waves.MaxStamina(0));
        arsenal.Arm(false, 32, 2);
        arsenal.DamageScale = 1f;
        BeginDay(true);
    }

    void BeginDay(bool first)
    {
        state = State.Day;
        sky.target = 0f;
        Show(hud);
        Banner(first ? "WICKWARDEN" : "DAWN", first ? "the Hollow come with the dark. guard the Great Candle." : $"night {night} survived. spend your wax.");
    }

    void BeginNight()
    {
        if (state is not (State.Day or State.Shop)) return;
        night++;
        state = State.Night;
        sky.target = 1f;
        Show(hud);
        queue.Clear();
        var list = new List<HollowKind>();
        foreach (HollowKind k in System.Enum.GetValues(typeof(HollowKind)))
            for (int i = 0; i < Waves.Count(k, Waves.MixNight(night)); i++) list.Add(k);
        if (endless) for (int i = 0; i < (night - Waves.FinalNight) * 3; i++) list.Add(HollowKind.Runner);
        for (int i = list.Count - 1; i > 0; i--)
        {
            int j = Random.Range(0, i + 1);
            (list[i], list[j]) = (list[j], list[i]);
        }
        if (list.Remove(HollowKind.King)) list.Insert(Mathf.Min(4, list.Count), HollowKind.King);
        foreach (var k in list) queue.Enqueue(k);
        spawnTimer = 3f;
        Sfx.Horn();
        Banner($"NIGHT {night}", Waves.IsBossNight(night) ? "something big walks with them" : "they are coming");
    }

    void Banner(string title, string line)
    {
        banner.text = title;
        sub.text = line;
        bannerTime = 3.2f;
    }

    public Vector3 TargetFor(Hollow h, out bool isPlayer)
    {
        Vector3 p = player.transform.position, at = h.transform.position;
        float d = (p - at).sqrMagnitude;
        isPlayer = player.Alive && h.kind switch
        {
            HollowKind.Runner or HollowKind.Leaper or HollowKind.King => true,
            HollowKind.Spitter => d < 18f * 18f,
            _ => d < 11f * 11f
        };
        return isPlayer ? p : candle.position;
    }

    public void DamageCandle(float amount)
    {
        if (state != State.Night) return;
        candleHealth = Mathf.Max(0f, candleHealth - amount);
        Sfx.Candle();
        Fx.Embers(candleFlame.position, 8);
        if (candleHealth <= 0f) Finish(false, "THE CANDLE WENT OUT");
    }

    public void OnHollowDied(Hollow h)
    {
        kills++;
        int total = Waves.Wax(h.kind);
        int drops = Mathf.Clamp(total / 2, 1, 6);
        for (int i = 0; i < drops; i++) Drop(waxTemplate, h.transform.position, total / drops + (i < total % drops ? 1 : 0));
        if (Random.value < 0.3f) Drop(shotTemplate, h.transform.position, 6);
        if (Random.value < 0.08f) Drop(healthTemplate, h.transform.position, 25);
        if (h == king)
        {
            king = null;
            Banner("THE GLOOM KING FALLS", "");
            Sfx.Win();
        }
    }

    void Drop(Pickup template, Vector3 at, int amount)
    {
        var p = Instantiate(template);
        p.gameObject.SetActive(true);
        p.amount = amount;
        p.Drop(at);
    }

    public void Collect(Pickup p)
    {
        switch (p.kind)
        {
            case Pickup.Kind.Wax: wax += p.amount; Sfx.Wax(); break;
            case Pickup.Kind.Shot: arsenal.Reserve += p.amount; Sfx.Reload(); break;
            default: player.Heal(p.amount); Sfx.Buy(); break;
        }
    }

    public void Summon(Vector3 at, int count)
    {
        for (int i = 0; i < count; i++)
        {
            Vector2 r = Random.insideUnitCircle.normalized * Random.Range(3f, 5f);
            Spawn(HollowKind.Shambler, at + new Vector3(r.x, 0f, r.y));
        }
        Fx.Smoke(at, 40);
    }

    Hollow Spawn(HollowKind kind, Vector3 at)
    {
        var h = Instantiate(templates[(int)kind]);
        h.gameObject.SetActive(true);
        h.Spawn(at, Waves.HealthScale(night));
        Fx.Smoke(h.transform.position + Vector3.up, 12);
        if (kind == HollowKind.King)
        {
            king = h;
            Sfx.Roar();
            ViewShake.Kick(0.5f);
        }
        return h;
    }

    void Update()
    {
        var k = Keyboard.current;
        var pad = Gamepad.current;
        bool pausePressed = (k != null && k.escapeKey.wasPressedThisFrame) || (pad != null && pad.startButton.wasPressedThisFrame);
        bannerTime -= Time.unscaledDeltaTime;
        float fade = Mathf.Clamp01(bannerTime);
        banner.color = new Color(banner.color.r, banner.color.g, banner.color.b, fade);
        sub.color = new Color(1f, 1f, 1f, fade * 0.9f);
        hurt.color = new Color(0.6f, 0.05f, 0.02f, player.Hurt * 0.35f + (player.Alive && player.Health < player.MaxHealth * 0.3f ? 0.12f : 0f));

        if (state == State.Menu)
        {
            menuYaw += Time.deltaTime * 4f;
            player.Look(menuYaw, 4f);
            return;
        }
        if (state == State.Paused)
        {
            if (pausePressed) Resume();
            return;
        }
        if (state == State.Shop)
        {
            if (pausePressed || (k != null && (k.eKey.wasPressedThisFrame || k.tabKey.wasPressedThisFrame))) CloseShop();
            RefreshShop();
            return;
        }
        if (!Playing) return;
        if (pausePressed)
        {
            pausedFrom = state;
            state = State.Paused;
            Time.timeScale = 0f;
            Show(pause);
            return;
        }

        float toCandle = Vector3.Distance(player.transform.position, candle.position);
        if (state == State.Day)
        {
            bool near = toCandle < 6f;
            prompt.text = near ? "[E] candle shop      [F] begin the night" : "walk to the Great Candle to shop      [F] begin the night";
            if (k != null && near && (k.eKey.wasPressedThisFrame || k.tabKey.wasPressedThisFrame)) OpenShop();
            if (k != null && k.fKey.wasPressedThisFrame) BeginNight();
            if (pad != null && near && pad.buttonEast.wasPressedThisFrame) OpenShop();
        }
        else
        {
            prompt.text = "";
            Night();
#if UNITY_EDITOR
            if (k != null && k.f6Key.wasPressedThisFrame) player.God = !player.God;
            if (k != null && k.f7Key.wasPressedThisFrame) foreach (var h in Hollow.All.ToArray()) if (h != king || Hollow.All.Count == 1) h.Hit(99999f, h.transform.position, false);
            if (k != null && k.f5Key.wasPressedThisFrame)
            {
                foreach (var h in Hollow.All.ToArray()) Destroy(h.gameObject);
                queue.Clear();
                night = 4;
                state = State.Day;
                BeginNight();
            }
#endif
        }
        RefreshHud();
    }

    void Night()
    {
        if (queue.Count > 0 && (spawnTimer -= Time.deltaTime) <= 0f)
        {
            spawnTimer = Waves.SpawnInterval(night) * (Hollow.All.Count > 24 ? 2f : 1f);
            var gate = gates[Random.Range(0, gates.Length)];
            Vector2 j = Random.insideUnitCircle * 2.5f;
            Spawn(queue.Dequeue(), gate.position + new Vector3(j.x, 0f, j.y));
        }
        if (queue.Count == 0 && Hollow.All.Count == 0)
        {
            dawnTimer += Time.deltaTime;
            if (dawnTimer < 1.5f) return;
            dawnTimer = 0f;
            best = Mathf.Max(best, night);
            PlayerPrefs.SetInt("Wickwarden.BestNight", best);
            Sfx.Clear();
            foreach (var p in FindObjectsByType<Pickup>(FindObjectsSortMode.None))
            {
                Collect(p);
                Destroy(p.gameObject);
            }
            player.Heal(player.MaxHealth * 0.5f);
            if (night == Waves.FinalNight && !endless) Finish(true, "DAWN BREAKS FOR GOOD");
            else BeginDay(false);
        }
    }

    void RefreshHud()
    {
        nightLabel.text = state == State.Day ? $"DAY {night + 1}" : $"NIGHT {night}";
        waxLabel.text = $"{wax} WAX";
        healthBar.rectTransform.sizeDelta = new Vector2(420f * player.Health / player.MaxHealth, healthBar.rectTransform.sizeDelta.y);
        staminaBar.rectTransform.sizeDelta = new Vector2(260f * player.Stamina / player.MaxStamina, staminaBar.rectTransform.sizeDelta.y);
        candleBar.rectTransform.sizeDelta = new Vector2(520f * candleHealth / Waves.CandleHealth, candleBar.rectTransform.sizeDelta.y);
        kingPanel.SetActive(king && !king.Dead);
        if (king) kingBar.rectTransform.sizeDelta = new Vector2(760f * Mathf.Max(0f, king.Health) / (king.maxHealth * Waves.HealthScale(night)), kingBar.rectTransform.sizeDelta.y);
        var g = arsenal.Current;
        weaponLabel.text = (g == Arsenal.Gun.Pistol ? "TALLOW PISTOL" : g == Arsenal.Gun.Shotgun ? "BELLOWS SHOTGUN" : "SNUFFER") + $"      BOMBS {arsenal.Bombs}";
        ammoLabel.text = g == Arsenal.Gun.Snuffer ? "-" : arsenal.Reloading ? "RELOADING" : $"{arsenal.Mag(g)} / {arsenal.Reserve}";
        float flame = 0.4f + 0.6f * candleHealth / Waves.CandleHealth;
        candleFlame.localScale = Vector3.one * flame;
        candleGlow.baseIntensity = 14f * flame;
    }

    void OpenShop()
    {
        state = State.Shop;
        RefreshHud();
        prompt.text = "";
        Show(shop);
        RefreshShop();
    }

    void CloseShop()
    {
        if (state != State.Shop) return;
        state = State.Day;
        Show(hud);
    }

    int Level(Ware w) => levels.TryGetValue(w, out int l) ? l : 0;

    void RefreshShop()
    {
        shopWax.text = $"you carry {wax} wax";
        beginNight.GetComponentInChildren<Text>().text = $"BEGIN NIGHT {night + 1}";
        for (int i = 0; i < Wares.Length; i++)
        {
            var w = Wares[i];
            int l = Level(w);
            bool maxed = l >= Waves.MaxLevel(w) || (w == Ware.Mend && candleHealth >= Waves.CandleHealth);
            int cost = Waves.Cost(w, l);
            string tier = Waves.MaxLevel(w) is > 1 and < 100 ? $"  {l}/{Waves.MaxLevel(w)}" : "";
            wareLabels[i].text = maxed ? $"{Waves.Name(w)}{tier}   DONE" : $"{Waves.Name(w)}{tier}   {cost} wax";
            wareButtons[i].interactable = !maxed && wax >= cost;
        }
    }

    void Buy(Ware w)
    {
        int l = Level(w);
        int cost = Waves.Cost(w, l);
        if (l >= Waves.MaxLevel(w) || wax < cost)
        {
            Sfx.Deny();
            return;
        }
        wax -= cost;
        levels[w] = l + 1;
        switch (w)
        {
            case Ware.Shotgun: arsenal.HasShotgun = true; break;
            case Ware.Damage: arsenal.DamageScale = Waves.DamageScale(l + 1); break;
            case Ware.Ammo: arsenal.Reserve += Waves.AmmoPack; break;
            case Ware.Bombs: arsenal.Bombs += Waves.BombPack; break;
            case Ware.MaxHealth: player.SetMax(Waves.MaxHealth(l + 1), player.MaxStamina); player.HealFull(); break;
            case Ware.Stamina: player.SetMax(player.MaxHealth, Waves.MaxStamina(l + 1)); break;
            default: candleHealth = Mathf.Min(Waves.CandleHealth, candleHealth + Waves.MendAmount); break;
        }
        Sfx.Buy();
        Fx.Sparkle(candleFlame.position, 20);
        RefreshShop();
    }

    void Finish(bool won, string title)
    {
        if (state == State.Over) return;
        state = State.Over;
        best = Mathf.Max(best, won ? night : night - 1);
        PlayerPrefs.SetInt("Wickwarden.BestNight", best);
        overTitle.text = title;
        overLine.text = $"nights survived {(won ? night : night - 1)}   ·   hollow put to rest {kills}";
        overBest.text = $"best: {best} nights";
        keepGoing.SetActive(won);
        if (won) Sfx.Win(); else Sfx.Lose();
        Show(over);
    }

    void KeepGoing()
    {
        endless = true;
        BeginDay(false);
    }

    void Resume()
    {
        Time.timeScale = 1f;
        state = pausedFrom;
        Show(hud);
    }

    void CycleVolume()
    {
        float v = Sfx.Volume + 0.2f;
        Sfx.Volume = v > 1.01f ? 0f : v;
        volumeLabel.text = $"VOLUME {Mathf.RoundToInt(Sfx.Volume * 100f)}%";
    }

    void Quit()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}
