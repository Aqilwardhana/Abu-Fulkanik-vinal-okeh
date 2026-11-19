using UnityEngine;
using UnityEditor;
using System;
using AshCleaningVR;
namespace AshCleaningVR.Editor {
 public static class AshCleaningSetupWizard {
  [MenuItem("Tools/Ash Cleaning VR/Create Demo Assets In Scene")]
  public static void Create(){
   var root=new GameObject("ASH_CLEANING_VR_DEMO");Undo.RegisterCreatedObjectUndo(root,"Create ash cleaning demo");
   var ash=GameObject.CreatePrimitive(PrimitiveType.Cylinder);ash.name="Ash_Interactive";ash.transform.SetParent(root.transform);ash.transform.position=new Vector3(0,.035f,1.2f);ash.transform.localScale=new Vector3(.55f,.025f,.55f);ash.AddComponent<AshPatch>();
   var bottle=new GameObject("SprayBottle_VR");bottle.transform.SetParent(root.transform);bottle.transform.position=new Vector3(-.4f,.9f,.8f);
   var body=GameObject.CreatePrimitive(PrimitiveType.Cylinder);body.name="BottleBody";body.transform.SetParent(bottle.transform);body.transform.localPosition=Vector3.zero;body.transform.localScale=new Vector3(.09f,.17f,.09f);Colorize(body,new Color(.25f,.67f,.87f));
   var nozzle=new GameObject("Nozzle_Forward_Z");nozzle.transform.SetParent(bottle.transform);nozzle.transform.localPosition=new Vector3(0,.12f,.07f);
   var tip=GameObject.CreatePrimitive(PrimitiveType.Cube);tip.name="NozzleMesh";tip.transform.SetParent(nozzle.transform);tip.transform.localPosition=Vector3.zero;tip.transform.localScale=new Vector3(.045f,.04f,.12f);Colorize(tip,Color.gray);
   var ps=nozzle.AddComponent<ParticleSystem>();var main=ps.main;main.playOnAwake=false;main.startLifetime=.28f;main.startSpeed=5;main.startSize=.016f;main.maxParticles=350;var emission=ps.emission;emission.rateOverTime=180;var shape=ps.shape;shape.shapeType=ParticleSystemShapeType.Cone;shape.angle=6;ps.transform.localRotation=Quaternion.Euler(0,0,0);
   var spray=bottle.AddComponent<SprayTool>();spray.nozzle=nozzle.transform;spray.waterParticles=ps;
   AddGrab(bottle);
   var broom=new GameObject("Broom_VR");broom.transform.SetParent(root.transform);broom.transform.position=new Vector3(.4f,.8f,.8f);
   var shaft=GameObject.CreatePrimitive(PrimitiveType.Cylinder);shaft.name="Handle";shaft.transform.SetParent(broom.transform);shaft.transform.localPosition=new Vector3(0,.28f,0);shaft.transform.localScale=new Vector3(.025f,.42f,.025f);Colorize(shaft,new Color(.49f,.29f,.12f));
   var head=GameObject.CreatePrimitive(PrimitiveType.Cube);head.name="BroomHead";head.transform.SetParent(broom.transform);head.transform.localPosition=new Vector3(0,-.16f,0);head.transform.localScale=new Vector3(.32f,.09f,.09f);Colorize(head,new Color(.65f,.48f,.21f));
   var tool=broom.AddComponent<BroomTool>();tool.broomHead=head.transform;AddGrab(broom);
   Selection.activeGameObject=root;Debug.Log("Demo created. Place above your floor. Requires XR Interaction Toolkit for grabbing.");
  }
  static void Colorize(GameObject go,Color color){var r=go.GetComponent<Renderer>();var m=new Material(Shader.Find("Universal Render Pipeline/Lit")??Shader.Find("Standard"));m.color=color;r.sharedMaterial=m;}
  static void AddGrab(GameObject go){var rigid=go.AddComponent<Rigidbody>();rigid.useGravity=true;rigid.collisionDetectionMode=CollisionDetectionMode.ContinuousDynamic;
   var col=go.AddComponent<BoxCollider>();col.size=new Vector3(.2f,.5f,.2f);col.center=new Vector3(0,.1f,0);
   Type grabType=Type.GetType("UnityEngine.XR.Interaction.Toolkit.Interactables.XRGrabInteractable, Unity.XR.Interaction.Toolkit")??Type.GetType("UnityEngine.XR.Interaction.Toolkit.XRGrabInteractable, Unity.XR.Interaction.Toolkit");
   if(grabType!=null)go.AddComponent(grabType);else Debug.LogWarning("XR Interaction Toolkit not found: add XR Grab Interactable manually to "+go.name);
  }
 }
}
