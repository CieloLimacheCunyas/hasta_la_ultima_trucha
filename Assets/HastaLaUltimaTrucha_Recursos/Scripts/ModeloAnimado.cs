// Hasta la Última Trucha – Cambia el cuerpo de un personaje por un modelo con esqueleto
// (Resources/Modelos) y lo anima por código: respirar, caminar, correr, agacharse y escanear.
// Sirve para cualquier modelo en pose T con los huesos Hips, Spine, Chest, Neck, Head,
// Left/Right UpperArm, LowerArm, UpperLeg, LowerLeg y Foot.
using System.Collections.Generic;
using UnityEngine;

public class ModeloAnimado : MonoBehaviour
{
    class Hueso { public Transform t; public Quaternion pose; }
    readonly Dictionary<string, Hueso> huesos = new Dictionary<string, Hueso>();

    Transform cadera, pieI, pieD;
    Vector3 caderaBase;
    float sueloPie, fase, velocidad, escaneo, abajo, azar, giro, rumbo;
    Vector3 ultima;
    bool esValeria;
    SkinnedMeshRenderer cuerpo;

    /// Otros scripts (por ejemplo, agacharse) la usan para bajar el cuerpo.
    public bool Agachado { get; set; }

    /// Devuelve false si el modelo no existe: el personaje se queda con su cuerpo anterior.
    public static bool Poner(GameObject personaje, string modelo)
    {
        GameObject pref = Resources.Load<GameObject>("Modelos/" + modelo);
        if (pref == null || personaje == null || MundoVivo.I == null || personaje.GetComponent<ModeloAnimado>() != null) return false;

        AnimacionSimple vieja = personaje.GetComponentInChildren<AnimacionSimple>(true);
        if (vieja != null) vieja.enabled = false;
        foreach (MeshRenderer r in personaje.GetComponentsInChildren<MeshRenderer>(true))
            if (r.GetComponent<TextMesh>() == null && !r.name.StartsWith("Cono")) r.enabled = false;   // se quedan los avisos y la luz de visión

        GameObject g = Instantiate(pref, personaje.transform, false);
        g.name = "Modelo_" + modelo;
        Material mat = new Material(MundoVivo.I.Mat(Color.white, 0.12f));
        Texture2D tex = Resources.Load<Texture2D>("Modelos/" + modelo + "_color");
        if (tex != null) mat.SetTexture("_BaseMap", tex);
        foreach (Renderer r in g.GetComponentsInChildren<Renderer>(true))
        {
            Material[] ms = new Material[r.sharedMaterials.Length];
            for (int i = 0; i < ms.Length; i++) ms[i] = mat;
            r.sharedMaterials = ms;
        }
        personaje.AddComponent<ModeloAnimado>().Preparar(g.transform);
        return true;
    }

    // nombre del personaje en la escena → modelos posibles (usa el primero que exista)
    static readonly string[,] Vecinos =
    {
        { "Rosa", "rosa" }, { "Teodoro", "teodoro" }, { "Remy", "remy" }, { "Marco", "marco" }, { "Juanita", "juanita" },
        { "Tuerto", "tuerto" }, { "Maruja", "maruja,rosa" }, { "Hilario", "hilario,aldeano" }, { "Lucho", "lucho,aldeano" },
        { "Fiscal", "fiscal" }, { "Juvall", "juvall" }, { "Encapuchado", "encapuchado" },
        { "Aldean", "aldeano" }, { "aldeano", "aldeano" },
    };

    /// Cambia a todos los vecinos del valle. Quien no tenga modelo nuevo se queda como estaba.
    public static void PonerVecinos()
    {
        foreach (AnimacionSimple a in FindObjectsByType<AnimacionSimple>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (a.GetComponentInParent<ModeloAnimado>(true) != null) continue;
            bool persona = false;
            foreach (Transform t in a.GetComponentsInChildren<Transform>(true)) if (t.name == "Pierna_D") { persona = true; break; }
            if (!persona) continue;
            string nombre = "";
            for (Transform t = a.transform; t != null && t.name != "Zonas_del_Valle"; t = t.parent) nombre += t.name + "/";
            bool puesto = false;
            for (int i = 0; i < Vecinos.GetLength(0) && !puesto; i++)
            {
                if (!nombre.Contains(Vecinos[i, 0])) continue;
                foreach (string m in Vecinos[i, 1].Split(',')) if (Poner(a.gameObject, m)) { puesto = true; break; }
                break;
            }
        }
    }

    void Preparar(Transform modelo)
    {
        VolverAPoseT(modelo);
        cuerpo = modelo.GetComponentInChildren<SkinnedMeshRenderer>(true);
        Quaternion inv = Quaternion.Inverse(transform.rotation);
        foreach (Transform t in modelo.GetComponentsInChildren<Transform>(true))
            huesos[t.name] = new Hueso { t = t, pose = inv * t.rotation };
        cadera = T("Hips"); pieI = T("LeftFoot"); pieD = T("RightFoot");
        if (cadera == null || pieI == null || pieD == null)
        {
            enabled = false;
            Debug.LogWarning("ModeloAnimado: a " + modelo.name + " le faltan huesos.");
            return;
        }
        caderaBase = transform.InverseTransformPoint(cadera.position);
        sueloPie = transform.InverseTransformPoint(pieI.position).y;
        esValeria = GetComponent<JugadorValeria>() != null;
        ultima = transform.position; rumbo = transform.eulerAngles.y;
        azar = Random.value * 10f;
    }

    /// El modelo puede llegar exportado en otra pose (por ejemplo, agachado).
    /// La malla recuerda dónde estaba cada hueso al crearla: se vuelve a esa pose.
    static void VolverAPoseT(Transform modelo)
    {
        var destino = new Dictionary<Transform, Matrix4x4>();
        foreach (SkinnedMeshRenderer r in modelo.GetComponentsInChildren<SkinnedMeshRenderer>(true))
        {
            Matrix4x4[] b = r.sharedMesh.bindposes;
            for (int i = 0; i < r.bones.Length && i < b.Length; i++)
                if (r.bones[i] != null) destino[r.bones[i]] = r.transform.localToWorldMatrix * b[i].inverse;
        }
        // primero los padres: GetComponentsInChildren ya los da en ese orden
        foreach (Transform t in modelo.GetComponentsInChildren<Transform>(true))
            if (destino.TryGetValue(t, out Matrix4x4 m)) t.SetPositionAndRotation(m.GetColumn(3), m.rotation);
    }

    Transform T(string n) => huesos.TryGetValue(n, out Hueso h) ? h.t : null;
    static Quaternion X(float a) => Quaternion.Euler(a, 0f, 0f);
    static Quaternion Y(float a) => Quaternion.Euler(0f, a, 0f);
    static Quaternion Z(float a) => Quaternion.Euler(0f, 0f, a);

    /// Orienta un hueso con un giro medido desde la pose T, en los ejes del personaje.
    void Girar(string n, Quaternion q)
    {
        if (huesos.TryGetValue(n, out Hueso h)) h.t.rotation = transform.rotation * q * h.pose;
    }

    void LateUpdate()
    {
        float dt = Time.deltaTime;
        if (dt <= 0f) return;
        Vector3 d = transform.position - ultima; d.y = 0f;
        ultima = transform.position;
        velocidad = Mathf.Lerp(velocidad, Mathf.Min(d.magnitude / dt, 10f), dt * 10f);
        float g = Mathf.DeltaAngle(rumbo, transform.eulerAngles.y) / dt;
        rumbo = transform.eulerAngles.y;
        giro = Mathf.Lerp(giro, Mathf.Clamp(g / 60f, -6f, 6f), dt * 6f);
        bool mira = esValeria && Entrada.Herramienta && Juego.I != null && Juego.I.Jugando;
        escaneo = Mathf.MoveTowards(escaneo, mira ? 1f : 0f, dt * 5f);
        abajo = Mathf.MoveTowards(abajo, Agachado ? 1f : 0f, dt * 4f);
        // cada ciclo son dos pasos: más largos mientras más rápido va
        if (cuerpo != null && !cuerpo.isVisible) return;   // nadie lo está viendo: no gasta tiempo en animarse
        fase += velocidad / Mathf.Lerp(1.3f, 2.9f, velocidad / 8f) * Mathf.PI * 2f * dt;
        Posar(velocidad, fase, escaneo, abajo);
    }

    public void Posar(float vel, float f, float escanea, float bajo)
    {
        float anda = Mathf.Clamp01(vel / 1.2f), corre = Mathf.Clamp01((vel - 2.5f) / 4f), t = Time.time + azar;
        float s = Mathf.Sin(f), c = Mathf.Cos(f);
        float aire = Mathf.Sin(t * 1.9f) * (1f - anda);

        // tronco
        Quaternion qCadera = X(corre * 8f + bajo * 14f) * Y(s * 6f * anda) * Z(-giro * anda);
        Quaternion qPecho = X(corre * 13f + bajo * 30f + aire * 0.8f + escanea * 4f) * Y(-s * 8f * anda) * Z(-giro * anda);
        Girar("Hips", qCadera);
        Girar("Spine", Quaternion.Slerp(qCadera, qPecho, 0.5f));
        Girar("Chest", qPecho);
        Girar("Neck", X(corre * 6f + bajo * 8f + escanea * 10f));
        Girar("Head", X(corre * 2f - aire * 0.6f + escanea * 18f) * Y(Mathf.Sin(t * 0.45f) * 9f * (1f - anda) * (1f - escanea)));

        Pierna("Left", s, c, anda, corre, bajo);
        Pierna("Right", -s, -c, anda, corre, bajo);
        Brazo("Left", 1f, -s, anda, corre, escanea, aire, qPecho);
        Brazo("Right", -1f, s, anda, corre, escanea, aire, qPecho);

        // la cola de caballo se queda atrás cuando corre y rebota con los pasos
        float cola = anda * 8f + corre * 22f + Mathf.Sin(f * 2f) * 7f * anda + aire;
        Girar("Cola1", qPecho * X(cola * 0.6f) * Z(giro * 2f + s * 5f * anda));
        Girar("Cola2", qPecho * X(cola) * Z(giro * 3.5f + s * 8f * anda));

        // el pie más bajo siempre toca el suelo; al correr hay un pequeño vuelo
        cadera.position = transform.TransformPoint(caderaBase);
        float masBajo = Mathf.Min(transform.InverseTransformPoint(pieI.position).y, transform.InverseTransformPoint(pieD.position).y);
        float vuelo = Mathf.Abs(c) * 0.07f * corre;
        cadera.position = transform.TransformPoint(caderaBase + Vector3.up * (sueloPie - masBajo + vuelo));
    }

    void Pierna(string lado, float s, float c, float anda, float corre, float bajo)
    {
        float muslo = s * Mathf.Lerp(24f, 36f, corre) * anda + corre * 10f + bajo * 62f;
        float rodilla = (Mathf.Max(0f, c) * Mathf.Lerp(42f, 92f, corre) + 6f) * anda + corre * 8f + bajo * 98f;
        Girar(lado + "UpperLeg", X(-muslo));
        Girar(lado + "LowerLeg", X(rodilla - muslo));
        float pie = Mathf.Max(0f, c) * Mathf.Lerp(16f, 40f, corre) * anda - Mathf.Max(0f, s) * 12f * anda;
        Girar(lado + "Foot", X(pie));
        Girar(lado + "Toes", X(pie * 0.5f));
    }

    void Brazo(string lado, float signo, float s, float anda, float corre, float escanea, float aire, Quaternion q)
    {
        float sube = s * Mathf.Lerp(22f, 46f, corre) * anda;
        float codo = Mathf.Lerp(Mathf.Lerp(12f, 22f, anda), 82f, corre);
        sube = Mathf.Lerp(sube, 24f, escanea); codo = Mathf.Lerp(codo, 78f, escanea);
        Quaternion abre = Z(signo * (78f - aire * 1.2f - corre * 6f));
        Quaternion ante = q * X(-sube - codo) * Y(signo * escanea * 22f) * abre;
        Girar(lado + "Shoulder", q);
        Girar(lado + "UpperArm", q * X(-sube) * abre);
        Girar(lado + "LowerArm", ante);
        Girar(lado + "Hand", ante);
    }
}
