using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Hace aparecer sombras que persiguen al jugador. Se activa al recuperar el primer recuerdo,
/// usa la sombra de la escena como molde y elige el punto de aparición más alejado del jugador.
/// Cuando una sombra se disipa, la repone tras una espera.
/// </summary>
public class DirectorSombras : MonoBehaviour
{
    [Header("Referencias")]
    public JugadorPrimeraPersona jugador;
    [Tooltip("Sombra de la escena que se copia (puede estar desactivada).")]
    public SombraAcechante molde;
    [Tooltip("Lugares donde pueden aparecer las sombras.")]
    public Transform[] puntosAparicion;

    [Header("Reglas")]
    [Tooltip("Recuerdos necesarios para que empiecen a aparecer sombras.")]
    public int recuerdosParaActivar = 1;
    [Tooltip("Sombras a la vez al empezar.")]
    public int maximoInicial = 1;
    [Tooltip("Con este número de recuerdos se permite una sombra más.")]
    public int recuerdosParaSegundaSombra = 3;
    [Tooltip("Segundos hasta reponer una sombra disipada.")]
    public float esperaReaparicion = 12f;
    [Tooltip("Distancia mínima al jugador para aparecer.")]
    public float distanciaMinima = 12f;
    [Tooltip("Velocidad de las sombras en m/s.")]
    public float velocidadSombras = 2.2f;
    [Tooltip("Multiplicador de velocidad (la visión espectral lo sube).")]
    public float multiplicadorVelocidad = 1f;

    /// <summary>Mientras es true las sombras no se mueven ni aparecen (escenas scriptadas).</summary>
    public bool Pausado { get; set; }
    public IReadOnlyList<SombraPerseguidora> Sombras => sombras;

    readonly List<SombraPerseguidora> sombras = new List<SombraPerseguidora>();
    SistemaCordura cordura;
    float proximaAparicion;
    bool activo;

    void Start()
    {
        cordura = jugador != null ? jugador.GetComponent<SistemaCordura>() : null;
        if (cordura != null) cordura.AlRecuperarRecuerdo += AlRecuperarRecuerdo;
    }

    void OnDestroy()
    {
        if (cordura != null) cordura.AlRecuperarRecuerdo -= AlRecuperarRecuerdo;
    }

    void AlRecuperarRecuerdo(int total)
    {
        if (!activo && total >= recuerdosParaActivar)
        {
            activo = true;
            proximaAparicion = Time.time + 2f;
        }
    }

    void Update()
    {
        if (!activo || Pausado || molde == null || jugador == null) return;
        if (GestorJuego.Instancia != null && !GestorJuego.Instancia.Jugando) return;
        if (jugador.Bloqueado) return;

        sombras.RemoveAll(s => s == null);
        int maximo = maximoInicial + (cordura != null && cordura.recuerdosObtenidos >= recuerdosParaSegundaSombra ? 1 : 0);
        if (sombras.Count < maximo && Time.time >= proximaAparicion)
            Aparecer();
    }

    /// <summary>Hace aparecer una sombra ya (si cabe), por ejemplo para una misión.</summary>
    public SombraPerseguidora AsegurarSombra()
    {
        activo = true;
        sombras.RemoveAll(s => s == null);
        return sombras.Count > 0 ? sombras[0] : Aparecer();
    }

    SombraPerseguidora Aparecer()
    {
        Transform punto = ElegirPunto();
        if (punto == null) return null;

        var copia = Instantiate(molde.gameObject, punto.position, Quaternion.identity);
        copia.name = "SombraPerseguidora";
        copia.transform.localScale = Vector3.one;
        copia.SetActive(true);

        // Física: collider trigger + Rigidbody cinemático para que el toque dispare OnTriggerEnter
        var cuerpo = copia.GetComponent<Rigidbody>();
        if (cuerpo == null) cuerpo = copia.AddComponent<Rigidbody>();
        cuerpo.isKinematic = true;
        cuerpo.useGravity = false;
        var capsula = copia.AddComponent<CapsuleCollider>();
        capsula.isTrigger = true;
        capsula.center = new Vector3(0f, 1.3f, 0f);
        capsula.height = 2.6f;
        capsula.radius = 0.45f;

        var sombra = copia.AddComponent<SombraPerseguidora>();
        sombra.velocidad = velocidadSombras;
        sombra.Configurar(this, jugador);
        copia.GetComponent<SombraAcechante>()?.Mirar(jugador.transform.position);
        sombras.Add(sombra);
        // Una voz avisa que una sombra te encontró (en 2D: a 12 m en 3D casi no se oiría)
        SonidosJuego.Reproducir(SonidosJuego.Evento.Aparicion);
        proximaAparicion = Time.time + esperaReaparicion;
        return sombra;
    }

    Transform ElegirPunto()
    {
        Transform mejor = null;
        float mejorDistancia = -1f;
        foreach (var p in puntosAparicion)
        {
            if (p == null) continue;
            float d = Vector3.Distance(p.position, jugador.transform.position);
            if (d > mejorDistancia) { mejor = p; mejorDistancia = d; }
        }
        // Entre los puntos lejanos, uno al azar para no ser predecible
        var lejanos = new List<Transform>();
        foreach (var p in puntosAparicion)
            if (p != null && Vector3.Distance(p.position, jugador.transform.position) >= distanciaMinima) lejanos.Add(p);
        return lejanos.Count > 0 ? lejanos[Random.Range(0, lejanos.Count)] : mejor;
    }

    public void SombraDisipada(SombraPerseguidora sombra)
    {
        sombras.Remove(sombra);
        proximaAparicion = Time.time + esperaReaparicion;
    }
}
