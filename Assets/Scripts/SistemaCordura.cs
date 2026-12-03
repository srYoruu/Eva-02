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
    public TextMeshProUGUI textoCordura;
    public TextMeshProUGUI textoRecuerdos;
    public TextMeshProUGUI textoMensajeRecuerdo;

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
        recuerdosObtenidos++;
        ActualizarUI();

        if (textoMensajeRecuerdo != null)
            textoMensajeRecuerdo.text = "Recuerdo recuperado: " + descripcion;
    }

    void ActualizarUI()
    {
        if (textoCordura != null)
            textoCordura.text = "Cordura: " + Mathf.RoundToInt(corduraActual) + "%";

        if (textoRecuerdos != null)
            textoRecuerdos.text = "Recuerdos: " + recuerdosObtenidos + " / " + recuerdosTotales;
    }
}