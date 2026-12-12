using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

// Работает и со старой, и с новой системой ввода Unity
public static class Controls
{
#if ENABLE_INPUT_SYSTEM
    static bool K(Key k) => Keyboard.current != null && Keyboard.current[k].isPressed;
    static bool Down(Key k) => Keyboard.current != null && Keyboard.current[k].wasPressedThisFrame;

    public static Vector2 Move => new Vector2((K(Key.D) ? 1 : 0) - (K(Key.A) ? 1 : 0), (K(Key.W) ? 1 : 0) - (K(Key.S) ? 1 : 0));
    public static Vector2 Look => Mouse.current != null ? Mouse.current.delta.ReadValue() * 0.1f : Vector2.zero;
    public static bool Attack => Mouse.current != null && Mouse.current.leftButton.isPressed;
    public static bool Run => K(Key.LeftShift);
    public static bool Jump => Down(Key.Space);
    public static bool Pause => Down(Key.Escape);
    public static bool NextWeapon => Down(Key.Q);
    public static bool Camera => Down(Key.V);
    public static bool Dash => Down(Key.LeftAlt);
    public static bool Inventory => Down(Key.E);
    public static bool Voice => Down(Key.M);
    public static bool Skill1 => Down(Key.Digit1);
    public static bool Skill2 => Down(Key.Digit2);
    public static bool Skill3 => Down(Key.Digit3);
    public static bool Skill4 => Down(Key.Digit4);
    public static bool Ultimate => Down(Key.R);
    public static bool Potion => Down(Key.F);
#else
    public static Vector2 Move => new Vector2((Input.GetKey(KeyCode.D) ? 1 : 0) - (Input.GetKey(KeyCode.A) ? 1 : 0), (Input.GetKey(KeyCode.W) ? 1 : 0) - (Input.GetKey(KeyCode.S) ? 1 : 0));
    public static Vector2 Look => new Vector2(Input.GetAxisRaw("Mouse X"), Input.GetAxisRaw("Mouse Y"));
    public static bool Attack => Input.GetMouseButton(0);
    public static bool Run => Input.GetKey(KeyCode.LeftShift);
    public static bool Jump => Input.GetKeyDown(KeyCode.Space);
    public static bool Pause => Input.GetKeyDown(KeyCode.Escape);
    public static bool NextWeapon => Input.GetKeyDown(KeyCode.Q);
    public static bool Camera => Input.GetKeyDown(KeyCode.V);
    public static bool Dash => Input.GetKeyDown(KeyCode.LeftAlt);
    public static bool Inventory => Input.GetKeyDown(KeyCode.E);
    public static bool Voice => Input.GetKeyDown(KeyCode.M);
    public static bool Skill1 => Input.GetKeyDown(KeyCode.Alpha1);
    public static bool Skill2 => Input.GetKeyDown(KeyCode.Alpha2);
    public static bool Skill3 => Input.GetKeyDown(KeyCode.Alpha3);
    public static bool Skill4 => Input.GetKeyDown(KeyCode.Alpha4);
    public static bool Ultimate => Input.GetKeyDown(KeyCode.R);
    public static bool Potion => Input.GetKeyDown(KeyCode.F);
#endif
}
