using UnityEngine;
using UnityEngine.XR;
namespace AshCleaningVR {
 public class SprayTool:MonoBehaviour {
  public Transform nozzle; public ParticleSystem waterParticles; public float range=2.5f; public LayerMask hitLayers=~0;
  Component grab; bool spraying;
  void Start(){grab=GetComponent("XRGrabInteractable"); if(waterParticles)waterParticles.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);}
  void Update(){bool held=GrabUtility.IsHeld(grab);bool pressed=held && GrabUtility.TriggerPressed(transform.position);
   if(pressed!=spraying){spraying=pressed;if(waterParticles){if(spraying)waterParticles.Play();else waterParticles.Stop();}}
   if(!spraying||!nozzle)return;
   RaycastHit hit;if(Physics.Raycast(nozzle.position,nozzle.forward,out hit,range,hitLayers,QueryTriggerInteraction.Collide)){
    AshPatch ash=hit.collider.GetComponentInParent<AshPatch>();if(ash)ash.ApplyWater(Time.deltaTime);
   }
  }
 }
 public static class GrabUtility {
  public static bool IsHeld(Component grab){if(!grab)return false;var p=grab.GetType().GetProperty("isSelected");return p!=null && (bool)p.GetValue(grab,null);}
  public static bool TriggerPressed(Vector3 pos){return Check(XRNode.LeftHand,pos)||Check(XRNode.RightHand,pos);}
  static bool Check(XRNode node,Vector3 pos){var d=InputDevices.GetDeviceAtXRNode(node);if(!d.isValid)return false;
   bool trigger=false;float value=0;d.TryGetFeatureValue(CommonUsages.triggerButton,out trigger);d.TryGetFeatureValue(CommonUsages.trigger,out value);
   Vector3 controllerPos;if(d.TryGetFeatureValue(CommonUsages.devicePosition,out controllerPos) && Vector3.Distance(pos,controllerPos)>.65f)return false;
   return trigger||value>.65f;
  }
 }
}
