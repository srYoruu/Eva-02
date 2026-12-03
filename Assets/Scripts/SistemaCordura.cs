using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using TMPro;

public class SistemaCordura : MonoBehaviour
{
    [Header("Valores")]
    public float corduraActual = 100f;
    public float corduraMaxima = 100f;
    public int recuerdosObtenidos = 0;
    public int recuerdosTotales = 1;

    [Header("Interfaz (UI)")]
    [Tooltip("Si se dejan vacíos, los crea HUDJuego al iniciar.")]
    public TextMeshProUGUI textoCordura;
    public TextMeshProUGUI textoRecuerdos;
    public TextMeshProUGUI textoMensajeRecuerdo;
    [Tooltip("Segundos que se ve el mensaje de recuerdo recuperado.")]
    public float duracionMensaje = 4f;

    Coroutine ocultarMensaje;

    void Start()
    {
        ActualizarUI();
        if (textoMensajeRecuerdo != null)
            textoMensajeRecuerdo.text = "";
    }

    public void ModificarCordura(float cantidad)
    {
        corduraActual = Mathf.Clamp(corduraActual + cantidad, 0f, corduraMaxima);
        ActualizarUI();

        if (corduraActual <= 0f)
        {
            SceneManager.LoadScene(SceneManager.GetActiveScene().name);
        }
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
    }

    IEnumerator OcultarMensaje()
    {
        yield return new WaitForSeconds(duracionMensaje);
        textoMensajeRecuerdo.text = "";
    }

    void ActualizarUI()
    {
        if (textoCordura != null)
            textoCordura.text = "Cordura: " + Mathf.RoundToInt(corduraActual) + "%";

        if (textoRecuerdos != null)
            textoRecuerdos.text = "Recuerdos: " + recuerdosObtenidos + " / " + recuerdosTotales;
    }
}
