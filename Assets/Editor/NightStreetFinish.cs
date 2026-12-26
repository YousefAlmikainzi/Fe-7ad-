using UnityEngine;
using UnityEngine.Rendering;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using System.Linq;
public static class NightStreetFinish {
 [MenuItem("Tools/Verify mystery street")]
 static void Run(){
 var scene=SceneManager.GetActiveScene();
 if(scene.name!="RiyadhStreetNight1"||Application.isPlaying)return;
 var root=GameObject.Find("10 Mystery night");
 if(!root){Debug.LogError("Night setup absent");return;}
 var player=GameObject.Find("Player");player.tag="Player";
 player.transform.SetPositionAndRotation(new Vector3(-6.74f,.16f,5.36f),Quaternion.Euler(0,-90,0));
 var sky=AssetDatabase.LoadAssetAtPath<Material>("Assets/RiyadhStreet/Mystery night sky.mat");
 if(!sky){sky=new Material(AssetDatabase.LoadAssetAtPath<Material>("Assets/Skybox/Skybox2.mat"));AssetDatabase.CreateAsset(sky,"Assets/RiyadhStreet/Mystery night sky.mat");}
 sky.SetFloat("_Exposure",.25f);EditorUtility.SetDirty(sky);RenderSettings.skybox=sky;
 var gate=GameObject.Find("Neighbor gate indicator");
 var inner=GameObject.Find("Neighbor house indicator");
 Physics.SyncTransforms();
 Vector3 start=gate.transform.position;start.y=.15f;
 Vector3 goal=inner.transform.position;goal.y=.15f;
 string Check(Vector3 p)=>string.Join(",",Physics.OverlapCapsule(p+Vector3.up*.34f,p+Vector3.up*1.4f,.29f,~0,QueryTriggerInteraction.Ignore).Select(c=>c.name));
 var reports=new System.Collections.Generic.List<string>();
 for(float dz=-.3f;dz<2f;dz+=.25f){var p=start+Vector3.forward*dz;string c=Check(p);if(c!="")reports.Add(p.ToString()+":"+c);}
 string end=Check(goal);
 var list=EditorBuildSettings.scenes.ToList();if(!list.Any(s=>s.path==scene.path)){list.Add(new EditorBuildSettingsScene(scene.path,true));EditorBuildSettings.scenes=list.ToArray();}
 EditorSceneManager.MarkSceneDirty(scene);AssetDatabase.SaveAssets();EditorSceneManager.SaveScene(scene);
 SceneView.lastActiveSceneView.LookAt(new Vector3(start.x+3,1.4f,5.2f),Quaternion.Euler(12,0,0),7.5f,false,true);
 Debug.Log("Night gate="+start+", inner="+goal+"; gate path obstacles: "+string.Join(" | ",reports)+"; inner "+end+"; player "+Check(player.transform.position));
 }
}
