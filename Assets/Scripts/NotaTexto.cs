using UnityEngine;

/// <summary>
/// Asegura que el texto 3D de la nota use la fuente integrada de Unity y su material.
/// Un TextMesh sin el material de su fuente no se dibuja (o sale en magenta).
/// </summary>
[ExecuteAlways]
[RequireComponent(typeof(TextMesh), typeof(MeshRenderer))]
public class NotaTexto : MonoBehaviour
{
    void OnEnable()
    {
        var texto = GetComponent<TextMesh>();
        if (texto.font == null)
        {
            texto.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        }

        var render = GetComponent<MeshRenderer>();
        if (texto.font != null && render.sharedMaterial != texto.font.material)
        {
            render.sharedMaterial = texto.font.material;
        }
    }
}
