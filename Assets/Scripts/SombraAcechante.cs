using System.Collections;
using UnityEngine;

/// <summary>
/// Figura oscura que flota y se disipa. El movimiento hacia el jugador lo controla SecuenciaTerror.
/// Debe empezar desactivada en la escena.
/// </summary>
public class SombraAcechante : MonoBehaviour
{
    [Tooltip("Hijo con la parte visible; es lo que flota y tiembla.")]
    public Transform cuerpo;
    [Tooltip("Punto entre los ojos: hacia donde mira la cámara del jugador.")]
    public Transform ojos;
    public float amplitudFlotar = 0.08f;
    public float frecuenciaFlotar = 1.7f;
    public float temblor = 0.03f;

    Vector3 escalaBase = Vector3.one;

    public Vector3 PuntoMirada => ojos != null ? ojos.position : transform.position + Vector3.up * 2f;

    void Awake()
    {
        escalaBase = transform.localScale;
    }

    void Update()
    {
        if (cuerpo == null) return;
        cuerpo.localPosition = new Vector3(0f, Mathf.Sin(Time.time * frecuenciaFlotar) * amplitudFlotar, 0f)
                               + Random.insideUnitSphere * temblor;
    }

    public void Aparecer(Vector3 posicion, Vector3 mirarA)
    {
        gameObject.SetActive(true);
        transform.localScale = escalaBase;
        transform.position = posicion;
        Mirar(mirarA);
    }

    public void Mirar(Vector3 punto)
    {
        Vector3 dir = punto - transform.position;
        dir.y = 0f;
        if (dir.sqrMagnitude > 0.0001f)
            transform.rotation = Quaternion.LookRotation(dir);
    }

    /// <summary>Se encoge y se hunde hasta desaparecer.</summary>
    public IEnumerator Disipar(float duracion)
    {
        Vector3 inicio = transform.position;
        for (float t = 0f; t < duracion; t += Time.deltaTime)
        {
            float k = t / duracion;
            transform.localScale = new Vector3(escalaBase.x * (1f + k), escalaBase.y * (1f - k), escalaBase.z * (1f + k));
            transform.position = inicio + Vector3.down * k * 0.5f;
            yield return null;
        }
        gameObject.SetActive(false);
        transform.localScale = escalaBase;
    }
}
