using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;

public enum Act { Forward, Back, Left, Right, Jump, Run, Use, Reload, Bomb, Shove, Sheet }

/// Keyboard, mouse and gamepad read in one place.
public static class Controls
{
    static readonly Key[] usual = { Key.W, Key.S, Key.A, Key.D, Key.Space, Key.LeftShift, Key.E, Key.R, Key.G, Key.V, Key.Tab };
    static readonly Key[] keys = Load();

    static Key[] Load()
    {
        var all = new Key[usual.Length];
        for (int i = 0; i < all.Length; i++)
        {
            var k = (Key)PlayerPrefs.GetInt("Wickwarden.Key." + (Act)i, (int)usual[i]);
            all[i] = Enum.IsDefined(typeof(Key), k) && k != Key.None ? k : usual[i];
        }
        return all;
    }

    static Keyboard K => Keyboard.current;
    static Mouse M => Mouse.current;
    static Gamepad G => Gamepad.current;
    public static bool OnPad { get; private set; }
    public static bool Auto { get; set; }
    /// The gamepad in use was unplugged or ran out of battery a moment ago.
    public static bool Lost { get; private set; }
    /// Lower when the sight passes over a Hollow, so a stick can stop on it.
    public static float Grip { get; set; } = 1f;
    static bool running;
    static float rumble;

    public static void Tick(float dt)
    {
        var g = G;
        Lost = OnPad && g == null;
        if (Lost) OnPad = false;
        if (g != null && (g.leftStick.ReadValue().sqrMagnitude > 0.2f || g.rightStick.ReadValue().sqrMagnitude > 0.2f || g.buttonSouth.isPressed || g.rightTrigger.isPressed)) OnPad = true;
        if (M != null && M.delta.ReadValue().sqrMagnitude > 4f || K != null && K.anyKey.isPressed) OnPad = false;
        if (rumble <= 0f) return;
        rumble -= dt;
        if (rumble <= 0f) g?.SetMotorSpeeds(0f, 0f);
    }

    public static void Rumble(float power, float time)
    {
        if (!OnPad || !Options.Rumble || G == null) return;
        G.SetMotorSpeeds(power * 0.6f, power);
        rumble = time;
    }

    public static void Still() { rumble = 0f; G?.ResetHaptics(); }

    static ButtonControl Of(Act a) => K?[keys[(int)a]];
    static bool Down(Act a, ButtonControl pad) => Of(a)?.wasPressedThisFrame == true || pad?.wasPressedThisFrame == true;
    static bool Held(Act a, ButtonControl other = null) => Of(a)?.isPressed == true || other?.isPressed == true;

    public static Vector2 Move
    {
        get
        {
            var v = Vector2.zero;
            if (K != null)
            {
                if (Held(Act.Forward, K.upArrowKey)) v.y += 1f;
                if (Held(Act.Back, K.downArrowKey)) v.y -= 1f;
                if (Held(Act.Right, K.rightArrowKey)) v.x += 1f;
                if (Held(Act.Left, K.leftArrowKey)) v.x -= 1f;
            }
            if (G != null) v += G.leftStick.ReadValue();
            return Vector2.ClampMagnitude(v, 1f);
        }
    }

    public static Vector2 Look(float dt)
    {
        float s = Mathf.Lerp(0.02f, 0.24f, Options.Look);
        var v = M != null ? M.delta.ReadValue() * s : Vector2.zero;
        if (G != null)
        {
            var r = G.rightStick.ReadValue();
            v += r * (r.magnitude * s * 1500f * dt * Grip);
        }
        if (Options.Invert) v.y = -v.y;
        return v;
    }

    public static bool Sprint
    {
        get
        {
            bool held = Held(Act.Run, G?.leftStickButton);
            if (!Options.Toggle) return held;
            if (Down(Act.Run, G?.leftStickButton)) running = !running;
            if (Move.y < 0.1f) running = false;
            return running;
        }
    }

    public static bool Jump => Down(Act.Jump, G?.buttonSouth);
    public static bool Fire => Auto || M?.leftButton.isPressed == true || G?.rightTrigger.isPressed == true;
    public static bool FireDown => Auto || M?.leftButton.wasPressedThisFrame == true || G?.rightTrigger.wasPressedThisFrame == true;
    public static bool Cancel => M?.rightButton.wasPressedThisFrame == true || G?.buttonEast.wasPressedThisFrame == true;
    public static bool Zoom => M?.rightButton.isPressed == true || G?.leftTrigger.isPressed == true;
    public static bool Reload => Down(Act.Reload, G?.buttonWest);
    public static bool Use => Down(Act.Use, G?.buttonWest);
    public static bool Bomb => Down(Act.Bomb, G?.leftShoulder) || Array.IndexOf(keys, Key.Q) < 0 && K?.qKey.wasPressedThisFrame == true;
    public static bool Shove => Down(Act.Shove, G?.rightStickButton);
    public static bool Pause => K?.escapeKey.wasPressedThisFrame == true || G?.startButton.wasPressedThisFrame == true;
    public static bool Back => K?.escapeKey.wasPressedThisFrame == true || G?.buttonEast.wasPressedThisFrame == true;
    public static bool Sheet => Down(Act.Sheet, G?.selectButton);

    public static int Wheel
    {
        get
        {
            float y = M != null ? M.scroll.ReadValue().y : 0f;
            if (G?.rightShoulder.wasPressedThisFrame == true || G?.buttonNorth.wasPressedThisFrame == true) return 1;
            return y > 0.01f ? -1 : y < -0.01f ? 1 : 0;
        }
    }

    public static int Number
    {
        get
        {
            if (K == null) return -1;
            for (int i = 0; i < 9; i++) if (K[Key.Digit1 + i].wasPressedThisFrame) return i;
            return -1;
        }
    }

    // ---- what they are called, and the keys somebody chose --------------------------------------------

    /// Texts name the usual key. This is what to press with what is in your hands now.
    public static string Name(string key) => OnPad
        ? key switch { "E" => "X", "SPACE" => "A", "G" => "LB", "V" => "R3", "CLICK" => "RT", "RIGHT CLICK" => "B", _ => key }
        : key switch { "E" => Name(Act.Use), "SPACE" => Name(Act.Jump), "G" => Name(Act.Bomb), "V" => Name(Act.Shove), "WASD" => Name(Act.Forward) + Name(Act.Left) + Name(Act.Back) + Name(Act.Right), _ => key };

    public static string Name(Act a)
    {
        var k = keys[(int)a];
        string s = k switch { Key.Space => "SPACE", Key.LeftCtrl or Key.RightCtrl => "CTRL", Key.LeftShift or Key.RightShift => "SHIFT", _ => K?[k].displayName };
        return string.IsNullOrEmpty(s) ? k.ToString().ToUpper() : s.ToUpper();
    }

    /// Two actions never share a key: the other one takes the key this one had.
    public static void Set(Act a, Key k)
    {
        int other = Array.IndexOf(keys, k);
        if (other >= 0) Put(other, keys[(int)a]);
        Put((int)a, k);
        PlayerPrefs.Save();
    }

    public static void Usual() { for (int i = 0; i < keys.Length; i++) Put(i, usual[i]); PlayerPrefs.Save(); }

    static void Put(int i, Key k) { keys[i] = k; PlayerPrefs.SetInt("Wickwarden.Key." + (Act)i, (int)k); }

    /// The key that went down in this frame, or none. Escape is always the way out.
    public static Key Pressed()
    {
        if (K == null || !K.anyKey.wasPressedThisFrame) return Key.None;
        foreach (var k in K.allKeys) if (k != null && k.wasPressedThisFrame && k.keyCode != Key.Escape) return k.keyCode;
        return Key.None;
    }
}
