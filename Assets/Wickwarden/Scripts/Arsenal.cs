using UnityEngine;
using UnityEngine.InputSystem;

public class Arsenal : MonoBehaviour
{
    public enum Gun { Pistol, Shotgun, Snuffer }

    public Player player;
    public Camera view;
    public Transform rig, pistol, shotgun, snuffer, pistolMuzzle, shotgunMuzzle;
    public Light flash;
    public Bomb bombTemplate;

    public Gun Current { get; private set; }
    public bool HasShotgun { get; set; }
    public int Reserve { get; set; }
    public int Bombs { get; set; }
    public float DamageScale { get; set; } = 1f;
    public int Mag(Gun g) => g == Gun.Pistol ? pistolMag : g == Gun.Shotgun ? shotgunMag : 0;
    public bool Reloading => reload > 0f;

    const int PistolSize = 8, ShotgunSize = 4;
    int pistolMag, shotgunMag;
    float cooldown, reload, swap, kick, swing, flashTime, bobPhase;
    Gun next;
    Vector3 rigHome;
    Vector2 sway;

    void Awake() => rigHome = rig.localPosition;

    public void Arm(bool shotgunOwned, int reserve, int bombs)
    {
        HasShotgun = shotgunOwned;
        Reserve = reserve;
        Bombs = bombs;
        pistolMag = PistolSize;
        shotgunMag = ShotgunSize;
        Current = next = Gun.Pistol;
        cooldown = reload = swap = kick = swing = 0f;
        ShowModel();
    }

    void ShowModel()
    {
        pistol.gameObject.SetActive(Current == Gun.Pistol);
        shotgun.gameObject.SetActive(Current == Gun.Shotgun);
        snuffer.gameObject.SetActive(Current == Gun.Snuffer);
    }

    void Select(Gun g)
    {
        if (g == Gun.Shotgun && !HasShotgun) return;
        if (g == Current && swap <= 0f) return;
        next = g;
        swap = 0.35f;
        reload = 0f;
        Sfx.Click();
    }

    void Update()
    {
        float dt = Time.deltaTime;
        cooldown -= dt;
        flashTime -= dt;
        flash.enabled = flashTime > 0f;
        kick = Mathf.Lerp(kick, 0f, 1f - Mathf.Exp(-dt * 12f));
        swing = Mathf.MoveTowards(swing, 0f, dt * 3.2f);

        if (swap > 0f)
        {
            float before = swap;
            swap -= dt;
            if (before > 0.175f && swap <= 0.175f)
            {
                Current = next;
                ShowModel();
            }
        }
        if (reload > 0f && (reload -= dt) <= 0f) FinishReload();

        var game = WardenGame.Instance;
        bool live = player.InputEnabled && player.Alive && game.Playing;
        if (live) HandleInput();
        Pose(dt);
    }

    void HandleInput()
    {
        var k = Keyboard.current;
        var m = Mouse.current;
        var pad = Gamepad.current;
        if (k != null)
        {
            if (k.digit1Key.wasPressedThisFrame) Select(Gun.Pistol);
            if (k.digit2Key.wasPressedThisFrame) Select(Gun.Shotgun);
            if (k.digit3Key.wasPressedThisFrame) Select(Gun.Snuffer);
            if (k.rKey.wasPressedThisFrame) StartReload();
            if (k.gKey.wasPressedThisFrame || k.qKey.wasPressedThisFrame) ThrowBomb();
        }
        if (m != null)
        {
            float scroll = m.scroll.ReadValue().y;
            if (Mathf.Abs(scroll) > 0.1f) Cycle(scroll > 0f ? -1 : 1);
        }
        if (pad != null)
        {
            if (pad.buttonNorth.wasPressedThisFrame) Cycle(1);
            if (pad.buttonWest.wasPressedThisFrame) StartReload();
            if (pad.rightShoulder.wasPressedThisFrame) ThrowBomb();
        }
        bool pull = (m != null && m.leftButton.wasPressedThisFrame) || (pad != null && pad.rightTrigger.wasPressedThisFrame);
        bool hold = (m != null && m.leftButton.isPressed) || (pad != null && pad.rightTrigger.isPressed);
        if ((Current == Gun.Snuffer ? hold : pull) && swap <= 0f && cooldown <= 0f) Fire();
    }

    void Cycle(int dir)
    {
        int n = 3;
        int i = (int)(swap > 0f ? next : Current);
        for (int s = 0; s < n; s++)
        {
            i = (i + dir + n) % n;
            if ((Gun)i == Gun.Shotgun && !HasShotgun) continue;
            Select((Gun)i);
            return;
        }
    }

    void StartReload()
    {
        if (reload > 0f || Current == Gun.Snuffer || Reserve < (Current == Gun.Shotgun ? 2 : 1)) return;
        if (Current == Gun.Pistol && pistolMag >= PistolSize) return;
        if (Current == Gun.Shotgun && shotgunMag >= ShotgunSize) return;
        reload = Current == Gun.Pistol ? 1.1f : 1.6f;
        Sfx.Reload();
    }

    void FinishReload()
    {
        if (Current == Gun.Pistol)
        {
            int take = Mathf.Min(PistolSize - pistolMag, Reserve);
            pistolMag += take;
            Reserve -= take;
        }
        else if (Current == Gun.Shotgun)
        {
            int take = Mathf.Min(ShotgunSize - shotgunMag, Reserve / 2);
            shotgunMag += take;
            Reserve -= take * 2;
        }
        Sfx.Click();
    }

    void Fire()
    {
        if (reload > 0f) return;
        Vector3 origin = view.transform.position, forward = view.transform.forward;
        if (Current == Gun.Snuffer)
        {
            cooldown = 0.55f;
            swing = 1f;
            Sfx.Swing();
            foreach (var h in Hollow.All.ToArray())
            {
                if (h.Dead) continue;
                Vector3 to = h.transform.position + Vector3.up - origin;
                if (to.magnitude > 2.6f || Vector3.Angle(forward, to) > 55f) continue;
                h.Hit(48f * DamageScale, origin, false);
                Fx.Ichor(h.transform.position + Vector3.up * 1.2f, 10);
                Sfx.Hit();
            }
            return;
        }
        ref int mag = ref Current == Gun.Pistol ? ref pistolMag : ref shotgunMag;
        if (mag <= 0)
        {
            cooldown = 0.25f;
            Sfx.Empty();
            StartReload();
            return;
        }
        mag--;
        bool shotgunShot = Current == Gun.Shotgun;
        cooldown = shotgunShot ? 0.8f : 0.24f;
        kick = shotgunShot ? 1f : 0.55f;
        flashTime = 0.05f;
        flash.transform.position = shotgunShot ? shotgunMuzzle.position : pistolMuzzle.position;
        Fx.Embers((shotgunShot ? shotgunMuzzle : pistolMuzzle).position, shotgunShot ? 10 : 4);
        ViewShake.Recoil(shotgunShot ? 5f : 2.2f);
        ViewShake.Kick(shotgunShot ? 0.25f : 0.08f);
        if (shotgunShot) Sfx.Shotgun(); else Sfx.Shoot();
        int pellets = shotgunShot ? 8 : 1;
        float spread = shotgunShot ? 6f : 0.6f, damage = (shotgunShot ? 10f : 21f) * DamageScale;
        for (int i = 0; i < pellets; i++)
        {
            Vector3 dir = Quaternion.AngleAxis(Random.Range(0f, spread), Quaternion.AngleAxis(Random.Range(0f, 360f), forward) * view.transform.up) * forward;
            if (!Physics.Raycast(origin, dir, out var hit, 70f, ~0, QueryTriggerInteraction.Ignore)) continue;
            var h = hit.collider.GetComponentInParent<Hollow>();
            if (h)
            {
                bool crit = hit.collider.name == "Head";
                h.Hit(damage * (crit ? 2f : 1f), origin, crit);
                Fx.Ichor(hit.point, crit ? 8 : 4);
                Sfx.Hit();
            }
            else Fx.Puff(hit.point, 3);
        }
        if (mag == 0) StartReload();
    }

    void ThrowBomb()
    {
        if (Bombs <= 0 || !bombTemplate) return;
        Bombs--;
        var b = Instantiate(bombTemplate);
        b.gameObject.SetActive(true);
        b.Throw(view.transform.position + view.transform.forward * 0.6f, view.transform.forward * 14f + Vector3.up * 3f, DamageScale);
        Sfx.Swing();
    }

    void Pose(float dt)
    {
        var m = Mouse.current;
        Vector2 look = m != null && player.InputEnabled ? m.delta.ReadValue() : Vector2.zero;
        sway = Vector2.Lerp(sway, Vector2.ClampMagnitude(look * 0.002f, 0.05f), 1f - Mathf.Exp(-dt * 10f));
        float moving = player.Moving ? (player.Sprinting ? 1.6f : 1f) : 0f;
        bobPhase += dt * (6f + moving * 4f) * Mathf.Max(0.15f, moving);
        Vector3 bob = new Vector3(Mathf.Cos(bobPhase) * 0.012f, Mathf.Abs(Mathf.Sin(bobPhase)) * 0.016f, 0f) * Mathf.Max(0.2f, moving);
        float lower = swap > 0f ? Mathf.Sin(swap / 0.35f * Mathf.PI) * 0.25f : 0f;
        float rel = reload > 0f ? 0.12f : 0f;
        rig.localPosition = rigHome + bob - new Vector3(sway.x, sway.y, 0f) + Vector3.down * (lower + rel) + Vector3.back * kick * 0.08f;
        float s = swing * swing;
        rig.localRotation = Quaternion.Euler(-kick * 8f + rel * 120f, 0f, 0f) * (Current == Gun.Snuffer ? Quaternion.Euler(s * 40f, -s * 70f, s * 30f) : Quaternion.identity);
    }
}
