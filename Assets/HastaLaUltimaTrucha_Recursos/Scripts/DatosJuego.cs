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
    public const int TotalNiveles = 20;

    public static readonly string[] NombresNiveles =
    {
        "", "Llegada", "La piscigranja", "El ladrón de muestras", "El río enfermo", "Bajo el agua",
        "La voz del pueblo", "El bosque de los vigías", "El campamento", "La gran huida", "Sanar el río",
        "La apelación", "El espía de la noche", "Ojos en el cielo", "La tormenta", "Debate en la radio",
        "El libro secreto", "El río renace", "La última trucha", "Pachamanca para todos", "La cena del pueblo"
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
        "El abogado de la minera dice que tus muestras son falsas. Toma 3 muestras nuevas frente a testigos y esquiva a los saboteadores.",
        "¡Ocín volvió y robó el disco duro con las pruebas! Síguelo en la oscuridad por sus huellas verdes y atrápalo.",
        "No puedes entrar al campamento de día. Vuela con Chalwa y fotografía los bidones, la oficina y los camiones.",
        "¡Tormenta! La presa de relaves puede romperse. Avisa a 3 familias antes de que acabe el tiempo y corre al refugio.",
        "Escucha al pueblo y gana el debate en la radio contra las mentiras de la minera. Un espía te vigila.",
        "Vuelve al campamento de noche y fotografía los documentos secretos. Todos los vigías están despiertos.",
        "Sana el río otra vez y suelta truchitas en 4 lugares limpios. ¡Mira cómo vuelve la vida!",
        "Reúne a 3 testigos del pueblo y presenta tus nuevas pruebas en la gran audiencia final.",
        "¡Ganamos! El pueblo prepara una pachamanca. Ayuda a Mama Rosa: recoge los ingredientes e invita a los vecinos.",
        "Es la noche de la gran cena. Siéntate con todos, escucha lo que cada uno quiere decirte y haz el brindis final.",
    };

    public static readonly string[] Capitulos =
    {
        "", "Capítulo 1 · La Herida", "Capítulo 1 · La Herida", "Capítulo 1 · La Herida",
        "Capítulo 2 · El rastro del veneno", "Capítulo 2 · El rastro del veneno", "Capítulo 2 · El rastro del veneno",
        "Capítulo 3 · El Fantasma de la Mina", "Capítulo 3 · El Fantasma de la Mina", "Capítulo 3 · El Fantasma de la Mina",
        "Capítulo 4 · Sanar el río",
        "Capítulo 5 · La apelación", "Capítulo 5 · La apelación", "Capítulo 5 · La apelación",
        "Capítulo 6 · La tormenta", "Capítulo 6 · La tormenta", "Capítulo 6 · La tormenta",
        "Capítulo 7 · El río renace", "Capítulo 7 · El río renace",
        "Epílogo · La fiesta del agua", "Epílogo · La fiesta del agua"
    };

    /// Lo que lograste en cada nivel (sale en la ventana de "Nivel completado").
    public static readonly string[] Logrados =
    {
        "",
        "Descubriste que una niebla verde bajó del cerro y que alguien no quiere visitas allá arriba.",
        "El escáner lo confirmó: cianuro. Y el estanque 4, con agua de manantial, demostró que el veneno llegó por el río.",
        "Recuperaste tus muestras. Ocín confesó que alguien de la mina le pagó.",
        "Tus 3 muestras del río tienen cianuro: ya tienes pruebas de laboratorio.",
        "Chalwa encontró la tubería escondida que llevaba el veneno al río.",
        "El pueblo confía en ti: ahora todos saben qué hacer y qué no hacer con el agua.",
        "Marco te mostró el camino secreto hacia el campamento minero.",
        "Fotografiaste los bidones, la tubería y el libro de cuentas. ¡Pruebas reales!",
        "Escapaste del campamento con todas las pruebas a salvo.",
        "El río empezó a sanar y la fiscal abrió el caso... pero la minera apeló.",
        "Tomaste muestras nuevas frente a testigos: nadie podrá decir que son falsas.",
        "Recuperaste el disco duro. Ocín dijo que lo mandó el abogado Juvall.",
        "Chalwa fotografió desde el aire los bidones, la oficina y los camiones.",
        "Avisaste a todas las familias a tiempo. Nadie salió herido en la tormenta.",
        "Ganaste el debate: el pueblo entiende qué es un relave y por qué hay que vigilar el río.",
        "Los documentos secretos prueban que la minera sabía que la presa no era segura.",
        "El río volvió a correr limpio y las truchitas nadan otra vez en el Yuracyacu.",
        "La justicia llegó al valle.",
        "Todo está listo para la gran pachamanca. ¡El pueblo entero vendrá!",
        "Gracias por salvar el Yuracyacu.",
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

    // ---------- Nivel 15: debate en la radio ----------
    public static readonly PreguntaRadio[] Debate =
    {
        new PreguntaRadio("El abogado de la minera dice que las muestras de la doctora son falsas. ¿Qué responde?",
            new RespuestaRadio("Las tomamos frente a testigos de la comunidad y las analizó un laboratorio acreditado.", 25),
            new RespuestaRadio("¡Él es un mentiroso y todos lo saben!", -10),
            new RespuestaRadio("Bueno... puede que me haya equivocado.", -20)),
        new PreguntaRadio("¿Qué es un relave y por qué es peligroso?",
            new RespuestaRadio("Es barro que sobra de la mina; puede tener químicos tóxicos si no se guarda bien.", 25),
            new RespuestaRadio("Es agua limpia que sale de la mina.", -20),
            new RespuestaRadio("No importa lo que sea.", -10)),
        new PreguntaRadio("Una oyente pregunta: ¿qué podemos hacer los vecinos?",
            new RespuestaRadio("Nada, es problema de los ingenieros.", -15),
            new RespuestaRadio("Vigilar el río juntos, avisar a la ANA y a la OEFA y no usar el agua hasta tener resultados.", 25),
            new RespuestaRadio("Ir a romper las máquinas de la mina.", -20)),
        new PreguntaRadio("Para terminar: ¿por qué vale la pena defender el Yuracyacu?",
            new RespuestaRadio("Porque el agua es vida: de ella dependen las truchas, los cultivos y nuestras familias.", 25),
            new RespuestaRadio("Para salir en la radio.", -15),
            new RespuestaRadio("En realidad no vale la pena.", -20)),
    };

    // ---------- Nivel 10: pruebas para la audiencia ----------
    public static readonly Prueba[] Pruebas =
    {
        new Prueba("pista_bidones", "Fotos de los bidones", "Bidones de cianuro de sodio en el campamento minero.", true),
        new Prueba("pista_tuberia", "Foto de la tubería", "La tubería que lleva el agua de la poza de cianuro al río.", true),
        new Prueba("pista_libro_cuentas", "Libro de cuentas", "Pagos del Consorcio Andino Aurora al Lic. Rodrigo Juvall.", true),
        new Prueba("rumor", "Rumor de la plaza", "Alguien dijo que fue un vecino envidioso.", false),
        new Prueba("trucha_sana", "Foto de una trucha sana", "Una trucha de otro río, sin relación con el caso.", false),
        new Prueba("carta", "Carta anónima", "Una carta sin firma que acusa a la radio.", false),
    };

    // ---------- Nivel 18: pruebas para la gran audiencia final ----------
    public static readonly Prueba[] PruebasFinales =
    {
        new Prueba("muestras_testigos", "Muestras con testigos", "3 muestras tomadas frente a la comunidad (nivel 11): el agua tenía cianuro.", true),
        new Prueba("fotos_dron", "Fotos aéreas de Chalwa", "Bidones y camiones del campamento fotografiados desde el aire (nivel 13).", true),
        new Prueba("libro_secreto", "Los documentos secretos", "Planos que muestran que la presa de relaves no era segura (nivel 16).", true),
        new Prueba("video_borroso", "Video borroso", "Un video de noche donde no se ve nada claro.", false),
        new Prueba("mensaje_redes", "Mensaje en redes", "Un comentario sin nombre que dice \"todos saben quién fue\".", false),
        new Prueba("foto_almuerzo", "Foto del almuerzo", "Una foto del abogado almorzando, sin relación con el caso.", false),
    };

    public static readonly string[] Finales =
    {
        "RÍO SANADO",
        "JUSTICIA A MEDIAS",
        "HERIDA ABIERTA",
    };

    public static readonly string[] TextosFinales =
    {
        "La Fiscal Elena Armey acepta todas las pruebas y los testigos del pueblo. El Consorcio Andino Aurora es denunciado y el Lic. Rodrigo Juvall pierde su cargo.\n\nCon la totora y los filtros, el Yuracyacu vuelve a correr limpio. Un año después, Juanita ve la primera trucha saltar en el río.",
        "La Fiscal abre una investigación, pero faltan pruebas para culpar a todos. El río mejora poco a poco.\n\nLa comunidad sigue vigilando: la herida empieza a cerrar, aunque no del todo.",
        "Sin pruebas firmes, el caso se archiva. El agua sigue prohibida y nadie responde por el daño.\n\nPero Valeria no se rinde: vuelve a la cabecera del río a buscar la verdad. (Intenta conseguir mejores pruebas.)",
    };

    // ---------- Logros ----------
    public static readonly string[,] Logros =
    {
        { "primera_ficha", "Primer hallazgo", "Recoge tu primera Ficha del río." },
        { "todas_fichas", "Guardiana del río", "Reúne las 20 Fichas del río." },
        { "sin_ser_visto", "Sombra del bosque", "Termina el nivel 7 sin perder vidas." },
        { "voz_pueblo", "La voz del pueblo", "Termina la entrevista con 100 % de confianza." },
        { "rio_sanado", "Río sanado", "Consigue el mejor final." },
        { "perfecto", "Investigadora perfecta", "Consigue las 60 estrellas." },
        { "truchas_libres", "Vuelve la vida", "Suelta truchitas en el río (nivel 17)." },
        { "tormenta", "Salvavidas", "Avisa a todas las familias en la tormenta sin perder vidas." },
        { "fiesta", "Gracias, doctora", "Celebra la gran cena con todo el pueblo." },
    };

    // ---------- Diálogos según el nivel ----------
    // Las páginas que empiezan con "V:" las dice la Dra. Valeria Ríos.
    public const string RespuestaValeria = "V:Gracias. Haré todo lo posible por salvar el río.";

    /// Devuelve la conversación de un personaje en este nivel (o null para usar su saludo normal).
    public static string[] Dialogo(int nivel, string nombre)
    {
        System.Func<string, bool> Es = s => nombre.Contains(s);
        if (Es("Juvall")) return new[] { "Yo firmé todos los permisos en regla. No hay nada que probar aquí, doctora.", "V:Eso lo veremos ante la Fiscal, licenciado." };
        switch (nivel)
        {
            case 1:
                if (Es("Rosa")) return new[] { "¡Doctora Ríos! Qué alivio que llegó.", "V:Vine apenas supe lo del río. ¿Qué vio usted, Mama Rosa?", "La noche antes de que murieran las truchas, una niebla verde bajó del cerro. Le saqué fotos.", "V:Esas fotos pueden ser una prueba muy importante. ¿Quién conoce bien los caminos del cerro?", "Taita Teodoro. Búsquelo en su casa, al otro lado de la plaza." };
                if (Es("Teodoro")) return new[] { "Hija, bienvenida a Pariahuanca.", "V:Taita, Mama Rosa dice que usted conoce los caminos hacia la cabecera del río.", "Así es. En mi casa guardo un mapa de los caminos antiguos. Míralo bien.", "V:Gracias, Taita. Lo revisaré ahora mismo.", "Ten cuidado, hija: allá arriba hay gente que no quiere que nadie se acerque." };
                if (Es("Juanita")) return new[] { "¿Usted va a curar el río, doctora?", "V:Voy a intentarlo con todas mis fuerzas, Juanita.", "Mi papá dice que las truchas no van a volver... yo creo que sí.", "V:Yo también lo creo. Y tú me vas a ayudar a cuidarlas." };
                break;
            case 2:
                if (Es("Remy")) return new[] { "Doctora, traje el analizador de la ANA y se lo puse a Chalwa.", "V:¡Buena idea, Remy! ¿Cómo lo usamos?", "Presione [Q] para volar con Chalwa. Póngase ENCIMA de cada estanque y presione [F].", "V:Entendido. Luego leo el resultado y respondo qué encontramos.", "Son 4 estanques. El cuarto se llena con agua de manantial... ya verá por qué es importante." };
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
                if (Es("Remy")) return new[] { "Chalwa puede bajar al agua y seguir el rastro del veneno.", "V:¿Cómo lo manejo?", "Acérquese al dron y presione [Q]. Para sacar una foto, mantenga [F].", "V:Perfecto. ¡Vamos, Chalwa!" };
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
                if (Es("Fiscal")) return new[] { "Doctora Ríos, primero sane el río.", "V:Lo haré: barrera, canal, filtro y totora.", "Luego venga y presente sus pruebas ante la comunidad." };
                if (Es("Juanita")) return new[] { "¡Mire, doctora! El agua ya no huele feo.", "V:Es gracias a todos, Juanita. El río se está sanando." };
                if (Es("Hilario")) return new[] { "Plantar totora en las orillas... ¡qué buena idea, doctora!", "V:La totora filtra el agua y protege las orillas, Don Hilario." };
                break;
            case 11:
                if (Es("Remy")) return new[] { "Doctora, malas noticias: el abogado Juvall apeló.", "V:¿Con qué argumento?", "Dice que nuestras muestras están contaminadas por el laboratorio. Hay que tomarlas otra vez, frente a testigos.", "V:Entonces las tomaremos a la vista de todo el pueblo. Que nadie dude.", "Cuidado: vi a dos encapuchados rondando el río. Mire su luz amarilla y no la pise." };
                break;
            case 12:
                if (Es("Remy")) return new[] { "¡Lo atrapó! Y recuperó el disco duro.", "V:Ocín dijo que alguien de la mina le pagó. Esto ya no es un accidente, Remy.", "Guardaré las copias en tres lugares distintos. No volverán a robarlas." };
                if (Es("Teodoro")) return new[] { "Hija, a estas horas los zorros y los ladrones andan sueltos.", "V:Lo sé, Taita. Pero no dejaré que se lleven la verdad." };
                break;
            case 13:
                if (Es("Remy")) return new[] { "De día los guardias no dejan pasar a nadie al campamento.", "V:Pero no pueden detener a un dron. ¡Vamos, Chalwa!" };
                break;
            case 14:
                if (Es("Rosa")) return new[] { "¿Qué pasa, doctora? ¡Está lloviendo muy fuerte!", "V:Mama Rosa, la presa de relaves puede romperse. ¡Vaya al local comunal ahora!", "¡Ay, Diosito! Voy con mis nietos. ¡Gracias por avisar!" };
                if (Es("Teodoro")) return new[] { "Hija, el cerro está sonando raro...", "V:Taita, la presa puede ceder. ¡Suba al local comunal, por favor!", "Voy, voy. Tú avisa a los demás, que eres más rápida." };
                if (Es("Hilario")) return new[] { "¡Mis paltas! La lluvia se las va a llevar.", "V:Don Hilario, las paltas se recuperan; usted no. ¡Al local comunal, ya!", "Tiene razón, doctora. ¡Vamos!" };
                if (Es("Juanita")) return new[] { "¡Doctora, tengo miedo de los truenos!", "V:Tranquila, Juanita. Corre con tu familia al local comunal. Yo voy enseguida." };
                break;
            case 15:
                if (Es("Hilario")) return new[] { "Doctora, en la radio dicen que usted inventó todo.", "V:Por eso voy a debatir, Don Hilario. La verdad se defiende con pruebas.", "Entonces explíqueles bien qué es un relave. Nadie lo entiende." };
                if (Es("Juanita")) return new[] { "Doctora, en el colegio hicimos un mural del río.", "V:¡Qué lindo, Juanita! ¿Qué dibujaron?", "Truchas saltando y el agua limpia. Así lo queremos.", "V:Así lo vamos a tener. Te lo prometo." };
                if (Es("Lucho")) return new[] { "Primero converse con Don Hilario y con Juanita, doctora.", "V:De acuerdo, Lucho. Quiero saber qué piensa el pueblo.", "Cuando esté lista, empieza el debate." };
                if (Es("Juvall")) return new[] { "Sus muestras no valen nada, doctora.", "V:Las tomamos frente a testigos, licenciado. Nos vemos en la radio." };
                break;
            case 16:
                if (Es("Marco")) return new[] { "Doctora, en la oficina guardan unos planos de la presa.", "V:Si prueban que sabían que no era segura, ganamos el caso.", "Todos los vigías están despiertos. Escóndase en los arbustos con flores." };
                break;
            case 17:
                if (Es("Remy")) return new[] { "Traje truchitas del criadero, doctora. Están sanas.", "V:Primero sanemos el río otra vez. Luego las soltamos en el agua limpia.", "Barrera, canal, filtro y totora. ¡Ya sabe el orden!" };
                if (Es("Juanita")) return new[] { "¿Ya puedo ver a las truchitas, doctora?", "V:Muy pronto, Juanita. Cuando el agua esté limpia, las soltamos juntas." };
                break;
            case 18:
                if (Es("Rosa")) return new[] { "Doctora, yo voy a contar lo que vi esa noche: la niebla verde bajando del cerro.", "V:Gracias, Mama Rosa. Su voz es muy importante." };
                if (Es("Teodoro")) return new[] { "Hija, llevo 70 años mirando este río. Nunca lo vi tan herido.", "V:Taita, cuénteselo a la fiscal. Usted es la memoria del Yuracyacu.", "Lo haré. Por mis nietos." };
                if (Es("Juanita")) return new[] { "¡Yo también quiero hablar en la audiencia!", "V:Cuéntales lo de tu mural, Juanita. Los niños también defienden el río." };
                if (Es("Hilario")) return new[] { "Mis paltas ya se riegan con agua limpia, doctora.", "V:Cuénteselo a la fiscal, Don Hilario. Eso también es una prueba." };
                if (Es("Fiscal")) return new[] { "Doctora Ríos, la audiencia final empieza pronto.", "V:Estoy reuniendo a mis testigos, fiscal.", "Tráigalos y luego venga con sus pruebas." };
                break;
            case 19:
                if (Es("Rosa")) return new[] { "¡Doctorcita! Vamos a hacer una pachamanca para todo el pueblo.", "V:¡Qué alegría, Mama Rosa! ¿Cómo la ayudo?", "Traiga papas, choclos y habas de las chacras, y leña para las piedras calientes.", "V:¡Voy volando! Luego invito a los vecinos.", "Invite a Don Hilario, a Lucho y a Taita Teodoro. ¡Nadie se puede quedar sin comer!" };
                if (Es("Hilario")) return new[] { "¿Una pachamanca? ¡Llevo paltas de mi chacra, ahora que se riegan con agua limpia!", "V:¡Lo esperamos esta noche, Don Hilario!" };
                if (Es("Lucho")) return new[] { "¡Lo anunciaré en la radio: todo Pariahuanca está invitado!", "V:Gracias, Lucho. Que vengan todos." };
                if (Es("Teodoro")) return new[] { "Hija, en mis tiempos celebrábamos al agua con una fiesta. Hoy volveremos a hacerlo.", "V:Entonces esta noche será una fiesta del agua, Taita." };
                if (Es("Juanita")) return new[] { "¡Yo ayudo a poner los platos, doctora!", "V:¡Gracias, Juanita! Eres la mejor ayudante." };
                break;
            case 20:
                if (Es("Rosa")) return new[] { "Doctora, cuando usted llegó yo había perdido la esperanza.", "V:La esperanza la trajo usted, Mama Rosa, con sus fotos de la niebla verde.", "Entonces la trajimos juntas. ¡Salud por eso!" };
                if (Es("Teodoro")) return new[] { "Hija, setenta años mirando este río... y hoy lo vuelvo a ver vivo.", "V:Gracias por su mapa y por sus consejos, Taita.", "Los abuelos decían: quien cuida el agua, cuida la vida. Tú lo hiciste." };
                if (Es("Remy")) return new[] { "Doctora, los últimos análisis salieron perfectos. El agua está limpia.", "V:Sin usted y sin Chalwa no lo habría logrado, Remy.", "Chalwa le manda saludos. Creo que la va a extrañar." };
                if (Es("Juanita")) return new[] { "¡Doctora! ¡Hoy vi una trucha saltar en el río!", "V:¿De verdad? ¡Esa es la mejor noticia del mundo, Juanita!", "Cuando sea grande quiero ser bióloga como usted." };
                if (Es("Hilario")) return new[] { "Pruebe estas paltas, doctora. Crecieron con agua limpia.", "V:¡Deliciosas, Don Hilario!" };
                if (Es("Lucho")) return new[] { "Esta noche la radio solo pone huaynos. ¡A celebrar!", "V:¡Que suene la música, Lucho!" };
                if (Es("Marco")) return new[] { "Doctora, el bosque está tranquilo. Los vigías se fueron.", "V:Gracias por guiarme, Marco. Fuiste muy valiente." };
                if (Es("Fiscal")) return new[] { "Doctora Ríos, el caso queda en manos de la justicia. Gracias por su trabajo.", "V:Gracias a usted, fiscal, por escuchar al pueblo." };
                break;
        }
        return null;
    }
}
