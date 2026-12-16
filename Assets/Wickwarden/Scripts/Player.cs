using System;
using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(CharacterController))]
public class Player : MonoBehaviour
{
    public Transform head;
    public float walkSpeed = 4.6f, sprintSpeed = 7.4f, jumpSpeed = 5.2f, gravity = 18f, lookSpeed = 0.11f, padLookSpeed = 160f;

    public float Health { get; private set; }
    public float MaxHealth { get; private set; } = 100f;
    public float Stamina { get; private set; }
    public float MaxStamina { get; private set; } = 100f;
    public bool Alive => Health > 0f;
    public bool Moving { get; private set; }
    public bool Sprinting { get; private set; }
    public float Hurt { get; private set; }
    public bool InputEnabled { get; set; }
    public bool God { get; set; }
    public Action died;

    CharacterController controller;
    CharacterController body => controller ? controller : controller = GetComponent<CharacterController>();
    float pitch, yaw, vertical, staminaDelay, stepPhase, guard;
    Vector3 push;

    public void Spawn(Vector3 at, float facing, float maxHealth, float maxStamina)
    {
        body.enabled = false;
        at.y = Waves.Height(at.x, at.z) + 0.1f;
        transform.position = at;
        body.enabled = true;
        yaw = facing;
        pitch = 0f;
        vertical = 0f;
        push = Vector3.zero;
        MaxHealth = maxHealth;
        MaxStamina = maxStamina;
        Health = maxHealth;
        Stamina = maxStamina;
        Hurt = 0f;
        Apply();
    }

    public void SetMax(float maxHealth, float maxStamina)
    {
        Health += maxHealth - MaxHealth;
        Stamina += maxStamina - MaxStamina;
        MaxHealth = maxHealth;
        MaxStamina = maxStamina;
    }

    public void HealFull() => Health = MaxHealth;

    public void Heal(float amount) => Health = Mathf.Min(MaxHealth, Health + amount);

    public void Look(float newYaw, float newPitch)
    {
        yaw = newYaw;
        pitch = newPitch;
        Apply();
    }

    public bool Spend(float stamina)
    {
        if (Stamina < stamina) return false;
        Stamina -= stamina;
        staminaDelay = 0.8f;
        return true;
    }

    public void Damage(float amount, Vector3 from, bool continuous = false)
    {
        if (!Alive || God || (!continuous && Time.time < guard)) return;
        if (!continuous) guard = Time.time + 0.5f;
        Health = Mathf.Max(0f, Health - amount);
        Hurt = continuous ? Mathf.Max(Hurt, 0.5f) : 1f;
        Vector3 away = transform.position - from;
        away.y = 0f;
        push += away.normalized * Mathf.Min(6f, amount * 0.35f);
        if (!continuous)
        {
            Sfx.Hurt();
            ViewShake.Kick(0.35f);
        }
        if (!Alive) died?.Invoke();
    }

    void Apply()
    {
        transform.rotation = Quaternion.Euler(0f, yaw, 0f);
        head.localRotation = Quaternion.Euler(pitch, 0f, 0f);
    }

    void Update()
    {
        Hurt = Mathf.MoveTowards(Hurt, 0f, Time.deltaTime * 1.6f);
        if (!InputEnabled || !Alive)
        {
            Moving = Sprinting = false;
            return;
        }
        var k = Keyboard.current;
        var m = Mouse.current;
        var pad = Gamepad.current;

        Vector2 look = m != null ? m.delta.ReadValue() * lookSpeed : Vector2.zero;
        if (pad != null) look += pad.rightStick.ReadValue() * padLookSpeed * Time.deltaTime;
        yaw += look.x;
        pitch = Mathf.Clamp(pitch - look.y, -85f, 85f);
        Apply();

        Vector2 move = Vector2.zero;
        if (k != null)
        {
            if (k.wKey.isPressed) move.y += 1f;
            if (k.sKey.isPressed) move.y -= 1f;
            if (k.dKey.isPressed) move.x += 1f;
            if (k.aKey.isPressed) move.x -= 1f;
        }
        if (pad != null) move += pad.leftStick.ReadValue();
        move = Vector2.ClampMagnitude(move, 1f);
        bool wantSprint = (k != null && k.leftShiftKey.isPressed) || (pad != null && pad.leftStickButton.isPressed);
        Moving = move.sqrMagnitude > 0.01f;
        Sprinting = wantSprint && Moving && move.y > 0.1f && Stamina > 1f;

        if (Sprinting)
        {
            Stamina = Mathf.Max(0f, Stamina - 22f * Time.deltaTime);
            staminaDelay = 0.6f;
        }
        else if ((staminaDelay -= Time.deltaTime) <= 0f) Stamina = Mathf.Min(MaxStamina, Stamina + 30f * Time.deltaTime);

        float speed = Sprinting ? sprintSpeed : walkSpeed;
        Vector3 planar = (transform.right * move.x + transform.forward * move.y) * speed;

        if (body.isGrounded)
        {
            vertical = -2f;
            bool jump = (k != null && k.spaceKey.wasPressedThisFrame) || (pad != null && pad.buttonSouth.wasPressedThisFrame);
            if (jump && Spend(12f)) vertical = jumpSpeed;
        }
        vertical -= gravity * Time.deltaTime;
        push = Vector3.MoveTowards(push, Vector3.zero, Time.deltaTime * 14f);
        body.Move((planar + push + Vector3.up * vertical) * Time.deltaTime);

        Vector3 p = transform.position;
        float r = new Vector2(p.x, p.z).magnitude;
        if (r > Waves.WorldRadius - 6f)
        {
            Vector3 back = new Vector3(p.x, 0f, p.z).normalized * (r - (Waves.WorldRadius - 6f));
            body.Move(-back);
        }

        if (Moving && body.isGrounded)
        {
            stepPhase += Time.deltaTime * (Sprinting ? 2.3f : 1.7f);
            if (stepPhase >= 1f)
            {
                stepPhase -= 1f;
                Sfx.Step();
            }
        }
    }
}
