
using UnityEngine;

[ExecuteAlways]
public class TerangkanAbuGLB : MonoBehaviour
{
    [Range(1f, 3f)]
    public float kecerahan = 1.8f;

    void OnEnable() => Terapkan();
    void OnValidate() => Terapkan();

    void Terapkan()
    {
        Renderer rend = GetComponent<Renderer>();
        if (rend == null) return;

        Material asli = rend.sharedMaterial;
        int id = Shader.PropertyToID("baseColorFactor");

        if (asli == null || !asli.HasProperty(id))
            return;

        Color warna = asli.GetColor(id);

        var block = new MaterialPropertyBlock();
        rend.GetPropertyBlock(block);

        block.SetColor(id, new Color(
            warna.r * kecerahan,
            warna.g * kecerahan,
            warna.b * kecerahan,
            warna.a
        ));

        rend.SetPropertyBlock(block);
    }
}
