using UnityEngine;
namespace AshCleaningVR {
 public class BroomTool:MonoBehaviour {
  public Transform broomHead;public float radius=.22f;Component grab;float warningCooldown;
  void Start(){grab=GetComponent("XRGrabInteractable");}
  void Update(){if(!GrabUtility.IsHeld(grab)||!broomHead)return;warningCooldown-=Time.deltaTime;
   foreach(var c in Physics.OverlapSphere(broomHead.position,radius)){
    AshPatch ash=c.GetComponentInParent<AshPatch>();if(!ash)continue;
    if(ash.wet)ash.Sweep(Time.deltaTime);else if(warningCooldown<=0){Debug.LogWarning("Jangan menyapu abu kering. Semprot air dahulu.");warningCooldown=2f;}
   }
  }
 }
}
