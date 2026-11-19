using UnityEngine;

[DisallowMultipleComponent]
public class AshPatch : MonoBehaviour
{
    public enum AshState { Dry, Wet, Clean }
    public AshState state = AshState.Dry;
    public Renderer targetRenderer;
    public Color dryColor = new Color(.57f,.56f,.53f,1f);
    public Color wetColor = new Color(.29f,.28f,.27f,1f);
    Material instanceMaterial;
    void Awake() { if (!targetRenderer) targetRenderer = GetComponent<Renderer>(); if(targetRenderer) instanceMaterial=targetRenderer.material; Apply(); }
    void Apply() { if(instanceMaterial) { var c=state==AshState.Wet?wetColor:dryColor; if(instanceMaterial.HasProperty("_BaseColor")) instanceMaterial.SetColor("_BaseColor",c); else if(instanceMaterial.HasProperty("_Color")) instanceMaterial.SetColor("_Color",c); else if(instanceMaterial.HasProperty("baseColorFactor")) instanceMaterial.SetColor("baseColorFactor",c); } if(targetRenderer)targetRenderer.enabled=state!=AshState.Clean; }
    public void Wet() { if(state!=AshState.Dry)return; state=AshState.Wet; Apply(); }
    public void Clean() { if(state!=AshState.Wet)return; state=AshState.Clean; Apply(); }
    [ContextMenu("Test: Wet")] void TestWet()=>Wet();
    [ContextMenu("Test: Clean")] void TestClean()=>Clean();
    [ContextMenu("Reset: Dry")] void ResetDry(){state=AshState.Dry;Apply();}
}
