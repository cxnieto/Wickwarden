using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(CharacterController))]
public class Warden : MonoBehaviour
{
    public Transform body, muzzle, reticle;
    public Spark sparkTemplate;
    public Light flame;

    public float Health { get; private set; }
    public float MaxHealth { get; private set; } = 100f;
    public float DashReady => Mathf.Clamp01(1f - dashCooldown / DashCooldown);
    public bool CanAct { get; set; }
    public System.Action died;

    public float speed = 6f, damage = 10f, fireRate = 4f;
    public int pierce;

    const float DashCooldown = 1.1f, DashTime = 0.16f, DashSpeed = 20f, ArenaRadius = 11.6f;

    CharacterController controller;
    Vector3 aim = Vector3.forward, velocity, dashDir;
    float fireTimer, dashTimer, dashCooldown, invulnerable, flash, walk;
    Vector3 bodyHome;
    bool mouseAim = true;

    void Awake()
    {
        controller = GetComponent<CharacterController>();
        bodyHome = body.localPosition;
    }

    public void ResetFor(Vector3 position, float maxHealth)
    {
        if (!controller) controller = GetComponent<CharacterController>();
        controller.enabled = false;
        transform.SetPositionAndRotation(position, Quaternion.identity);
        controller.enabled = true;
        MaxHealth = Health = maxHealth;
        velocity = Vector3.zero;
        invulnerable = dashTimer = dashCooldown = 0f;
        gameObject.SetActive(true);
    }

    public void SetMaxHealth(float value)
    {
        Health += value - MaxHealth;
        MaxHealth = value;
    }

    public void Heal(float amount) => Health = Mathf.Min(MaxHealth, Health + amount);

    public bool Hurt(float amount)
    {
        if (invulnerable > 0f || Health <= 0f) return false;
        Health -= amount;
        invulnerable = 0.9f;
        flash = 1f;
        Sfx.Hurt();
        CameraShake.Kick(0.35f);
        if (Health <= 0f)
        {
            Health = 0f;
            died?.Invoke();
        }
        return true;
    }

    void Update()
    {
        invulnerable -= Time.deltaTime;
        dashCooldown -= Time.deltaTime;
        fireTimer -= Time.deltaTime;
        flash = Mathf.MoveTowards(flash, 0f, Time.deltaTime * 3f);
        if (flame) flame.intensity = 2.6f + Mathf.PerlinNoise(Time.time * 6f, 0.3f) * 0.8f;

        var k = Keyboard.current;
        var mouse = Mouse.current;
        var pad = Gamepad.current;

        Vector2 move = Vector2.zero;
        if (CanAct)
        {
            if (k != null)
                move = new Vector2((k.dKey.isPressed ? 1 : 0) - (k.aKey.isPressed ? 1 : 0), (k.wKey.isPressed ? 1 : 0) - (k.sKey.isPressed ? 1 : 0));
            if (pad != null) move += pad.leftStick.ReadValue();
            move = Vector2.ClampMagnitude(move, 1f);
        }

        bool shoot = false;
        if (CanAct)
        {
            if (mouse != null && mouse.delta.ReadValue().sqrMagnitude > 1f) mouseAim = true;
            if (pad != null && pad.rightStick.ReadValue().sqrMagnitude > 0.1f)
            {
                mouseAim = false;
                Vector2 r = pad.rightStick.ReadValue();
                aim = new Vector3(r.x, 0f, r.y).normalized;
                shoot |= r.sqrMagnitude > 0.4f;
            }
            if (mouseAim && mouse != null)
            {
                var ray = Camera.main.ScreenPointToRay(mouse.position.ReadValue());
                if (new Plane(Vector3.up, Vector3.up * 0.8f).Raycast(ray, out float d))
                {
                    Vector3 to = ray.GetPoint(d) - transform.position;
                    to.y = 0f;
                    if (to.sqrMagnitude > 0.05f) aim = to.normalized;
                    if (reticle) reticle.position = new Vector3(ray.GetPoint(d).x, 0.05f, ray.GetPoint(d).z);
                }
                shoot |= mouse.leftButton.isPressed;
            }
            if (!mouseAim && reticle) reticle.position = transform.position + aim * 3.5f + Vector3.up * 0.05f;
            if (pad != null) shoot |= pad.rightTrigger.isPressed;

            bool dash = (k != null && k.spaceKey.wasPressedThisFrame) || (pad != null && (pad.leftShoulder.wasPressedThisFrame || pad.buttonSouth.wasPressedThisFrame))
                        || (mouse != null && mouse.rightButton.wasPressedThisFrame);
            if (dash && dashCooldown <= 0f)
            {
                dashDir = move.sqrMagnitude > 0.05f ? new Vector3(move.x, 0f, move.y).normalized : aim;
                dashTimer = DashTime;
                dashCooldown = DashCooldown;
                invulnerable = Mathf.Max(invulnerable, DashTime + 0.05f);
                Sfx.Dash();
                Fx.Puff(transform.position + Vector3.up * 0.3f, 8);
            }
        }
        if (reticle) reticle.gameObject.SetActive(CanAct);

        Vector3 wish = new Vector3(move.x, 0f, move.y) * speed;
        velocity = Vector3.MoveTowards(velocity, wish, Time.deltaTime * 50f);
        Vector3 step = velocity;
        if (dashTimer > 0f)
        {
            dashTimer -= Time.deltaTime;
            step = dashDir * DashSpeed;
        }
        controller.Move(step * Time.deltaTime);
        Vector3 p = transform.position;
        Vector3 flat = new(p.x, 0f, p.z);
        if (flat.magnitude > ArenaRadius) flat = flat.normalized * ArenaRadius;
        if (Vector3.Distance(flat, p) > 0.001f)
        {
            controller.enabled = false;
            transform.position = flat;
            controller.enabled = true;
        }

        transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(aim), Time.deltaTime * 20f);
        float moving = Mathf.Clamp01(velocity.magnitude / speed);
        walk += Time.deltaTime * 13f * moving;
        body.localPosition = bodyHome + Vector3.up * Mathf.Abs(Mathf.Sin(walk)) * 0.1f * moving;
        body.localScale = Vector3.one * (1f + flash * 0.15f);
        body.gameObject.SetActive(invulnerable <= 0f || dashTimer > 0f || Mathf.Repeat(Time.time * 14f, 1f) > 0.35f);

        if (CanAct && shoot && fireTimer <= 0f)
        {
            fireTimer = 1f / fireRate;
            var spark = Instantiate(sparkTemplate, muzzle.position, Quaternion.LookRotation(aim));
            spark.gameObject.SetActive(true);
            spark.Launch(aim, damage, pierce);
            Sfx.Shoot();
        }
    }
}
