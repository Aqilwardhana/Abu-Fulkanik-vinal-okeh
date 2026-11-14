using UnityEngine;
using UnityEngine.Rendering;

namespace Kelompok7.AbuVulkanik
{
    /// <summary>Camera-local PPE presentation; never changes tracking, attachment, physics or other views.</summary>
    [DisallowMultipleComponent]
    public sealed class AbuPPEWearVisual : MonoBehaviour
    {
        public AbuItem item;
        public Renderer[] exteriorDetails;
        public Renderer firstPersonRenderer;
        public Material firstPersonMaterial;
        public Vector3 firstPersonOffset;
        public bool fitLensToView;
        private bool[] previous;
        private bool applied;
        private bool viewApplied;
        private Transform viewTransform;
        private Vector3 viewPosition;
        private Quaternion viewRotation;
        private Vector3 viewScale;
        private Material viewMaterial;
        private bool viewForcedOff;

        private void OnEnable()
        {
            RenderPipelineManager.beginCameraRendering += BeforeCamera;
            RenderPipelineManager.endCameraRendering += AfterCamera;
        }

        private void BeforeCamera(ScriptableRenderContext context, Camera camera)
        {
            Restore();
            if (item == null || !item.IsWorn || item.session == null || item.session.player == null
                || camera != item.session.player.Camera || exteriorDetails == null) return;
            if (previous == null || previous.Length != exteriorDetails.Length)
                previous = new bool[exteriorDetails.Length];
            for (int i = 0; i < exteriorDetails.Length; i++)
            {
                var renderer = exteriorDetails[i];
                if (renderer == null || renderer == firstPersonRenderer) continue;
                previous[i] = renderer.forceRenderingOff;
                renderer.forceRenderingOff = true;
            }
            applied = true;
            if (firstPersonRenderer == null) return;
            viewTransform = firstPersonRenderer.transform;
            viewPosition = viewTransform.localPosition;
            viewRotation = viewTransform.localRotation;
            viewScale = viewTransform.localScale;
            viewMaterial = firstPersonRenderer.sharedMaterial;
            viewForcedOff = firstPersonRenderer.forceRenderingOff;
            viewApplied = true;
            firstPersonRenderer.forceRenderingOff = false;
            if (firstPersonMaterial != null) firstPersonRenderer.sharedMaterial = firstPersonMaterial;
            if (fitLensToView) FitLens(camera);
            else viewTransform.position += camera.transform.rotation * firstPersonOffset;
        }

        private void FitLens(Camera camera)
        {
            var filter = firstPersonRenderer.GetComponent<MeshFilter>();
            if (filter == null || filter.sharedMesh == null) return;
            var bounds = filter.sharedMesh.bounds;
            float distance = Mathf.Max(.20f, camera.nearClipPlane + .10f);
            float tanY = Mathf.Tan(camera.fieldOfView * .5f * Mathf.Deg2Rad);
            float tanX = tanY * camera.aspect;
            if (camera.stereoEnabled)
            {
                // Overscan both asymmetric eye frusta. No discernible lens edge is placed at near depth.
                foreach (var eye in new[] { Camera.StereoscopicEye.Left, Camera.StereoscopicEye.Right })
                {
                    var p = camera.GetStereoProjectionMatrix(eye);
                    tanX = Mathf.Max(tanX, Mathf.Abs((1 + p.m02) / p.m00), Mathf.Abs((-1 + p.m02) / p.m00));
                    tanY = Mathf.Max(tanY, Mathf.Abs((1 + p.m12) / p.m11), Mathf.Abs((-1 + p.m12) / p.m11));
                }
            }
            float halfWidth = distance * tanX * 1.25f + .045f;
            float halfHeight = distance * tanY * 1.65f + .035f;
            var parentScale = viewTransform.parent != null ? viewTransform.parent.lossyScale : Vector3.one;
            float depthScale = Mathf.Abs(viewTransform.lossyScale.z);
            viewTransform.rotation = camera.transform.rotation;
            viewTransform.localScale = new Vector3(
                halfWidth / Mathf.Max(.00001f, bounds.extents.x * Mathf.Abs(parentScale.x)),
                halfHeight / Mathf.Max(.00001f, bounds.extents.y * Mathf.Abs(parentScale.y)),
                depthScale / Mathf.Max(.00001f, Mathf.Abs(parentScale.z)));
            viewTransform.position = camera.transform.position + camera.transform.forward * distance
                - viewTransform.TransformVector(bounds.center);
        }

        private void AfterCamera(ScriptableRenderContext context, Camera camera) { Restore(); }

        private void Restore()
        {
            if (viewApplied)
            {
                if (viewTransform != null)
                {
                    viewTransform.localPosition = viewPosition;
                    viewTransform.localRotation = viewRotation;
                    viewTransform.localScale = viewScale;
                }
                if (firstPersonRenderer != null)
                {
                    firstPersonRenderer.sharedMaterial = viewMaterial;
                    firstPersonRenderer.forceRenderingOff = viewForcedOff;
                }
                viewApplied = false;
            }
            if (!applied) return;
            for (int i = 0; i < exteriorDetails.Length; i++)
                if (exteriorDetails[i] != null && exteriorDetails[i] != firstPersonRenderer)
                    exteriorDetails[i].forceRenderingOff = previous[i];
            applied = false;
        }

        private void OnDisable()
        {
            RenderPipelineManager.beginCameraRendering -= BeforeCamera;
            RenderPipelineManager.endCameraRendering -= AfterCamera;
            Restore();
        }
    }
}
