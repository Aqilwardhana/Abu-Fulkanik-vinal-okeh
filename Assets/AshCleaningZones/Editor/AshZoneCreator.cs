#if UNITY_EDITOR
using UnityEngine;
using UnityEditor;

public static class AshZoneCreator
{
    [MenuItem("Tools/Ash Cleaning Zones/Create 5 Movable Zones")]
    static void Create()
    {
        var root=new GameObject("ASH_ZONES_MOVE_EACH_ZONE"); Undo.RegisterCreatedObjectUndo(root,"Create ash zones");
        var shader=Shader.Find("Universal Render Pipeline/Lit"); if(!shader)shader=Shader.Find("Standard");
        var mat=new Material(shader){name="Ash_Gray_RuntimeMaterial"};
        if(mat.HasProperty("_BaseColor"))mat.SetColor("_BaseColor",new Color(.57f,.56f,.53f)); else mat.color=Color.gray;
        // Place near scene origin; user positions zones manually and adjusts heights to their terrain.
        for(int z=0;z<5;z++)
        {
            var zone=new GameObject($"Ash_Zone_{z+1:00}_MOVE_ME"); Undo.RegisterCreatedObjectUndo(zone,"Create ash zone");
            zone.transform.SetParent(root.transform); zone.transform.localPosition=new Vector3((z%3)*2.5f,0,(z/3)*2.5f);
            for(int i=0;i<4;i++)
            {
                var patch=GameObject.CreatePrimitive(PrimitiveType.Cube); patch.name=$"Ash_Patch_{i+1:00}";
                Undo.RegisterCreatedObjectUndo(patch,"Create ash patch");patch.transform.SetParent(zone.transform);
                float a=(i*2.39996f)+z*.4f; float r=.28f+.13f*(i%3);
                patch.transform.localPosition=new Vector3(Mathf.Cos(a)*r,.012f,Mathf.Sin(a)*r);
                patch.transform.localScale=new Vector3(.65f+.12f*(i%2),.018f,.46f+.1f*(i%3));
                patch.transform.localRotation=Quaternion.Euler(0,(i*47+z*23)%180,0);
                var ren=patch.GetComponent<MeshRenderer>();ren.sharedMaterial=mat;
                var ash=patch.AddComponent<AshPatch>();ash.targetRenderer=ren;
            }
        }
        Selection.activeGameObject=root; EditorGUIUtility.PingObject(root);
        Debug.Log("5 ash zones created. Move each Ash_Zone_XX_MOVE_ME using W. Adjust Y to sit just above outdoor ground. Test Wet/Clean using component context menu during Play mode.");
    }
}
#endif
