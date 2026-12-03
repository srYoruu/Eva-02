using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using TMPro;

/// <summary>
/// Crea la interfaz del juego al iniciar: cordura, recuerdos, aviso de interacción,
/// mensajes, lectura de notas, el panel de reacción rápida y la pantalla de muerte.
/// Va en el jugador, junto a SistemaCordura. Se arma por código para no depender
/// de un Canvas en la escena.
/// </summary>
public class HUDJuego : MonoBehaviour
{
    [Tooltip("Fuente de los textos. Si se deja vacía, se usa la predeterminada de TextMesh Pro.")]
    public TMP_FontAsset fuente;
    public Color colorTexto = new Color(0.85f, 0.82f, 0.75f);
    public Color colorTinta = new Color(0.45f, 0.03f, 0.03f);
    public Color colorPeligro = new Color(0.75f, 0.05f, 0.05f);

    RectTransform raiz;
    TextMeshProUGUI textoAviso;
    GameObject panelLectura;
    TextMeshProUGUI textoLectura;
    TextMeshProUGUI textoGrande;
    Coroutine ocultarGrande;

    GameObject panelReaccion;
    TextMeshProUGUI tituloReaccion, instruccionReaccion;
    RectTransform zonaReaccion, marcaReaccion;

    GameObject panelMuerte;
    TextMeshProUGUI textoMotivo;
    Image destello;
    Coroutine rutinaDestello;

    public bool LecturaAbierta => panelLectura != null && panelLectura.activeSelf;
    public bool JuegoTerminado { get; private set; }

    void Awake()
    {
        if (fuente == null) fuente = TMP_Settings.defaultFontAsset;

        var canvasGO = new GameObject("HUD", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        var canvas = canvasGO.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 10;
        var escala = canvasGO.GetComponent<CanvasScaler>();
        escala.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        escala.referenceResolution = new Vector2(1920, 1080);
        escala.matchWidthOrHeight = 0.5f;
        raiz = (RectTransform)canvasGO.transform;

        CrearEventSystem();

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

        textoGrande = CrearTexto(raiz, "MensajeGrande", "", 46, TextAlignmentOptions.Center,
                                 new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 260), new Vector2(1600, 160));
        textoGrande.fontStyle = FontStyles.Bold;
        textoGrande.gameObject.SetActive(false);

        CrearPanelLectura();
        CrearPanelReaccion();
        CrearPanelMuerte();

        // Destello a pantalla completa, por encima de todo (no bloquea clics)
        destello = CrearImagen(raiz, "Destello", Color.clear, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);

        // Conectar con SistemaCordura si sus textos no están asignados
        var sistema = GetComponent<SistemaCordura>();
        if (sistema != null)
        {
            if (sistema.textoCordura == null) sistema.textoCordura = cordura;
            if (sistema.textoRecuerdos == null) sistema.textoRecuerdos = recuerdos;
            if (sistema.textoMensajeRecuerdo == null) sistema.textoMensajeRecuerdo = mensaje;
        }
    }

    void Update()
    {
        if (!JuegoTerminado || Keyboard.current == null) return;
        if (Keyboard.current.rKey.wasPressedThisFrame || Keyboard.current.enterKey.wasPressedThisFrame ||
            Keyboard.current.numpadEnterKey.wasPressedThisFrame)
            Reiniciar();
    }

    // ---------- Avisos y mensajes ----------

    public void MostrarAviso(string texto)
    {
        bool mostrar = !string.IsNullOrEmpty(texto);
        if (textoAviso.gameObject.activeSelf != mostrar) textoAviso.gameObject.SetActive(mostrar);
        if (mostrar) textoAviso.text = texto;
    }

    /// <summary>Muestra un texto grande en el centro durante unos segundos.</summary>
    public void MostrarMensajeGrande(string texto, float duracion)
    {
        textoGrande.text = texto;
        textoGrande.gameObject.SetActive(true);
        if (ocultarGrande != null) StopCoroutine(ocultarGrande);
        ocultarGrande = StartCoroutine(OcultarGrande(duracion));
    }

    IEnumerator OcultarGrande(float duracion)
    {
        yield return new WaitForSeconds(duracion);
        textoGrande.gameObject.SetActive(false);
    }

    /// <summary>Destello de color a pantalla completa que se desvanece.</summary>
    public void Destello(Color color, float duracion)
    {
        if (rutinaDestello != null) StopCoroutine(rutinaDestello);
        rutinaDestello = StartCoroutine(RutinaDestello(color, duracion));
    }

    IEnumerator RutinaDestello(Color color, float duracion)
    {
        for (float t = 0f; t < duracion; t += Time.deltaTime)
        {
            destello.color = new Color(color.r, color.g, color.b, color.a * (1f - t / duracion));
            yield return null;
        }
        destello.color = Color.clear;
    }

    // ---------- Lectura de notas ----------

    public void AbrirLectura(string texto)
    {
        MostrarAviso(null);
        textoLectura.text = texto;
        panelLectura.SetActive(true);
    }

    public void CerrarLectura() => panelLectura.SetActive(false);

    // ---------- Reacción rápida (pulsar en el momento justo) ----------

    /// <summary>Muestra el panel de reacción con una zona de acierto entre zonaInicio y zonaFin (0..1).</summary>
    public void MostrarReaccion(string titulo, string instruccion, float zonaInicio, float zonaFin)
    {
        MostrarAviso(null);
        tituloReaccion.text = titulo;
        instruccionReaccion.text = instruccion;
        zonaReaccion.anchorMin = new Vector2(zonaInicio, 0f);
        zonaReaccion.anchorMax = new Vector2(zonaFin, 1f);
        zonaReaccion.offsetMin = zonaReaccion.offsetMax = Vector2.zero;
        ActualizarReaccion(0f);
        panelReaccion.SetActive(true);
    }

    /// <summary>Mueve la marca de la barra (0 = inicio, 1 = la sombra te alcanza).</summary>
    public void ActualizarReaccion(float progreso)
    {
        marcaReaccion.anchorMin = new Vector2(progreso, 0f);
        marcaReaccion.anchorMax = new Vector2(progreso, 1f);
        marcaReaccion.anchoredPosition = Vector2.zero;
    }

    public void OcultarReaccion() => panelReaccion.SetActive(false);

    // ---------- Muerte ----------

    public void MostrarMuerte(string motivo)
    {
        if (JuegoTerminado) return;
        JuegoTerminado = true;

        MostrarAviso(null);
        panelLectura.SetActive(false);
        panelReaccion.SetActive(false);
        textoGrande.gameObject.SetActive(false);

        textoMotivo.text = motivo;
        panelMuerte.SetActive(true);
        Destello(new Color(0.6f, 0f, 0f, 1f), 1.2f);

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    /// <summary>Vuelve a cargar la escena desde cero.</summary>
    public void Reiniciar()
    {
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    // ---------- Construcción de la interfaz ----------

    void CrearEventSystem()
    {
        if (FindFirstObjectByType<EventSystem>() != null) return;
        var es = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
        es.GetComponent<InputSystemUIInputModule>().AssignDefaultActions();
    }

    void CrearPanelLectura()
    {
        panelLectura = CrearImagen(raiz, "PanelLectura", new Color(0f, 0f, 0f, 0.85f),
                                   Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero).gameObject;
        var rtPanel = (RectTransform)panelLectura.transform;

        var hoja = CrearImagen(rtPanel, "Hoja", new Color(0.78f, 0.74f, 0.62f),
                               new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(760, 900));
        hoja.rectTransform.localRotation = Quaternion.Euler(0, 0, -2f);

        textoLectura = CrearTexto(hoja.rectTransform, "TextoNota", "", 64, TextAlignmentOptions.Center,
                                  Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        textoLectura.rectTransform.offsetMin = new Vector2(60, 60);
        textoLectura.rectTransform.offsetMax = new Vector2(-60, -60);
        textoLectura.color = colorTinta;
        textoLectura.fontStyle = FontStyles.Italic;

        var cerrar = CrearTexto(rtPanel, "Cerrar", "E / Esc para cerrar", 26, TextAlignmentOptions.Center,
                                new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 50), new Vector2(600, 40));
        cerrar.color = new Color(1f, 1f, 1f, 0.4f);
        panelLectura.SetActive(false);
    }

    void CrearPanelReaccion()
    {
        // Ventana grande en el centro de la pantalla
        var panel = CrearImagen(raiz, "PanelReaccion", new Color(0.02f, 0f, 0f, 0.8f),
                                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, -60), new Vector2(1200, 420));
        panelReaccion = panel.gameObject;
        var rt = panel.rectTransform;

        tituloReaccion = CrearTexto(rt, "Titulo", "", 72, TextAlignmentOptions.Center,
                                    new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -30), new Vector2(1150, 100));
        tituloReaccion.color = colorPeligro;
        tituloReaccion.fontStyle = FontStyles.Bold;

        instruccionReaccion = CrearTexto(rt, "Instruccion", "", 36, TextAlignmentOptions.Center,
                                         new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -140), new Vector2(1150, 60));

        var barra = CrearImagen(rt, "Barra", new Color(0.15f, 0.15f, 0.15f, 1f),
                                new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 110), new Vector2(1000, 70));
        zonaReaccion = CrearImagen(barra.rectTransform, "Zona", new Color(colorPeligro.r, colorPeligro.g, colorPeligro.b, 0.9f),
                                   Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero).rectTransform;
        marcaReaccion = CrearImagen(barra.rectTransform, "Marca", Color.white,
                                    new Vector2(0, 0), new Vector2(0, 1), Vector2.zero, new Vector2(12, 30)).rectTransform;
        marcaReaccion.pivot = new Vector2(0.5f, 0.5f);

        var tecla = CrearTexto(rt, "Tecla", "[ E ]", 40, TextAlignmentOptions.Center,
                               new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 30), new Vector2(400, 60));
        tecla.fontStyle = FontStyles.Bold;
        panelReaccion.SetActive(false);
    }

    void CrearPanelMuerte()
    {
        var panel = CrearImagen(raiz, "PanelMuerte", new Color(0f, 0f, 0f, 0.92f),
                                Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        panelMuerte = panel.gameObject;
        var rt = panel.rectTransform;

        var titulo = CrearTexto(rt, "Titulo", "HAS MUERTO", 120, TextAlignmentOptions.Center,
                                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 170), new Vector2(1600, 160));
        titulo.color = colorPeligro;
        titulo.fontStyle = FontStyles.Bold;

        textoMotivo = CrearTexto(rt, "Motivo", "", 38, TextAlignmentOptions.Center,
                                 new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 40), new Vector2(1500, 80));
        textoMotivo.fontStyle = FontStyles.Italic;

        var boton = CrearImagen(rt, "BotonReiniciar", new Color(0.35f, 0.02f, 0.02f, 1f),
                                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, -110), new Vector2(420, 100));
        boton.raycastTarget = true;
        var b = boton.gameObject.AddComponent<Button>();
        var colores = b.colors;
        colores.highlightedColor = new Color(1f, 0.65f, 0.65f);
        colores.pressedColor = new Color(0.7f, 0.7f, 0.7f);
        b.colors = colores;
        b.onClick.AddListener(Reiniciar);
        var etiqueta = CrearTexto(boton.rectTransform, "Texto", "Reiniciar", 48, TextAlignmentOptions.Center,
                                  Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        etiqueta.fontStyle = FontStyles.Bold;

        var pista = CrearTexto(rt, "Pista", "o presiona R / Enter", 26, TextAlignmentOptions.Center,
                               new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, -200), new Vector2(600, 40));
        pista.color = new Color(1f, 1f, 1f, 0.4f);
        panelMuerte.SetActive(false);
    }

    Image CrearImagen(RectTransform padre, string nombre, Color color, Vector2 anclaMin, Vector2 anclaMax,
                      Vector2 posicion, Vector2 tamanoCaja)
    {
        var go = new GameObject(nombre, typeof(RectTransform), typeof(Image));
        var rt = (RectTransform)go.transform;
        rt.SetParent(padre, false);
        Colocar(rt, anclaMin, anclaMax, posicion, tamanoCaja);
        var img = go.GetComponent<Image>();
        img.color = color;
        img.raycastTarget = false;
        return img;
    }

    TextMeshProUGUI CrearTexto(RectTransform padre, string nombre, string texto, float tamano,
                               TextAlignmentOptions alineacion, Vector2 anclaMin, Vector2 anclaMax,
                               Vector2 posicion, Vector2 tamanoCaja)
    {
        var go = new GameObject(nombre, typeof(RectTransform));
        var rt = (RectTransform)go.transform;
        rt.SetParent(padre, false);
        Colocar(rt, anclaMin, anclaMax, posicion, tamanoCaja);

        var tmp = go.AddComponent<TextMeshProUGUI>();
        if (fuente != null) tmp.font = fuente;
        tmp.text = texto;
        tmp.fontSize = tamano;
        tmp.alignment = alineacion;
        tmp.color = colorTexto;
        tmp.raycastTarget = false;
        return tmp;
    }

    static void Colocar(RectTransform rt, Vector2 anclaMin, Vector2 anclaMax, Vector2 posicion, Vector2 tamanoCaja)
    {
        rt.anchorMin = anclaMin;
        rt.anchorMax = anclaMax;
        rt.pivot = new Vector2(anclaMin.x == anclaMax.x ? anclaMin.x : 0.5f, anclaMin.y == anclaMax.y ? anclaMin.y : 0.5f);
        rt.anchoredPosition = posicion;
        rt.sizeDelta = tamanoCaja;
    }
}
