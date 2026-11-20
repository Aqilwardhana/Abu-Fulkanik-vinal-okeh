using UnityEngine;
using UnityEngine.UI;

namespace Kelompok7.AbuVulkanik
{
    /// <summary>
    /// Keep camera-following safety UI legible near walls while retaining stereo world-space geometry.
    /// Reuses Unity's existing always-visible GUI text shader; creates no visual asset files.
    /// </summary>
    [RequireComponent(typeof(Canvas))]
    public sealed class AbuCameraHUDVisibility : MonoBehaviour
    {
        public Shader overlayShader;
        private Material runtimeMaterial;
        private Graphic[] graphics;
        private Material[] originalMaterials;

        private void Awake()
        {
            if (overlayShader == null) return;
            runtimeMaterial = new Material(overlayShader)
            {
                name = "Runtime Camera HUD - Existing GUI Shader",
                hideFlags = HideFlags.HideAndDontSave,
                renderQueue = 4000
            };
            graphics = GetComponentsInChildren<Graphic>(true);
            originalMaterials = new Material[graphics.Length];
            for (int i = 0; i < graphics.Length; i++)
            {
                originalMaterials[i] = graphics[i].material;
                graphics[i].material = runtimeMaterial;
            }
        }

        private void OnDestroy()
        {
            if (graphics != null)
                for (int i = 0; i < graphics.Length; i++)
                    if (graphics[i] != null) graphics[i].material = originalMaterials[i];
            if (runtimeMaterial != null) Destroy(runtimeMaterial);
        }
    }
}
