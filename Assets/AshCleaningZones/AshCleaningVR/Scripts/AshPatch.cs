using UnityEngine;
namespace AshCleaningVR {
 public class AshPatch : MonoBehaviour {
  public bool wet; public float cleaningProgress; public float wetSeconds=0.35f; public float cleanSeconds=1.2f;
  float waterAccum; Renderer rend; Material mat;
  void Awake(){rend=GetComponent<Renderer>(); if(rend){mat=rend.material; mat.color=new Color(.54f,.53f,.51f);}}
  public void ApplyWater(float dt){if(wet)return;waterAccum+=dt;if(waterAccum>=wetSeconds){wet=true;if(mat)mat.color=new Color(.24f,.24f,.25f);Debug.Log("Abu basah: sekarang bisa disapu");}}
  public void Sweep(float dt){if(!wet){Debug.LogWarning("Basahi abu sebelum menyapu!");return;}cleaningProgress+=dt;if(mat)mat.color=Color.Lerp(new Color(.24f,.24f,.25f),new Color(.24f,.24f,.25f,0),cleaningProgress/cleanSeconds);if(cleaningProgress>=cleanSeconds){Debug.Log("Abu berhasil dibersihkan!");gameObject.SetActive(false);}}
 }
}
