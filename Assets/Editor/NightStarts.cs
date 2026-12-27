using UnityEngine;
using UnityEditor;
using UnityEngine.SceneManagement;
using UnityEditor.SceneManagement;
using System.Linq;
public static class NightStarts {
 [MenuItem("Tools/Match night courtyard starts")]
 static void Run(){
 var current=SceneManager.GetActiveScene();
 if(Application.isPlaying||SceneManager.sceneCount!=1||current.isDirty)return;
 var day=EditorSceneManager.OpenScene("Assets/Scenes/RiyadhStreetGood1.unity",OpenSceneMode.Additive);
 GameObject Find(Scene scene,string n)=>scene.GetRootGameObjects().Single(o=>o.name==n);
 try{
 var source=Find(day,"Player").transform;
 var marker=Find(day,"Courtyard exit indicator");
 var trigger=Find(day,"Morning gate trigger");
 foreach(string name in new[]{"RiyadhStreetNight1","RiyadhStreetNight2Good","RiyadhStreetNight2Bad"}){
 var s=current.name==name?current:EditorSceneManager.OpenScene("Assets/Scenes/"+name+".unity",OpenSceneMode.Additive);
 try{
 SceneManager.SetActiveScene(s);
 var p=Find(s,"Player").transform;
 p.SetPositionAndRotation(source.position,source.rotation);
 var gate=Find(s,"02 Playable villas").transform.Find("Yellow Villa").GetComponentsInChildren<Transform>().Single(t=>t.name=="Yellow_StreetDoor");
 if(!s.GetRootGameObjects().Any(o=>o.name==marker.name)){
 var exit=Object.Instantiate(marker);exit.name=marker.name;
 var so=new SerializedObject(exit.GetComponent<DoorInteraction>());
 so.FindProperty("door").objectReferenceValue=gate;
 so.ApplyModifiedPropertiesWithoutUndo();
 var obj=new GameObject("Night gate trigger");
 obj.transform.position=trigger.transform.position;
 var close=obj.AddComponent<NightGateClose>();
 close.gate=gate;close.exitPoint=exit;
 foreach(var c in trigger.GetComponents<BoxCollider>()){
 var copy=obj.AddComponent<BoxCollider>();
 EditorUtility.CopySerialized(c,copy);
 if(!copy.isTrigger)close.blocker=copy;
 }
 if(exit.scene!=s||obj.scene!=s||!close.blocker)throw new System.Exception(name);
 }
 EditorSceneManager.MarkSceneDirty(s);
 if(!EditorSceneManager.SaveScene(s))throw new System.Exception(name);
 Debug.Log("Night courtyard saved "+name+" "+p.position+" "+gate.position);
 }finally{SceneManager.SetActiveScene(current);if(s!=current)EditorSceneManager.CloseScene(s,true);}
 }
 }finally{EditorSceneManager.CloseScene(day,true);}
 }
}
