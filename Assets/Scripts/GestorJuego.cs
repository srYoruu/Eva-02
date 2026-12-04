using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

/// <summary>Estados posibles de la partida.</summary>
public enum EstadoJuego { Jugando, Victoria, Derrota }

/// <summary>
/// Lleva el estado de la partida (jugando, victoria, derrota) y el reinicio.
/// Hay uno por escena; los demás scripts lo encuentran con GestorJuego.Instancia.
/// </summary>
public class GestorJuego : MonoBehaviour
{
    public static GestorJuego Instancia { get; private set; }

    [Tooltip("Interfaz donde se muestran las pantallas de victoria y derrota.")]
    public HUDJuego hud;

    [Tooltip("Texto de la pantalla de victoria: la revelación del protagonista.")]
    [TextArea(3, 8)]
    public string textoVictoria =
        "Cruzas la puerta... y no la abres: la atraviesas.\n" +
        "Ahora lo recuerdas todo. Nunca saliste de este instituto.\n" +
        "Eres un fantasma.";

    public EstadoJuego Estado { get; private set; } = EstadoJuego.Jugando;
    public bool Jugando => Estado == EstadoJuego.Jugando;

    /// <summary>Se dispara al cambiar de estado (por ejemplo, para sonidos de victoria o muerte).</summary>
    public event Action<EstadoJuego> AlCambiarEstado;

    InputAction accionReiniciar;

    void Awake()
    {
        Instancia = this;
        if (hud == null) hud = FindFirstObjectByType<HUDJuego>();
        accionReiniciar = InputSystem.actions != null ? InputSystem.actions.FindAction("Player/Reiniciar") : null;
    }

    void OnEnable() => accionReiniciar?.Enable();

    void OnDestroy()
    {
        if (Instancia == this) Instancia = null;
    }

    void Update()
    {
        // En victoria o derrota, R (o Start en el mando) reinicia la escena
        if (!Jugando && accionReiniciar != null && accionReiniciar.WasPressedThisFrame())
            Reiniciar();
    }

    public void Perder(string motivo)
    {
        if (!Jugando) return;
        Estado = EstadoJuego.Derrota;
        if (hud != null) hud.MostrarMuerte(motivo);
        AlCambiarEstado?.Invoke(Estado);
    }

    public void Ganar()
    {
        if (!Jugando) return;
        Estado = EstadoJuego.Victoria;
        if (hud != null) hud.MostrarVictoria(textoVictoria);
        AlCambiarEstado?.Invoke(Estado);
    }

    /// <summary>Vuelve a cargar la escena desde cero.</summary>
    public void Reiniciar()
    {
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    /// <summary>Atajo para morir aunque no haya GestorJuego en la escena.</summary>
    public static void Morir(string motivo)
    {
        if (Instancia != null) Instancia.Perder(motivo);
        else Debug.LogWarning("No hay GestorJuego en la escena. Motivo de muerte: " + motivo);
    }
}
