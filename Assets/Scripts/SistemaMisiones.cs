using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Misiones cortas con tiempo límite. Cada habilidad nueva impone una misión:
/// si el tiempo se acaba antes de cumplirla, el jugador muere.
/// Solo corre una misión a la vez; las demás esperan en cola.
/// </summary>
public class SistemaMisiones : MonoBehaviour
{
    public HUDJuego hud;
    public SistemaCordura cordura;
    public JugadorPrimeraPersona jugador;
    [Tooltip("Texto cuando no hay misión. {0} = recuerdos recuperados, {1} = totales.")]
    public string objetivoGeneral = "recupera tus recuerdos ({0} / {1}) y encuentra la salida";
    [Tooltip("Segundos que se ve el anuncio de misión nueva o cumplida.")]
    public float duracionAnuncio = 3.5f;

    class Mision
    {
        public string texto;
        public float restante;
        public Func<bool> cumplida;
        public string motivoFallo;
        public string anuncio;
        public Action alIniciar;
        public bool anunciada;
    }

    Mision actual;
    readonly List<Mision> cola = new List<Mision>();

    public bool HayMision => actual != null;

    /// <summary>
    /// Agrega una misión. Con inmediata = true empieza ya y la que estaba en curso
    /// vuelve a la cola con el tiempo que le quedaba.
    /// </summary>
    public void Iniciar(string texto, float segundos, Func<bool> cumplida, string motivoFallo,
                        bool inmediata = false, string anuncio = null, Action alIniciar = null)
    {
        var m = new Mision { texto = texto, restante = segundos, cumplida = cumplida,
                             motivoFallo = motivoFallo, anuncio = anuncio, alIniciar = alIniciar };
        if (inmediata)
        {
            if (actual != null) cola.Insert(0, actual);
            actual = m;
            Anunciar(m);
        }
        else
        {
            cola.Add(m);
        }
    }

    void Update()
    {
        if (GestorJuego.Instancia != null && !GestorJuego.Instancia.Jugando) return;

        if (actual == null && cola.Count > 0)
        {
            actual = cola[0];
            cola.RemoveAt(0);
            if (!actual.anunciada) Anunciar(actual);
        }

        if (actual != null)
        {
            if (actual.cumplida != null && actual.cumplida())
            {
                hud.MostrarMensajeGrande("Misión cumplida: " + actual.texto, 2.5f);
                actual = null;
            }
            else
            {
                // El tiempo no corre mientras se lee una nota o durante una escena
                bool pausa = hud.LecturaAbierta || (jugador != null && jugador.Bloqueado);
                if (!pausa) actual.restante -= Time.deltaTime;
                if (actual.restante <= 0f)
                {
                    GestorJuego.Morir(actual.motivoFallo);
                    return;
                }
                hud.MostrarMision(actual.texto, actual.restante);
            }
        }

        if (actual == null && cordura != null)
            hud.MostrarMision(string.Format(objetivoGeneral, cordura.recuerdosObtenidos, cordura.recuerdosTotales));
    }

    void Anunciar(Mision m)
    {
        m.anunciada = true;
        m.alIniciar?.Invoke();
        hud.MostrarMensajeGrande(m.anuncio ?? $"Nueva misión: {m.texto} ({Mathf.CeilToInt(m.restante)} s)", duracionAnuncio);
    }
}
