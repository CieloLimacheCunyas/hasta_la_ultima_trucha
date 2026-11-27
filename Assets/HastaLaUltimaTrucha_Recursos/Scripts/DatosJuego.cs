// Hasta la Última Trucha – Datos del juego: objetivos, preguntas, diálogos por nivel,
// entrevista de radio, pruebas de la audiencia, finales y logros.
using System.Collections.Generic;
using UnityEngine;

public class Objetivo
{
    public string texto;
    public string tipo;           // hablar, pista, ficha, escanear, muestra, foto, sanar, atrapar, dron, entrevista, audiencia
    public int necesarios = 1;
    public int hechos;
    public bool opcional;
    public readonly List<string> claves = new List<string>();
    public readonly List<Transform> lugares = new List<Transform>();
    readonly HashSet<string> vistos = new HashSet<string>();

    public bool Completo => hechos >= necesarios;

    public Objetivo(string tipo, string texto, int necesarios = 1, bool opcional = false)
    {
        this.tipo = tipo; this.texto = texto; this.necesarios = necesarios; this.opcional = opcional;
    }

    /// Explicación corta de CÓMO cumplir el objetivo (sale debajo, en el panel).
    public string pista = "";
    public Objetivo Pista(string texto) { pista = texto; return this; }

    public Objetivo Lugar(string clave, Transform lugar)
    {
        claves.Add(clave);
        lugares.Add(lugar);
        return this;
    }

    /// Devuelve true si este evento avanzó el objetivo.
    public bool Recibir(string tipoEvento, string detalle)
    {
        if (Completo || tipoEvento != tipo) return false;
        int i = -1;
        if (claves.Count > 0)
        {
            for (int k = 0; k < claves.Count; k++)
                if (!string.IsNullOrEmpty(claves[k]) && detalle.Contains(claves[k])) { i = k; break; }
            if (i < 0) return false;
        }
        string marca = i >= 0 ? claves[i] : detalle;
        if (vistos.Contains(marca)) return false;
        vistos.Add(marca);
        hechos++;
        if (i >= 0) lugares[i] = null;   // ya no hay que ir ahí
        return true;
    }

    /// El lugar pendiente más cercano a 'desde'.
    public Transform LugarPendiente(Vector3 desde)
    {
        Transform mejor = null; float d = Mathf.Infinity;
        foreach (Transform t in lugares)
        {
            if (t == null || !t.gameObject.activeInHierarchy) continue;
            float x = (t.position - desde).sqrMagnitude;
            if (x < d) { d = x; mejor = t; }
        }
        return mejor;
    }
}

public class Pregunta
{
    public string texto;
    public string[] opciones;
    public int correcta;
    public string explicacion;
    public Pregunta(string texto, string[] opciones, int correcta, string explicacion)
    { this.texto = texto; this.opciones = opciones; this.correcta = correcta; this.explicacion = explicacion; }
}

public class RespuestaRadio
{
    public string texto; public int confianza;
    public RespuestaRadio(string t, int c) { texto = t; confianza = c; }
}

public class PreguntaRadio
{
    public string texto; public RespuestaRadio[] respuestas;
    public PreguntaRadio(string t, params RespuestaRadio[] r) { texto = t; respuestas = r; }
}

public class Prueba
{
    public string id, nombre, descripcion; public bool verdadera;
    public Prueba(string id, string nombre, string descripcion, bool verdadera)
    { this.id = id; this.nombre = nombre; this.descripcion = descripcion; this.verdadera = verdadera; }
}

public static class DatosJuego
{
    public static readonly string[] NombresNiveles =
    {
        "", "Llegada", "La piscigranja", "El ladrón de muestras", "El río enfermo", "Bajo el agua",
        "La voz del pueblo", "El bosque de los vigías", "El campamento", "La gran huida", "La última trucha"
    };

    /// Lo que tienes que hacer en cada nivel (sale 5 segundos al empezar).
    public static readonly string[] Misiones =
    {
        "",
        "Llegas a Pariahuanca. Habla con Mama Rosa y Taita Teodoro para saber qué le pasó al río.",
        "Ve a la piscigranja. Habla con el Ing. Remy y escanea los 4 estanques con Chalwa. Un encapuchado ronda: ¡no dejes que te vea!",
        "¡Un encapuchado robó tus muestras! Sigue sus huellas verdes, corre con Shift y atrápalo cuando se canse.",
        "Toma 3 muestras del río. Recarga tu traje en las estaciones azules y esquiva a los 2 encapuchados.",
        "Maneja a Chalwa y encuentra la tubería escondida. Tómale una foto como prueba.",
        "Escucha al pueblo y responde la entrevista con la verdad. Un espía te vigila: no te dejes atrapar.",
        "Entra al bosque de noche y encuentra a Marco sin que los vigías te vean.",
        "Entra al campamento y fotografía las 3 pruebas. Esquiva la luz de los vigías y escóndete en los arbustos con flores.",
        "¡Te descubrieron! Escapa al bosque antes de que se acabe el tiempo.",
        "Sana el río paso a paso (¡cuidado con los saboteadores!) y presenta tus pruebas a la fiscal.",
    };

    public static readonly string[] Capitulos =
    {
        "", "Capítulo 1 · La Herida", "Capítulo 1 · La Herida", "Capítulo 1 · La Herida",
        "Capítulo 2 · El rastro del veneno", "Capítulo 2 · El rastro del veneno", "Capítulo 2 · El rastro del veneno",
        "Capítulo 3 · El Fantasma de la Mina", "Capítulo 3 · El Fantasma de la Mina", "Capítulo 3 · El Fantasma de la Mina",
        "Capítulo 4 · Sanar el río"
    };

    // ---------- Nivel 2: el escáner ----------
    public static readonly Pregunta[] PreguntasEscaner =
    {
        new Pregunta("El analizador detecta una sustancia en el agua que huele a almendras amargas. ¿Qué es?",
            new[] { "Cianuro", "Cloro de piscina", "Sal de mesa" }, 0,
            "El cianuro tiene un olor a almendras amargas y es muy tóxico incluso en cantidades pequeñísimas."),
        new Pregunta("En el sedimento hay restos de cianuro. ¿De dónde suele venir en un río de montaña?",
            new[] { "De los fertilizantes de las paltas", "De la minería de oro", "De la lluvia ácida" }, 1,
            "La minería usa cianuro para separar el oro de la roca. Si se vierte al río, lo envenena."),
        new Pregunta("Las truchas muertas tienen las branquias rojo brillante. ¿Qué les pasó?",
            new[] { "Se murieron de frío", "Comieron demasiado", "El cianuro no las dejó usar el oxígeno" }, 2,
            "El cianuro impide que las células usen el oxígeno: el pez se asfixia aunque haya oxígeno en el agua."),
        new Pregunta("¡En el estanque 4 las truchas siguen vivas! Se llena con agua de un manantial, no del río. ¿Por qué se salvaron?",
            new[] { "Porque su agua no viene del río envenenado", "Porque son truchas más fuertes", "Porque comen otra comida" }, 0,
            "El manantial no recibe agua del río. Si solo murieron las truchas que usan agua del río, el veneno llegó por el río."),
    };

    // ---------- Nivel 6: entrevista en la radio ----------
    public static readonly PreguntaRadio[] Entrevista =
    {
        new PreguntaRadio("Doctora, la gente pregunta: ¿se puede tomar el agua del río?",
            new RespuestaRadio("No. Hasta nuevo aviso, nadie debe tomarla ni usarla para regar.", 25),
            new RespuestaRadio("Si la hierven, no pasa nada.", -15),
            new RespuestaRadio("No sé, pregúntenle a otro.", -5)),
        new PreguntaRadio("¿Quién tiene la culpa de lo que pasó?",
            new RespuestaRadio("Seguro fueron los del pueblo de al lado.", -20),
            new RespuestaRadio("Seguimos investigando: las pruebas nos llevarán al responsable.", 25),
            new RespuestaRadio("Nadie, fue un accidente de la naturaleza.", -10)),
        new PreguntaRadio("¿Qué hacemos con los peces muertos?",
            new RespuestaRadio("Se pueden vender si se cocinan bien.", -20),
            new RespuestaRadio("Tírenlos de vuelta al río.", -15),
            new RespuestaRadio("No los coman ni los toquen sin guantes; hay que enterrarlos lejos del río.", 25)),
        new PreguntaRadio("Última pregunta: ¿hay esperanza para el Yuracyacu?",
            new RespuestaRadio("Sí, si actuamos juntos: denunciar ante la OEFA y la ANA y recuperar las orillas con plantas.", 25),
            new RespuestaRadio("No, el río está perdido para siempre.", -10),
            new RespuestaRadio("Eso le toca solo al gobierno.", -5)),
    };

    // ---------- Nivel 10: pruebas para la audiencia ----------
    public static readonly Prueba[] Pruebas =
    {
        new Prueba("pista_bidones", "Fotos de los bidones", "Bidones de cianuro de sodio en el campamento minero.", true),
        new Prueba("pista_tuberia", "Foto de la tubería", "La tubería que lleva el agua de la poza de cianuro al río.", true),
        new Prueba("pista_libro_cuentas", "Libro de cuentas", "Pagos del Consorcio Villap al Lic. Rodrigo Juvall.", true),
        new Prueba("rumor", "Rumor de la plaza", "Alguien dijo que fue un vecino envidioso.", false),
        new Prueba("trucha_sana", "Foto de una trucha sana", "Una trucha de otro río, sin relación con el caso.", false),
        new Prueba("carta", "Carta anónima", "Una carta sin firma que acusa a la radio.", false),
    };

    public static readonly string[] Finales =
    {
        "RÍO SANADO",
        "JUSTICIA A MEDIAS",
        "HERIDA ABIERTA",
    };

    public static readonly string[] TextosFinales =
    {
        "La Fiscal Elena Armey acepta las pruebas. El Consorcio Villap es denunciado y el Lic. Rodrigo Juvall pierde su cargo.\n\nCon la totora y los filtros, el Yuracyacu vuelve a correr limpio. Un año después, Juanita ve la primera trucha saltar en el río.",
        "La Fiscal abre una investigación, pero faltan pruebas para culpar a todos. El río mejora poco a poco.\n\nLa comunidad sigue vigilando: la herida empieza a cerrar, aunque no del todo.",
        "Sin pruebas firmes, el caso se archiva. El agua sigue prohibida y nadie responde por el daño.\n\nPero Valeria no se rinde: vuelve a la cabecera del río a buscar la verdad. (Intenta conseguir mejores pruebas.)",
    };

    // ---------- Logros ----------
    public static readonly string[,] Logros =
    {
        { "primera_ficha", "Primer hallazgo", "Recoge tu primera Ficha del río." },
        { "todas_fichas", "Guardiana del río", "Reúne las 10 Fichas del río." },
        { "sin_ser_visto", "Sombra del bosque", "Termina el nivel 7 sin perder vidas." },
        { "voz_pueblo", "La voz del pueblo", "Termina la entrevista con 100 % de confianza." },
        { "rio_sanado", "Río sanado", "Consigue el mejor final." },
        { "perfecto", "Investigadora perfecta", "Consigue las 30 estrellas." },
    };

    // ---------- Diálogos según el nivel ----------
    // Las páginas que empiezan con "V:" las dice la Dra. Valeria Kunya.
    public const string RespuestaValeria = "V:Gracias. Haré todo lo posible por salvar el río.";

    /// Devuelve la conversación de un personaje en este nivel (o null para usar su saludo normal).
    public static string[] Dialogo(int nivel, string nombre)
    {
        System.Func<string, bool> Es = s => nombre.Contains(s);
        if (Es("Juvall")) return new[] { "Yo firmé todos los permisos en regla. No hay nada que probar aquí, doctora.", "V:Eso lo veremos ante la Fiscal, licenciado." };
        switch (nivel)
        {
            case 1:
                if (Es("Rosa")) return new[] { "¡Doctora Kunya! Qué alivio que llegó.", "V:Vine apenas supe lo del río. ¿Qué vio usted, Mama Rosa?", "La noche antes de que murieran las truchas, una niebla verde bajó del cerro. Le saqué fotos.", "V:Esas fotos pueden ser una prueba muy importante. ¿Quién conoce bien los caminos del cerro?", "Taita Teodoro. Búsquelo en su casa, al otro lado de la plaza." };
                if (Es("Teodoro")) return new[] { "Hija, bienvenida a Pariahuanca.", "V:Taita, Mama Rosa dice que usted conoce los caminos hacia la cabecera del río.", "Así es. En mi casa guardo un mapa de los caminos antiguos. Míralo bien.", "V:Gracias, Taita. Lo revisaré ahora mismo.", "Ten cuidado, hija: allá arriba hay gente que no quiere que nadie se acerque." };
                if (Es("Juanita")) return new[] { "¿Usted va a curar el río, doctora?", "V:Voy a intentarlo con todas mis fuerzas, Juanita.", "Mi papá dice que las truchas no van a volver... yo creo que sí.", "V:Yo también lo creo. Y tú me vas a ayudar a cuidarlas." };
                break;
            case 2:
                if (Es("Remy")) return new[] { "Doctora, traje el analizador de la ANA.", "V:Perfecto, Remy. ¿Cómo lo usamos?", "Acérquese al borde de un estanque, donde brilla la luz dorada, y mantenga presionada la tecla [F] hasta que se llene el círculo.", "V:Entendido. Luego leo el resultado y respondo qué encontramos.", "Exacto. Si se equivoca, perdemos tiempo... y salud. ¡Son 3 estanques!" };
                if (Es("Maruja")) return new[] { "Mis truchas... todas flotando, doctora.", "V:Vamos a descubrir qué pasó, Doña Maruja. Se lo prometo." };
                break;
            case 3:
                if (Es("Rosa")) return new[] { "¡Doctora! Un encapuchado entró a la piscigranja y se llevó sus muestras.", "V:¿¡Mis muestras!? ¿Hacia dónde se fue?", "¡Corrió hacia el pueblo! Si corre con [Shift], lo alcanza cuando se canse.", "V:¡No dejaré que se escape!" };
                if (Es("Teodoro")) return new[] { "Esos encapuchados bajan de noche, hija.", "V:Ya sabemos que alguien quiere esconder la verdad, Taita. No me voy a rendir." };
                break;
            case 4:
                if (Es("Remy")) return new[] { "La niebla de cianuro sube por el río. Su traje la protege solo un rato.", "V:¿Y si se acaba el traje?", "Recárguelo en las estaciones azules. Necesitamos 3 muestras del agua, río arriba.", "V:Voy por ellas. Usted aléjese de la niebla, Remy." };
                break;
            case 5:
                if (Es("Remy")) return new[] { "Chalwa puede bajar al agua y seguir el rastro del veneno.", "V:¿Cómo lo manejo?", "Acérquese al dron y presione [C]. Para sacar una foto, mantenga [F].", "V:Perfecto. ¡Vamos, Chalwa!" };
                break;
            case 6:
                if (Es("Maruja")) return new[] { "Doctora, todas mis truchas murieron.", "V:Lo siento mucho, Doña Maruja. Voy a contar la verdad por la radio.", "La gente tiene miedo. Dígales qué hacer, por favor." };
                if (Es("Hilario")) return new[] { "Si el agua llega a mis paltas, perdemos la cosecha.", "V:Por ahora no riegue con agua del río, Don Hilario. Se lo explicaré a todos.", "Gracias, doctora. Nadie sabe qué hacer." };
                if (Es("Lucho")) return new[] { "Primero converse con Doña Maruja y Don Hilario.", "V:De acuerdo, Lucho. Vuelvo enseguida.", "Cuando esté lista, salimos al aire." };
                break;
            case 7:
                if (Es("Marco")) return new[] { "¡Doctora! Yo conozco el monte.", "V:¡Marco! Necesito llegar al campamento sin que me vean.", "Los vigías tienen linternas. Si ve un \"?\" amarillo, aléjese o escóndase.", "V:¿Y si me ven?", "Verá un \"!\" rojo: ¡corra! Y no corra cerca de ellos sin motivo: la escuchan." };
                break;
            case 8:
                if (Es("Marco")) return new[] { "Las pruebas están en el campamento, doctora.", "V:Necesito fotos de los bidones, de la tubería y del libro de cuentas. Mantengo [F] para fotografiar." };
                break;
            case 9:
                if (Es("Marco")) return new[] { "¡Sonó la alarma!", "V:¡Marco, corre al bosque! ¡Yo te sigo!" };
                break;
            case 10:
                if (Es("Fiscal")) return new[] { "Doctora Kunya, primero sane el río.", "V:Lo haré: barrera, canal, filtro y totora.", "Luego venga y presente sus pruebas ante la comunidad." };
                if (Es("Juanita")) return new[] { "¡Mire, doctora! El agua ya no huele feo.", "V:Es gracias a todos, Juanita. El río se está sanando." };
                if (Es("Hilario")) return new[] { "Plantar totora en las orillas... ¡qué buena idea, doctora!", "V:La totora filtra el agua y protege las orillas, Don Hilario." };
                break;
        }
        return null;
    }
}
