// Hasta la Última Trucha – Si la computadora va lenta, baja la calidad de a poquitos
// (primero la resolución, luego las sombras y el pasto) para que el juego siga fluido.
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

public class CalidadAutomatica : MonoBehaviour
{
    const float Minimo = 32f;      // cuadros por segundo
    int nivel, cuadros;
    float tiempo, gracia = 6f;

    void Update()
    {
        // solo mide mientras se juega, y perdona los primeros segundos de cada nivel
        if (Juego.I == null || !Juego.I.Jugando || (Interfaz.I != null && Interfaz.I.Ocupada)) { gracia = 5f; cuadros = 0; tiempo = 0f; return; }
        float dt = Time.unscaledDeltaTime;
        if (dt > 0.5f) return;     // cambió de pestaña o estaba cargando
        if (gracia > 0f) { gracia -= dt; return; }
        cuadros++; tiempo += dt;
        if (tiempo < 4f) return;
        if (cuadros / tiempo < Minimo && nivel < 3) Bajar(++nivel);
        cuadros = 0; tiempo = 0f;
    }

    void Bajar(int n)
    {
        gracia = 2f;
        UniversalRenderPipelineAsset u = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
        if (u != null)
        {
            u.renderScale = n == 1 ? 0.85f : n == 2 ? 0.72f : 0.6f;
            if (n >= 2) u.shadowDistance = 28f;
        }
        if (n >= 3)
        {
            if (Juego.I.sol != null) Juego.I.sol.shadows = LightShadows.None;
            PastoVivo p = FindAnyObjectByType<PastoVivo>();
            if (p != null) p.Aligerar();
        }
        Fusion.Alcance = n == 1 ? 0.9f : n == 2 ? 0.75f : 0.6f;
        Fusion.PonerDistancias();
        Debug.Log("Calidad automática: nivel " + n);
    }
}
