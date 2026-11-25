// Hasta la Última Trucha – El río pasa de verde tóxico a turquesa limpio.
// Uso: ponlo en el plano del río (Rio_Agua). Asigna los dos materiales.
// Para probar: clic derecho en el componente > "Probar: sanar el río".
using System.Collections;
using UnityEngine;

public class RioQueSeSana : MonoBehaviour
{
    public Material aguaToxica;
    public Material aguaLimpia;
    [Tooltip("Segundos que tarda el agua en limpiarse")]
    public float duracion = 4f;
    [Tooltip("Partículas que se activan al sanar (brillos, truchas saltando)")]
    public ParticleSystem efectoSanado;
    public AudioSource sonidoSanado;

    Renderer rend;
    Material instancia;
    public bool EstaSano { get; private set; }

    void Awake()
    {
        rend = GetComponent<Renderer>();
        if (aguaToxica != null)
        {
            instancia = new Material(aguaToxica);
            rend.material = instancia;
        }
    }

    [ContextMenu("Probar: sanar el río")]
    public void Sanar()
    {
        if (EstaSano || instancia == null || aguaLimpia == null) return;
        EstaSano = true;
        StartCoroutine(Transicion());
        if (efectoSanado != null) efectoSanado.Play();
        if (sonidoSanado != null) sonidoSanado.Play();
    }

    /// Vuelve a dejar el agua tóxica (para repetir el nivel 10).
    public void Reiniciar()
    {
        StopAllCoroutines();
        EstaSano = false;
        if (instancia != null && aguaToxica != null) instancia.Lerp(aguaToxica, aguaToxica, 1f);
    }

    IEnumerator Transicion()
    {
        float t = 0f;
        while (t < 1f)
        {
            t += Time.deltaTime / Mathf.Max(0.01f, duracion);
            instancia.Lerp(aguaToxica, aguaLimpia, Mathf.SmoothStep(0f, 1f, t));
            yield return null;
        }
        instancia.Lerp(aguaToxica, aguaLimpia, 1f);
    }
}
