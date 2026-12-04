using UnityEngine;

/// <summary>
/// Algo que el jugador puede mirar y usar con E.
/// Necesita un collider (en este objeto o en un hijo) para que el rayo del jugador lo encuentre.
/// </summary>
public class ObjetoInteractuable : MonoBehaviour
{
    [Header("Interacción")]
    public string mensajeAlMirar = "Presiona E para interactuar";
    [Tooltip("Si tiene texto, se muestra en pantalla completa al interactuar (por ejemplo, una nota).")]
    [TextArea(2, 6)] public string textoLectura;

    [Header("Efectos (solo la primera vez)")]
    public float cambioCordura;
    public bool agregarRecuerdo;
    public string descripcionRecuerdo;
    [Tooltip("Sonido que se reproduce la primera vez que se usa.")]
    public AudioClip sonido;

    /// <summary>Se dispara la primera vez que el jugador usa este objeto.</summary>
    public event System.Action<ObjetoInteractuable> AlUsar;

    bool usado;

    /// <summary>True después del primer uso.</summary>
    public bool Usado => usado;

    public void Interactuar(SistemaCordura sistemaCordura)
    {
        if (usado) return;
        usado = true;
        AlUsar?.Invoke(this);

        if (sonido != null)
            AudioSource.PlayClipAtPoint(sonido, transform.position);

        if (sistemaCordura == null)
        {
            Debug.LogWarning("Falta el SistemaCordura en el jugador: no se aplican cordura ni recuerdos.", this);
            return;
        }

        if (cambioCordura != 0f)
            sistemaCordura.ModificarCordura(cambioCordura);

        if (agregarRecuerdo)
            sistemaCordura.AgregarRecuerdo(descripcionRecuerdo);
    }
}
