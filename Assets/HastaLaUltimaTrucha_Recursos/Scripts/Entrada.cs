// Hasta la Última Trucha – Lee el teclado y el mouse.
// Funciona con el Input System nuevo (Unity 6) y con el antiguo.
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

public static class Entrada
{
#if ENABLE_INPUT_SYSTEM
    static Keyboard K => UnityEngine.InputSystem.Keyboard.current;
    static Mouse M => UnityEngine.InputSystem.Mouse.current;

    public static Vector2 Mover()
    {
        if (K == null) return Vector2.zero;
        float x = (K.dKey.isPressed || K.rightArrowKey.isPressed ? 1f : 0f) - (K.aKey.isPressed || K.leftArrowKey.isPressed ? 1f : 0f);
        float y = (K.wKey.isPressed || K.upArrowKey.isPressed ? 1f : 0f) - (K.sKey.isPressed || K.downArrowKey.isPressed ? 1f : 0f);
        return Vector2.ClampMagnitude(new Vector2(x, y), 1f);
    }
    public static bool Correr => K != null && (K.leftShiftKey.isPressed || K.rightShiftKey.isPressed);
    public static bool Saltar => K != null && K.spaceKey.wasPressedThisFrame;
    public static bool Subir => K != null && K.spaceKey.isPressed;
    public static bool Bajar => K != null && (K.cKey.isPressed || K.leftCtrlKey.isPressed);
    public static bool Interactuar => K != null && K.eKey.wasPressedThisFrame;
    public static bool CambiarDron => K != null && K.qKey.wasPressedThisFrame;
    public static bool Piedra => K != null && K.gKey.wasPressedThisFrame;
    public static bool Mapa => K != null && K.mKey.wasPressedThisFrame;
    public static bool Expediente => K != null && K.tabKey.wasPressedThisFrame;
#if UNITY_WEBGL && !UNITY_EDITOR
    // en el navegador, Ctrl + W cierra la pestaña: ahí solo se usa C
    public static bool Agachar => K != null && K.cKey.wasPressedThisFrame;
#else
    public static bool Agachar => K != null && (K.cKey.wasPressedThisFrame || K.leftCtrlKey.wasPressedThisFrame);
#endif
    public static bool Herramienta => K != null && K.fKey.isPressed;
    public static bool VerControles => K != null && K.hKey.wasPressedThisFrame;
    public static bool Arriba => K != null && (K.wKey.wasPressedThisFrame || K.upArrowKey.wasPressedThisFrame);
    public static bool Abajo => K != null && (K.sKey.wasPressedThisFrame || K.downArrowKey.wasPressedThisFrame);
    public static bool Aceptar => K != null && (K.enterKey.wasPressedThisFrame || K.spaceKey.wasPressedThisFrame);
    public static bool Pausa => K != null && (K.escapeKey.wasPressedThisFrame || K.pKey.wasPressedThisFrame);
    public static bool Girando => M != null && M.rightButton.isPressed;
    public static Vector2 MovimientoMouse => M != null ? M.delta.ReadValue() * 0.1f : Vector2.zero;
    public static float Rueda
    {
        get
        {
            if (M == null) return 0f;
            float s = M.scroll.ReadValue().y;
            return Mathf.Abs(s) > 5f ? s / 120f : s; // según la versión llega 120 o 1 por "clic"
        }
    }
#else
    public static Vector2 Mover()
    {
        return Vector2.ClampMagnitude(new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical")), 1f);
    }
    public static bool Correr => Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);
    public static bool Saltar => Input.GetKeyDown(KeyCode.Space);
    public static bool Subir => Input.GetKey(KeyCode.Space);
    public static bool Bajar => Input.GetKey(KeyCode.C) || Input.GetKey(KeyCode.LeftControl);
    public static bool Interactuar => Input.GetKeyDown(KeyCode.E);
    public static bool CambiarDron => Input.GetKeyDown(KeyCode.Q);
    public static bool Piedra => Input.GetKeyDown(KeyCode.G);
    public static bool Mapa => Input.GetKeyDown(KeyCode.M);
    public static bool Expediente => Input.GetKeyDown(KeyCode.Tab);
    public static bool Agachar => Input.GetKeyDown(KeyCode.C);
    public static bool Herramienta => Input.GetKey(KeyCode.F);
    public static bool VerControles => Input.GetKeyDown(KeyCode.H);
    public static bool Arriba => Input.GetKeyDown(KeyCode.W) || Input.GetKeyDown(KeyCode.UpArrow);
    public static bool Abajo => Input.GetKeyDown(KeyCode.S) || Input.GetKeyDown(KeyCode.DownArrow);
    public static bool Aceptar => Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.Space);
    public static bool Pausa => Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.P);
    public static bool Girando => Input.GetMouseButton(1);
    public static Vector2 MovimientoMouse => new Vector2(Input.GetAxis("Mouse X"), Input.GetAxis("Mouse Y"));
    public static float Rueda => Input.mouseScrollDelta.y;
#endif
}
