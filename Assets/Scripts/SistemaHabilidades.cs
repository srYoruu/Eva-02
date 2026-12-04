using System.Collections;
using System.Text;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Habilidades que dependen de la cordura (la regla propia de UMBRAL):
/// - Destello (cordura ≥ umbral): la linterna repele o disipa a las sombras de delante.
/// - Visión espectral (cordura &lt; umbral): resalta la próxima nota, pero las sombras corren más.
/// - Recordar (siempre): sacrificar cordura para revelar dónde está la próxima nota.
/// Escucha a SistemaCordura y, la primera vez que se desbloquea cada habilidad, impone una misión.
/// </summary>
public class SistemaHabilidades : MonoBehaviour
{
    [Header("Referencias")]
    public JugadorPrimeraPersona jugador;
    public SistemaCordura cordura;
    public SistemaMisiones misiones;
    public DirectorSombras director;
    public HUDJuego hud;
    [Tooltip("Linterna del jugador. Si se deja vacía, se busca en la cámara.")]
    public Light linterna;

    [Header("Regla de cordura")]
    [Tooltip("Con cordura igual o mayor se usa el Destello; por debajo, la Visión espectral.")]
    [SerializeField, Range(0f, 100f)] float umbralCordura = 50f;

    [Header("Destello (cordura alta)")]
    [Tooltip("Segundos de recarga entre destellos.")]
    [SerializeField] float recargaDestello = 6f;
    [Tooltip("Alcance del destello en metros.")]
    [SerializeField] float alcanceDestello = 9f;
    [Tooltip("Las sombras más cerca que esto se disipan; las demás retroceden.")]
    [SerializeField] float radioDisipar = 5f;
    [Tooltip("Metros que retrocede una sombra alcanzada lejos.")]
    [SerializeField] float empujeDestello = 4f;
    [Tooltip("Medio ángulo del cono del destello, en grados.")]
    [SerializeField] float anguloDestello = 40f;
    [Tooltip("Segundos para cumplir la misión del destello.")]
    [SerializeField] float tiempoMisionDestello = 60f;

    [Header("Visión espectral (cordura baja)")]
    [Tooltip("Segundos que dura la visión.")]
    [SerializeField] float duracionVision = 6f;
    [Tooltip("Segundos de recarga de la visión.")]
    [SerializeField] float recargaVision = 12f;
    [Tooltip("Las sombras se mueven más rápido mientras la visión está activa.")]
    [SerializeField] float multiplicadorSombrasVision = 1.6f;
    [Tooltip("Segundos para cumplir la misión de la visión.")]
    [SerializeField] float tiempoMisionVision = 60f;

    [Header("Recordar (sacrificar cordura)")]
    [Tooltip("Cordura que cuesta revelar la próxima nota.")]
    [SerializeField] float costoRecordar = 15f;
    [Tooltip("Segundos para pulsar T otra vez y confirmar.")]
    [SerializeField] float ventanaConfirmacion = 3f;
    [Tooltip("Segundos que queda señalada la nota.")]
    [SerializeField] float duracionRevelacion = 10f;

    public Color colorEspectral = new Color(0.45f, 0.85f, 1f);

    InputAction accionDestello, accionVision, accionSacrificar;
    bool despierto, destelloDesbloqueado, visionDesbloqueada;
    float destelloListo, visionLista, visionHasta, confirmarHasta;
    int destellosAcertados;
    bool visionActiva;

    public bool CorduraAlta => cordura.Porcentaje >= umbralCordura;
    public bool DestelloDisponible => destelloDesbloqueado && CorduraAlta;
    public bool VisionDisponible => visionDesbloqueada && !CorduraAlta;

    void Awake()
    {
        if (linterna == null && jugador != null && jugador.Camara != null)
            linterna = jugador.Camara.GetComponentInChildren<Light>();

        var acciones = InputSystem.actions;
        if (acciones != null)
        {
            accionDestello = acciones.FindAction("Player/Destello");
            accionVision = acciones.FindAction("Player/VisionEspectral");
            accionSacrificar = acciones.FindAction("Player/Sacrificar");
        }
    }

    void OnEnable()
    {
        accionDestello?.Enable();
        accionVision?.Enable();
        accionSacrificar?.Enable();
        if (cordura != null) cordura.AlRecuperarRecuerdo += AlRecuperarRecuerdo;
    }

    void OnDisable()
    {
        if (cordura != null) cordura.AlRecuperarRecuerdo -= AlRecuperarRecuerdo;
    }

    void AlRecuperarRecuerdo(int total) => despierto = true;

    void Update()
    {
        if (GestorJuego.Instancia != null && !GestorJuego.Instancia.Jugando)
        {
            TerminarVision();
            return;
        }

        bool escena = jugador.Bloqueado || hud.LecturaAbierta || (director != null && director.Pausado);
        if (!escena) EvaluarDesbloqueos();

        if (visionActiva && (Time.time >= visionHasta || !VisionDisponible)) TerminarVision();

        if (!escena && !jugador.Bloqueado && !hud.LecturaAbierta)
        {
            if (Pulsada(accionDestello)) IntentarDestello();
            if (Pulsada(accionVision)) IntentarVision();
            if (Pulsada(accionSacrificar)) IntentarRecordar();
        }

        hud.MostrarHabilidades(TextoHabilidades());
    }

    static bool Pulsada(InputAction a) => a != null && a.WasPressedThisFrame();

    // ---------- Desbloqueos y misiones ----------

    void EvaluarDesbloqueos()
    {
        if (!despierto) return;

        if (CorduraAlta && !destelloDesbloqueado)
        {
            destelloDesbloqueado = true;
            int acertadosAlEmpezar = 0;
            misiones.Iniciar("usa el destello contra una sombra", tiempoMisionDestello,
                             () => destellosAcertados > acertadosAlEmpezar,
                             "No te defendiste. La sombra se alimentó de tu miedo.",
                             anuncio: $"Habilidad desbloqueada: DESTELLO  [F / clic]\nMisión: úsalo contra una sombra ({tiempoMisionDestello:0} s)",
                             alIniciar: () =>
                             {
                                 acertadosAlEmpezar = destellosAcertados;
                                 if (director != null) director.AsegurarSombra();
                             });
        }
        else if (!CorduraAlta && !visionDesbloqueada)
        {
            visionDesbloqueada = true;
            int recuerdosAlEmpezar = 0;
            misiones.Iniciar("encuentra la siguiente nota", tiempoMisionVision,
                             () => cordura.recuerdosObtenidos > recuerdosAlEmpezar || cordura.TieneTodosLosRecuerdos,
                             "Te perdiste en tus propios recuerdos.",
                             anuncio: $"Habilidad desbloqueada: VISIÓN ESPECTRAL  [Q]\nMisión: encuentra la siguiente nota ({tiempoMisionVision:0} s)",
                             alIniciar: () => recuerdosAlEmpezar = cordura.recuerdosObtenidos);
        }
    }

    // ---------- Destello ----------

    void IntentarDestello()
    {
        if (!destelloDesbloqueado) return;
        if (!CorduraAlta)
        {
            hud.MostrarMensajeGrande($"Sin cordura suficiente para el destello (necesitas {umbralCordura:0} %)", 1.5f);
            return;
        }
        if (Time.time < destelloListo) return;
        destelloListo = Time.time + recargaDestello;

        StartCoroutine(AnimarLinterna());
        SonidosJuego.Reproducir(SonidosJuego.Evento.Destello);
        hud.Destello(new Color(1f, 1f, 0.9f, 0.35f), 0.3f);

        if (director == null || jugador.Camara == null) return;
        Vector3 origen = jugador.Camara.position;
        Vector3 frente = jugador.Camara.forward;
        float cosCono = Mathf.Cos(anguloDestello * Mathf.Deg2Rad);
        bool acerto = false;

        foreach (var sombra in director.Sombras)
        {
            if (sombra == null) continue;
            Vector3 hacia = sombra.transform.position + Vector3.up * 1.3f - origen;
            float d = hacia.magnitude;
            if (d > alcanceDestello || Vector3.Dot(frente, hacia / d) < cosCono) continue;

            acerto = true;
            if (d <= radioDisipar) sombra.Disipar();
            else sombra.Repeler(jugador.transform.position, empujeDestello);
        }
        if (acerto) destellosAcertados++;
    }

    IEnumerator AnimarLinterna()
    {
        if (linterna == null) yield break;
        float normal = linterna.intensity;
        float rangoNormal = linterna.range;
        linterna.intensity = normal * 12f;
        linterna.range = rangoNormal * 1.5f;
        for (float t = 0f; t < 0.35f; t += Time.deltaTime)
        {
            float k = t / 0.35f;
            linterna.intensity = Mathf.Lerp(normal * 12f, normal, k);
            linterna.range = Mathf.Lerp(rangoNormal * 1.5f, rangoNormal, k);
            yield return null;
        }
        linterna.intensity = normal;
        linterna.range = rangoNormal;
    }

    // ---------- Visión espectral ----------

    void IntentarVision()
    {
        if (!visionDesbloqueada) return;
        if (CorduraAlta)
        {
            hud.MostrarMensajeGrande($"La visión espectral solo aparece con cordura menor a {umbralCordura:0} %", 1.5f);
            return;
        }
        if (visionActiva || Time.time < visionLista) return;

        visionActiva = true;
        visionHasta = Time.time + duracionVision;
        visionLista = visionHasta + recargaVision;
        hud.MostrarVision(true);
        if (director != null) director.multiplicadorVelocidad = multiplicadorSombrasVision;
        MarcadorRevelacion.Crear(ObjetivoSiguiente(out _), duracionVision, colorEspectral);
    }

    void TerminarVision()
    {
        if (!visionActiva) return;
        visionActiva = false;
        hud.MostrarVision(false);
        if (director != null) director.multiplicadorVelocidad = 1f;
    }

    // ---------- Recordar (sacrificar cordura) ----------

    void IntentarRecordar()
    {
        if (Time.time > confirmarHasta)
        {
            // Primera pulsación: mostrar el costo y pedir confirmación
            confirmarHasta = Time.time + ventanaConfirmacion;
            string aviso = cordura.corduraActual <= costoRecordar ? "\n¡Cuidado! Te quedarías sin cordura." : "";
            hud.MostrarMensajeGrande($"¿Sacrificar {costoRecordar:0} de cordura para recordar dónde está la próxima nota?\nPulsa T otra vez para confirmar{aviso}", ventanaConfirmacion);
            return;
        }

        confirmarHasta = 0f;
        Vector3 destino = ObjetivoSiguiente(out string nombre);
        MarcadorRevelacion.Crear(destino, duracionRevelacion, colorEspectral);
        hud.MostrarMensajeGrande($"Recuerdas... {nombre} {DescribirDireccion(destino)}", 3.5f);
        cordura.ModificarCordura(-costoRecordar);
    }

    /// <summary>La nota sin leer más cercana o, si ya no quedan, la salida.</summary>
    Vector3 ObjetivoSiguiente(out string nombre)
    {
        ObjetoInteractuable mejor = null;
        float mejorDistancia = float.MaxValue;
        foreach (var o in FindObjectsByType<ObjetoInteractuable>(FindObjectsSortMode.None))
        {
            if (o.Usado || !o.agregarRecuerdo) continue;
            float d = Vector3.Distance(o.transform.position, jugador.transform.position);
            if (d < mejorDistancia) { mejor = o; mejorDistancia = d; }
        }
        if (mejor != null)
        {
            nombre = "una nota está";
            return mejor.transform.position;
        }
        var salida = FindFirstObjectByType<ZonaSalida>();
        nombre = "la salida está";
        return salida != null ? salida.transform.position : jugador.transform.position;
    }

    string DescribirDireccion(Vector3 destino)
    {
        Vector3 d = destino - jugador.transform.position;
        d.y = 0f;
        float angulo = Vector3.SignedAngle(jugador.transform.forward, d, Vector3.up);
        string lado = Mathf.Abs(angulo) < 45f ? "delante de ti"
                    : Mathf.Abs(angulo) > 135f ? "detrás de ti"
                    : angulo > 0f ? "a tu derecha" : "a tu izquierda";
        return $"{lado}, a unos {Mathf.RoundToInt(d.magnitude)} m.";
    }

    // ---------- HUD ----------

    string TextoHabilidades()
    {
        var sb = new StringBuilder();
        if (DestelloDisponible)
            sb.Append("Habilidad activa: Destello [F / clic]  ").Append(Estado(destelloListo));
        else if (VisionDisponible)
            sb.Append("Habilidad activa: Visión espectral [Q]  ").Append(visionActiva ? "(activa)" : Estado(visionLista));
        else
            sb.Append("Habilidad activa: ninguna");

        sb.Append("\nOtras: ");
        if (jugador.puedeSaltar) sb.Append("Salto [Espacio] · ");
        if (destelloDesbloqueado && !DestelloDisponible) sb.Append($"Destello (cordura >= {umbralCordura:0} %) · ");
        if (visionDesbloqueada && !VisionDisponible) sb.Append($"Visión (cordura < {umbralCordura:0} %) · ");
        sb.Append($"Recordar [T] (-{costoRecordar:0} cordura)");
        return sb.ToString();
    }

    static string Estado(float listoEn)
    {
        float falta = listoEn - Time.time;
        return falta > 0f ? $"(recarga {Mathf.CeilToInt(falta)} s)" : "(lista)";
    }
}
