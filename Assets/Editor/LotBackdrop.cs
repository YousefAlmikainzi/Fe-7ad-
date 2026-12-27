using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using System.Linq;
public static class LotBackdrop {
 [MenuItem("Tools/Mask missing lot")]
 static void Apply(){
 var s=SceneManager.GetActiveScene();
 if(s.name!="RiyadhStreetBad1"||Application.isPlaying||GameObject.Find("Rear villas"))return;
 var car=GameObject.Find("08 Parked cars").transform.Cast<Transform>().Single(t=>Vector3.Distance(t.position,new Vector3(-17.9f,0,3.24f))<.2f);
 var far=GameObject.Find("06 Background villas").transform;
 var root=new GameObject("Rear villas").transform;root.SetParent(far,true);
 car.gameObject.SetActive(false);
 for(int i=0;i<2;i++){
 var house=Object.Instantiate(far.Find("West "+(1-i)),root,true);
 house.name="Rear villa "+(i+1);
 house.Rotate(0,180,0,Space.World);
 house.position=new Vector3(-26.5f-i*15.2f,-.19f,37.1f);
 foreach(var c in house.GetComponentsInChildren<Collider>()) c.enabled=false;
 }
 var wall=GameObject.CreatePrimitive(PrimitiveType.Cube);
 Object.DestroyImmediate(wall.GetComponent<Collider>());
 wall.name="Rear boundary wall";wall.transform.SetParent(root,true);
 wall.transform.position=new Vector3(-29,1.12f,26.82f);
 wall.transform.localScale=new Vector3(31,2.65f,.24f);
 wall.GetComponent<Renderer>().sharedMaterial=root.GetComponentsInChildren<MeshRenderer>().SelectMany(r=>r.sharedMaterials).FirstOrDefault(m=>m&&m.name.ToLower().Contains("white"))??AssetDatabase.LoadAssetAtPath<Material>("Assets/RiyadhStreet/Chalk white.mat");
 EditorSceneManager.MarkSceneDirty(s);
 if(EditorSceneManager.SaveScene(s))Debug.Log("Rear villas saved "+wall.GetComponent<Renderer>().sharedMaterial+" car active "+car.gameObject.activeSelf);
 Selection.activeGameObject=null;
 SceneView.lastActiveSceneView?.LookAt(new Vector3(-21,2,15),Quaternion.Euler(2,-14,0),6.25f,false,true);
 }
}
