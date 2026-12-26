using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using System.Linq;
public static class NeighborEntry {
 [MenuItem("Tools/Connect neighbor entrance")]
 static void Connect(){
 var scene=SceneManager.GetActiveScene();
 if(scene.name!="RiyadhStreetNight1"||scene.isDirty||Application.isPlaying)return;
 var marker=GameObject.Find("Neighbor house indicator");
 var door=GameObject.Find("02 Playable villas").transform.Find("House1").GetComponentsInChildren<MeshRenderer>().Single(r=>r.name=="House_Door");
 if(!marker.GetComponent<BoxCollider>().isTrigger||!marker.GetComponent<Renderer>().enabled||!Application.CanStreamedLevelBeLoaded("NeighborHouse1")&& !EditorBuildSettings.scenes.Any(s=>s.enabled&&s.path=="Assets/Scenes/NeighborHouse1.unity"))return;
 var b=door.bounds;
 var link=marker.GetComponent<DoorInteraction>()??Undo.AddComponent<DoorInteraction>(marker);
 var so=new SerializedObject(link);
 so.FindProperty("door").objectReferenceValue=door.transform;
 so.FindProperty("destinationScene").stringValue="NeighborHouse1";
 so.FindProperty("openAngle").floatValue=door.transform.position.x<=b.center.x?-5:5;
 so.FindProperty("openSpeed").floatValue=10;
 so.FindProperty("fadeDuration").floatValue=.5f;
 so.ApplyModifiedProperties();
 Physics.SyncTransforms();
 var p=marker.transform.position;
 bool clear=!Physics.CheckCapsule(p+Vector3.down*.43f,p+Vector3.up*.66f,.29f,~0,QueryTriggerInteraction.Ignore);
 EditorSceneManager.MarkSceneDirty(scene);
 if(EditorSceneManager.SaveScene(scene)) Debug.Log("Neighbor entry saved. Clear="+clear+" door="+b.center+" marker="+p);
 Selection.activeGameObject=marker;
 }
}
