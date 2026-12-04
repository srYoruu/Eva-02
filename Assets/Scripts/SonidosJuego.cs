using System;
using UnityEngine;

/// <summary>
/// Reproduce los efectos de sonido del juego.
/// Los demás scripts llaman a <see cref="Reproducir"/> con un evento; si no hay un SonidosJuego
/// en la escena, o si un evento no tiene clip asignado, simplemente no suena nada.
/// La música va en su propio AudioSource (objeto "Musica"), más baja que los efectos.
/// </summary>
public class SonidosJuego : MonoBehaviour
{
    public enum Evento { Nota, Grito, Aparicion, Derrumbe, Muerte, Victoria, Destello }

    [Serializable]
    public class Efecto
    {
        public AudioClip clip;
        [Tooltip("Volumen de este efecto (se multiplica por el volumen general).")]
        [Range(0f, 1f)] public float volumen = 0.9f;
    }

    public static SonidosJuego Instancia { get; private set; }

    [Header("Referencias")]
    [Tooltip("Para sonar al recuperar un recuerdo (leer una nota).")]
    public SistemaCordura cordura;
    [Tooltip("Para sonar al morir y al ganar.")]
    public GestorJuego gestor;
    [Tooltip("La música de fondo: se apaga poco a poco al terminar la partida.")]
    public AudioSource musica;

    [Header("Volumen")]
    [Tooltip("Volumen general de los efectos. La música debe quedar por debajo.")]
    [Range(0f, 1f)] public float volumenEfectos = 0.9f;

    [Header("Efectos")]
    public Efecto nota = new Efecto();
    public Efecto grito = new Efecto();
    public Efecto aparicion = new Efecto();
    public Efecto derrumbe = new Efecto();
    public Efecto muerte = new Efecto();
    public Efecto victoria = new Efecto();
    public Efecto destello = new Efecto();

    AudioSource fuente;
    float volumenMusica;
    bool apagarMusica;

    void Awake()
    {
        Instancia = this;
        // Fuente 2D para los efectos que se oyen "dentro de la cabeza"
        fuente = gameObject.AddComponent<AudioSource>();
        fuente.playOnAwake = false;
        fuente.spatialBlend = 0f;
        if (musica != null) volumenMusica = musica.volume;
    }

    void OnDestroy()
    {
        if (Instancia == this) Instancia = null;
    }

    void OnEnable()
    {
        if (cordura != null) cordura.AlRecuperarRecuerdo += AlRecuperarRecuerdo;
        if (gestor != null) gestor.AlCambiarEstado += AlCambiarEstado;
    }

    void OnDisable()
    {
        if (cordura != null) cordura.AlRecuperarRecuerdo -= AlRecuperarRecuerdo;
        if (gestor != null) gestor.AlCambiarEstado -= AlCambiarEstado;
    }

    void Update()
    {
        // Al terminar la partida la música se va apagando
        if (apagarMusica && musica != null && musica.volume > volumenMusica * 0.25f)
            musica.volume = Mathf.MoveTowards(musica.volume, volumenMusica * 0.25f, Time.deltaTime * 0.15f);
    }

    void AlRecuperarRecuerdo(int total) => Reproducir(Evento.Nota);

    void AlCambiarEstado(EstadoJuego estado)
    {
        if (estado == EstadoJuego.Derrota) Reproducir(Evento.Muerte);
        else if (estado == EstadoJuego.Victoria) Reproducir(Evento.Victoria);
        if (estado != EstadoJuego.Jugando) apagarMusica = true;
    }

    Efecto Buscar(Evento evento)
    {
        switch (evento)
        {
            case Evento.Nota: return nota;
            case Evento.Grito: return grito;
            case Evento.Aparicion: return aparicion;
            case Evento.Derrumbe: return derrumbe;
            case Evento.Muerte: return muerte;
            case Evento.Victoria: return victoria;
            default: return destello;
        }
    }

    /// <summary>Reproduce un efecto en 2D (se oye igual desde cualquier lugar).</summary>
    public static void Reproducir(Evento evento)
    {
        if (Instancia == null) return;
        var e = Instancia.Buscar(evento);
        if (e == null || e.clip == null) return;
        Instancia.fuente.PlayOneShot(e.clip, e.volumen * Instancia.volumenEfectos);
    }

    /// <summary>Reproduce un efecto en 3D, en un punto del mundo (para saber de dónde viene).</summary>
    public static void ReproducirEn(Evento evento, Vector3 posicion)
    {
        if (Instancia == null) return;
        var e = Instancia.Buscar(evento);
        if (e == null || e.clip == null) return;
        AudioSource.PlayClipAtPoint(e.clip, posicion, e.volumen * Instancia.volumenEfectos);
    }
}
