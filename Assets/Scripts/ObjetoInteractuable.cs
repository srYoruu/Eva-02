using UnityEngine;

public class ObjetoInteractuable : MonoBehaviour
{
    [Header("Interacción")]
    public string mensajeAlMirar = "Presiona E para interactuar";
    public float cambioCordura;
    public bool agregarRecuerdo;
    public string descripcionRecuerdo;

    public void Interactuar(SistemaCordura sistemaCordura)
    {
        if (sistemaCordura == null)
        {
            Debug.LogWarning("No se puede interactuar: falta el SistemaCordura.", this);
            return;
        }

        if (cambioCordura != 0f)
            sistemaCordura.ModificarCordura(cambioCordura);

        if (agregarRecuerdo)
            sistemaCordura.AgregarRecuerdo(descripcionRecuerdo);
    }
}
