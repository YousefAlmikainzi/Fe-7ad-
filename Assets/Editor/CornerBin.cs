using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
public static class CornerBin {
 [MenuItem("Tools/Prepare street copy")]
 static void Prepare(){
 var s=EditorSceneManager.GetActiveScene();
 if(s.name!="RiyadhStreet"||Application.isPlaying||GameObject.Find("Corner bin"))return;
 const string path="Assets/Models/Trash_Can/";
 var g=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(path+"Trash_Can.fbx"));
 var t=g.transform;g.name="Corner bin";t.SetParent(GameObject.Find("01 Streets and paving").transform,true);
 t.Rotate(Vector3.up,25,Space.World);
 var rr=g.GetComponentsInChildren<MeshRenderer>();
 Bounds BoundsNow(){var b=rr[0].bounds;foreach(var r in rr)b.Encapsulate(r.bounds);return b;}
 t.localScale*=1.06f/BoundsNow().size.y;
 var b=BoundsNow();t.position+=new Vector3(2.04f-b.center.x,.117f-b.min.y,6.04f-b.center.z);
 var m=new Material(Shader.Find("Universal Render Pipeline/Lit"));
 m.mainTexture=AssetDatabase.LoadAssetAtPath<Texture2D>(path+"Textures/T_Trash_Can_BaseColor.png");
 m.SetFloat("_Smoothness",.19f);
 AssetDatabase.CreateAsset(m,"Assets/RiyadhStreet/CornerBin.mat");
 foreach(var r in rr){var a=r.sharedMaterials;for(int i=0;i<a.Length;i++)a[i]=m;r.sharedMaterials=a;PrefabUtility.RecordPrefabInstancePropertyModifications(r);}
 PrefabUtility.RecordPrefabInstancePropertyModifications(t);PrefabUtility.RecordPrefabInstancePropertyModifications(g);
 var c=new GameObject("Bin collision");c.transform.SetParent(t);c.transform.position=BoundsNow().center;
 c.AddComponent<BoxCollider>().size=Vector3.Scale(BoundsNow().size,new Vector3(.8f,1,.8f));
 foreach(string n in new[]{"EnteringPoint1","EnteringPoint2"}){var o=GameObject.Find(n);if(o)o.SetActive(false);}
 EditorSceneManager.MarkSceneDirty(s);AssetDatabase.SaveAssets();EditorSceneManager.SaveScene(s);
 SceneView.lastActiveSceneView.LookAt(BoundsNow().center,Quaternion.Euler(19,-32,0),2.15f,false,true);
 Debug.Log("Corner bin saved "+BoundsNow());
 }
}