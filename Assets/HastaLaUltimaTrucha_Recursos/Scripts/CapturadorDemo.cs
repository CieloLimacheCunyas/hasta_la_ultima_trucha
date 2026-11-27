// Hasta la Última Trucha – Capturador de la demo (solo en el Editor).
// En Play, presiona F9: recorre los 20 niveles y guarda 4 fotos de cada uno
// en la carpeta "Capturas_Demo" (al lado de Assets). Presiona F9 otra vez para parar.
#if UNITY_EDITOR
using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;

public class CapturadorDemo : MonoBehaviour
{
    static CapturadorDemo yo;
    Coroutine rutina;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Montar()
    {
        if (yo != null) return;
        var go = new GameObject("CapturadorDemo");
        DontDestroyOnLoad(go);
        yo = go.AddComponent<CapturadorDemo>();
    }

    void Update()
    {
        if (Keyboard.current == null || !Keyboard.current.f9Key.wasPressedThisFrame) return;
        if (rutina != null) { StopCoroutine(rutina); rutina = null; Debug.Log("[Demo] Capturas detenidas."); return; }
        rutina = StartCoroutine(Capturar());
    }

    string carpeta;
    int escala = 1;

    void Foto(int n, string letra)
    {
        string ruta = Path.Combine(carpeta, "n" + n.ToString("00") + "_" + letra + ".png");
        ScreenCapture.CaptureScreenshot(ruta, escala);
    }

    IEnumerator Capturar()
    {
        carpeta = Path.Combine(Application.dataPath, "..", "Capturas_Demo");
        Directory.CreateDirectory(carpeta);
        escala = Screen.width < 1500 ? 2 : 1;
        Debug.Log("[Demo] Capturando 20 niveles en " + carpeta);

        for (int n = 1; n <= DatosJuego.TotalNiveles; n++)
        {
            Juego.I.IniciarNivel(n);
            yield return new WaitForSeconds(1.6f);
            Foto(n, "a");                                   // tarjeta "TU MISIÓN"
            yield return new WaitForSeconds(5.2f);
            Foto(n, "b");                                   // jugando, con el HUD

            var cam = Camera.main;
            var seguir = cam != null ? cam.GetComponent<CamaraSeguir>() : null;
            var jug = JugadorValeria.Instancia != null ? JugadorValeria.Instancia : FindAnyObjectByType<JugadorValeria>();
            if (cam != null && jug != null)
            {
                Vector3 pv = jug.transform.position;
                Transform obj = Juego.I.LugarObjetivo();
                Vector3 po = obj != null ? obj.position : pv + jug.transform.forward * 15f;
                if (seguir != null) seguir.enabled = false;

                // vista aérea: desde detrás de Valeria mirando hacia su objetivo
                Vector3 dir = po - pv; dir.y = 0;
                if (dir.sqrMagnitude < 1f) dir = jug.transform.forward;
                dir.Normalize();
                Vector3 medio = Vector3.Lerp(pv, po, 0.45f);
                cam.transform.position = pv - dir * 12f + Vector3.up * 9f;
                cam.transform.LookAt(medio + Vector3.up * 1f);
                yield return null; yield return new WaitForEndOfFrame();
                Foto(n, "c");
                yield return new WaitForSeconds(0.4f);

                // el lugar del objetivo, de cerca
                Vector3 lado = Vector3.Cross(Vector3.up, dir);
                cam.transform.position = po - dir * 7f + lado * 4f + Vector3.up * 4.5f;
                cam.transform.LookAt(po + Vector3.up * 1f);
                yield return null; yield return new WaitForEndOfFrame();
                Foto(n, "d");
                yield return new WaitForSeconds(0.4f);

                if (seguir != null) seguir.enabled = true;
            }
            Debug.Log("[Demo] Nivel " + n + " listo.");
        }
        Debug.Log("[Demo] ¡Listo! Fotos en " + carpeta);
        rutina = null;
        Juego.I.IrAlMenu();
    }
}
#endif
