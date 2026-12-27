using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using System.Linq;

public static class BadStreetSetup
{
 [MenuItem("Tools/Configure bad street")]
 static void Run(){
    if(Application.isPlaying || SceneManager.sceneCount!=1 || SceneManager.GetActiveScene().isDirty) return;
    var scene=SceneManager.GetActiveScene();
    if(scene.name!="RiyadhStreetBad1")scene=EditorSceneManager.OpenScene("Assets/Scenes/RiyadhStreetBad1.unity");
    if(GameObject.Find("Morning gate trigger")) return;
    var roots=scene.GetRootGameObjects();
    var outside=roots.Single(x=>x.name=="EnteringPoint1");
    var inside=roots.Single(x=>x.name=="EnteringPoint2");
    var parts=GameObject.Find("Yellow Villa").GetComponentsInChildren<Transform>();
    var gate=parts.Single(t=>t.name=="Yellow_StreetDoor");
    var door=parts.Single(t=>t.name=="Yellow_HouseDoor");
    var player=GameObject.Find("Player");
    player.tag="Player";
    var start=new Vector3(-2,.155f,16.4f);
    var dest=new Vector3(-6.7f,.18f,9.05f);
    player.transform.SetPositionAndRotation(start,new Quaternion(0,.94071466f,0,-.33919898f));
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
    var missing=new GameObject("Missing first villa").transform;
    GameObject.Find("02 Playable villas").transform.Find("House1").gameObject.SetActive(false);
    GameObject.Find("House1 neighbours").SetActive(false);
    foreach(Transform t in GameObject.Find("04 Lighting fixtures").transform)
      if(t.position.x < -13 && t.position.x > -29 && t.position.z > 5 && t.position.z < 8)t.gameObject.SetActive(false);
    var source=GameObject.Find("05 Roadworks and limits").transform.Cast<Transform>().First(t=>t.name.StartsWith("Road_Hole"));
    var pit=Object.Instantiate(source,missing,true);
    pit.name="Collapsed lot";
    pit.position=new Vector3(-21,.10f,15.95f);
    pit.rotation=Quaternion.Euler(0,90,0);
    var fit=new GameObject("Pit scale").transform;
    fit.SetParent(missing);fit.position=pit.position;
    pit.SetParent(fit,true);
    Bounds BoundsOfPit()=>pit.GetComponentsInChildren<Renderer>().Select(r=>r.bounds).Aggregate((a,b)=>{a.Encapsulate(b);return a;});
    var size=BoundsOfPit().size;
    fit.localScale=new Vector3(14.75f/size.x,4.5f/size.y,18.8f/size.z);
    var bounds=BoundsOfPit();
    fit.position+=new Vector3(-21-bounds.center.x,0,16.1f-bounds.center.z);
    var land=GameObject.Find("Ground beyond property lines");
    var b=land.GetComponent<Renderer>().bounds;
    void Patch(string label,float x,float z,float xmax,float zmax,float top){
        var slab=Object.Instantiate(land,missing);
        slab.name=label;
        slab.transform.localScale=new Vector3(xmax-x,.3f,zmax-z);
        slab.transform.position=new Vector3((x+xmax)/2,top-.15f,(z+zmax)/2);
    }
    Patch("West ground",b.min.x,b.min.z,-25.35f,b.max.z,b.max.y);
    Patch("East ground",-16.65f,b.min.z,b.max.x,b.max.z,b.max.y);
    Patch("Front soil",-25.35f,b.min.z,-16.65f,10.1f,b.max.y);
    Patch("Rear soil",-25.35f,21.9f,-16.65f,b.max.z,b.max.y);
    Patch("Pit floor",-26,9,-16,23,BoundsOfPit().min.y-.08f);
    land.SetActive(false);
    var boundary=GameObject.Find("House1 frontage").GetComponent<BoxCollider>();
    int gaps=0;
    Physics.SyncTransforms();
    for(int i=0;i<=150;i++)if(!boundary.Raycast(new Ray(new Vector3(-28.5f+i*.1f,1,5),Vector3.forward),out _,3))gaps++;
    Debug.Log($"Missing villa check: gaps={gaps}, bounds={BoundsOfPit()}, orange pair={GameObject.Find("Orange neighbours")!=null}");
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
    if(EditorSceneManager.SaveScene(scene))Debug.Log($"Bad street saved: spawn={player.transform.position}, exitBlocked={Block(dest)}, closed={closed}, openHits={hits}, gateCollider={gate.GetComponent<BoxCollider>()}");
    Selection.activeGameObject=missing.gameObject;
    SceneView.lastActiveSceneView?.LookAt(new Vector3(-21,0,15),Quaternion.Euler(36,-12,0),13f,false,true);
 }
}
