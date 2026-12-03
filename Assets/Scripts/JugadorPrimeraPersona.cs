using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Control en primera persona: caminar, mirar con el ratón (o el stick derecho)
/// e interactuar con lo que hay delante de la cámara.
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

    [Header("Interacción")]
    public float distanciaInteraccion = 2.5f;

    CharacterController controller;
    SistemaCordura sistemaCordura;
    HUDJuego hud;
    float rotacionVertical;
    float velocidadCaida;

    InputAction accionMover, accionMirar, accionInteractuar, accionCorrer;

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
    }

    void OnEnable()
    {
        accionMover?.Enable();
        accionMirar?.Enable();
        accionInteractuar?.Enable();
        accionCorrer?.Enable();
        BloquearCursor(true);
    }

    void Update()
    {
        // Escape suelta el cursor; un clic lo vuelve a capturar.
        if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame && !EstaLeyendo())
            BloquearCursor(false);
        if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame && Cursor.lockState != CursorLockMode.Locked)
            BloquearCursor(true);

        if (EstaLeyendo())
        {
            // Mientras se lee una nota el jugador no se mueve; E o Escape la cierran.
            bool cerrar = accionInteractuar.WasPressedThisFrame() ||
                          (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame);
            if (cerrar) hud.CerrarLectura();
            AplicarGravedad(Vector3.zero);
            return;
        }

        Mirar();
        Mover();
        DetectarInteraccion();
    }

    bool EstaLeyendo() => hud != null && hud.LecturaAbierta;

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
