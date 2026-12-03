// Hasta la Última Trucha – Piedra que lanza Valeria [G].
// Al caer hace ruido: los vigías cercanos van a mirar y dejan libre el camino.
using UnityEngine;

public class PiedraDistraccion : MonoBehaviour
{
    public const float AlcanceRuido = 16f;
    AudioClip golpe;
    bool sono;

    public static void Lanzar(Transform quien, Vector3 direccion, AudioClip golpe)
    {
        GameObject g = new GameObject("Piedra_Distraccion");
        g.transform.position = quien.position + Vector3.up * 1.5f + direccion * 0.6f;
        g.transform.localScale = Vector3.one * 0.14f;
        g.AddComponent<MeshFilter>().sharedMesh = Formas.Bulto(1, 0.2f, 3);
        if (MundoVivo.I != null) g.AddComponent<MeshRenderer>().sharedMaterial = MundoVivo.I.Mat(new Color(0.55f, 0.53f, 0.5f), 0.2f);
        SphereCollider s = g.AddComponent<SphereCollider>();
        s.radius = 0.7f;
        foreach (Collider c in quien.GetComponentsInChildren<Collider>()) Physics.IgnoreCollision(s, c);
        Rigidbody r = g.AddComponent<Rigidbody>();
        r.mass = 0.4f;
        r.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
        r.linearVelocity = direccion * 11f + Vector3.up * 5.5f;
        r.angularVelocity = Random.insideUnitSphere * 12f;
        g.AddComponent<PiedraDistraccion>().golpe = golpe;
        Destroy(g, 8f);
    }

    void OnCollisionEnter(Collision c)
    {
        if (sono) return;
        sono = true;
        if (golpe != null) AudioSource.PlayClipAtPoint(golpe, transform.position, 1f);
        int oyeron = 0;
        foreach (GuardiaVigia v in GuardiaVigia.Todos)
            if (v != null && v.OirRuido(transform.position, AlcanceRuido)) oyeron++;
        if (oyeron > 0 && Interfaz.I != null) Interfaz.I.Aviso(oyeron == 1 ? "Un vigía fue a ver qué sonó" : oyeron + " vigías fueron a ver qué sonó", UIFabrica.Turquesa);
    }
}
