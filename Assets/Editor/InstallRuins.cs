using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using System.Linq;
using System.IO;
public static class InstallRuins {
 [MenuItem("Tools/Install ruins puzzle")]
 static void Install(){
 var s=SceneManager.GetActiveScene();
 if(s.name!="NeighborHouse1"||Application.isPlaying||GameObject.Find("Laptop puzzle"))return;
 var files=Directory.GetFiles("Assets/2DAssets","*.png");
 Texture2D Get(string str)=>AssetDatabase.LoadAssetAtPath<Texture2D>(files.Single(f=>f.Contains(str)).Replace((char)92,'/'));
 var screen=Object.FindObjectsByType<Transform>(FindObjectsSortMode.None).Where(t=>t.name=="Computer_Monitor").OrderBy(t=>t.position.z).First();
 var p=GameObject.FindWithTag("Player").GetComponent<Rigidbody>();
 var g=new GameObject("Laptop puzzle");Undo.RegisterCreatedObjectUndo(g,"Install puzzle");
 g.transform.position=new Vector3(screen.position.x,4.25f,screen.position.z+1.69f);
 var c=g.AddComponent<BoxCollider>();c.isTrigger=true;c.size=new Vector3(3,1.7f,2.55f);
 var r=g.AddComponent<RuinsPuzzle>();r.hero=Get("Blue platformer");r.tiles=Get("Minimalist");r.ruins=Get("Mysterious");r.player=p;r.screen=screen;
 var list=EditorBuildSettings.scenes.ToList();
 foreach(string n in new[]{"yourHouseGood1","yourHouseBad1"}){
 string path="Assets/Scenes/"+n+".unity";
 var item=list.Find(i=>i.path==path);if(item==null)list.Add(new EditorBuildSettingsScene(path,true));else item.enabled=true;
 }
 EditorBuildSettings.scenes=list.ToArray();
 EditorSceneManager.MarkSceneDirty(s);EditorSceneManager.SaveScene(s);Selection.activeGameObject=g;
 Debug.Log("Ruins ready "+screen.position+" trigger "+g.transform.position);
 }
}
