using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using System.Linq;

public static class MorningGateSetup
{
 [MenuItem("Tools/Configure good street")]
 static void Run(){
    if(Application.isPlaying || SceneManager.sceneCount!=1 || SceneManager.GetActiveScene().isDirty) return;
    var scene=SceneManager.GetActiveScene();
    if(scene.name!="RiyadhStreetGood1")scene=EditorSceneManager.OpenScene("Assets/Scenes/RiyadhStreetGood1.unity");
    if(GameObject.Find("Morning gate trigger")) return;
    var roots=scene.GetRootGameObjects();
    var outside=roots.Single(x=>x.name=="EnteringPoint1");
    var inside=roots.Single(x=>x.name=="EnteringPoint2");
    var parts=GameObject.Find("Yellow Villa").GetComponentsInChildren<Transform>();
    var gate=parts.Single(t=>t.name=="Yellow_StreetDoor");
    var door=parts.Single(t=>t.name=="Yellow_HouseDoor");
    var player=GameObject.Find("Player");
    player.tag="Player";
    var start=new Vector3(-2,.18f,16.4f);
    var dest=new Vector3(-6.7f,.18f,9.05f);
    player.transform.SetPositionAndRotation(start,Quaternion.LookRotation(dest-start));
    var exit=Object.Instantiate(outside);
    exit.name="Courtyard exit indicator";
    exit.transform.position=new Vector3(dest.x,.895f,dest.z);
    void Set(GameObject go,Transform t,string target,float angle,float speed){
      var d=go.GetComponent<DoorInteraction>()??go.AddComponent<DoorInteraction>();
      var so=new SerializedObject(d);
      so.FindProperty("door").objectReferenceValue=t;
      so.FindProperty("destinationScene").stringValue=target;
      so.FindProperty("openAngle").floatValue=angle;
      so.FindProperty("openSpeed").floatValue=speed;
      so.ApplyModifiedPropertiesWithoutUndo();
      go.SetActive(go==exit);
    }
    Set(exit,gate,"",-90,120);
    Set(outside,gate,"",-90,120);
    Set(inside,door,"yourHouse",-5,10);
    var obj=new GameObject("Morning gate trigger");
    obj.transform.position=new Vector3(-6.7f,1.15f,5.44f);
    var trigger=obj.AddComponent<BoxCollider>();
    trigger.isTrigger=true;trigger.size=new Vector3(4,2.4f,.5f);
    var m=obj.AddComponent<MorningGate>();
    m.gate=gate;m.exitPoint=exit;m.gateEntry=outside;m.houseEntry=inside;
    m.blocker=obj.AddComponent<BoxCollider>();m.blocker.center=new Vector3(0,0,1.16f);
    m.blocker.size=new Vector3(1.58f,2.4f,.1f);m.blocker.enabled=false;
    Physics.SyncTransforms();
    bool Block(Vector3 p)=>Physics.CheckCapsule(p+Vector3.up*.32f,p+Vector3.up*1.4f,.29f,~0,QueryTriggerInteraction.Ignore);
    var rotation=gate.rotation;
    var closed=Block(new Vector3(-6.7f,.16f,6.9f));
    gate.rotation=Quaternion.AngleAxis(-90,Vector3.up)*rotation;
    Physics.SyncTransforms();
    int hits=0;
    for(int i=0;i<=40;i++) if(Block(Vector3.Lerp(dest,new Vector3(-6.7f,.16f,5.44f),i/40f)))hits++;
    gate.rotation=rotation;
    Physics.SyncTransforms();
    EditorSceneManager.MarkSceneDirty(scene);
    if(EditorSceneManager.SaveScene(scene))Debug.Log($"Good street saved: startBlocked={Block(start)}, exitBlocked={Block(dest)}, closed={closed}, openHits={hits}, gateCollider={gate.GetComponent<BoxCollider>()}");
    Selection.activeGameObject=obj;
 }
}
