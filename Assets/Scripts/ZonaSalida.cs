using UnityEngine;

/// <summary>
/// Trigger de la salida del instituto. Si el jugador entra con todos los recuerdos, gana;
/// si le faltan, se le avisa cuántos le quedan.
/// </summary>
[RequireComponent(typeof(Collider))]
public class ZonaSalida : MonoBehaviour
{
    [Tooltip("Texto cuando faltan recuerdos. {0} = recuperados, {1} = totales.")]
    public string mensajeIncompleto = "La puerta no cede. Aún no recuerdas lo suficiente ({0} / {1}).";
    [Tooltip("Segundos entre avisos mientras el jugador sigue dentro.")]
    public float esperaEntreAvisos = 4f;

    float proximoAviso;

    void Reset()
    {
        GetComponent<Collider>().isTrigger = true;
    }

    void OnTriggerEnter(Collider otro) => Comprobar(otro);
    void OnTriggerStay(Collider otro) => Comprobar(otro);

    void Comprobar(Collider otro)
    {
        var gestor = GestorJuego.Instancia;
        if (gestor == null || !gestor.Jugando) return;

        var cordura = otro.GetComponent<SistemaCordura>();
        if (cordura == null) return; // no es el jugador

        if (cordura.TieneTodosLosRecuerdos)
        {
            gestor.Ganar();
        }
        else if (Time.time >= proximoAviso && gestor.hud != null)
        {
            gestor.hud.MostrarMensajeGrande(
                string.Format(mensajeIncompleto, cordura.recuerdosObtenidos, cordura.recuerdosTotales), 3f);
            proximoAviso = Time.time + esperaEntreAvisos;
        }
    }
}
