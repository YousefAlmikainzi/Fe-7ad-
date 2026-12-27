using UnityEngine;
using UnityEditor;
using UnityEngine.SceneManagement;
using UnityEditor.SceneManagement;
using System.Linq;
public static class MorningExit {
 static GameObject Find(Scene s,string name)=>s.GetRootGameObjects().SelectMany(x=>x.GetComponentsInChildren<Transform>(true)).Single(x=>x.name==name).gameObject;
 [MenuItem("Tools/Set morning exits")]
 static void Run(){
 var good=SceneManager.GetActiveScene();
 if(good.name!="yourHouseGood1"||Application.isPlaying||SceneManager.sceneCount!=1) return;
 var night=EditorSceneManager.OpenScene("Assets/Scenes/yourHouseNight.unity",OpenSceneMode.Additive);
 try{
 var spawn=Find(night,"Player").transform;
 var model=Find(night,"Night exit indicator");
 var builds=EditorBuildSettings.scenes.ToList();
 foreach(var suffix in new[]{"Good1","Bad1"}){
 var target="RiyadhStreet"+suffix;
 var path="Assets/Scenes/"+target+".unity";
 if(!AssetDatabase.LoadAssetAtPath<SceneAsset>(path)) throw new System.Exception(path);
 var entry=builds.Find(x=>x.path==path);
 if(entry==null) builds.Add(new EditorBuildSettingsScene(path,true)); else entry.enabled=true;
 var s=suffix=="Good1"?good:EditorSceneManager.OpenScene("Assets/Scenes/yourHouseBad1.unity",OpenSceneMode.Additive);
 try{
 var player=Find(s,"Player");
 var door=Find(s,"Door_Living_Dark");
 var sleep=Find(s,"SleepPoint");
 player.transform.SetPositionAndRotation(spawn.position,spawn.rotation);
 sleep.SetActive(false);
 var marker=s.GetRootGameObjects().FirstOrDefault(x=>x.name=="Morning exit indicator");
 if(!marker){marker=Object.Instantiate(model);SceneManager.MoveGameObjectToScene(marker,s);marker.name="Morning exit indicator";}
 var so=new SerializedObject(marker.GetComponent<DoorInteraction>());
 so.FindProperty("door").objectReferenceValue=door.transform;
 so.FindProperty("destinationScene").stringValue=target;
 so.ApplyModifiedPropertiesWithoutUndo();
 EditorSceneManager.MarkSceneDirty(s);
 if(!EditorSceneManager.SaveScene(s))throw new System.Exception(s.name);
 Debug.Log("Morning saved "+s.name+" "+player.transform.position+" to "+target);
 }finally{if(s!=good)EditorSceneManager.CloseScene(s,true);}
 }
 EditorBuildSettings.scenes=builds.ToArray();
 }finally{EditorSceneManager.CloseScene(night,true);}
 }
}
