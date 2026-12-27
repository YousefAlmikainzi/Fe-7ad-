using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using System.Linq;
public static class MorningClearance {
 [MenuItem("Tools/Check morning path")]
 static void Run(){
 var s=SceneManager.GetActiveScene();
 if(s.name!="RiyadhStreetGood1"||Application.isPlaying)return;
 var p=GameObject.Find("Player").transform;
 var dest=GameObject.Find("Courtyard exit indicator").transform.position;
 var original=p.position;
 p.position=Vector3.down*30;
 Physics.SyncTransforms();
 string Hits(Vector3 pos)=>string.Join(",",Physics.OverlapCapsule(pos+Vector3.up*.31f,pos+Vector3.up*1.39f,.3f,~0,QueryTriggerInteraction.Ignore).Select(x=>x.name));
 Debug.Log("Original spawn overlaps "+Hits(original));
 var best=original;int score=int.MaxValue;
 for(int i=0;i<13;i++){
 var point=new Vector3(-2f,1.6f,16.48f-i*.16f);
 if(!Physics.Raycast(point,Vector3.down,out var hit,2f,~0,QueryTriggerInteraction.Ignore))continue;
 var start=hit.point+Vector3.up*.04f;
 if(Hits(start)!="")continue;
 int n=0;
 var end=new Vector3(dest.x,.18f,dest.z);
 for(int k=1;k<40;k++)if(Hits(Vector3.Lerp(start,end,k/40f))!="")n++;
 if(n<score){score=n;best=start;}
 if(score==0)break;
 }
 Debug.Log("Morning path spawn "+best+" overlaps="+Hits(best)+" straight path hits="+score);
 p.position=best;
 p.rotation=Quaternion.LookRotation(Vector3.ProjectOnPlane(dest-best,Vector3.up));
 EditorSceneManager.MarkSceneDirty(s);EditorSceneManager.SaveScene(s);
 }
}
