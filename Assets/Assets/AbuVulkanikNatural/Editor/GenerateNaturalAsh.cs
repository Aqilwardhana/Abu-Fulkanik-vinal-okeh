using Kelompok7.AbuVulkanik;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

public static class GenerateNaturalAsh
{
    public const string Folder = "Assets/AbuVulkanikNatural/Generated";
    public const string PrefabPath = Folder + "/Abu_Vulkanik_Natural.prefab";

    [MenuItem("Tools/Abu Vulkanik/Buat Prefab Abu Natural")]
    public static void Generate() => EditorGUIUtility.PingObject(BuildPrefab());

    public static GameObject BuildPrefab()
    {
        string texturePath = Folder + "/Abu_Natural_Alpha.png";
        var texture = MakeTexture(512);
        System.IO.File.WriteAllBytes(texturePath, texture.EncodeToPNG());
        Object.DestroyImmediate(texture);
        AssetDatabase.ImportAsset(texturePath, ImportAssetOptions.ForceSynchronousImport);
        var importer = (TextureImporter)AssetImporter.GetAtPath(texturePath);
        importer.alphaIsTransparency = true;
        importer.alphaSource = TextureImporterAlphaSource.FromInput;
        importer.mipmapEnabled = true;
        importer.wrapMode = TextureWrapMode.Clamp;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.SaveAndReimport();

        // Preserve the existing transparent URP material and its GUID.
        var material = AssetDatabase.LoadAssetAtPath<Material>(Folder + "/M_AbuVulkanik_Natural.mat");
        material.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(texturePath));
        EditorUtility.SetDirty(material);

        var root = new GameObject("Abu_Vulkanik_Natural");
        try
        {
            var placement = root.AddComponent<AshFloorPlacement>();
            var surface = root.GetComponent<MeshRenderer>();
            SetMaterial(surface, material);
            var target = root.AddComponent<BoxCollider>();
            SetTarget(target, new Vector2(.7f, .45f));
            var state = root.AddComponent<global::AshPatch>();
            state.targetRenderer = surface;
            state.dryColor = Color.white;
            state.wetColor = new Color(.49f, .48f, .47f);
            // The temporary editor mesh is reconstructed by AshFloorPlacement on activation.
            root.GetComponent<MeshFilter>().sharedMesh = null;
            var prefab = PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            AssetDatabase.SaveAssets();
            return prefab;
        }
        finally
        {
            Object.DestroyImmediate(root);
        }
    }

    public static void SetMaterial(MeshRenderer surface, Material material)
    {
        surface.sharedMaterial = material;
        surface.shadowCastingMode = ShadowCastingMode.Off;
        surface.receiveShadows = false;
        surface.lightProbeUsage = LightProbeUsage.Off;
        surface.reflectionProbeUsage = ReflectionProbeUsage.Off;
    }

    public static void SetTarget(BoxCollider target, Vector2 size)
    {
        target.isTrigger = true;
        target.center = new Vector3(0f, .019f, 0f);
        target.size = new Vector3(size.x * .73f, .04f, size.y * .73f);
    }

    private static Texture2D MakeTexture(int size)
    {
        var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
        var pixels = new Color32[size * size];
        var random = new System.Random(9217);
        for (int y = 0; y < size; y++)
        for (int x = 0; x < size; x++)
        {
            float u = (x + .5f) / size - .5f;
            float v = (y + .5f) / size - .5f;
            float angle = Mathf.Atan2(v, u);
            float cloud = Mathf.PerlinNoise(x * .013f + 17f, y * .013f + 27f);
            float clusters = Mathf.PerlinNoise(x * .059f + 33f, y * .059f + 15f);
            float grain = (float)random.NextDouble();
            float radius = .33f + .035f * Mathf.Sin(3f * angle + .6f)
                + .018f * Mathf.Cos(7f * angle) + .045f * (cloud - .5f);
            float feather = Mathf.SmoothStep(0f, 1f, (radius - Mathf.Sqrt(u * u + v * v)) / .11f);
            float coverage = feather * (.25f + cloud * .30f + clusters * .20f + grain * .15f);
            byte shade = (byte)Mathf.RoundToInt(111f + 37f * cloud + 17f * clusters + 31f * (grain - .5f));
            byte alpha = (byte)Mathf.RoundToInt(255f * coverage);
            pixels[y * size + x] = new Color32(shade, shade, (byte)(shade - 2), alpha);
        }
        texture.SetPixels32(pixels);
        texture.Apply();
        return texture;
    }
}
