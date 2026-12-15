using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

public class CryptGame : MonoBehaviour
{
    enum State { Menu, Fighting, Shop, Paused, Over }

    public static CryptGame Instance { get; private set; }

    public Warden warden;
    public Transform candle, candleFlame;
    public Light candleLight;
    public Transform[] gates;
    public Murk[] templates;
    public Wax waxTemplate;
    public float candleRadius = 1.3f;

    public bool Fighting => state == State.Fighting;

    static readonly Upgrade[] Upgrades = { Upgrade.Damage, Upgrade.FireRate, Upgrade.Speed, Upgrade.MaxHealth, Upgrade.Pierce, Upgrade.Mend };

    State state, pausedFrom;
    int wave, wax, kills, best;
    bool endless;
    float candleHealth, spawnTimer, waveBanner;
    readonly Queue<MurkKind> queue = new();
    readonly Dictionary<Upgrade, int> levels = new();
    Murk boss;

    Ui ui;
    RectTransform menu, hud, shop, pause, over;
    Text waveLabel, waxLabel, banner, bestLabel, volumeLabel, shopTitle, overTitle, overLine, overBest;
    Image wardenBar, candleBar, bossBar, dashBar;
    GameObject bossPanel, keepGoing;
    Text[] upgradeLabels;
    Button[] upgradeButtons;

    void Awake()
    {
        Instance = this;
        Time.timeScale = 1f;
        Sfx.Init();
        best = PlayerPrefs.GetInt("Wickwarden.Best", 0);
        warden.died = OnDefeat;
        BuildUi();
        ShowMenu();
    }

    void BuildUi()
    {
        if (!FindAnyObjectByType<EventSystem>())
            new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
        ui = new Ui("UI", 10);
        var dimColor = new Color(Ui.Ink.r, Ui.Ink.g, Ui.Ink.b, 0.86f);
        var grey = new Color(0.36f, 0.32f, 0.42f);

        menu = ui.Group(ui.Root);
        var logoTex = Resources.Load<Texture2D>("UI/logo");
        var logo = new GameObject("Logo", typeof(RectTransform), typeof(RawImage));
        Ui.Place(logo, menu, new Vector2(0.5f, 1f), new Vector2(0f, -50f), new Vector2(920f, 920f * logoTex.height / logoTex.width));
        logo.GetComponent<RawImage>().texture = logoTex;
        logo.GetComponent<RawImage>().raycastTarget = false;
        logo.AddComponent<Bob>();
        var card = ui.Panel(menu, new Vector2(0.5f, 0f), new Vector2(0f, 130f), new Vector2(500f, 420f), dimColor);
        var play = ui.MakeButton(card, "LIGHT THE WICK", new Vector2(0.5f, 1f), new Vector2(0f, -40f), Ui.Coral, StartRun, 420f);
        volumeLabel = ui.MakeButton(card, "", new Vector2(0.5f, 1f), new Vector2(0f, -140f), Ui.Teal, CycleVolume, 420f).GetComponentInChildren<Text>();
        ui.MakeButton(card, "QUIT", new Vector2(0.5f, 1f), new Vector2(0f, -240f), grey, Quit, 420f);
        bestLabel = ui.Label(card, "", 30, new Vector2(0.5f, 0f), new Vector2(0f, 40f), Ui.Sun, true);
        ui.Label(menu, "WASD move     mouse aim, hold click to shoot     SPACE or right click to dash     gamepad: sticks, RT, LB", 24,
            new Vector2(0.5f, 0f), new Vector2(0f, 40f), new Color(1f, 1f, 1f, 0.75f));
        menu.gameObject.AddComponent<MenuFocus>().first = play.gameObject;

        hud = ui.Group(ui.Root);
        var wavePanel = ui.Panel(hud, new Vector2(0f, 1f), new Vector2(30f, -24f), new Vector2(300f, 84f), dimColor);
        wavePanel.pivot = new Vector2(0f, 1f);
        waveLabel = ui.Label(wavePanel, "", 40, new Vector2(0.5f, 0.5f), new Vector2(0f, 2f), Ui.Sun, true);
        var waxPanel = ui.Panel(hud, new Vector2(1f, 1f), new Vector2(-30f, -24f), new Vector2(260f, 84f), dimColor);
        waxPanel.pivot = new Vector2(1f, 1f);
        waxLabel = ui.Label(waxPanel, "", 40, new Vector2(0.5f, 0.5f), new Vector2(0f, 2f), Color.white, true);
        wardenBar = Bar(hud, new Vector2(0f, 0f), new Vector2(30f, 40f), 420f, "WARDEN", new Color(1f, 0.55f, 0.3f), true);
        dashBar = Bar(hud, new Vector2(0f, 0f), new Vector2(30f, 18f), 200f, "", new Color(0.7f, 0.85f, 1f), true, 10f);
        candleBar = Bar(hud, new Vector2(0.5f, 0f), new Vector2(0f, 40f), 560f, "GREAT CANDLE", Ui.Sun, false);
        bossPanel = ui.Group(hud).gameObject;
        bossBar = Bar((RectTransform)bossPanel.transform, new Vector2(0.5f, 1f), new Vector2(0f, -150f), 760f, "THE GLOOM KING", new Color(0.7f, 0.3f, 1f), false);
        banner = ui.Label(hud, "", 96, new Vector2(0.5f, 0.5f), new Vector2(0f, 180f), Ui.Sun, true);

        shop = ui.Group(ui.Root);
        var sc = ui.Panel(shop, new Vector2(0.5f, 0.5f), new Vector2(0f, -10f), new Vector2(880f, 800f), dimColor);
        shopTitle = ui.Label(sc, "", 64, new Vector2(0.5f, 1f), new Vector2(0f, -30f), Ui.Sun, true);
        ui.Label(sc, "spend your wax at the candle", 28, new Vector2(0.5f, 1f), new Vector2(0f, -112f), new Color(1f, 1f, 1f, 0.7f));
        upgradeLabels = new Text[Upgrades.Length];
        upgradeButtons = new Button[Upgrades.Length];
        for (int i = 0; i < Upgrades.Length; i++)
        {
            var u = Upgrades[i];
            var b = ui.MakeButton(sc, "", new Vector2(0.5f, 1f), new Vector2(0f, -160f - i * 74f), Ui.Teal, () => Buy(u), 760f);
            b.GetComponent<RectTransform>().sizeDelta = new Vector2(760f, 66f);
            upgradeButtons[i] = b;
            upgradeLabels[i] = b.GetComponentInChildren<Text>();
            upgradeLabels[i].fontSize = 30;
        }
        var nextWave = ui.MakeButton(sc, "NEXT WAVE", new Vector2(0.5f, 0f), new Vector2(0f, 36f), Ui.Coral, NextWave, 420f);
        shop.gameObject.AddComponent<MenuFocus>().first = nextWave.gameObject;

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
        var oc = ui.Panel(over, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(760f, 560f), dimColor);
        overTitle = ui.Label(oc, "", 70, new Vector2(0.5f, 1f), new Vector2(0f, -40f), Ui.Sun, true);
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
            var label = ui.Label(back, title, 24, new Vector2(0.5f, 1f), new Vector2(0f, 30f), Color.white, true);
            label.rectTransform.pivot = new Vector2(0.5f, 0f);
        }
        return fill;
    }

    static void SetBar(Image fill, float fraction, float width)
    {
        fill.rectTransform.sizeDelta = new Vector2(width * Mathf.Clamp01(fraction), fill.rectTransform.sizeDelta.y);
    }

    void Show(RectTransform panel)
    {
        menu.gameObject.SetActive(panel == menu);
        hud.gameObject.SetActive(panel == hud || panel == pause || panel == shop);
        shop.gameObject.SetActive(panel == shop);
        pause.gameObject.SetActive(panel == pause);
        over.gameObject.SetActive(panel == over);
        Cursor.visible = panel != hud;
        warden.CanAct = panel == hud && state == State.Fighting;
    }

    void ShowMenu()
    {
        Time.timeScale = 1f;
        state = State.Menu;
        ClearArena();
        warden.gameObject.SetActive(false);
        candleHealth = Waves.CandleHealth;
        bestLabel.text = best > 0 ? $"BEST  WAVE {best}" : "THE CRYPT AWAITS";
        volumeLabel.text = $"VOLUME  {Mathf.RoundToInt(Sfx.Volume * 100f)}%";
        Show(menu);
    }

    void CycleVolume()
    {
        float next = Sfx.Volume + 0.2f;
        Sfx.Volume = next > 1.01f ? 0f : next;
        volumeLabel.text = $"VOLUME  {Mathf.RoundToInt(Sfx.Volume * 100f)}%";
    }

    void ClearArena()
    {
        for (int i = Murk.All.Count - 1; i >= 0; i--) Destroy(Murk.All[i].gameObject);
        foreach (var w in FindObjectsByType<Wax>(FindObjectsSortMode.None)) Destroy(w.gameObject);
        foreach (var b in FindObjectsByType<Blob>(FindObjectsSortMode.None)) Destroy(b.gameObject);
        foreach (var s in FindObjectsByType<Spark>(FindObjectsSortMode.None)) Destroy(s.gameObject);
        queue.Clear();
        boss = null;
    }

    void StartRun()
    {
        Time.timeScale = 1f;
        ClearArena();
        levels.Clear();
        foreach (var u in Upgrades) levels[u] = 0;
        wave = 0;
        wax = kills = 0;
        endless = false;
        candleHealth = Waves.CandleHealth;
        warden.ResetFor(new Vector3(0f, 0f, -3f), Waves.MaxHealth(0));
        ApplyStats();
        NextWave();
    }

    void ApplyStats()
    {
        warden.damage = Waves.Damage(levels[Upgrade.Damage]);
        warden.fireRate = Waves.FireRate(levels[Upgrade.FireRate]);
        warden.speed = Waves.MoveSpeed(levels[Upgrade.Speed]);
        warden.pierce = Waves.Pierce(levels[Upgrade.Pierce]);
        warden.SetMaxHealth(Waves.MaxHealth(levels[Upgrade.MaxHealth]));
    }

    void NextWave()
    {
        wave++;
        var list = new List<MurkKind>();
        foreach (MurkKind k in System.Enum.GetValues(typeof(MurkKind)))
            if (k != MurkKind.Boss)
                for (int i = 0; i < Waves.Count(k, wave); i++) list.Add(k);
        for (int i = list.Count - 1; i > 0; i--)
        {
            int j = Random.Range(0, i + 1);
            (list[i], list[j]) = (list[j], list[i]);
        }
        if (Waves.IsBossWave(wave)) list.Insert(Mathf.Min(3, list.Count), MurkKind.Boss);
        queue.Clear();
        foreach (var k in list) queue.Enqueue(k);
        spawnTimer = 1.5f;
        state = State.Fighting;
        banner.text = Waves.IsBossWave(wave) ? $"WAVE {wave}\n<size=48>the gloom king stirs</size>" : $"WAVE {wave}";
        waveBanner = 2.4f;
        Sfx.Horn();
        Show(hud);
    }

    public void Spawn(MurkKind kind, Vector3 at)
    {
        var m = Instantiate(templates[(int)kind], at, Quaternion.LookRotation(-at.normalized));
        m.gameObject.SetActive(true);
        m.Init(kind, Waves.HealthScale(wave));
        if (kind == MurkKind.Boss)
        {
            boss = m;
            CameraShake.Kick(0.6f);
            Sfx.Roar();
        }
    }

    public void Killed(Murk m)
    {
        kills++;
        Vector3 at = m.transform.position;
        int drops = Waves.Wax(m.kind);
        for (int i = 0; i < drops; i++)
        {
            var w = Instantiate(waxTemplate, at + Vector3.up * 0.6f, Quaternion.identity);
            w.gameObject.SetActive(true);
            w.Pop(new Vector3(Random.Range(-2.5f, 2.5f), Random.Range(4f, 7f), Random.Range(-2.5f, 2.5f)));
        }
        Fx.Smoke(at + Vector3.up * m.height, m.kind == MurkKind.Boss ? 80 : 14);
        Sfx.Pop();
        if (m.kind == MurkKind.Boss)
        {
            CameraShake.Kick(0.8f);
            boss = null;
        }
        else CameraShake.Kick(0.08f);
        m.gameObject.SetActive(false);
        Destroy(m.gameObject);
    }

    public void CollectWax(int amount)
    {
        wax += amount;
        Sfx.Wax();
    }

    public void HurtCandle(float amount)
    {
        if (state != State.Fighting) return;
        candleHealth -= amount;
        Sfx.Candle();
        Fx.Embers(candle.position + Vector3.up * 2.2f, 8);
        CameraShake.Kick(0.15f);
        if (candleHealth <= 0f)
        {
            candleHealth = 0f;
            OnDefeat();
        }
    }

    void OnDefeat()
    {
        if (state == State.Over) return;
        state = State.Over;
        warden.CanAct = false;
        Sfx.Lose();
        SaveBest(wave - 1);
        overTitle.text = candleHealth <= 0f ? "THE LIGHT WENT OUT" : "THE WARDEN FELL";
        overLine.text = $"held the crypt for {wave - 1} waves   ·   {kills} shades banished";
        overBest.text = $"BEST  WAVE {best}";
        keepGoing.SetActive(false);
        Show(over);
    }

    void OnVictory()
    {
        state = State.Over;
        warden.CanAct = false;
        Sfx.Win();
        SaveBest(wave);
        overTitle.text = "THE CANDLE STILL BURNS";
        overLine.text = $"all {Waves.FinalWave} waves held   ·   {kills} shades banished";
        overBest.text = "keep going for an endless night?";
        keepGoing.SetActive(true);
        Show(over);
    }

    void SaveBest(int reached)
    {
        if (reached <= best) return;
        best = reached;
        PlayerPrefs.SetInt("Wickwarden.Best", best);
        PlayerPrefs.Save();
    }

    void KeepGoing()
    {
        endless = true;
        OpenShop();
    }

    void WaveCleared()
    {
        Sfx.Clear();
        foreach (var w in FindObjectsByType<Wax>(FindObjectsSortMode.None)) w.vacuum = true;
        warden.Heal(warden.MaxHealth * 0.25f);
        if (wave >= Waves.FinalWave && !endless)
        {
            OnVictory();
            return;
        }
        OpenShop();
    }

    void OpenShop()
    {
        state = State.Shop;
        shopTitle.text = $"WAVE {wave} HELD";
        RefreshShop();
        Show(shop);
    }

    void RefreshShop()
    {
        for (int i = 0; i < Upgrades.Length; i++)
        {
            var u = Upgrades[i];
            int lvl = levels[u];
            bool maxed = lvl >= Waves.MaxLevel(u) || (u == Upgrade.Mend && candleHealth >= Waves.CandleHealth);
            int cost = Waves.Cost(u, lvl);
            string level = u == Upgrade.Mend ? $"{Mathf.CeilToInt(candleHealth / Waves.CandleHealth * 100f)}%" : $"Lv {lvl}";
            upgradeLabels[i].text = maxed ? $"{Waves.Name(u).ToUpper()}   {level}   ·   DONE" : $"{Waves.Name(u).ToUpper()}   {level}   ·   {cost} WAX";
            var colors = upgradeButtons[i].colors;
            colors.normalColor = maxed ? new Color(0.25f, 0.22f, 0.3f) : wax >= cost ? Ui.Teal : new Color(0.3f, 0.26f, 0.36f);
            upgradeButtons[i].colors = colors;
            upgradeLabels[i].color = !maxed && wax >= cost ? Color.white : new Color(1f, 1f, 1f, 0.45f);
        }
    }

    void Buy(Upgrade u)
    {
        int lvl = levels[u];
        int cost = Waves.Cost(u, lvl);
        bool maxed = lvl >= Waves.MaxLevel(u) || (u == Upgrade.Mend && candleHealth >= Waves.CandleHealth);
        if (maxed || wax < cost)
        {
            Sfx.Deny();
            return;
        }
        wax -= cost;
        if (u == Upgrade.Mend) candleHealth = Mathf.Min(Waves.CandleHealth, candleHealth + Waves.MendAmount);
        else levels[u] = lvl + 1;
        ApplyStats();
        Sfx.Buy();
        Fx.Sparkle(candle.position + Vector3.up * 2.5f, 20);
        RefreshShop();
    }

    void Resume()
    {
        Time.timeScale = 1f;
        state = pausedFrom;
        Show(state == State.Shop ? shop : hud);
    }

    void Quit()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    void Update()
    {
        var k = Keyboard.current;
        var pad = Gamepad.current;
        bool pausePressed = (k != null && k.escapeKey.wasPressedThisFrame) || (pad != null && pad.startButton.wasPressedThisFrame);

        if (state == State.Fighting)
        {
            if (queue.Count > 0)
            {
                spawnTimer -= Time.deltaTime;
                if (spawnTimer <= 0f)
                {
                    spawnTimer = Waves.SpawnInterval(wave) * Random.Range(0.7f, 1.3f);
                    var gate = gates[Random.Range(0, gates.Length)];
                    Spawn(queue.Dequeue(), gate.position + Random.insideUnitSphere.Flat() * 0.8f);
                }
            }
            else if (Murk.All.Count == 0) WaveCleared();

            if (pausePressed && state == State.Fighting)
            {
                pausedFrom = State.Fighting;
                state = State.Paused;
                Time.timeScale = 0f;
                Show(pause);
            }
        }
        else if (state == State.Shop && pausePressed)
        {
            pausedFrom = State.Shop;
            state = State.Paused;
            Show(pause);
        }
        else if (state == State.Paused && pausePressed) Resume();
#if UNITY_EDITOR
        if (k != null && k.f5Key.wasPressedThisFrame && state == State.Fighting)
        {
            ClearArena();
            wave = 4;
            NextWave();
        }
#endif

        waveBanner -= Time.deltaTime;
        banner.color = new Color(Ui.Sun.r, Ui.Sun.g, Ui.Sun.b, Mathf.Clamp01(waveBanner));
        waveLabel.text = endless || wave > Waves.FinalWave ? $"WAVE {wave}" : $"WAVE {wave}/{Waves.FinalWave}";
        waxLabel.text = $"{wax} WAX";
        SetBar(wardenBar, warden.Health / warden.MaxHealth, 420f);
        SetBar(dashBar, warden.DashReady, 200f);
        SetBar(candleBar, candleHealth / Waves.CandleHealth, 560f);
        bossPanel.SetActive(boss && state != State.Shop);
        if (boss) SetBar(bossBar, boss.HealthFraction, 760f);

        float health = candleHealth / Waves.CandleHealth;
        if (candleLight) candleLight.range = Mathf.Lerp(8f, 17f, health);
        if (candleFlame) candleFlame.localScale = Vector3.one * Mathf.Lerp(0.5f, 1f, health);
    }
}

static class VectorExtensions
{
    public static Vector3 Flat(this Vector3 v) => new(v.x, 0f, v.z);
}
