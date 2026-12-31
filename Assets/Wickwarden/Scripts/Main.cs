using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using Wick.Core;

public enum Phase { Title, Day, Night, Over }

/// Runs the days and the nights.
public class Main : MonoBehaviour
{
    public Run Run { get; private set; }
    public Town Town { get; private set; }
    public Warden Warden { get; private set; }
    public Arms Arms { get; private set; }
    public Horde Horde { get; private set; }
    public Shots Shots { get; private set; }
    public Yard Yard { get; private set; }
    public Hud Hud { get; private set; }
    public Screens Screens { get; private set; }
    public Phase Phase { get; private set; }
    public Vector3? Pointing { get; private set; }
    public Color PointColor { get; private set; }
    public int Left => plan.Count - spawned + Horde.All.Count;
    public float NightPart => plan.Count == 0 ? 0f : Left / (float)plan.Count;
    public int Mode => Run.S.mode;
    public int DailyScore { get; private set; }
    float Pace { get; set; } = 1f;
    public NightLog Log { get; private set; } = new();

    public sealed class NightLog { public int kills, heads, wax, levels, startXp; public float time; public bool hurt, candleHurt; }

    List<Spawn> plan = new();
    int spawned;
    float clock, candleAlarm, cardWait, idle, calm, view, flagHold, coachAt;
    bool flagging, ending;
    Vector3 alarmAt;
    static readonly Color gold = new(1f, 0.8f, 0.4f), red = new(1f, 0.35f, 0.25f);

    [SerializeField] Catalog catalog;
    [SerializeField] Warden warden;
    [SerializeField] Horde horde;
    [SerializeField] Shots shots;
    [SerializeField] Yard yard;

    RectTransform veil;

    /// Pressing Play with a place open works too: it brings the rest of the game along.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        if (!FindAnyObjectByType<Main>() && FindAnyObjectByType<Town>()) SceneManager.LoadScene("Game", LoadSceneMode.Additive);
    }

    void Awake()
    {
        catalog.Use();
        (Warden, Horde, Shots, Yard) = (warden, horde, shots, yard);
        Arms = warden.GetComponent<Arms>();
        Horde.Main = Shots.Main = Yard.Main = Arms.Main = this;
        Horde.Died = Killed;
        Warden.Fell = () => Lose(false);
        Warden.Climbed = () => Save.Book.climbs++;
        Warden.Struck = from => Hud.Struck(from);
    }

    IEnumerator Start()
    {
        SceneManager.SetActiveScene(gameObject.scene);
        Physics.IgnoreLayerCollision(2, Env.Foe);
        Save.Load();
        Options.Apply();
        Run = new Run(Run.Fresh("warden", 1));
        Warden.Run = Run;
        Hud = new Hud(this);
        Screens = new Screens(this);
        veil = Kit.Canvas("Veil", 30);
        Kit.Fill(veil, "Black").gameObject.AddComponent<UnityEngine.UI.Image>().color = Color.black;
        Town = FindAnyObjectByType<Town>();
        if (Town) Settle(); else yield return Travel(Land.Of(Save.Run.active ? Save.Run.map : 0));
        ToTitle();
    }

    /// Leaves the place you were in and opens the one where the run happens.
    IEnumerator Travel(Land land)
    {
        veil.gameObject.SetActive(true);
        if (Town)
        {
            var old = Town.gameObject.scene;
            Town = null;
            yield return SceneManager.UnloadSceneAsync(old);
        }
        yield return SceneManager.LoadSceneAsync(land.Scene, LoadSceneMode.Additive);
        Town = FindAnyObjectByType<Town>();
        Settle();
    }

    void Settle()
    {
        Town.Open();
        veil.gameObject.SetActive(false);
    }

    // ---- where you are ------------------------------------------------------------------------

    public void ToTitle()
    {
        StopAllCoroutines();
        Time.timeScale = 1f;
        AudioListener.pause = false;
        Phase = Phase.Title;
        Save.Slot = 0;
        ending = false;
        Clean();
        Hud.Show(false);
        Arms.Shown = false;
        Warden.Active = false;
        Warden.Hands.gameObject.SetActive(false);
        Town.NightGoal = 1f;
        Town.Blood = 0f;
        Town.Flame = 1f;
        Town.DropFlag();
        Sound.Duck(1f);
        Sound.Song("menu");
        Free(true);
        Screens.Title();
    }

    void Clean()
    {
        Horde.Clear();
        Shots.Clear();
        Yard.Clear();
        Fx.Clear();
        plan = new List<Spawn>();
        spawned = 0;
        Pointing = null;
        flagging = false;
        candleAlarm = 0f;
    }

    static void Free(bool on)
    {
        Cursor.lockState = on ? CursorLockMode.None : CursorLockMode.Locked;
        Cursor.visible = on;
    }

    static int Today => System.DateTime.Now.Year * 10000 + System.DateTime.Now.Month * 100 + System.DateTime.Now.Day;
    public static RunState TodaysNight => Run.Daily(Today);

    public void NewRun(string hero, int map, int mode)
    {
        Save.Slot = mode;
        Save.Run = Run.Fresh(hero, (int)(System.DateTime.UtcNow.Ticks % 100000) + 1, map, mode);
        Save.Book.runs++;
        Resume(() =>
        {
            if (mode == Wick.Core.Mode.Story) Screens.Letter(0);
            else if (Run.S.relicsOwed > 0) Gifts();
        });
    }

    public void NewDaily()
    {
        Save.Slot = Wick.Core.Mode.Daily;
        Save.Run = TodaysNight;
        Save.Book.runs++;
        if (Save.Book.dailyDay != Today) { Save.Book.dailyDay = Today; Save.Book.dailyBest = 0; }
        Resume();
    }

    public void Continue(int mode) { Save.Slot = mode; Resume(); }

    void Gifts() { Freeze(); Screens.Gift(() => { if (Run.S.relicsOwed > 0) Gifts(); else { Screens.Close(); Unpause(); } }); }

    public void Resume(System.Action then = null)
    {
        Clean();
        var land = Land.Of(Save.Run.map);
        if (global::Town.Land == land) Ready(then);
        else StartCoroutine(Go());

        IEnumerator Go()
        {
            yield return Travel(land);
            Ready(then);
        }
    }

    void Ready(System.Action then)
    {
        Town.Flame = 1f;
        Run = new Run(Save.Run);
        Warden.Run = Run;
        Town.Fog = Run.S.twist == Wick.Core.Mode.Fog;
        Yard.Sync();
        Hud.Bind();
        Hud.Show(true);
        Arms.Shown = true;
        Arms.Begin();
        Town.DropFlag();
        Day(true);
        Unpause();
        then?.Invoke();
    }

    public void Day(bool move)
    {
        Phase = Phase.Day;
        ending = false;
        Town.NightGoal = 0f;
        Town.Blood = 0f;
        Sound.Song("day" + global::Town.Land.Tune);
        Warden.Active = true;
        if (move) Warden.Put(Town.Stand(0f, -13f), 25f);
        string title = Mode switch { Wick.Core.Mode.Endless => Loc.F("Hour {0}", Run.S.night), Wick.Core.Mode.Daily => Loc.T("Night of the Day"), Wick.Core.Mode.Bosses => Loc.F("Boss {0} of {1}", Run.S.stage + 1, Land.All.Length), _ => Loc.F("Day {0}", Run.S.night) };
        var twist = Wick.Core.Mode.Twists[Run.S.twist];
        Hud.Say(title, 3.2f, Mode == Wick.Core.Mode.Daily ? Loc.T(twist.name) + ". " + Loc.T(twist.text) : Mode == Wick.Core.Mode.Bosses || Mode == 0 && Run.S.night == Nights.Final ? global::Town.Land.Warning : "Visit the peddler, then ring the bell");
        coachAt = Time.time + 3f;
    }

    public void Ring()
    {
        if (Phase != Phase.Day) return;
        Yard.StopPlan();
        Hud.Prompt(null);
        Phase = Phase.Night;
        Save.Run = Run.S;
        Save.Write();
        int n = Run.S.night;
        plan = Nights.Plan(Run.S);
        spawned = 0;
        clock = 0f;
        idle = 0f;
        Log = new NightLog { startXp = Run.S.level };
        Arms.OnlyMelee = true;
        Horde.Begin(n);
        Town.Ring();
        Town.NightGoal = 1f;
        bool king = Nights.HasBoss(Run.S);
        Town.Blood = king ? 1f : 0f;
        Sound.Play("tollnight", 0.9f, 1f, 0f);
        Tune(king);
        var fresh = Nights.New(n, global::Town.Land);
        string below = king && Mode != Wick.Core.Mode.Endless ? global::Town.Land.Rises : null;
        if (!king && Mode == 0 && fresh.Count > 0 && n > 1) below = Loc.F("New tonight: {0}", string.Join(", ", fresh.ConvertAll(f => Loc.T(f.Name))));
        Hud.Say(Mode == Wick.Core.Mode.Endless ? Loc.F("Hour {0}", n) : Mode == 0 ? Loc.F("Night {0}", n) : Loc.T(global::Town.Land.Name), 3.4f, below ?? "Keep the candle lit");
        if (Mode == 0) Save.Book.Reach(global::Town.Land.Index, n);
        Earned();
    }

    void Tune(bool king)
    {
        string t = global::Town.Land.Tune;
        if (king) Sound.Song(global::Town.Land.Index == Land.All.Length - 1 ? "last" : "boss");
        else Sound.Song(t == "" ? "night_low" : "low" + t, t == "" ? "night_high" : "high" + t);
    }

    public void Pause()
    {
        if (Phase is Phase.Title or Phase.Over || Screens.Open) return;
        Freeze();
        Screens.Pause();
    }

    public void Freeze()
    {
        Time.timeScale = 0f;
        Hud.Hush();
        Free(true);
        Sound.Duck(0.5f);
    }

    public void Unpause()
    {
        Time.timeScale = Pace;
        Sound.Duck(1f);
        Free(false);
    }

    void OnApplicationFocus(bool on) { if (!on && Application.isPlaying && !Application.isEditor && Hud != null) Pause(); }
    void OnApplicationQuit() { Controls.Still(); Save.Write(); }

    public void Quit()
    {
        Save.Write();
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    // ---- frame ----------------------------------------------------------------------------------

    void Update()
    {
        if (!Town || Screens == null) return;
        Controls.Tick(Time.unscaledDeltaTime);
        if (Phase == Phase.Title) Stroll();
#if UNITY_EDITOR
        if (Bot) Drive();
#endif
        if (Screens.Open) { if (Controls.Back && Screens.OnBack != null) Screens.OnBack(); return; }
        if (Phase is Phase.Title or Phase.Over) return;
        if (Controls.Pause || Controls.Lost) { Pause(); return; }
        if (Controls.Sheet) { Freeze(); Screens.Sheet(null); return; }

        float dt = Mathf.Min(Time.deltaTime, 0.05f);
        if (dt <= 0f) return;
        if (Warden.Active) Warden.Tick(dt);
        Arms.Tick(dt, Warden.Active && Yard.Building == null);
        Shots.Tick(dt);
        Yard.Drops(dt);
        Run.Tick(dt);
        Town.Flame = Run.S.candle / Run.MaxCandle;
        Town.Hurt(Mathf.Max(Warden.Hurt * 0.7f, Run.S.health < Run.MaxHealth * 0.3f ? 0.6f : 0f));
        if (Phase == Phase.Day) DayTick(dt); else NightTick(dt);
        if (Phase is Phase.Day or Phase.Night) { Hud.Tick(dt); Coach(); }
        Cards(dt);
    }

    void Stroll()
    {
        view += Time.deltaTime * 0.035f;
        // the tower stands in the way of this walk
        float r = Mathf.Lerp(8.5f, (global::Town.Land.Index == 4 ? 9.5f : 15f) + (global::Town.Land.Index == 4 ? 1f : 3f) * Mathf.Sin(view * 1.7f), Mathf.InverseLerp(12f, 38f, Mathf.Abs(Mathf.DeltaAngle(view * Mathf.Rad2Deg, 315f))));
        var at = new Vector3(Mathf.Sin(view) * r, 0f, Mathf.Cos(view) * r);
        at.y = Town.Ground(at.x, at.z) + 5.6f + 0.8f * Mathf.Sin(view * 2.3f);
        var side = Vector3.Cross(Vector3.up, at.normalized);
        Warden.Show(at, side * 4.2f + Vector3.up * 3.6f);
    }

    void DayTick(float dt)
    {
        var p = Warden.transform.position;
        if (Yard.Building != null)
        {
            Yard.Aim(dt);
            if (Yard.Building != null) Hud.Prompt(Yard.Fits ? Loc.F("{0} place   ·   wheel turn   ·   {1} done", Controls.Name("CLICK"), Controls.Name("RIGHT CLICK")) : Loc.T("It does not fit here"));
            return;
        }
        bool stall = Near(p, Town.Stall.x, Town.Stall.z, 4.4f), bell = Near(p, Town.Bell.x, Town.Bell.z, 3.4f);
        var trap = stall || bell ? null : Yard.Under(p + Warden.transform.forward * 1.2f);
        Hud.Prompt(stall ? Loc.F("{0} trade with the peddler", Controls.Name("E")) : bell ? Loc.F("{0} ring the bell and begin the night", Controls.Name("E")) : trap != null ? Loc.F("{0} take this trap down for half its price", Controls.Name("E")) : null);
        Pointing = !stall && !bell && !Options.Taught ? new Vector3(Town.Stall.x, 0f, Town.Stall.z) : null;
        PointColor = gold;
        if (!Controls.Use) return;
        if (stall) { Freeze(); Screens.Shop(0); }
        else if (bell) Ring();
        else if (trap != null) { Yard.Remove(trap); Sound.Play("build", 0.6f, 0.8f); }
    }

    static bool Near(Vector3 p, float x, float z, float r) => (p.x - x) * (p.x - x) + (p.z - z) * (p.z - z) < r * r;

    void NightTick(float dt)
    {
        clock += dt;
        Log.time += dt;
        int n = Run.S.night;
        // an empty street brings the next ones sooner
        idle = Horde.All.Count == 0 && spawned > 0 ? idle + dt : 0f;
        if (idle > 2.5f && spawned < plan.Count) clock = Mathf.Max(clock, plan[spawned].At);
        while (spawned < plan.Count && plan[spawned].At <= clock && Horde.All.Count < Nights.Alive(n))
        {
            var s = plan[spawned++];
            Enter(Content.Foes[s.Foe], s.Gate, s.Elite);
        }
        Horde.Tick(dt);
        Yard.Traps(dt);
        calm = Mathf.Lerp(calm, Mathf.Clamp01(Horde.All.Count / (14f + n * 5f) + (Run.S.candle < Run.MaxCandle * 0.35f ? 0.4f : 0f)), 1f - Mathf.Exp(-0.5f * dt));
        Sound.Danger(calm);

        candleAlarm -= dt;
        Pointing = null;
        if (Mode == Wick.Core.Mode.Endless && !ending)
        {
            var p = Warden.transform.position;
            bool stall = Near(p, Town.Stall.x, Town.Stall.z, 4.4f);
            Hud.Prompt(stall ? Loc.F("{0} trade with the peddler", Controls.Name("E")) : null);
            if (stall && Controls.Use) { Freeze(); Screens.Shop(0); return; }
            if (spawned >= plan.Count && Horde.All.Count < 8) { NextHour(); return; }
        }
        if (flagging) Flag(dt);
        else if (candleAlarm > 0f) { Pointing = alarmAt; PointColor = red; }
        else if (Left is > 0 and <= 5 && Horde.All.Count > 0) { Pointing = Horde.All[0].Pos; PointColor = gold; }
        if (!flagging && Left == 0 && Warden.Active && !ending) StartCoroutine(Mode == Wick.Core.Mode.Daily ? DailyWon() : Dawn());
    }

    /// The horde does not stop: the next hour is planned while the last few are still walking.
    void NextHour()
    {
        Marks();
        int done = Run.S.night;
        Save.Book.hours = Mathf.Max(Save.Book.hours, done);
        bool gift = Run.Hour();
        int n = Run.S.night;
        Save.Run = Run.S;
        Save.Write();
        plan = Nights.Plan(Run.S);
        spawned = 0;
        clock = -3f;
        idle = 0f;
        Log = new NightLog();
        Horde.Begin(n);
        bool king = Nights.HasBoss(Run.S);
        Town.Blood = king ? 1f : 0f;
        Tune(king);
        Sound.Play("tollnight", 0.7f, 1.15f, 0f);
        Hud.Say(Loc.F("Hour {0}", n), 3f, king ? "Someone big is coming" : "They never stopped");
        Earned();
        if (gift) Gifts();
    }

    IEnumerator DailyWon()
    {
        ending = true;
        Hud.Prompt(null);
        Hud.Say("Dawn", 3f, "They melt with the light");
        Town.NightGoal = 0f;
        Sound.Song("win");
        Sound.Play("victory", 1f, 1f, 0f);
        for (float t = 0f; t < 3f; t += Time.deltaTime) { Yard.Drops(Mathf.Min(Time.deltaTime, 0.05f), true); Horde.Tick(Mathf.Min(Time.deltaTime, 0.05f)); yield return null; }
        var b = Save.Book;
        if (b.dailyWon != Run.S.seed) { b.dailyWon = Run.S.seed; b.dailyWins++; }
        Marks();
        Score(true);
        Save.Run = new RunState();
        Save.Write();
        Phase = Phase.Over;
        Freeze();
        Hud.Show(false);
        Screens.DailyOver(true);
    }

    void Score(bool won)
    {
        DailyScore = Run.Score(Log.kills, Log.heads, won);
        if (Save.Book.dailyDay == Run.S.seed) Save.Book.dailyBest = Mathf.Max(Save.Book.dailyBest, DailyScore);
    }

    void Enter(Foe f, int gate, bool elite)
    {
        var (x, z) = Room.Gates[gate];
        var at = Town.Stand(x, z);
        for (int i = 0; i < 12; i++)
        {
            // never inside a tree
            float a = Random.Range(-0.5f, 0.5f), c = Mathf.Cos(a), s = Mathf.Sin(a);
            var p = Town.Stand(x * c - z * s, x * s + z * c);
            if (Town.Field.At(p.x, p.z) > p.y + 1f) continue;
            at = p;
            break;
        }
        Horde.Spawn(f, at, elite);
        if (!Save.Book.seenFoes.Contains(f.Key)) Save.Book.seenFoes.Add(f.Key);
        if (!f.Boss) return;
        Sound.Play("king", 1f);
        Warden.Kick(0f, 0.8f);
        Hud.Say(f.Name, 3.5f, f.Text);
    }

    public void Summon(Vector3 around, int count, string key)
    {
        var f = Content.Foes[Content.FoeIndex(key)];
        for (int i = 0; i < count && Horde.All.Count < 130; i++)
        {
            float a = i * 6.283f / count;
            var at = around + new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a)) * Random.Range(2.5f, 4.5f);
            if (Town.Field.At(at.x, at.z) > Town.Ground(at.x, at.z) + 1f) continue;
            at.y = Town.Ground(at.x, at.z);
            Horde.Spawn(f, at, false);
            Fx.Smoke(at + Vector3.up, 3, new Color(0.35f, 0.2f, 0.5f), 1.1f, 1f);
        }
    }

    public void HitCandle(float amount, Vector3 from)
    {
        if (Phase != Phase.Night || ending) return;
        Log.candleHurt = true;
        Hud.CandleHit();
        Town.Hit = 1f;
        alarmAt = from;
        if (candleAlarm <= 0f) Sound.Play("candle", 0.7f);
        candleAlarm = 1.6f;
        Fx.Chunks(new Vector3(from.x, 0f, from.z).normalized * 1.2f + Vector3.up * 1.8f, Vector3.up * 0.4f, 5, Fx.Wax, 3f);
        if (Run.HurtCandle(amount)) Lose(true);
    }

    void Killed(Hollow h, bool head)
    {
        var book = Save.Book;
        int levels = Run.Kill(h.Foe, h.Elite);
        Log.kills++;
        book.kills++;
        if (head) { book.heads++; Log.heads++; }
        if (h.LastCause == Hollow.Cause.Fire) book.burns++;
        if (h.LastCause == Hollow.Cause.Blast) book.blasts++;
        if (h.Elite) book.elites++;
        book.Down(h.Foe.Key);
        int drop = Mathf.CeilToInt(h.Foe.Wax * (h.Elite ? 4f : 1f) * Run.Sheet.Scale(Stat.Wax) * 0.4f);
        if (drop > 0 && (h.Elite || h.Foe.Boss || Random.value < 0.6f)) Yard.Leave(0, h.Pos, h.Foe.Boss ? drop : Mathf.CeilToInt(drop * 1.6f));
        if (h.Elite || Run.Roll(0.045f + Run.Sheet[Stat.AmmoDrop])) Yard.Leave(1, h.Pos, 1);
        if (h.Foe.Boss || Run.Roll(Run.S.health < Run.MaxHealth * 0.4f ? 0.05f : 0.018f)) Yard.Leave(2, h.Pos, 1);
        if (h.LastCause != Hollow.Cause.Self && h.Foe.Key != "bloater" && Run.Roll(Run.Sheet[Stat.KillBlast])) StartCoroutine(Later(0.12f, () => Shots.Explode(h.Middle, 2.8f, h.Max * 0.35f * Run.Sheet.Scale(Stat.BombPower) + 30f, Hollow.Cause.Blast)));
        if (levels > 0)
        {
            Log.levels += levels;
            cardWait = 0.45f;
            Sound.Play("level", 0.8f, 1f, 0f);
            Hud.Say(Loc.F("Level {0}", Run.S.level), 1.2f);
            book.bestLevel = Mathf.Max(book.bestLevel, Run.S.level);
        }
        if (h.Foe.Boss) KingDown();
        Earned();
    }

    static IEnumerator Later(float t, System.Action act) { yield return new WaitForSeconds(t); act(); }

    void Cards(float dt)
    {
        if (Run.S.points <= 0 || Screens.Open || !Warden.Active || Warden.Climbing) return;
        cardWait -= dt;
        if (cardWait > 0f) return;
        Freeze();
        Screens.Skills(Run.SkillCards(), () => { cardWait = 0.1f; if (Run.S.points <= 0) Unpause(); });
    }

    public void Earn(int wax)
    {
        Run.S.wax += wax;
        Log.wax += wax;
        Save.Book.waxEarned += wax;
    }

    void Earned()
    {
        foreach (var f in Feats.Check(Save.Book)) Screens.Toast(f.Name, f.Text);
    }

    // ---- the king and the flag --------------------------------------------------------------------

    void KingDown()
    {
        Time.timeScale = 0.35f;
        StartCoroutine(Slow());
        Sound.Play("king", 1f, 0.7f);
        Warden.Kick(0f, 1f);
        if (Mode == Wick.Core.Mode.Bosses)
        {
            plan = plan.GetRange(0, spawned);
            Hud.Say(global::Town.Land.Falls, 4f, "The rest go with him");
            StartCoroutine(Later(0.4f, () => { foreach (var o in Horde.All.ToArray()) o.Kill(false, Hollow.Cause.End); }));
            return;
        }
        if (Mode != 0 || Run.S.night != Nights.Final) return;
        flagging = true;
        flagHold = 0f;
        Town.RaiseFlag();
        plan = plan.GetRange(0, spawned);
        Hud.Say(global::Town.Land.Falls, 5f, "Climb the tower and touch the flag");
    }

    IEnumerator Slow()
    {
        yield return new WaitForSecondsRealtime(1.4f);
        if (!Screens.Open) Time.timeScale = Pace;
    }

    /// With the king gone his court comes for you, and does not stop until the flag is up.
    void Flag(float dt)
    {
        Pointing = Town.FlagAt;
        PointColor = gold;
        idle += dt;
        if (Horde.All.Count < 34 && (flagHold -= dt) <= 0f)
        {
            flagHold = 0.8f;
            Enter(Content.Foes[Content.FoeIndex(global::Town.Land.Court[Random.value < 0.55f ? 0 : Random.value < 0.6f ? 1 : 2])], Random.Range(0, Nights.Gates), false);
        }
        if (Town.FlagUp && (Warden.transform.position - Town.FlagAt).sqrMagnitude < 5f) StartCoroutine(Win());
        else if (!Town.FlagUp && (Warden.transform.position - Town.FlagAt).sqrMagnitude < 9f) Hud.Prompt(Loc.T("Hold on, it is still going up"));
        else Hud.Prompt(null);
    }

    IEnumerator Win()
    {
        flagging = false;
        ending = true;
        Hud.Prompt(null);
        foreach (var h in Horde.All.ToArray()) h.Kill(false, Hollow.Cause.End);
        Horde.Tick(0.01f);
        Shots.Clear();
        Town.NightGoal = 0f;
        Town.Blood = 0f;
        Sound.Song("win");
        Sound.Play("victory", 1f, 1f, 0f);
        Hud.Say("Morning", 5f, global::Town.Land.Still);
        var b = Save.Book;
        b.Win(global::Town.Land.Index);
        if (global::Town.Land.Index == 0 && !b.wonWith.Contains(Run.Hero.Key)) b.wonWith.Add(Run.Hero.Key);
        if (b.bestTime <= 0f || Run.S.time < b.bestTime) b.bestTime = Run.S.time;
        Run.S.flagged = true;
        Marks();
        Run.Dawn();
        Save.Run = Run.S;
        Save.Write();
        for (float t = 0f; t < 4.5f; t += Time.deltaTime) { Horde.Tick(Mathf.Min(Time.deltaTime, 0.05f)); yield return null; }
        Freeze();
        Screens.Won();
    }

    IEnumerator Dawn()
    {
        ending = true;
        Hud.Prompt(null);
        Hud.Say("Dawn", 3f, "They melt with the light");
        Town.NightGoal = 0f;
        Town.Blood = 0f;
        Sound.Song("day" + global::Town.Land.Tune);
        Sound.Play("dawn", 0.9f, 1f, 0f);
        Yard.Drops(0.02f);
        for (float t = 0f; t < 2.6f; t += Time.deltaTime) { Yard.Drops(Mathf.Min(Time.deltaTime, 0.05f), true); Horde.Tick(Mathf.Min(Time.deltaTime, 0.05f)); yield return null; }
        while (Run.S.points > 0) yield return null;
        Marks();
        int night = Run.S.night;
        Run.Dawn();
        if (Mode == Wick.Core.Mode.Bosses && ++Run.S.stage >= Land.All.Length)
        {
            var b = Save.Book;
            b.duels++;
            if (b.duelTime <= 0f || Run.S.time < b.duelTime) b.duelTime = Run.S.time;
            Earned();
            Save.Run = new RunState();
            Save.Write();
            Phase = Phase.Over;
            Freeze();
            Hud.Show(false);
            Sound.Song("win");
            Screens.DuelsWon();
            yield break;
        }
        if (Mode == Wick.Core.Mode.Bosses) Run.Travel(Run.S.stage);
        Save.Run = Run.S;
        Save.Write();
        Shots.Clear();
        Freeze();
        Screens.Morning(night);
    }

    /// Marks for the book that belong to one whole night.
    void Marks()
    {
        var b = Save.Book;
        if (Run.S.night >= 3)
        {
            b.untouched |= !Log.hurt;
            b.flawless |= !Log.candleHurt;
            b.meleeOnly |= Arms.OnlyMelee;
        }
        b.bestKills = Mathf.Max(b.bestKills, Run.S.kills);
        if (Mode == 0) b.Reach(global::Town.Land.Index, Run.S.night + 1);
        b.time += Log.time;
        Earned();
    }

    void LateUpdate()
    {
        bool show = !Screens.Open && (Phase is Phase.Day or Phase.Night);
        if (Hud.Root.gameObject.activeSelf != show && Phase != Phase.Over) Hud.Show(show);
        if (Phase == Phase.Night && Warden.Hurt > 0.9f) Log.hurt = true;
    }

    void Lose(bool candle)
    {
        if (Phase != Phase.Night || ending) return;
        ending = true;
        Phase = Phase.Over;
        Warden.Active = false;
        Save.Book.bestKills = Mathf.Max(Save.Book.bestKills, Run.S.kills);
        Save.Book.time += Log.time;
        if (Mode == Wick.Core.Mode.Daily) Score(false);
        Save.Run = new RunState();
        Save.Write();
        Sound.Play("fall", 1f, 1f, 0f);
        Sound.Song("menu");
        Hud.Prompt(null);
        StartCoroutine(Fall(candle));
    }

    IEnumerator Fall(bool candle)
    {
        var cam = Warden.Cam.transform;
        var from = cam.localPosition;
        var turn = cam.localRotation;
        for (float t = 0f; t < 2.6f; t += Time.deltaTime)
        {
            float dt = Mathf.Min(Time.deltaTime, 0.05f), k = Mathf.SmoothStep(0f, 1f, t / 1.1f);
            if (candle) { Town.Flame = 0f; cam.rotation = Quaternion.Slerp(cam.rotation, Quaternion.LookRotation(new Vector3(0f, 4f, 0f) - cam.position), dt * 3f); }
            else { cam.localPosition = Vector3.Lerp(from, new Vector3(0.2f, 0.35f, 0f), k); cam.localRotation = turn * Quaternion.Euler(-12f * k, 0f, 62f * k); }
            Arms.Shown = false;
            Warden.Hands.gameObject.SetActive(false);
            Horde.Tick(dt);
            Shots.Tick(dt);
            Town.Hurt(k);
            yield return null;
        }
        Hud.Show(false);
        Free(true);
        if (Mode == Wick.Core.Mode.Daily) Screens.DailyOver(false); else Screens.Over(candle);
    }

    /// The language changed: labels are written once, so the interface is built again.
    public void Retell()
    {
        bool shown = Phase is Phase.Day or Phase.Night;
        Destroy(Hud.Root.gameObject);
        Hud = new Hud(this);
        Hud.Bind();
        Hud.Show(shown);
    }

    public void Relearn() => lesson = 0;

    // ---- first steps ---------------------------------------------------------------------------------

    int lesson;

    void Coach()
    {
        if (Options.Taught) return;
        var s = Run.S;
        switch (lesson)
        {
            case 0: Hud.Hint(Controls.Name("WASD"), "Walk to the peddler, where the light is"); if (Near(Warden.transform.position, Town.Stall.x, Town.Stall.z, 5f)) lesson++; break;
            case 1: Hud.Hint(Controls.Name("E"), "Buy a trap or some bombs. Wax is all the money there is"); if (s.traps.Count > 0 || s.bombs > 2 || s.arms.Count > 2 || s.wax < 60 || Phase == Phase.Night) lesson++; break;
            case 2: Hud.Hint(Controls.Name("SPACE"), "Jump against a wall or a roof to climb it"); if (Warden.Climbing || Phase == Phase.Night) lesson++; break;
            case 3: Hud.Hint(Controls.Name("E"), "Ring the bell under the small roof when you are ready"); if (Phase == Phase.Night) { lesson++; coachAt = Time.time; } break;
            case 4: Hud.Hint(Controls.Name("CLICK"), "Aim for the wick on their heads. It does double damage"); if (Log.kills >= 5 || Time.time > coachAt + 25f) { lesson++; coachAt = Time.time; } break;
            case 5: Hud.Hint(Controls.Name("V"), "Push them back when they get too close"); if (Arms.Shoves > 0 || Time.time > coachAt + 16f) { lesson++; coachAt = Time.time; } break;
            case 6: Hud.Hint(Controls.Name("G"), "Throw a bomb when they come together. Do not let them reach the candle"); if (Time.time > coachAt + 16f) lesson++; break;
            default: Hud.Hint(null, null); Options.Taught = true; break;
        }
    }

#if UNITY_EDITOR
    // ---- shortcuts for testing in the editor -------------------------------------------------------------

    public void TestMode(int mode, int map) => NewRun("warden", map, mode);
    public void TestTwist(int twist) { Run.S.twist = twist; Town.Fog = twist == Wick.Core.Mode.Fog; }

    public void TestNight(int night, int wax, int map = 0)
    {
        Save.Slot = 0;
        Save.Run = Run.Fresh("warden", 7, map);
        Save.Run.night = night;
        Save.Run.wax = wax;
        Options.Taught = true;
        Screens.Close();
        Resume();
    }

    public bool Bot { get; set; }
    float press;

    /// Stands where it is told, looks at the closest head and shoots. Good enough to see a whole night go by.
    void Drive()
    {
        if (Screens.Open) { press += Time.unscaledDeltaTime; if (press > 1.2f) { press = 0f; Screens.TestPress(); } Controls.Auto = false; return; }
        press = 0f;
        var cam = Warden.Cam.transform.position;
        var h = Phase == Phase.Night ? Horde.Closest(cam, 34f, true) : null;
        Hollow near = null;
        foreach (var o in Horde.All) if (near == null || o.Pos.sqrMagnitude < near.Pos.sqrMagnitude) near = o;
        if (near != null && !flagging && Phase == Phase.Night)
        {
            var p = Warden.transform.position;
            float at = Mathf.Atan2(p.x, p.z) * Mathf.Rad2Deg, to = Mathf.MoveTowardsAngle(at, Mathf.Atan2(near.Pos.x, near.Pos.z) * Mathf.Rad2Deg, 38f * Time.deltaTime) * Mathf.Deg2Rad;
            Warden.TestSlide(Town.Stand(Mathf.Sin(to) * 7.5f, Mathf.Cos(to) * 7.5f));
        }
        Controls.Auto = h != null;
        if (h == null) return;
        var d = h.Rig.Head.transform.TransformPoint(h.Rig.Head.center) - cam;
        Warden.Look(Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg, -Mathf.Asin(Mathf.Clamp(d.normalized.y, -1f, 1f)) * Mathf.Rad2Deg);
        int best = 0;
        for (int i = 0; i < Run.S.arms.Count; i++) { var w = Run.Weapon(Run.S.arms[i].key); if (!w.Melee && (Run.S.arms[i].mag > 0 || Run.S.arms[i].reserve > 0) && w.Range >= Mathf.Min(d.magnitude, 40f)) best = i; }
        Arms.Switch(best);
    }

    public void TestScreen(int i)
    {
        Freeze();
        switch (i)
        {
            case 0: Screens.Shop(0); break;
            case 1: Screens.Shop(1); break;
            case 2: Screens.Shop(2); break;
            case 3: Screens.Shop(3); break;
            case 4: Screens.Almanac(0, Screens.Title); break;
            case 5: Screens.Almanac(1, Screens.Title); break;
            case 6: Screens.Almanac(2, Screens.Title); break;
            case 7: Screens.Record(0, Screens.Title); break;
            case 8: Screens.Record(1, Screens.Title); break;
            case 9: Screens.Settings(Screens.Title); break;
            case 10: Screens.Sheet(null); break;
            case 11: Screens.Pause(); break;
            case 12: Screens.Letter(1); break;
            case 13: Run.S.relicsOwed = 1; Run.S.rerolls = 1; Screens.Morning(2); break;
            case 14: Screens.Over(true); break;
            case 15: Screens.Won(); break;
            case 16: Screens.Credits(Screens.Title); break;
            case 17: Screens.Heroes(Screens.Title); break;
            case 19: Screens.Lands(Screens.Title, 0); break;
            case 20: Screens.Modes(Screens.Title); break;
            case 21: Screens.Daily(Screens.Title); break;
            case 22: Screens.DuelsWon(); break;
            case 23: Screens.DailyOver(true); break;
            case 24: Screens.Title(); break;
            case 18: Run.S.points = 1; Screens.Skills(Run.SkillCards(), () => { }); break;
        }
    }

    public void TestRich()
    {
        for (int i = 0; i < 26; i++) Run.S.skills[i] = Mathf.Min(1 + i % 3, Content.Skills[i].Max);
        for (int i = 0; i < 11; i++) Run.S.relics.Add(Content.Relics[i * 2].Key);
        foreach (string k in new[] { "shotgun", "crossbow", "launcher" }) Run.Give(k);
        Run.Refresh();
    }

    public void TestParade(int from, int to)
    {
        var w = Warden.transform;
        for (int i = from; i < to; i++)
        {
            var at = w.position + w.forward * (Content.Foes[i].Boss ? 9f : 5.5f) + w.right * ((i - (from + to - 1) * 0.5f) * 1.7f);
            Horde.Spawn(Content.Foes[i], Town.Stand(at.x, at.z), i == from);
        }
    }

    public void TestPhoto(bool on) { Hud.Root.GetComponentInParent<Canvas>().enabled = !on; Arms.Shown = !on; }
    public void TestGod(bool on) => Warden.God = on;
    public void TestGive(string weapon) { Run.Give(weapon); Arms.Switch(Run.S.arms.Count - 1); }
    public void TestPut(float x, float z, float facing, float pitch) { Warden.Put(new Vector3(x, Town.Floor(x, z), z), facing); Warden.Look(facing, pitch); }
    public void TestSkip(float seconds) => clock += seconds;
    public void TestKing() => Horde.King?.Kill(false, Hollow.Cause.Shot);
    public void TestRoyal() { var k = Horde.King; k.Health = k.Max * 0.6f; var at = k.Pos - k.Pos.normalized * 13f; Warden.Put(Town.Stand(at.x, at.z), 0f); var d = k.Pos - at; Warden.Look(Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg, -6f); }
    public void TestTrap(int i, float x, float z) { Run.S.wax += 999; Debug.Log("trap " + Run.Place(Content.Traps[i], x, z, 0f)); Yard.Sync(); }
    public void TestFlag() => Warden.Put(Town.FlagAt + new Vector3(0.8f, 0.1f, 0.8f), 40f);
    public void TestKillAll() { foreach (var h in Horde.All.ToArray()) h.Kill(false, Hollow.Cause.Trap); }
#endif
}
