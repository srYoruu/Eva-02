using UnityEngine;

/// <summary>
/// Trigger de peligro: si el jugador entra, muere con el motivo indicado.
/// Se usa, por ejemplo, para el vacío bajo el suelo derrumbado.
/// </summary>
[RequireComponent(typeof(Collider))]
public class ZonaMortal : MonoBehaviour
{
    [Tooltip("Texto que se muestra en la pantalla de muerte.")]
    public string motivo = "Caíste al vacío.";

    void Reset()
    {
        GetComponent<Collider>().isTrigger = true;
    }

    void OnTriggerEnter(Collider otro)
    {
        if (otro.GetComponent<JugadorPrimeraPersona>() != null)
            GestorJuego.Morir(motivo);
    }
}
