// Hace que la textura del agua se mueva como si el río corriera.
// Ponlo en el plano del río junto a RioQueSeSana.
using UnityEngine;

public class MovimientoAgua : MonoBehaviour
{
    public Vector2 velocidad = new Vector2(0f, 0.04f);
    public Vector2 velocidadOndas = new Vector2(0.02f, 0.03f);
    Renderer rend;
    Vector2 offset, offsetOndas;

    void Start() { rend = GetComponent<Renderer>(); }

    void LateUpdate()
    {
        if (rend == null) return;
        offset += velocidad * Time.deltaTime;
        offsetOndas += velocidadOndas * Time.deltaTime;
        Material m = rend.material;
        if (m.HasProperty("_BaseMap")) m.SetTextureOffset("_BaseMap", offset);
        if (m.HasProperty("_BumpMap")) m.SetTextureOffset("_BumpMap", offsetOndas);
    }
}
