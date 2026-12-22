using UnityEngine;
using UnityEngine.InputSystem;

/// Keyboard, mouse and gamepad read in one place.
public static class Controls
{
    static Keyboard K => Keyboard.current;
    static Mouse M => Mouse.current;
    static Gamepad G => Gamepad.current;
    public static bool OnPad { get; private set; }
    public static bool Auto { get; set; }
    static bool running;
    static float rumble;

    public static void Tick(float dt)
    {
        var g = G;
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

    public static Vector2 Move
    {
        get
        {
            var v = Vector2.zero;
            if (K != null)
            {
                if (K.wKey.isPressed || K.upArrowKey.isPressed) v.y += 1f;
                if (K.sKey.isPressed || K.downArrowKey.isPressed) v.y -= 1f;
                if (K.dKey.isPressed || K.rightArrowKey.isPressed) v.x += 1f;
                if (K.aKey.isPressed || K.leftArrowKey.isPressed) v.x -= 1f;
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
            v += r * (r.magnitude * s * 1500f * dt);
        }
        if (Options.Invert) v.y = -v.y;
        return v;
    }

    public static bool Sprint
    {
        get
        {
            bool held = K?.leftShiftKey.isPressed == true || G?.leftStickButton.isPressed == true;
            if (!Options.Toggle) return held;
            if (K?.leftShiftKey.wasPressedThisFrame == true || G?.leftStickButton.wasPressedThisFrame == true) running = !running;
            if (Move.y < 0.1f) running = false;
            return running;
        }
    }

    public static bool Jump => K?.spaceKey.wasPressedThisFrame == true || G?.buttonSouth.wasPressedThisFrame == true;
    public static bool Fire => Auto || M?.leftButton.isPressed == true || G?.rightTrigger.isPressed == true;
    public static bool FireDown => Auto || M?.leftButton.wasPressedThisFrame == true || G?.rightTrigger.wasPressedThisFrame == true;
    public static bool Cancel => M?.rightButton.wasPressedThisFrame == true || G?.buttonEast.wasPressedThisFrame == true;
    public static bool Zoom => M?.rightButton.isPressed == true || G?.leftTrigger.isPressed == true;
    public static bool Reload => K?.rKey.wasPressedThisFrame == true || G?.buttonWest.wasPressedThisFrame == true;
    public static bool Use => K?.eKey.wasPressedThisFrame == true || G?.buttonWest.wasPressedThisFrame == true;
    public static bool Bomb => K?.gKey.wasPressedThisFrame == true || K?.qKey.wasPressedThisFrame == true || G?.leftShoulder.wasPressedThisFrame == true;
    public static bool Shove => K?.vKey.wasPressedThisFrame == true || G?.rightStickButton.wasPressedThisFrame == true;
    public static bool Pause => K?.escapeKey.wasPressedThisFrame == true || G?.startButton.wasPressedThisFrame == true;
    public static bool Back => K?.escapeKey.wasPressedThisFrame == true || G?.buttonEast.wasPressedThisFrame == true;
    public static bool Sheet => K?.tabKey.wasPressedThisFrame == true || G?.selectButton.wasPressedThisFrame == true;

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

    public static string Name(string key) => !OnPad ? key : key switch { "E" => "X", "SPACE" => "A", "G" => "LB", "R" => "X", "SHIFT" => "L3", "ESC" => "START", "TAB" => "VIEW", "CLICK" => "RT", "RIGHT CLICK" => "B", _ => key };
}
