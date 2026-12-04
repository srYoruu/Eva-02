using System.Collections;
using UnityEngine;

/// <summary>
/// Sombra que persigue al jugador esquivando paredes con raycasts sencillos (SphereCast).
/// Si lo toca (trigger), el jugador muere. Mientras está cerca, le drena cordura.
/// La crea DirectorSombras a partir de la sombra de la escena.
/// </summary>
[RequireComponent(typeof(Rigidbody))]
public class SombraPerseguidora : MonoBehaviour
{
    [Tooltip("Metros por segundo.")]
    public float velocidad = 2.2f;
    [Tooltip("Radio con el que detecta paredes delante.")]
    public float radioDeteccion = 0.45f;
    [Tooltip("Distancia de revisión de obstáculos.")]
    public float distanciaDeteccion = 1.3f;
    [Tooltip("A esta distancia (en el plano) se considera que tocó al jugador. Respaldo del trigger.")]
    public float distanciaContacto = 0.8f;
    [Tooltip("Radio en el que la sombra le quita cordura al jugador.")]
    public float radioDrenaje = 6f;
    [Tooltip("Cordura que quita por segundo dentro del radio.")]
    public float drenajePorSegundo = 2f;

    static readonly float[] angulosPrueba = { 0f, 35f, -35f, 70f, -70f, 110f, -110f, 150f, -150f };

    DirectorSombras director;
    JugadorPrimeraPersona jugador;
    SistemaCordura cordura;
    SombraAcechante visual;
    bool disipandose;

    public void Configurar(DirectorSombras director, JugadorPrimeraPersona jugador)
    {
        this.director = director;
        this.jugador = jugador;
        cordura = jugador.GetComponent<SistemaCordura>();
        visual = GetComponent<SombraAcechante>();
    }

    void Update()
    {
        if (jugador == null || disipandose) return;
        if (GestorJuego.Instancia != null && !GestorJuego.Instancia.Jugando) return;
        if (jugador.Bloqueado || (director != null && director.Pausado)) return;

        Vector3 hacia = jugador.transform.position - transform.position;
        hacia.y = 0f;
        float distancia = hacia.magnitude;

        if (distancia < distanciaContacto)
        {
            Atrapar();
            return;
        }

        if (cordura != null && distancia < radioDrenaje)
            cordura.ModificarCordura(-drenajePorSegundo * Time.deltaTime);

        Vector3 direccion = ElegirDireccion(hacia / distancia);
        float multiplicador = director != null ? director.multiplicadorVelocidad : 1f;
        transform.position += direccion * velocidad * multiplicador * Time.deltaTime;
        if (visual != null) visual.Mirar(jugador.transform.position);
    }

    /// <summary>Prueba la dirección directa y, si hay pared, ángulos cada vez más abiertos.</summary>
    Vector3 ElegirDireccion(Vector3 deseada)
    {
        Vector3 origen = transform.position + Vector3.up * 1f;
        foreach (float angulo in angulosPrueba)
        {
            Vector3 d = Quaternion.Euler(0f, angulo, 0f) * deseada;
            bool bloqueado = Physics.SphereCast(origen, radioDeteccion, d, out RaycastHit golpe, distanciaDeteccion,
                                                ~0, QueryTriggerInteraction.Ignore)
                             && golpe.collider.GetComponent<JugadorPrimeraPersona>() == null;
            if (!bloqueado) return d;
        }
        return Vector3.zero;
    }

    void OnTriggerEnter(Collider otro)
    {
        if (!disipandose && otro.GetComponent<JugadorPrimeraPersona>() != null)
            Atrapar();
    }

    void Atrapar()
    {
        if (jugador != null && (jugador.Bloqueado || (director != null && director.Pausado))) return;
        SonidosJuego.Reproducir(SonidosJuego.Evento.Grito);
        GestorJuego.Morir("Una sombra te tocó.");
    }

    /// <summary>Empuja la sombra lejos de un punto (por ejemplo, el destello de la linterna).</summary>
    public void Repeler(Vector3 desde, float metros)
    {
        Vector3 d = transform.position - desde;
        d.y = 0f;
        if (d.sqrMagnitude < 0.01f) d = -jugador.transform.forward;
        transform.position += d.normalized * metros;
    }

    /// <summary>Hace desaparecer la sombra; el director la repone más tarde.</summary>
    public void Disipar()
    {
        if (disipandose) return;
        disipandose = true;
        StartCoroutine(RutinaDisipar());
    }

    IEnumerator RutinaDisipar()
    {
        // Se encoge y se hunde (no se usa SombraAcechante.Disipar porque desactiva el objeto
        // y cortaría esta corrutina antes de avisar al director)
        if (director != null) director.SombraDisipada(this);
        Vector3 escala = transform.localScale;
        Vector3 inicio = transform.position;
        const float duracion = 0.6f;
        for (float t = 0f; t < duracion; t += Time.deltaTime)
        {
            float k = t / duracion;
            transform.localScale = new Vector3(escala.x * (1f + k), escala.y * (1f - k), escala.z * (1f + k));
            transform.position = inicio + Vector3.down * k * 0.5f;
            yield return null;
        }
        Destroy(gameObject);
    }
}
