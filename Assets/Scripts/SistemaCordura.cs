using System;
using System.Collections;
using UnityEngine;
using TMPro;

/// <summary>
/// Cordura (0–100 %) y recuerdos recuperados. Es la regla propia del juego:
/// cada nota sube o baja la cordura, y el nivel de cordura decide qué habilidades
/// tiene el jugador (ver SistemaHabilidades). Si la cordura llega a 0, el jugador pierde.
/// </summary>
public class SistemaCordura : MonoBehaviour
{
    [Header("Valores")]
    [Tooltip("Cordura al empezar.")]
    public float corduraActual = 100f;
    public float corduraMaxima = 100f;
    public int recuerdosObtenidos = 0;
    [Tooltip("Notas que hay en el nivel. Para ganar hay que recuperarlas todas.")]
    public int recuerdosTotales = 4;

    [Header("Interfaz (UI)")]
    [Tooltip("Si se dejan vacíos, los crea HUDJuego al iniciar.")]
    public TextMeshProUGUI textoCordura;
    public TextMeshProUGUI textoRecuerdos;
    public TextMeshProUGUI textoMensajeRecuerdo;
    [Tooltip("Segundos que se ve el mensaje de recuerdo recuperado.")]
    public float duracionMensaje = 4f;

    /// <summary>Se dispara cada vez que cambia la cordura (valor nuevo, cambio aplicado).</summary>
    public event Action<float, float> AlCambiarCordura;
    /// <summary>Se dispara al recuperar un recuerdo.</summary>
    public event Action<int> AlRecuperarRecuerdo;

    public bool TieneTodosLosRecuerdos => recuerdosObtenidos >= recuerdosTotales;
    public float Porcentaje => corduraMaxima > 0f ? corduraActual / corduraMaxima * 100f : 0f;

    Coroutine ocultarMensaje;

    void Start()
    {
        ActualizarUI();
        if (textoMensajeRecuerdo != null)
            textoMensajeRecuerdo.text = "";
    }

    public void ModificarCordura(float cantidad)
    {
        if (GestorJuego.Instancia != null && !GestorJuego.Instancia.Jugando) return;

        float antes = corduraActual;
        corduraActual = Mathf.Clamp(corduraActual + cantidad, 0f, corduraMaxima);
        ActualizarUI();
        if (!Mathf.Approximately(antes, corduraActual))
            AlCambiarCordura?.Invoke(corduraActual, corduraActual - antes);

        if (corduraActual <= 0f)
            GestorJuego.Morir("Tu cordura se quebró por completo.");
    }

    public void AgregarRecuerdo(string descripcion)
    {
        recuerdosObtenidos = Mathf.Min(recuerdosObtenidos + 1, recuerdosTotales);
        ActualizarUI();

        if (textoMensajeRecuerdo != null)
        {
            textoMensajeRecuerdo.text = "Recuerdo recuperado: " + descripcion;
            if (ocultarMensaje != null) StopCoroutine(ocultarMensaje);
            ocultarMensaje = StartCoroutine(OcultarMensaje());
        }
        AlRecuperarRecuerdo?.Invoke(recuerdosObtenidos);
    }

    IEnumerator OcultarMensaje()
    {
        yield return new WaitForSeconds(duracionMensaje);
        textoMensajeRecuerdo.text = "";
    }

    void ActualizarUI()
    {
        if (textoCordura != null)
        {
            textoCordura.text = "Cordura: " + Mathf.RoundToInt(Porcentaje) + "%";
            textoCordura.color = Porcentaje < 50f ? new Color(0.55f, 0.85f, 1f) : new Color(0.85f, 0.82f, 0.75f);
        }

        if (textoRecuerdos != null)
            textoRecuerdos.text = "Recuerdos: " + recuerdosObtenidos + " / " + recuerdosTotales;
    }
}
