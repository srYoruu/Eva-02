using UnityEngine;
using TMPro;

public class JugadorPrimeraPersona : MonoBehaviour
{
    [Header("Movimiento y Cámara")]
    public float velocidad = 4.5f;
    public float sensibilidadMouse = 2f;
    public Transform camaraJugador;

    [Header("Interacción")]
    public float distanciaInteraccion = 3.5f;
    public TextMeshProUGUI textoInteraccion;

    private CharacterController controller;
    private SistemaCordura sistemaCordura;
    private float rotacionVertical = 0f;
    private float velocidadCaida = 0f;

    void Start()
    {
        controller = GetComponent<CharacterController>();
        sistemaCordura = GetComponent<SistemaCordura>();
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    void Update()
    {
        MoverYMirar();
        DetectarInteraccion();
    }

    void MoverYMirar()
    {
        float mouseX = Input.GetAxis("Mouse X") * sensibilidadMouse;
        float mouseY = Input.GetAxis("Mouse Y") * sensibilidadMouse;

        transform.Rotate(Vector3.up * mouseX);

        rotacionVertical -= mouseY;
        rotacionVertical = Mathf.Clamp(rotacionVertical, -80f, 80f);
        camaraJugador.localRotation = Quaternion.Euler(rotacionVertical, 0f, 0f);

        float x = Input.GetAxis("Horizontal");
        float z = Input.GetAxis("Vertical");
        Vector3 mover = transform.right * x + transform.forward * z;

        if (controller.isGrounded && velocidadCaida < 0)
            velocidadCaida = -2f;
        velocidadCaida += -9.81f * Time.deltaTime;

        controller.Move(((mover * velocidad) + (Vector3.up * velocidadCaida)) * Time.deltaTime);
    }

    void DetectarInteraccion()
    {
        Ray rayo = new Ray(camaraJugador.position, camaraJugador.forward);
        RaycastHit golpe;

        if (Physics.Raycast(rayo, out golpe, distanciaInteraccion))
        {
            ObjetoInteractuable objeto = golpe.collider.GetComponent<ObjetoInteractuable>();
            if (objeto != null)
            {
                if (textoInteraccion != null)
                {
                    textoInteraccion.gameObject.SetActive(true);
                    textoInteraccion.text = objeto.mensajeAlMirar;
                }

                if (Input.GetKeyDown(KeyCode.E))
                {
                    objeto.Interactuar(sistemaCordura);
                }
                return;
            }
        }

        if (textoInteraccion != null)
            textoInteraccion.gameObject.SetActive(false);
    }
}