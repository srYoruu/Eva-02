using System;
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Secuencia después de leer la nota:
/// 1) la bombilla falla y se apaga;
/// 2) la sombra ataca y el jugador debe pulsar E en el momento justo (si falla, muere);
/// 3) si acierta, se desbloquea el salto, se abre una grieta y el suelo se derrumba;
///    si no consigue saltar la grieta, cae y muere.
/// </summary>
public class SecuenciaTerror : MonoBehaviour
{
    [Header("Referencias")]
    public JugadorPrimeraPersona jugador;
    public HUDJuego hud;
    [Tooltip("El objeto que dispara la secuencia al usarse (la nota).")]
    public ObjetoInteractuable disparador;
    public SombraAcechante sombra;
    public SueloColapsable suelo;
    public Light luzPrincipal;
    public LuzParpadeante parpadeoLuz;
    [Tooltip("Las sombras perseguidoras se pausan durante toda la secuencia.")]
    public DirectorSombras director;

    [Header("Ataque de la sombra")]
    public float esperaAntesDelAtaque = 1.5f;
    [Tooltip("A cuántos metros del jugador aparece la sombra.")]
    public float distanciaAparicion = 9f;
    [Tooltip("Segundos que tarda la sombra en alcanzar al jugador.")]
    public float duracionAtaque = 3.2f;
    [Tooltip("Inicio de la zona de acierto (0..1 de la barra).")]
    [Range(0f, 1f)] public float zonaInicio = 0.55f;
    [Tooltip("Fin de la zona de acierto (0..1 de la barra).")]
    [Range(0f, 1f)] public float zonaFin = 0.85f;

    [Header("Derrumbe")]
    public float esperaAntesDelDerrumbe = 1f;
    [Tooltip("Misión del salto: segundos para cruzar la grieta y llegar a la zona segura.")]
    public float tiempoMisionSalto = 15f;
    public SistemaMisiones misiones;

    InputAction accionReaccion;
    bool iniciada;

    void Awake()
    {
        accionReaccion = InputSystem.actions != null ? InputSystem.actions.FindAction("Player/Interact") : null;
    }

    void OnEnable()
    {
        if (disparador != null) disparador.AlUsar += AlUsarDisparador;
        accionReaccion?.Enable();
    }

    void OnDisable()
    {
        if (disparador != null) disparador.AlUsar -= AlUsarDisparador;
    }

    void AlUsarDisparador(ObjetoInteractuable _)
    {
        if (iniciada) return;
        iniciada = true;
        StartCoroutine(SecuenciaConPausa());
    }

    IEnumerator SecuenciaConPausa()
    {
        if (director != null) director.Pausado = true;
        yield return Secuencia();
        if (director != null) director.Pausado = false;
    }

    IEnumerator Secuencia()
    {
        // Esperar a que el jugador cierre la nota
        yield return null;
        while (hud.LecturaAbierta) yield return null;

        // La bombilla falla y se apaga
        if (parpadeoLuz != null) parpadeoLuz.enabled = false;
        if (luzPrincipal != null)
        {
            for (int i = 0; i < 7; i++)
            {
                luzPrincipal.enabled = !luzPrincipal.enabled;
                yield return new WaitForSeconds(UnityEngine.Random.Range(0.05f, 0.2f));
            }
            luzPrincipal.enabled = false;
        }
        yield return new WaitForSeconds(esperaAntesDelAtaque);
        if (hud.JuegoTerminado) yield break;

        // La sombra ataca
        jugador.Bloqueado = true;
        bool sobrevivio = false;
        yield return Ataque(r => sobrevivio = r);
        if (!sobrevivio) yield break;

        // La luz vuelve... y el suelo cede
        if (luzPrincipal != null) luzPrincipal.enabled = true;
        if (parpadeoLuz != null) parpadeoLuz.enabled = true;
        hud.MostrarMensajeGrande("El suelo cruje...", 2f);
        yield return new WaitForSeconds(esperaAntesDelDerrumbe);
        yield return suelo.AbrirGrieta();

        jugador.puedeSaltar = true;
        jugador.Bloqueado = false;
        const string anuncioSalto = "Habilidad desbloqueada: SALTAR  [Espacio]\nMisión: ¡corre (Shift) y salta la grieta!";
        if (misiones != null)
        {
            // La misión del salto: llegar a la zona segura antes de que se acabe el tiempo
            misiones.Iniciar("salta la grieta y escapa del derrumbe", tiempoMisionSalto,
                             () => jugador.transform.position.z < suelo.BordeSeguroZ && jugador.EnSuelo,
                             "El suelo se derrumbó contigo.", inmediata: true,
                             anuncio: anuncioSalto + $" ({tiempoMisionSalto:0} s)");
        }
        else
        {
            hud.MostrarMensajeGrande(anuncioSalto, 4f);
        }
        yield return suelo.DerrumbarResto();

        if (!hud.JuegoTerminado)
            hud.MostrarMensajeGrande("Escapaste... por ahora.", 5f);
    }

    IEnumerator Ataque(Action<bool> resultado)
    {
        Vector3 pj = jugador.transform.position;
        // La sombra sale de la oscuridad del pasillo, por detrás del jugador
        Vector3 inicio = new Vector3(Mathf.Clamp(pj.x, -12f, 12f), 0f, pj.z - distanciaAparicion);
        Vector3 fin = new Vector3(pj.x, 0f, pj.z - 1.1f);
        sombra.Aparecer(inicio, pj);
        SonidosJuego.Reproducir(SonidosJuego.Evento.Grito);
        hud.MostrarReaccion("¡LA SOMBRA ATACA!", "Pulsa E cuando la marca blanca entre en la zona roja",
                            zonaInicio, zonaFin);

        for (float t = 0f; ; t += Time.deltaTime)
        {
            float p = Mathf.Clamp01(t / duracionAtaque);
            sombra.transform.position = Vector3.Lerp(inicio, fin, Mathf.SmoothStep(0f, 1f, p));
            sombra.Mirar(jugador.transform.position);
            jugador.ApuntarHacia(sombra.PuntoMirada, 6f);
            hud.ActualizarReaccion(p);

            if (accionReaccion != null && accionReaccion.WasPressedThisFrame())
            {
                hud.OcultarReaccion();
                if (p >= zonaInicio && p <= zonaFin)
                {
                    hud.Destello(Color.white, 0.6f);
                    yield return sombra.Disipar(0.7f);
                    resultado(true);
                }
                else
                {
                    GestorJuego.Morir("Reaccionaste demasiado pronto. La sombra te alcanzó.");
                    resultado(false);
                }
                yield break;
            }

            if (p >= 1f)
            {
                hud.OcultarReaccion();
                GestorJuego.Morir("No reaccionaste a tiempo. La sombra te alcanzó.");
                resultado(false);
                yield break;
            }
            yield return null;
        }
    }
}
