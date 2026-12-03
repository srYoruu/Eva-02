using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// Crea la interfaz del juego al iniciar: cordura, recuerdos, aviso de interacción,
/// mensajes y la vista de lectura de notas. Va en el jugador, junto a SistemaCordura.
/// Se arma por código para no depender de un Canvas en la escena.
/// </summary>
public class HUDJuego : MonoBehaviour
{
    [Tooltip("Fuente de los textos. Si se deja vacía, se usa la predeterminada de TextMesh Pro.")]
    public TMP_FontAsset fuente;
    public Color colorTexto = new Color(0.85f, 0.82f, 0.75f);
    public Color colorTinta = new Color(0.45f, 0.03f, 0.03f);

    TextMeshProUGUI textoAviso;
    GameObject panelLectura;
    TextMeshProUGUI textoLectura;

    public bool LecturaAbierta => panelLectura != null && panelLectura.activeSelf;

    void Awake()
    {
        if (fuente == null) fuente = TMP_Settings.defaultFontAsset;

        var canvasGO = new GameObject("HUD", typeof(Canvas), typeof(CanvasScaler));
        var canvas = canvasGO.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 10;
        var escala = canvasGO.GetComponent<CanvasScaler>();
        escala.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        escala.referenceResolution = new Vector2(1920, 1080);
        escala.matchWidthOrHeight = 0.5f;
        var raiz = (RectTransform)canvasGO.transform;

        // Punto de mira
        var mira = CrearTexto(raiz, "Mira", "·", 48, TextAlignmentOptions.Center,
                              new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(40, 40));
        mira.color = new Color(1f, 1f, 1f, 0.5f);

        var cordura = CrearTexto(raiz, "Cordura", "", 30, TextAlignmentOptions.TopLeft,
                                 new Vector2(0, 1), new Vector2(0, 1), new Vector2(40, -30), new Vector2(500, 45));
        var recuerdos = CrearTexto(raiz, "Recuerdos", "", 30, TextAlignmentOptions.TopLeft,
                                   new Vector2(0, 1), new Vector2(0, 1), new Vector2(40, -75), new Vector2(500, 45));
        var mensaje = CrearTexto(raiz, "MensajeRecuerdo", "", 34, TextAlignmentOptions.Center,
                                 new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -160), new Vector2(1400, 60));
        mensaje.fontStyle = FontStyles.Italic;

        textoAviso = CrearTexto(raiz, "AvisoInteraccion", "", 30, TextAlignmentOptions.Center,
                                new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 220), new Vector2(1200, 50));
        textoAviso.gameObject.SetActive(false);

        // Vista de lectura: fondo oscuro con el texto de la nota en grande
        panelLectura = new GameObject("PanelLectura", typeof(RectTransform), typeof(Image));
        var rtPanel = (RectTransform)panelLectura.transform;
        rtPanel.SetParent(raiz, false);
        rtPanel.anchorMin = Vector2.zero;
        rtPanel.anchorMax = Vector2.one;
        rtPanel.offsetMin = rtPanel.offsetMax = Vector2.zero;
        panelLectura.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0.85f);

        var hoja = new GameObject("Hoja", typeof(RectTransform), typeof(Image));
        var rtHoja = (RectTransform)hoja.transform;
        rtHoja.SetParent(rtPanel, false);
        rtHoja.sizeDelta = new Vector2(760, 900);
        rtHoja.localRotation = Quaternion.Euler(0, 0, -2f);
        hoja.GetComponent<Image>().color = new Color(0.78f, 0.74f, 0.62f);

        textoLectura = CrearTexto(rtHoja, "TextoNota", "", 64, TextAlignmentOptions.Center,
                                  Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        var rtTexto = textoLectura.rectTransform;
        rtTexto.offsetMin = new Vector2(60, 60);
        rtTexto.offsetMax = new Vector2(-60, -60);
        textoLectura.color = colorTinta;
        textoLectura.fontStyle = FontStyles.Italic;

        var cerrar = CrearTexto(rtPanel, "Cerrar", "E / Esc para cerrar", 26, TextAlignmentOptions.Center,
                                new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 50), new Vector2(600, 40));
        cerrar.color = new Color(1f, 1f, 1f, 0.4f);
        panelLectura.SetActive(false);

        // Conectar con SistemaCordura si sus textos no están asignados
        var sistema = GetComponent<SistemaCordura>();
        if (sistema != null)
        {
            if (sistema.textoCordura == null) sistema.textoCordura = cordura;
            if (sistema.textoRecuerdos == null) sistema.textoRecuerdos = recuerdos;
            if (sistema.textoMensajeRecuerdo == null) sistema.textoMensajeRecuerdo = mensaje;
        }
    }

    public void MostrarAviso(string texto)
    {
        bool mostrar = !string.IsNullOrEmpty(texto);
        if (textoAviso.gameObject.activeSelf != mostrar) textoAviso.gameObject.SetActive(mostrar);
        if (mostrar) textoAviso.text = texto;
    }

    public void AbrirLectura(string texto)
    {
        MostrarAviso(null);
        textoLectura.text = texto;
        panelLectura.SetActive(true);
    }

    public void CerrarLectura() => panelLectura.SetActive(false);

    TextMeshProUGUI CrearTexto(RectTransform padre, string nombre, string texto, float tamano,
                               TextAlignmentOptions alineacion, Vector2 anclaMin, Vector2 anclaMax,
                               Vector2 posicion, Vector2 tamanoCaja)
    {
        var go = new GameObject(nombre, typeof(RectTransform));
        var rt = (RectTransform)go.transform;
        rt.SetParent(padre, false);
        rt.anchorMin = anclaMin;
        rt.anchorMax = anclaMax;
        rt.pivot = new Vector2(anclaMin.x == anclaMax.x ? anclaMin.x : 0.5f, anclaMin.y == anclaMax.y ? anclaMin.y : 0.5f);
        rt.anchoredPosition = posicion;
        rt.sizeDelta = tamanoCaja;

        var tmp = go.AddComponent<TextMeshProUGUI>();
        if (fuente != null) tmp.font = fuente;
        tmp.text = texto;
        tmp.fontSize = tamano;
        tmp.alignment = alineacion;
        tmp.color = colorTexto;
        tmp.raycastTarget = false;
        return tmp;
    }
}
