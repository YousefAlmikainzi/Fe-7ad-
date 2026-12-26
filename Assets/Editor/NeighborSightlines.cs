using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using UnityEngine.Rendering;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Object=UnityEngine.Object;

public static class NeighborSightlines {
 const string PathName="Assets/Scenes/NeighborHouse1.unity", Lib="Assets/Models/Interior_Library", Finish="Assets/VillaFinishes/";
 const float H=3.4f, Start=6.7f, End=12.5f, SX=-5.8f;
 static Transform group;
 static Dictionary<string,string> models;
 static Dictionary<string,Material> cache=new();
 static Material plaster,trim,baseboard,oak,tile,accent,rail,bedWall,glass;
 static Color C(string s){ColorUtility.TryParseHtmlString("#"+s,out var c);return c;}
 static Material Mat(string n, string color=null, Material src=null) {
  if(cache.TryGetValue(n,out var m)) return m;
  var existing=AssetDatabase.LoadAssetAtPath<Material>(Finish+n+".mat");
  if(existing) return cache[n]=existing;
  m=AssetDatabase.LoadAssetAtPath<Material>(Finish+"Neighbor "+n+".mat");
  if(!m){
   m=new Material(Shader.Find("Universal Render Pipeline/Lit"));
   m.color=color!=null?C(color):src?src.color:Color.white;
   m.SetFloat("_Smoothness",.1f);
   if(src){
    var tex=AssetDatabase.LoadAssetAtPath<Texture2D>(Lib+"/Textures/T_"+(n.StartsWith("Color_")?"Color_Palette":n)+".png");
    m.mainTexture=tex?tex:src.mainTexture;
   }
   AssetDatabase.CreateAsset(m,Finish+"Neighbor "+n+".mat");
  }
  return cache[n]=m;
 }
 static Material FinishFor(Material src) {
  if(!src)return plaster;
  if(src.name=="Glass_Window"||src.name=="Dayglass")return glass;
  if(src.name=="Light_Emission")return Mat("Unlit fittings");
  return Mat(src.name,null,src);
 }
 static void Group(string n){group=new GameObject(n).transform;}
 static GameObject Cube(string n,float x,float y,float z,float w,float h,float d,Material mat,bool collide=true){
  var go=GameObject.CreatePrimitive(PrimitiveType.Cube);go.name=n;go.transform.SetParent(group);go.transform.position=new Vector3(x,y,z);go.transform.localScale=new Vector3(w,h,d);
  go.GetComponent<Renderer>().sharedMaterial=mat;
  if(!collide)Object.DestroyImmediate(go.GetComponent<Collider>());
  go.isStatic=true;return go;
 }
 static void XWall(float a,float b,float z,float y=0,Material mat=null){
  if(b-a<.01f)return;float x=(a+b)/2f;
  Cube("Wall",x,y+1.6f,z,b-a,3.2f,.18f,mat?mat:plaster);
  Cube("Skirting",x,y+.065f,z,b-a,.13f,.23f,baseboard,false);
  Cube("Ceiling trim",x,y+3.15f,z,b-a,.1f,.24f,trim,false);
 }
 static void ZWall(float x,float a,float b,float y=0,Material mat=null){
  if(b-a<.01f)return;float z=(a+b)/2f;
  Cube("Wall",x,y+1.6f,z,.18f,3.2f,b-a,mat?mat:plaster);
  Cube("Skirting",x,y+.065f,z,.23f,.13f,b-a,baseboard,false);
  Cube("Ceiling trim",x,y+3.15f,z,.24f,.1f,b-a,trim,false);
 }
 static void XOpening(float a,float b,float z,float center,float width,float y=0){
  XWall(a,center-width/2,z,y);XWall(center+width/2,b,z,y);
  Cube("Header",center,y+2.79f,z,width,.82f,.18f,plaster);
  Cube("Timber lintel",center,y+2.37f,z,width,.10f,.25f,oak,false);
 }
 static void ZOpening(float x,float a,float b,float center,float width,float y=0){
  ZWall(x,a,center-width/2,y);ZWall(x,center+width/2,b,y);
  Cube("Header",x,y+2.79f,center,.18f,.82f,width,plaster);
  Cube("Timber lintel",x,y+2.37f,center,.25f,.10f,width,oak,false);
 }
 static void Slab(string n,float x1,float x2,float z1,float z2,float top,Material mat){
  Cube(n,(x1+x2)/2,top-.1f,(z1+z2)/2,x2-x1,.2f,z2-z1,mat);
 }
 static Transform Prop(string n,float x,float z,float yaw=0,float y=0,bool solid=false,float scale=1){
  var o=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(models[n]));
  var t=o.transform;t.SetParent(group,true);t.position=new Vector3(x,y,z);t.rotation=Quaternion.Euler(0,yaw,0)*t.rotation;t.localScale*=scale;
  PrefabUtility.RecordPrefabInstancePropertyModifications(t);
  var rr=o.GetComponentsInChildren<MeshRenderer>();if(rr.Length==0)return t;
  var b=rr[0].bounds;
  foreach(var r in rr){b.Encapsulate(r.bounds);r.sharedMaterials=r.sharedMaterials.Select(FinishFor).ToArray();PrefabUtility.RecordPrefabInstancePropertyModifications(r);}
  if(solid){var go=new GameObject(n+" collision");go.transform.SetParent(group);go.transform.position=b.center;go.AddComponent<BoxCollider>().size=b.size;go.isStatic=true;}
  return t;
 }
 static void Pool(string n,float x,float y,float z,float range,float intensity){
  var l=new GameObject(n).AddComponent<Light>(); l.transform.SetParent(group);l.transform.position=new Vector3(x,y,z);
  l.type=LightType.Point;l.color=C("A8C6EF");l.range=range;l.intensity=intensity;l.shadows=LightShadows.None;
 }
 static void CheckRoute(Scene scene,GameObject player){
  var rb=player.GetComponent<Rigidbody>();var original=player.transform.position;var rot=player.transform.rotation;var mode=Physics.simulationMode;
  bool success=false;
  try{
   Physics.simulationMode=SimulationMode.Script;Physics.SyncTransforms();var phys=scene.GetPhysicsScene();float dt=Time.fixedDeltaTime;
   void Walk(float x,float z,float y){
    for(int i=0;i<360;i++){
      var d=new Vector3(x-rb.position.x,0,z-rb.position.z);
      var v=Vector3.ClampMagnitude(d/dt,3.0f);v.y=rb.linearVelocity.y;rb.linearVelocity=v;
      phys.Simulate(dt);
      if(d.magnitude<.06f&&Mathf.Abs(rb.position.y-y)<.12f)return;
    }
    throw new System.Exception("Blocked at "+rb.position+" toward ("+x+","+y+","+z+")");
   }
   Walk(0,6.08f,0);Walk(SX,6.08f,0);Walk(SX,13.25f,H);Walk(-3.3f,13.25f,H);Walk(-3.3f,10.5f,H);Walk(3.2f,10.5f,H);
   Walk(-3.3f,10.5f,H);Walk(-3.3f,13.25f,H);Walk(SX,13.25f,H);Walk(SX,6.08f,0);Walk(0,6.08f,0);Walk(0,1.4f,0);
   success=true;
  } catch(System.Exception e){Debug.LogWarning("Neighbor route check: "+e.Message);}
  finally{rb.linearVelocity=Vector3.zero;rb.angularVelocity=Vector3.zero;rb.position=original;rb.rotation=rot;player.transform.SetPositionAndRotation(original,rot);Physics.simulationMode=mode;Physics.SyncTransforms();}
  if(success) Debug.Log("NeighborHouse1: Rigidbody route from entry to study and back passed.");
 }
 [MenuItem("Tools/Improve neighbor stairs")]
 static void Improve(){
 var scene=SceneManager.GetActiveScene();
 if(scene.name!="NeighborHouse1"||scene.isDirty||Application.isPlaying||GameObject.Find("10 Stair and landing details"))return;
 var stairs=GameObject.Find("05 Staircase and upper floor").transform;
 var wall=stairs.Find("Stair side wall");
 var plant=GameObject.Find("07 Upper landing").transform.Find("Houseplant_Broad_Leaf");
 if(!wall||!plant)return;
 models=Directory.GetFiles(Lib,"*.fbx",SearchOption.AllDirectories).ToDictionary(p=>Path.GetFileNameWithoutExtension(p),p=>p.Replace((char)92,'/'));
 oak=Mat("Smoked oak");trim=Mat("Ivory");plaster=Mat("Sand plaster");glass=Mat("Midnight windows");
 Group("10 Stair and landing details");
 wall.gameObject.SetActive(false);
 foreach(Transform t in stairs){
 if(t.name=="Tread")t.GetComponent<Renderer>().sharedMaterial=oak;
 if(t.name=="Step riser")t.GetComponent<Renderer>().sharedMaterial=trim;
 }
 for(int i=0;i<20;i++){
 float h=(i+1)*.17f,z=Start+(i+.5f)*.29f;
 Cube("Stepped stringer",-4.79f,h/2,z,.13f,h,.29f,oak,false);
 Cube("Tread edge",-5.8f,h-.02f,z-.15f,1.96f,.04f,.028f,Mat("Travertine"),false);
 }
 Cube("Rail barrier",-4.79f,1.7f,9.6f,.1f,3.4f,5.8f,oak).GetComponent<Renderer>().enabled=false;
 Cube("Newel",-4.79f,.53f,6.71f,.12f,1.06f,.12f,oak);
 Cube("Second handrail",-6.78f,2.62f,9.6f,.08f,.08f,6.72f,oak,false).transform.rotation=Quaternion.Euler(-30.38f,0,0);
 for(int i=0;i<5;i++)Cube("Handrail bracket",-6.84f,.88f+.85f*i,6.7f+1.45f*i,.14f,.07f,.06f,oak,false);
 ZWall(-4.79f,12.5f,14);
 Prop("Picture_Portrait_Frame",-4.67f,13.23f,90,1.05f);
 Cube("Landing alcove closure",3.9f,H+1.6f,6.98f,6.2f,3.2f,1.24f,plaster);
 Cube("Landing oak panel",.79f,H+1.55f,6.98f,.06f,3.1f,1.22f,oak,false);
 plant.position=new Vector3(.31f,H,7.02f);PrefabUtility.RecordPrefabInstancePropertyModifications(plant);
 Cube("Stair approach runner",-2.91f,.008f,6.15f,5.76f,.016f,.78f,Mat("Muted sage"),false);
 for(int i=0;i<2;i++)Cube("Runner border",-2.91f,.018f,5.84f+i*.62f,5.76f,.004f,.025f,trim,false);
 Prop("Window_Bedroom_Double",-6.84f,8.9f,90,2.43f);
 Pool("Stair window spill",-6.25f,2.7f,8.65f,6.8f,2.3f);
 Pool("Lower stair spill",-4.14f,1.42f,6.97f,4.8f,1.05f);
 CheckRoute(scene,GameObject.FindWithTag("Player"));
 EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
 SceneView.lastActiveSceneView.LookAt(new Vector3(-4.89f,1.42f,8.25f),Quaternion.Euler(3,-65,0),1.95f,false,true);
 Debug.Log("Neighbor stairs updated");
 }
}
