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
            if (!mesh)
                return;

            meshFilter.sharedMesh = null;
            if (Application.IsPlaying(gameObject))
                Destroy(mesh);
            else
                DestroyImmediate(mesh);
            mesh = null;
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
