using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Suelo hecho de losas que se derrumban. Primero se abre una grieta (las primeras losas)
/// y luego el resto cae desde el fondo hacia la grieta, persiguiendo al jugador.
/// Los "pasajeros" (por ejemplo, la mesa) caen junto con la losa sobre la que están.
/// </summary>
public class SueloColapsable : MonoBehaviour
{
    [Tooltip("Losas en orden: la primera es la más cercana a la zona segura, la última la del fondo.")]
    public Transform[] losas;
    [Tooltip("Cuántas losas (desde la primera) forman la grieta que hay que saltar.")]
    public int losasGrieta = 3;
    [Tooltip("Objetos que caen con la losa que tienen debajo.")]
    public Transform[] pasajeros;
    [Tooltip("Segundos que tiembla una losa antes de caer.")]
    public float tiempoTemblor = 0.6f;
    [Tooltip("Segundos entre una losa y la siguiente durante el derrumbe.")]
    public float intervalo = 0.5f;
    public float intensidadTemblor = 0.05f;

    readonly HashSet<Transform> enCaida = new HashSet<Transform>();

    /// <summary>Coordenada z donde empieza el suelo que se derrumba: por debajo es zona segura.</summary>
    public float BordeSeguroZ { get; private set; }
    /// <summary>True desde que empieza el derrumbe.</summary>
    public bool Derrumbandose { get; private set; }

    void Awake()
    {
        BordeSeguroZ = float.MaxValue;
        foreach (var losa in losas)
        {
            var c = losa != null ? losa.GetComponent<Collider>() : null;
            if (c != null) BordeSeguroZ = Mathf.Min(BordeSeguroZ, c.bounds.min.z);
        }
    }

    /// <summary>Derrumba las losas de la grieta y espera a que caigan.</summary>
    public IEnumerator AbrirGrieta()
    {
        Derrumbandose = true;
        SonidosJuego.Reproducir(SonidosJuego.Evento.Derrumbe);
        for (int i = 0; i < Mathf.Min(losasGrieta, losas.Length); i++)
            StartCoroutine(Caer(losas[i]));
        yield return new WaitForSeconds(tiempoTemblor + 0.4f);
    }

    /// <summary>Derrumba el resto, del fondo hacia la grieta, y espera a que termine.</summary>
    public IEnumerator DerrumbarResto()
    {
        for (int i = losas.Length - 1; i >= losasGrieta; i--)
        {
            StartCoroutine(Caer(losas[i]));
            yield return new WaitForSeconds(intervalo);
        }
        yield return new WaitForSeconds(tiempoTemblor + 1.5f);
    }

    IEnumerator Caer(Transform losa)
    {
        if (losa == null || enCaida.Contains(losa)) yield break;
        enCaida.Add(losa);

        var col = losa.GetComponent<Collider>();
        var encima = new List<Transform>();
        if (col != null && pasajeros != null)
        {
            Bounds b = col.bounds;
            foreach (var p in pasajeros)
            {
                if (p == null || enCaida.Contains(p)) continue;
                Vector3 pos = p.position;
                if (pos.x >= b.min.x && pos.x <= b.max.x && pos.z >= b.min.z && pos.z <= b.max.z)
                {
                    encima.Add(p);
                    enCaida.Add(p);
                }
            }
        }

        // Temblor
        Vector3 origen = losa.position;
        for (float t = 0f; t < tiempoTemblor; t += Time.deltaTime)
        {
            losa.position = origen + Random.insideUnitSphere * intensidadTemblor;
            yield return null;
        }
        losa.position = origen;

        // Caída libre, con un leve giro
        float velocidad = 0f;
        Vector3 eje = new Vector3(Random.Range(-1f, 1f), 0f, Random.Range(-1f, 1f)).normalized;
        for (float t = 0f; t < 4f; t += Time.deltaTime)
        {
            velocidad += -Physics.gravity.y * Time.deltaTime;
            Vector3 desplazamiento = Vector3.down * velocidad * Time.deltaTime;
            losa.position += desplazamiento;
            losa.Rotate(eje, 12f * Time.deltaTime, Space.World);
            foreach (var p in encima) p.position += desplazamiento;
            if (t > 0.12f && col != null) col.enabled = false;
            yield return null;
        }

        losa.gameObject.SetActive(false);
        foreach (var p in encima) p.gameObject.SetActive(false);
    }

    void OnDrawGizmos()
    {
        if (losas == null) return;
        for (int i = 0; i < losas.Length; i++)
        {
            if (losas[i] == null) continue;
            Gizmos.color = i < losasGrieta ? new Color(1f, 0.2f, 0.1f, 0.6f) : new Color(1f, 0.7f, 0.1f, 0.25f);
            Gizmos.DrawWireCube(losas[i].position, losas[i].lossyScale);
        }
    }
}
