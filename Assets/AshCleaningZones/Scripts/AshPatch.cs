using UnityEngine;

[DisallowMultipleComponent]
public class AshPatch : MonoBehaviour
{
    public enum AshState { Dry, Wet, Clean }

    public AshState state = AshState.Dry;
    public Renderer targetRenderer;
    public Color dryColor = new Color(.57f, .56f, .53f, 1f);
    public Color wetColor = new Color(.29f, .28f, .27f, 1f);

    private MaterialPropertyBlock properties;
    private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
    private static readonly int LegacyColor = Shader.PropertyToID("_Color");
    private static readonly int GltfColor = Shader.PropertyToID("baseColorFactor");

    private void Awake() => Apply();

    private void Apply()
    {
        if (!targetRenderer)
            targetRenderer = GetComponent<Renderer>();
        if (!targetRenderer)
            return;

        targetRenderer.enabled = state != AshState.Clean;
        var material = targetRenderer.sharedMaterial;
        if (!material)
            return;

        int colorProperty = material.HasProperty(BaseColor) ? BaseColor :
            material.HasProperty(LegacyColor) ? LegacyColor : GltfColor;
        if (!material.HasProperty(colorProperty))
            return;

        properties ??= new MaterialPropertyBlock();
        targetRenderer.GetPropertyBlock(properties);
        properties.SetColor(colorProperty, state == AshState.Wet ? wetColor : dryColor);
        targetRenderer.SetPropertyBlock(properties);
    }

    [ContextMenu("Test: Wet")]
    public void Wet()
    {
        if (state != AshState.Dry)
            return;
        state = AshState.Wet;
        Apply();
    }

    [ContextMenu("Test: Clean")]
    public void Clean()
    {
        if (state != AshState.Wet)
            return;
        state = AshState.Clean;
        Apply();
    }

    [ContextMenu("Reset: Dry")]
    public void ResetDry()
    {
        state = AshState.Dry;
        Apply();
    }
}
