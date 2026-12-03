using UnityEngine;

/// <summary>
/// Hace parpadear una luz de forma irregular, como una bombilla en mal estado.
/// Combina un temblor suave (ruido Perlin) con apagones cortos al azar.
/// </summary>
[RequireComponent(typeof(Light))]
public class LuzParpadeante : MonoBehaviour
{
    [Tooltip("Intensidad normal de la luz.")]
    [SerializeField] float intensidadBase = 5f;

    [Tooltip("Cuánto oscila la intensidad alrededor de la base (0 = nada, 1 = mucho).")]
    [SerializeField, Range(0f, 1f)] float variacion = 0.3f;

    [Tooltip("Velocidad del temblor suave.")]
    [SerializeField] float velocidad = 7f;

    [Tooltip("Apagones por segundo, en promedio.")]
    [SerializeField] float apagonesPorSegundo = 0.4f;

    [Tooltip("Duración mínima y máxima de cada apagón, en segundos.")]
    [SerializeField] Vector2 duracionApagon = new Vector2(0.04f, 0.3f);

    Light luz;
    float semilla;
    float apagadaHasta;

    void Awake()
    {
        luz = GetComponent<Light>();
        semilla = Random.value * 100f;
    }

    void Update()
    {
        if (Time.time < apagadaHasta)
        {
            luz.intensity = intensidadBase * 0.03f;
            return;
        }

        if (Random.value < apagonesPorSegundo * Time.deltaTime)
        {
            apagadaHasta = Time.time + Random.Range(duracionApagon.x, duracionApagon.y);
        }

        float ruido = Mathf.PerlinNoise(semilla, Time.time * velocidad); // 0..1
        luz.intensity = intensidadBase * (1f - variacion + 2f * variacion * ruido);
    }
}
