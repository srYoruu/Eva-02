using UnityEngine;

/// <summary>
/// Columna de luz temporal que señala un lugar (la próxima nota o la salida).
/// La crean la visión espectral y el sacrificio de cordura.
/// </summary>
public class MarcadorRevelacion : MonoBehaviour
{
    Light foco, brillo;
    float duracion, inicio, intensidadFoco, intensidadBrillo;

    public static MarcadorRevelacion Crear(Vector3 posicion, float duracion, Color color)
    {
        var go = new GameObject("MarcadorRevelacion");
        go.transform.position = posicion;
        var m = go.AddComponent<MarcadorRevelacion>();
        m.duracion = duracion;
        m.inicio = Time.time;

        // Foco desde arriba, como un haz de luz sobre el objetivo
        var gFoco = new GameObject("Haz");
        gFoco.transform.SetParent(go.transform, false);
        gFoco.transform.localPosition = Vector3.up * 5f;
        gFoco.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        m.foco = gFoco.AddComponent<Light>();
        m.foco.type = LightType.Spot;
        m.foco.color = color;
        m.foco.range = 9f;
        m.foco.spotAngle = 30f;
        m.foco.intensity = m.intensidadFoco = 12f;

        // Brillo suave alrededor
        var gBrillo = new GameObject("Brillo");
        gBrillo.transform.SetParent(go.transform, false);
        gBrillo.transform.localPosition = Vector3.up * 0.8f;
        m.brillo = gBrillo.AddComponent<Light>();
        m.brillo.type = LightType.Point;
        m.brillo.color = color;
        m.brillo.range = 3f;
        m.brillo.intensity = m.intensidadBrillo = 2f;
        return m;
    }

    void Update()
    {
        float t = (Time.time - inicio) / duracion;
        if (t >= 1f)
        {
            Destroy(gameObject);
            return;
        }
        // Pulsa y se apaga al final
        float pulso = 0.75f + 0.25f * Mathf.Sin(Time.time * 6f);
        float desvanecer = t > 0.8f ? (1f - t) / 0.2f : 1f;
        foco.intensity = intensidadFoco * pulso * desvanecer;
        brillo.intensity = intensidadBrillo * pulso * desvanecer;
    }
}
