using System;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using Wick.Core;

/// The player's body: walking, running, jumping, climbing whatever has a top, and the eyes.
[RequireComponent(typeof(CharacterController))]
public class Warden : MonoBehaviour
{
    const float Walk = 4.7f, Sprint = 7.4f, Leap = 5.6f, Gravity = 18f, Eye = 1.62f, MaxClimb = 10.5f;

    public Run Run { get; set; }
    public Camera Cam { get; private set; }
    public Transform Hands { get; private set; }
    public bool Active { get; set; }
    public bool God { get; set; }
    public float Stamina { get; private set; }
    public float Hurt { get; private set; }
    public float Zoom { get; set; }
    public bool Running { get; private set; }
    public bool Climbing => climb > 0f;
    public bool Grounded => body.isGrounded;
    public bool High => !body.isGrounded || transform.position.y > Town.Ground(transform.position.x, transform.position.z) + 1.4f;
    public Vector3 Chest => transform.position + Vector3.up * 1.1f;
    public float Speed01 { get; private set; }
    public Vector3 HitFrom { get; private set; }
    public Action Fell, Climbed;

    CharacterController body;
    float yaw, pitch, fall, rest, step, shake, kick, climb, climbTime, dip, guard, air;
    Vector3 push, climbFrom, climbUp, climbTo;

    public static Warden Make()
    {
        var g = new GameObject("Warden") { layer = 2 };
        var w = g.AddComponent<Warden>();
        w.body = g.GetComponent<CharacterController>();
        w.body.height = 1.8f;
        w.body.radius = 0.34f;
        w.body.center = Vector3.up * 0.93f;
        w.body.stepOffset = 0.45f;
        w.body.slopeLimit = 52f;
        w.Cam = new GameObject("Eyes") { tag = "MainCamera" }.AddComponent<Camera>();
        w.Cam.transform.SetParent(g.transform, false);
        w.Cam.transform.localPosition = Vector3.up * Eye;
        w.Cam.gameObject.AddComponent<AudioListener>();
        w.Cam.nearClipPlane = 0.03f;
        w.Cam.farClipPlane = 140f;
        w.Cam.clearFlags = CameraClearFlags.Skybox;
        w.Cam.gameObject.AddComponent<UniversalAdditionalCameraData>().renderPostProcessing = true;
        w.Hands = new GameObject("Hands").transform;
        w.Hands.SetParent(w.Cam.transform, false);
        w.Hands.localScale = Vector3.one * 0.4f;
        return w;
    }

    public void Put(Vector3 at, float facing)
    {
        body.enabled = false;
        transform.position = at + Vector3.up * 0.05f;
        body.enabled = true;
        yaw = facing;
        pitch = fall = climb = Hurt = 0f;
        push = Vector3.zero;
        Stamina = Run?.MaxStamina ?? 100f;
        Aim();
    }

    public void TestSlide(Vector3 at) { body.enabled = false; transform.position = at + Vector3.up * 0.02f; body.enabled = true; }

    public void Look(float newYaw, float newPitch) { yaw = newYaw; pitch = newPitch; Aim(); }

    /// The title screen borrows the eyes for its slow walk around the village.
    public void Show(Vector3 at, Vector3 look)
    {
        Cam.transform.position = at;
        Cam.transform.rotation = Quaternion.LookRotation(look - at);
        Cam.fieldOfView = 52f;
    }

    public void Settle()
    {
        Cam.transform.localPosition = Vector3.up * Eye;
        Aim();
    }

    public bool Spend(float amount)
    {
        if (Stamina < amount) return false;
        Stamina -= amount;
        rest = 0.7f;
        return true;
    }

    public void Kick(float up, float shakeBy = 0f)
    {
        kick += up;
        if (Options.Shake) shake = Mathf.Min(1f, shake + shakeBy);
    }

    public void Push(Vector3 v) => push += v;

    public void Damage(float amount, Vector3 from, bool steady = false)
    {
        if (!Active || God || !steady && Time.time < guard) return;
        if (!steady) guard = Time.time + 0.35f;
        HitFrom = from;
        Hurt = steady ? Mathf.Max(Hurt, 0.55f) : 1f;
        if (!steady)
        {
            var away = transform.position - from;
            away.y = 0f;
            push += away.normalized * Mathf.Min(7f, amount * 0.3f);
            Sound.Play("hurt", 0.7f);
            Kick(-1.5f, 0.45f);
            Controls.Rumble(0.7f, 0.18f);
        }
        if (Run.Hurt(amount)) { Active = false; Fell?.Invoke(); }
    }

    void Aim()
    {
        transform.rotation = Quaternion.Euler(0f, yaw, 0f);
        float s = shake * shake;
        Cam.transform.localRotation = Quaternion.Euler(pitch - kick + s * (Mathf.PerlinNoise(Time.time * 26f, 0f) - 0.5f) * 7f, s * (Mathf.PerlinNoise(0f, Time.time * 24f) - 0.5f) * 7f, s * (Mathf.PerlinNoise(Time.time * 22f, 9f) - 0.5f) * 9f);
    }

    public void Tick(float dt)
    {
        Hurt = Mathf.MoveTowards(Hurt, 0f, dt * 1.5f);
        shake = Mathf.MoveTowards(shake, 0f, dt * 1.8f);
        kick = Mathf.Lerp(kick, 0f, 1f - Mathf.Exp(-9f * dt));
        dip = Mathf.Lerp(dip, 0f, 1f - Mathf.Exp(-10f * dt));
        var look = Controls.Look(dt) * Mathf.Lerp(1f, 0.55f, Zoom);
        yaw += look.x;
        pitch = Mathf.Clamp(pitch - look.y, -86f, 86f);
        Aim();
        float fov = Mathf.Lerp(60f, 100f, Options.Fov);
        Cam.fieldOfView = Mathf.Lerp(Cam.fieldOfView, Mathf.Lerp(fov + (Running ? 5f : 0f), fov * 0.62f, Zoom), 1f - Mathf.Exp(-12f * dt));

        if (climb > 0f) { ClimbOn(dt); return; }

        var move = Controls.Move;
        bool moving = move.sqrMagnitude > 0.01f;
        Running = Controls.Sprint && moving && move.y > 0.1f && Stamina > 0.5f && Zoom < 0.5f;
        if (Running) { Stamina = Mathf.Max(0f, Stamina - 17f * dt); rest = 0.55f; }
        else if ((rest -= dt) <= 0f) Stamina = Mathf.Min(Run.MaxStamina, Stamina + 34f * dt);

        float speed = (Running ? Sprint : Walk) * Run.Sheet.Scale(Stat.Speed) * Mathf.Lerp(1f, 0.6f, Zoom);
        var flat = (transform.right * move.x + transform.forward * move.y) * speed;
        if (body.isGrounded)
        {
            if (air > 0.35f) { dip = Mathf.Min(0.35f, -fall * 0.022f); Sound.Play("land", Mathf.Clamp01(-fall * 0.05f)); }
            air = 0f;
            fall = -2.5f;
        }
        else air += dt;
        if (Controls.Jump && !Grab() && air < 0.12f && Spend(8f)) { fall = Leap * Mathf.Sqrt(Run.Sheet.Scale(Stat.Jump)); air = 0.2f; }
        fall -= Gravity * dt;
        push = Vector3.MoveTowards(push, Vector3.zero, dt * 15f);
        body.Move((flat + push + Vector3.up * fall) * dt);

        var p = transform.position;
        float r = new Vector2(p.x, p.z).magnitude;
        if (r > Village.World - 1f) body.Move(new Vector3(p.x, 0f, p.z) * ((Village.World - 1f) / r - 1f));
        if (p.y < -20f) Put(Town.Stand(0f, -6f), 0f);

        Speed01 = moving && body.isGrounded ? Running ? 1f : 0.6f : 0f;
        if (Speed01 > 0f)
        {
            float was = step;
            step += dt * (Running ? 2.9f : 2.05f);
            if ((int)was != (int)step) Sound.Play((int)step % 2 == 0 ? "step1" : "step2", Running ? 0.55f : 0.38f, 1f, 0.12f);
        }
        float bob = Options.Shake ? Mathf.Abs(Mathf.Sin(step * Mathf.PI)) * 0.045f * Speed01 : 0f;
        Cam.transform.localPosition = Vector3.up * (Eye + bob - dip);
    }

    /// Looks for a wall in front and for its top. If you have the breath for it, you go up.
    bool Grab()
    {
        var p = transform.position;
        var f = transform.forward;
        if (!Physics.SphereCast(p + Vector3.up * 0.75f, 0.2f, f, out var wall, 1.0f, Env.WorldMask) && !Physics.SphereCast(p + Vector3.up * 1.45f, 0.2f, f, out wall, 1.0f, Env.WorldMask)) return false;
        if (wall.collider is CapsuleCollider || wall.normal.y > 0.6f) return false;
        var into = -new Vector3(wall.normal.x, 0f, wall.normal.z).normalized;
        if (into.sqrMagnitude < 0.5f) into = f;
        var above = new Vector3(wall.point.x, p.y + MaxClimb + 1.5f, wall.point.z) + into * 0.42f;
        if (!Physics.Raycast(above, Vector3.down, out var top, MaxClimb + 1.4f, Env.WorldMask)) return false;
        float h = top.point.y - p.y;
        if (h < 0.7f || h > MaxClimb || top.normal.y < 0.5f) return false;
        if (Physics.CheckSphere(top.point + Vector3.up * 1.2f, 0.3f, Env.WorldMask)) return false;
        if (!Spend(h * 5f)) return true;
        climbFrom = p;
        climbUp = new Vector3(p.x, top.point.y + 0.1f, p.z) - into * (h > 2.2f ? 0.55f : 0f);
        climbTo = top.point + Vector3.up * 0.06f;
        climbTime = (h / 4.2f + 0.22f) / Run.Sheet.Scale(Stat.Climb);
        climb = 1e-4f;
        Climbed?.Invoke();
        return true;
    }

    void ClimbOn(float dt)
    {
        float was = climb;
        climb += dt / climbTime;
        if ((int)(was * climbTime * 3f) != (int)(climb * climbTime * 3f) || was < 1e-3f) Sound.Play("climb", 0.5f);
        float k = Mathf.Clamp01(climb), split = 0.82f;
        body.enabled = false;
        transform.position = k < split ? Vector3.Lerp(climbFrom, climbUp, k / split) : Vector3.Lerp(climbUp, climbTo, (k - split) / (1f - split));
        body.enabled = true;
        Cam.transform.localPosition = new Vector3(Mathf.Sin(climb * climbTime * 9f) * 0.05f, Eye, 0f);
        fall = 0f;
        air = 0f;
        Running = false;
        Speed01 = 0f;
        if (climb >= 1f) climb = 0f;
    }
}
