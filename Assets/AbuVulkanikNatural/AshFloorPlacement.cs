using UnityEngine;

namespace Kelompok7.AbuVulkanik
{
    [ExecuteAlways, DisallowMultipleComponent, RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
    public sealed class AshFloorPlacement : MonoBehaviour
    {
        [SerializeField] private Collider paving;
        [SerializeField] private Vector2 footprint = new Vector2(.7f, .45f);
        [SerializeField] private int variation;
        private Mesh mesh;
        private MeshFilter meshFilter;
        private MeshRenderer surface;
        private Matrix4x4 lastPose;
        private Matrix4x4 lastFloorPose;
        private bool checkedPose;
        private Vector3[] samples;
        private const int MaskSize = 48;
        private Texture2D sweepMask;
        private Color32[] maskPixels;
        private MaterialPropertyBlock maskProperties;
        private static readonly int SweepMask = Shader.PropertyToID("_SweepMask");
        public bool HasVisibleSurface => isActiveAndEnabled && surface && !surface.forceRenderingOff;
        public float RemainingCoverage { get; private set; } = 1f;

        private void OnEnable()
        {
            meshFilter = GetComponent<MeshFilter>();
            surface = GetComponent<MeshRenderer>();
            checkedPose = false;
            BuildMesh();
        }

        private void Start()
        {
            if (Application.IsPlaying(gameObject))
                Snap();
        }

        private void OnValidate() => checkedPose = false;

        private void Update()
        {
            if (Application.IsPlaying(gameObject))
                return;

            var floorPose = paving ? paving.transform.localToWorldMatrix : Matrix4x4.zero;
            if (!checkedPose || lastPose != transform.localToWorldMatrix || lastFloorPose != floorPose)
                Snap();
        }

        private void OnDisable()
        {
            ResetSweep();
            if (!mesh)
                return;

            meshFilter.sharedMesh = null;
            if (Application.IsPlaying(gameObject))
                Destroy(mesh);
            else
                DestroyImmediate(mesh);
            mesh = null;
        }

        public void ResetSweep()
        {
            RemainingCoverage = 1f;
            if (!sweepMask) return;
            surface.GetPropertyBlock(maskProperties);
            maskProperties.SetTexture(SweepMask, Texture2D.whiteTexture);
            surface.SetPropertyBlock(maskProperties);
            if (Application.IsPlaying(gameObject))
                Destroy(sweepMask);
            else
                DestroyImmediate(sweepMask);
            sweepMask = null;
            maskPixels = null;
        }

        public float SweepBetween(Vector3 from, Vector3 to)
        {
            const float radius = .14f;
            const float spacing = .05f;
            if (!sweepMask)
            {
                sweepMask = new Texture2D(MaskSize, MaskSize, TextureFormat.RGBA32, false, true)
                    { name = "Ash sweep coverage", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
                maskPixels = new Color32[MaskSize * MaskSize];
                System.Array.Fill(maskPixels, new Color32(255, 255, 255, 255));
                maskProperties ??= new MaterialPropertyBlock();
                surface.GetPropertyBlock(maskProperties);
                maskProperties.SetTexture(SweepMask, sweepMask);
                surface.SetPropertyBlock(maskProperties);
            }

            Vector3 start = transform.InverseTransformPoint(from);
            Vector3 end = transform.InverseTransformPoint(to);
            Vector3 worldStart = transform.TransformPoint(new Vector3(start.x, 0, start.z));
            Vector3 worldEnd = transform.TransformPoint(new Vector3(end.x, 0, end.z));
            Vector3 stroke = worldEnd - worldStart;
            float strokeLength = stroke.magnitude;
            float dose = Mathf.Min(1f, strokeLength / spacing) * .36f;
            float inverseLengthSquared = strokeLength > .001f ? 1f / stroke.sqrMagnitude : 0f;
            Vector3 center = transform.position;
            Vector3 axisX = transform.TransformVector(Vector3.right * footprint.x);
            Vector3 axisZ = transform.TransformVector(Vector3.forward * footprint.y);
            float total = 0f, remaining = 0f;
            for (int y = 0; y < MaskSize; y++)
            for (int x = 0; x < MaskSize; x++)
            {
                var offset = new Vector2((x + .5f) / MaskSize - .5f, (y + .5f) / MaskSize - .5f);
                Vector3 point = center + axisX * offset.x + axisZ * offset.y;
                float along = Mathf.Clamp01(Vector3.Dot(point - worldStart, stroke) * inverseLengthSquared);
                float influence = 1f - Mathf.SmoothStep(0f, 1f,
                    Vector3.Distance(point, worldStart + stroke * along) / radius);
                int index = x + y * MaskSize;
                byte coverage = (byte)Mathf.Max(0, maskPixels[index].r - Mathf.RoundToInt(255f * dose * influence));
                maskPixels[index] = new Color32(coverage, coverage, coverage, 255);
                float weight = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.22f, .37f, offset.magnitude));
                total += weight;
                remaining += weight * coverage / 255f;
            }
            sweepMask.SetPixels32(maskPixels);
            sweepMask.Apply(false);
            RemainingCoverage = remaining / total;
            return RemainingCoverage;
        }

        private void BuildMesh()
        {
            const int segments = 24;
            samples = new Vector3[segments + 1];
            var uv = new Vector2[samples.Length];
            var triangles = new int[segments * 3];
            uv[0] = new Vector2(.5f, .5f);
            for (int i = 0; i < segments; i++)
            {
                float angle = i * (2f * Mathf.PI / segments);
                float radius = .46f + .024f * Mathf.Sin(3f * angle + variation)
                    + .014f * Mathf.Cos(7f * angle - variation);
                var point = radius * new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                samples[i + 1] = new Vector3(point.x * footprint.x, 0, point.y * footprint.y);
                uv[i + 1] = point + uv[0];
                triangles[3 * i] = 0;
                triangles[3 * i + 1] = (i + 1) % segments + 1;
                triangles[3 * i + 2] = i + 1;
            }

            if (!mesh)
                mesh = new Mesh { name = "Volcanic ash footprint", hideFlags = HideFlags.HideAndDontSave };
            mesh.vertices = samples;
            mesh.uv = uv;
            mesh.triangles = triangles;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            meshFilter.sharedMesh = mesh;
        }

        [ContextMenu("Snap to paving")]
        private void SnapFromMenu() => Snap();

        public bool Snap()
        {
            if (!meshFilter)
            {
                meshFilter = GetComponent<MeshFilter>();
                surface = GetComponent<MeshRenderer>();
            }
            if (!checkedPose)
                BuildMesh();

            Physics.SyncTransforms();
            var ray = new Ray(transform.position + Vector3.up * .6f, Vector3.down);
            var floor = paving;
            if (!floor)
            {
                float closest = float.PositiveInfinity;
                foreach (var hit in Physics.RaycastAll(ray, 1.25f, 1 << 2, QueryTriggerInteraction.Ignore))
                {
                    if (!hit.collider.name.StartsWith("Ash placement - ", System.StringComparison.Ordinal) ||
                        hit.distance >= closest)
                        continue;
                    floor = hit.collider;
                    closest = hit.distance;
                }
            }

            bool supported = false;
            if (floor && floor.Raycast(ray, out var center, 1.25f) && center.normal.normalized.y >= .95f)
            {
                const float lift = .002f;
                Vector3 normal = center.normal.normalized;
                Vector3 oldPosition = transform.position;
                Quaternion oldRotation = transform.rotation;
                Vector3 forward = Vector3.ProjectOnPlane(transform.forward, normal);
                Vector3 position = center.point + normal * lift;
                Quaternion rotation = Quaternion.LookRotation(forward, normal);
                if (oldPosition != position || oldRotation != rotation)
                    transform.SetPositionAndRotation(position, rotation);

                supported = true;
                foreach (var vertex in samples)
                {
                    Vector3 point = transform.TransformPoint(vertex);
                    var sample = new Ray(point + Vector3.up * .08f, Vector3.down);
                    if (floor.Raycast(sample, out var hit, .16f) &&
                        Mathf.Abs(Vector3.Dot(point - hit.point, normal) - lift) <= .005f)
                        continue;
                    supported = false;
                    break;
                }

                if (!supported)
                    transform.SetPositionAndRotation(oldPosition, oldRotation);
            }

            bool inPrefabStage = false;
#if UNITY_EDITOR
            inPrefabStage = UnityEditor.SceneManagement.PrefabStageUtility.GetPrefabStage(gameObject) != null;
#endif
            surface.forceRenderingOff = gameObject.scene.IsValid() && !inPrefabStage && !supported;
            lastPose = transform.localToWorldMatrix;
            lastFloorPose = paving ? paving.transform.localToWorldMatrix : Matrix4x4.zero;
            checkedPose = true;
            return supported;
        }
    }
}
