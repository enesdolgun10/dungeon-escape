using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

/// <summary>
/// Klavye girdilerini tek bir yerde toplar. Proje hem eski Input Manager hem de
/// yeni Input System ile derlenebilsin diye iki yol da desteklenir.
/// Kontroller (GDD 5.2): WASD / Oklar = hareket, E = etkileşim, ESC = duraklat, R = bölümü yeniden başlat.
/// </summary>
public static class GameInput
{
    public static bool Up => Held(KeyId.Up);
    public static bool Down => Held(KeyId.Down);
    public static bool Left => Held(KeyId.Left);
    public static bool Right => Held(KeyId.Right);

    public static bool UpPressed => Pressed(KeyId.Up);
    public static bool DownPressed => Pressed(KeyId.Down);
    public static bool LeftPressed => Pressed(KeyId.Left);
    public static bool RightPressed => Pressed(KeyId.Right);

    public static bool InteractPressed => Pressed(KeyId.Interact);
    public static bool PausePressed => Pressed(KeyId.Pause);
    public static bool RestartPressed => Pressed(KeyId.Restart);
    public static bool ConfirmPressed => Pressed(KeyId.Confirm);

    enum KeyId { Up, Down, Left, Right, Interact, Pause, Restart, Confirm }

#if ENABLE_INPUT_SYSTEM
    static bool Held(KeyId id)
    {
        var k = Keyboard.current;
        if (k == null) return false;
        switch (id)
        {
            case KeyId.Up: return k.wKey.isPressed || k.upArrowKey.isPressed;
            case KeyId.Down: return k.sKey.isPressed || k.downArrowKey.isPressed;
            case KeyId.Left: return k.aKey.isPressed || k.leftArrowKey.isPressed;
            case KeyId.Right: return k.dKey.isPressed || k.rightArrowKey.isPressed;
            case KeyId.Interact: return k.eKey.isPressed;
            case KeyId.Pause: return k.escapeKey.isPressed;
            case KeyId.Restart: return k.rKey.isPressed;
            case KeyId.Confirm: return k.enterKey.isPressed || k.numpadEnterKey.isPressed || k.spaceKey.isPressed;
        }
        return false;
    }

    static bool Pressed(KeyId id)
    {
        var k = Keyboard.current;
        if (k == null) return false;
        switch (id)
        {
            case KeyId.Up: return k.wKey.wasPressedThisFrame || k.upArrowKey.wasPressedThisFrame;
            case KeyId.Down: return k.sKey.wasPressedThisFrame || k.downArrowKey.wasPressedThisFrame;
            case KeyId.Left: return k.aKey.wasPressedThisFrame || k.leftArrowKey.wasPressedThisFrame;
            case KeyId.Right: return k.dKey.wasPressedThisFrame || k.rightArrowKey.wasPressedThisFrame;
            case KeyId.Interact: return k.eKey.wasPressedThisFrame;
            case KeyId.Pause: return k.escapeKey.wasPressedThisFrame;
            case KeyId.Restart: return k.rKey.wasPressedThisFrame;
            case KeyId.Confirm: return k.enterKey.wasPressedThisFrame || k.numpadEnterKey.wasPressedThisFrame || k.spaceKey.wasPressedThisFrame;
        }
        return false;
    }
#else
    static bool Held(KeyId id)
    {
        switch (id)
        {
            case KeyId.Up: return Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow);
            case KeyId.Down: return Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow);
            case KeyId.Left: return Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow);
            case KeyId.Right: return Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow);
            case KeyId.Interact: return Input.GetKey(KeyCode.E);
            case KeyId.Pause: return Input.GetKey(KeyCode.Escape);
            case KeyId.Restart: return Input.GetKey(KeyCode.R);
            case KeyId.Confirm: return Input.GetKey(KeyCode.Return) || Input.GetKey(KeyCode.KeypadEnter) || Input.GetKey(KeyCode.Space);
        }
        return false;
    }

    static bool Pressed(KeyId id)
    {
        switch (id)
        {
            case KeyId.Up: return Input.GetKeyDown(KeyCode.W) || Input.GetKeyDown(KeyCode.UpArrow);
            case KeyId.Down: return Input.GetKeyDown(KeyCode.S) || Input.GetKeyDown(KeyCode.DownArrow);
            case KeyId.Left: return Input.GetKeyDown(KeyCode.A) || Input.GetKeyDown(KeyCode.LeftArrow);
            case KeyId.Right: return Input.GetKeyDown(KeyCode.D) || Input.GetKeyDown(KeyCode.RightArrow);
            case KeyId.Interact: return Input.GetKeyDown(KeyCode.E);
            case KeyId.Pause: return Input.GetKeyDown(KeyCode.Escape);
            case KeyId.Restart: return Input.GetKeyDown(KeyCode.R);
            case KeyId.Confirm: return Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter) || Input.GetKeyDown(KeyCode.Space);
        }
        return false;
    }
#endif
}
