using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Control en primera persona: caminar, mirar con el ratón (o el stick derecho),
/// saltar (cuando se desbloquea) e interactuar con lo que hay delante de la cámara.
/// Usa las acciones del Input System del proyecto (InputSystem_Actions, mapa "Player").
/// </summary>
[RequireComponent(typeof(CharacterController))]
public class JugadorPrimeraPersona : MonoBehaviour
{
    [Header("Movimiento y Cámara")]
    public float velocidad = 3f;
    public float velocidadCorrer = 5f;
    [Tooltip("Sensibilidad del ratón.")]
    public float sensibilidadMouse = 0.12f;
    [Tooltip("Grados por segundo al mirar con el stick del mando.")]
    public float sensibilidadMando = 140f;
    [Tooltip("Si se deja vacío, se usa la cámara hija del jugador.")]
    public Transform camaraJugador;

    [Header("Salto")]
    [Tooltip("El salto empieza bloqueado; lo desbloquea la secuencia de la sombra.")]
    public bool puedeSaltar = false;
    public float alturaSalto = 1.3f;

    [Header("Muerte")]
    [Tooltip("Si el jugador cae por debajo de esta altura, muere.")]
    public float alturaMuerte = -6f;

    [Header("Interacción")]
    public float distanciaInteraccion = 2.5f;

    /// <summary>Si es true, el jugador no puede moverse, mirar ni interactuar (escenas scriptadas).</summary>
    public bool Bloqueado { get; set; }

    CharacterController controller;
    SistemaCordura sistemaCordura;
    HUDJuego hud;
    float rotacionVertical;
    float velocidadCaida;

    InputAction accionMover, accionMirar, accionInteractuar, accionCorrer, accionSaltar, accionCancelar, accionClic;

    /// <summary>Transform de la cámara del jugador.</summary>
    public Transform Camara => camaraJugador;
    /// <summary>True si el jugador está apoyado en el suelo.</summary>
    public bool EnSuelo => controller != null && controller.isGrounded;

    static bool JuegoTerminado() => GestorJuego.Instancia != null && !GestorJuego.Instancia.Jugando;

    void Awake()
    {
        controller = GetComponent<CharacterController>();
        sistemaCordura = GetComponent<SistemaCordura>();
        hud = GetComponent<HUDJuego>();

        if (camaraJugador == null)
        {
            var cam = GetComponentInChildren<Camera>();
            if (cam != null) camaraJugador = cam.transform;
        }

        var acciones = InputSystem.actions;
        if (acciones == null)
        {
            Debug.LogError("No hay acciones de Input System para el proyecto. " +
                           "Asigna InputSystem_Actions en Project Settings > Input System Package.", this);
            enabled = false;
            return;
        }
        accionMover = acciones.FindAction("Player/Move", true);
        accionMirar = acciones.FindAction("Player/Look", true);
        accionInteractuar = acciones.FindAction("Player/Interact", true);
        accionCorrer = acciones.FindAction("Player/Sprint", true);
        accionSaltar = acciones.FindAction("Player/Jump", true);
        accionCancelar = acciones.FindAction("UI/Cancel");
        accionClic = acciones.FindAction("UI/Click");
    }

    void OnEnable()
    {
        accionMover?.Enable();
        accionMirar?.Enable();
        accionInteractuar?.Enable();
        accionCorrer?.Enable();
        accionSaltar?.Enable();
        accionCancelar?.Enable();
        accionClic?.Enable();
        BloquearCursor(true);
    }

    void Update()
    {
        if (JuegoTerminado()) return;

        if (transform.position.y < alturaMuerte)
        {
            GestorJuego.Morir("Caíste al vacío.");
            return;
        }

        // Escape (UI/Cancel) suelta el cursor; un clic (UI/Click) lo vuelve a capturar.
        bool cancelar = accionCancelar != null && accionCancelar.WasPressedThisFrame();
        if (cancelar && !EstaLeyendo())
            BloquearCursor(false);
        if (accionClic != null && accionClic.WasPressedThisFrame() && Cursor.lockState != CursorLockMode.Locked)
            BloquearCursor(true);

        if (EstaLeyendo())
        {
            // Mientras se lee una nota el jugador no se mueve; E o Escape la cierran.
            bool cerrar = accionInteractuar.WasPressedThisFrame() || cancelar;
            if (cerrar) hud.CerrarLectura();
            AplicarGravedad(Vector3.zero);
            return;
        }

        if (Bloqueado)
        {
            if (hud != null) hud.MostrarAviso(null);
            AplicarGravedad(Vector3.zero);
            return;
        }

        Mirar();
        Mover();
        DetectarInteraccion();
    }

    bool EstaLeyendo() => hud != null && hud.LecturaAbierta;

    /// <summary>Gira suavemente el cuerpo y la cámara para mirar hacia un punto.</summary>
    public void ApuntarHacia(Vector3 punto, float rapidez)
    {
        if (camaraJugador == null) return;
        Vector3 dir = punto - camaraJugador.position;
        if (dir.sqrMagnitude < 0.0001f) return;

        float k = 1f - Mathf.Exp(-rapidez * Time.deltaTime);
        float yaw = Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg;
        transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.Euler(0f, yaw, 0f), k);

        float pitch = -Mathf.Atan2(dir.y, new Vector2(dir.x, dir.z).magnitude) * Mathf.Rad2Deg;
        rotacionVertical = Mathf.Clamp(Mathf.Lerp(rotacionVertical, pitch, k), -80f, 80f);
        camaraJugador.localRotation = Quaternion.Euler(rotacionVertical, 0f, 0f);
    }

    void Mirar()
    {
        if (Cursor.lockState != CursorLockMode.Locked || camaraJugador == null) return;

        Vector2 mirar = accionMirar.ReadValue<Vector2>();
        bool esRaton = accionMirar.activeControl != null && accionMirar.activeControl.device is Pointer;
        mirar *= esRaton ? sensibilidadMouse : sensibilidadMando * Time.deltaTime;

        transform.Rotate(Vector3.up * mirar.x);
        rotacionVertical = Mathf.Clamp(rotacionVertical - mirar.y, -80f, 80f);
        camaraJugador.localRotation = Quaternion.Euler(rotacionVertical, 0f, 0f);
    }

    void Mover()
    {
        Vector2 entrada = accionMover.ReadValue<Vector2>();
        float rapidez = accionCorrer.IsPressed() ? velocidadCorrer : velocidad;
        Vector3 mover = (transform.right * entrada.x + transform.forward * entrada.y) * rapidez;

        if (puedeSaltar && controller.isGrounded && accionSaltar.WasPressedThisFrame())
            velocidadCaida = Mathf.Sqrt(2f * alturaSalto * -Physics.gravity.y);

        AplicarGravedad(mover);
    }

    void AplicarGravedad(Vector3 mover)
    {
        if (controller.isGrounded && velocidadCaida < 0f)
            velocidadCaida = -2f;
        velocidadCaida += Physics.gravity.y * Time.deltaTime;

        controller.Move((mover + Vector3.up * velocidadCaida) * Time.deltaTime);
    }

    void DetectarInteraccion()
    {
        ObjetoInteractuable objeto = null;
        if (camaraJugador != null &&
            Physics.Raycast(camaraJugador.position, camaraJugador.forward, out RaycastHit golpe,
                            distanciaInteraccion, ~0, QueryTriggerInteraction.Collide))
        {
            objeto = golpe.collider.GetComponentInParent<ObjetoInteractuable>();
        }

        if (hud != null) hud.MostrarAviso(objeto != null ? objeto.mensajeAlMirar : null);

        if (objeto != null && accionInteractuar.WasPressedThisFrame())
        {
            objeto.Interactuar(sistemaCordura);
            if (hud != null && !string.IsNullOrEmpty(objeto.textoLectura))
                hud.AbrirLectura(objeto.textoLectura);
        }
    }

    void BloquearCursor(bool bloquear)
    {
        Cursor.lockState = bloquear ? CursorLockMode.Locked : CursorLockMode.None;
        Cursor.visible = !bloquear;
    }
}
