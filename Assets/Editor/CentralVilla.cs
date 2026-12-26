using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using UnityEngine.Rendering;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Object=UnityEngine.Object;

public static class CentralVilla {
 const string PathName="Assets/Scenes/NeighborHouse1.unity", Lib="Assets/Models/Interior_Library", Finish="Assets/VillaFinishes/";
 const float H=3.4f, Start=3.2f, End=9f, SX=0f;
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
 static void Build(){
 Group("01 Courtyard villa shell");
 Slab("Stone",-7.1f,7.1f,-.1f,11.3f,0,tile);
 Slab("Roof",-7.1f,7.1f,-.1f,11.3f,6.8f,trim);
 Slab("West",-7.1f,-1.06f,-.1f,11.3f,H,tile);
 Slab("East",1.06f,7.1f,-.1f,11.3f,H,tile);
 Slab("Bridge",-1.06f,1.06f,9,11.3f,H,tile);
 XOpening(-7,7,0,0,1.05f);Prop("Door_Living_Dark",0,0,0,0,true);
 XWall(-7,7,0,H);
 foreach(float y in new[]{0f,H}){
 XWall(-7,7,11.2f,y);ZWall(-7,0,11.2f,y);ZWall(7,0,11.2f,y);
 foreach(int s in new[]{-1,1}){
 ZWall(s*1.15f,3.2f,9,y,bedWall);
 if(y==0)ZOpening(s*1.15f,0,3.2f,1.65f,2.5f,0);
 
 }}

 foreach(int s in new[]{-1,1}){
 ZWall(s*1.15f,0,3.2f,H,bedWall);
 Cube("Cornice return",s*1.15f,3.3f,4.5f,.19f,.2f,9,oak,false);
 Cube("Stair jamb",s*1.15f,1.6f,3.17f,.23f,3.2f,.17f,oak);
 Prop("Window_Living_Large",s*4.3f,.14f,0,.65f);
 Prop("Curtain_Rod_Living",s*4.3f,.24f,0,2.52f);
 Prop("Curtain_Sheer_White_Living",s*4.3f,.25f);
 Prop("Window_Bedroom_Double",s*4.3f,11.04f,180,.95f);
 Prop("Window_Bedroom_Double",s*4.3f,11.04f,180,H+.94f);
 }
 Group("02 Double height entrance");
 Prop("Doormat_Entrance",0,.53f);
 Prop("Sandals_Saudi_Pair",.71f,.78f,20);
 Prop("Window_Bedroom_Double",0,11.04f,180,H+.85f);
 Prop("Pendant_Dining",0,1.65f,0,6.6f);
  float run=End-Start, angle=-Mathf.Atan(H/run)*Mathf.Rad2Deg, len=Mathf.Sqrt(run*run+H*H);
  var q=Quaternion.Euler(angle,0,0);
  var ramp=new GameObject("Stair slope collider");ramp.transform.SetParent(group);
  ramp.transform.SetPositionAndRotation(new Vector3(SX,H/2,(Start+End)/2)-q*Vector3.up*.08f,q);
  ramp.AddComponent<BoxCollider>().size=new Vector3(2.13f,.16f,len+.035f);
  for(int i=0;i<20;i++){
   float z=Start+run*(i+.5f)/20, ht=H*(i+1)/20;
   Cube("Tread",SX,ht-.045f,z,2.13f,.09f,run/20+.015f,oak,false);
   Cube("Step riser",SX,ht/2-.04f,z,2.13f,ht-.08f,run/20,accent,false);
  }
 foreach(int s in new[]{-1,1}){
 Cube("Walnut handrail",s*.96f,2.58f,6.1f,.085f,.09f,len,oak,false).transform.rotation=q;
 for(int i=0;i<=5;i++)Cube("Bracket",s*1.015f,.81f+i*.68f,3.2f+i*1.16f,.13f,.08f,.055f,rail,false);
 }
 Group("03 West salon");
 Prop("Carpet_Traditional_Red",-4.1f,3.75f,0,.005f,false,1.32f);
 Prop("Majlis_Seat_2m",-6.38f,3.75f,90,0,true,1.22f);
 Prop("Majlis_Seat_2m",-4.1f,1,0,0,true,1.2f);
 Prop("Majlis_Seat_2m",-4.1f,6.35f,180,0,true,1.2f);
 Prop("Majlis_Serving_Table",-4.1f,3.75f,0,0,true);
 Prop("Serving_Tray_Round",-4.1f,3.75f,0,.42f);
 Prop("Dallah_Coffee_Pot",-4.24f,3.75f,25,.44f);
 Prop("Finjan_Coffee_Cup",-3.96f,3.7f,0,.44f);
 Prop("Houseplant_Broad_Leaf",-6.25f,1.02f);
 Prop("Picture_Landscape_Frame",-6.85f,3.75f,90,1.27f,false,1.55f);
 Prop("Ceiling_Light_Round",-4.1f,3.75f,0,3.2f);
 Group("04 Rear family room");
 Prop("Sofa_Two_Seat",-4.2f,10.25f,180,0,true);
 Prop("Armchair",-6.18f,8.65f,75,0,true);
 Prop("Coffee_Table_Round",-4.2f,8.75f,0,0,true);
 Prop("Book_Open",-4.2f,8.75f,0,.47f);
 Prop("Bookshelf_Tall",-1.66f,7.3f,-90,0,true);
 XWall(-1.2f,1.2f,9);
 Prop("Dining_Sideboard",0,10.72f,180,0,true);
 Prop("Mirror_Wall_Round",0,11.05f,180,1.25f);
 Group("05 East dining");
  Prop("Rug_Geometric_Gray",4.3f,3.8f,0,.004f,false,1.3f);
  Prop("Dining_Table_Round",4.45f,3.9f,0,0,true,1.15f);
  foreach(int i in new[]{0,1,2,3}){
   float a=i*90*Mathf.Deg2Rad;Prop("Dining_Chair_Wooden",4.45f+Mathf.Sin(a)*.95f,3.9f+Mathf.Cos(a)*.95f,i*90+180,0,true);
  }
  Prop("Fruit_Bowl",4.45f,3.9f,0,.76f);
  Prop("Pendant_Dining",4.45f,3.9f,0,3.2f);
  Prop("Houseplant_Broad_Leaf",6.35f,1.05f);
  Prop("Refrigerator",6.42f,7.46f,-90,0,true);
  for(int i=0;i<2;i++){
   float z=9.0f+i*1.2f;
   Prop("Kitchen_Lower_120_Double",6.56f,z,-90,0,true);
   Prop(i==0?"Countertop_120_Sink":"Countertop_120",6.56f,z,-90,.86f);
   Prop("Kitchen_Upper_120_Double",6.72f,z,-90,1.49f);
  }
  Prop("Sink_Double",6.56f,9.0f,-90,.9f);Prop("Faucet_Kitchen_Curved",6.72f,9.0f,-90,.9f);
  Prop("Electric_Kettle",6.48f,10.1f,-90,.9f);
 Prop("Dining_Sideboard",1.68f,5.1f,90,0,true);
 Prop("Picture_Landscape_Frame",1.31f,5.1f,90,1.26f);
 Prop("Kitchen_Lower_120_Double",3,10.72f,180,0,true);
 Prop("Countertop_120",3,10.72f,180,.86f);
 Prop("Microwave",3,10.72f,180,.9f);
 XOpening(1.25f,7,7.2f,3.4f,1.8f,H);
 XOpening(-7,-1.25f,7.2f,-3.4f,2.3f,H);
  Group("06 Upstairs bedroom");
  Prop("Window_Bedroom_Double",3.6f,.14f,0,H+.95f);
  Prop("Curtain_Rod_Bedroom",3.6f,.24f,0,H+2.5f);
  Prop("Curtain_Gray_Closed_Bedroom",3.6f,.25f,0,H);
  Prop("Rug_Large_Beige",3.6f,2.55f,0,H+.003f,false,1.25f);
  Prop("Bed_Double",3.6f,1.6f,0,H,true);Prop("Blanket_Double",3.6f,1.6f,0,H+.27f);
  foreach(int s in new[]{-1,1}){
   Prop("Pillow_Gray",3.6f+s*.35f,.91f,0,H+.5f);
   Prop("Bedside_Table",3.6f+s*1.12f,.68f,0,H,true);
   Prop("Lamp_Bedside",3.6f+s*1.12f,.68f,0,H+.52f);
  }
  Prop("Picture_Landscape_Frame",-5.75f,.14f,0,H+1.3f,false,1.2f);
  Prop("Slippers_Pair",2.4f,2.28f,10,H+.01f);
 Prop("Dresser_Wide",5.9f,6.68f,180,H,true);
 Prop("Mirror_Wall_Round",5.9f,7.05f,180,H+1.2f);
 Prop("Ceiling_Light_Round",4,3.6f,0,H+3.2f);
 Prop("Wardrobe_Three_Door_Cream",6.49f,4.4f,-90,H,true);Group("07 Library");
 Prop("Bookshelf_Tall",-6.55f,3.1f,90,H,true);
 Prop("Bookshelf_Tall",-6.55f,4.7f,90,H,true);
 Prop("Bookshelf_Small",-1.68f,2.2f,-90,H,true);
 Prop("Picture_Landscape_Frame",-1.31f,4.65f,-90,H+1.25f);
 Prop("Window_Bedroom_Double",-4,.14f,0,H+.92f);
 Prop("Rug_Geometric_Gray",-4,3.7f,0,H+.005f,false,1.3f);
 Prop("Ceiling_Light_Round",-4,3.6f,0,H+3.2f);
 Group("08 Writing desk");
  Prop("Study_Desk",4.9f,12.93f,180,H,true,1.25f);
  Prop("Computer_Monitor",4.9f,13.02f,180,H+.91f);
  Prop("Keyboard",4.9f,12.66f,180,H+.91f);
  Prop("Computer_Mouse",4.6f,12.63f,180,H+.91f);
  Prop("Desk_Lamp_Study",5.49f,13.06f,180,H+.91f);
  Prop("Notebook",4.24f,12.76f,180,H+.91f);
  Prop("Office_Chair",4.9f,11.95f,180,H,true);
 group.SetPositionAndRotation(new Vector3(.9f,0,13.91f),Quaternion.Euler(0,180,0));
 Group("09 Gallery");
 foreach(int s in new[]{-1,1}){
 Prop("Armchair",s*6.08f,9.8f,-s*113,H,true);
 Prop("Houseplant_Broad_Leaf",s*6.32f,7.9f,0,H);
 Prop("Rug_Large_Beige",s*4.18f,9.25f,0,H+.003f,false,.82f);
 Prop("Ceiling_Light_Round",s*4,9.3f,0,H+3.2f);}
 }
 static void Lighting(){
  Group("09 Night ambient");
  var sun=new GameObject("Moonlight").AddComponent<Light>();sun.transform.SetParent(group);sun.type=LightType.Directional;sun.transform.rotation=Quaternion.Euler(30,65,0);sun.color=C("A9C5FF");sun.intensity=.4f;sun.shadows=LightShadows.Soft;
  RenderSettings.sun=sun;RenderSettings.skybox=null;RenderSettings.ambientMode=AmbientMode.Trilight;
  RenderSettings.ambientSkyColor=C("62728E");RenderSettings.ambientEquatorColor=C("485673");RenderSettings.ambientGroundColor=C("34415C");
  RenderSettings.reflectionIntensity=.08f;RenderSettings.fog=false;
  Pool("Majlis window ambient",-4.7f,1.85f,.9f,5.7f,.9f);
  Pool("Dining window ambient",4.8f,1.8f,1.1f,5.8f,.92f);
  Pool("Rear window ambient",-.3f,1.85f,10.1f,7.2f,.68f);
  Pool("Kitchen window ambient",3.25f,1.8f,10.1f,5.5f,.75f);
  Pool("Landing window ambient",-2.65f,H+1.85f,10.1f,7,.84f);
  Pool("Bedroom window ambient",3.6f,H+1.85f,1.04f,7,.95f);
  Pool("Library",-4,H+1.6f,1.3f,7,1.2f);Pool("Landing",0,4.95f,10.35f,8,2);Pool("Stairs",0,2.75f,5,6,1.35f);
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
     Walk(0,10,H);foreach(int side in new[]{1,-1}){Walk(side*3.4f,10,H);Walk(side*3.4f,4,H);Walk(side*3.4f,10,H);Walk(0,10,H);}
     Walk(0,1.4f,0);
   success=true;
  } catch(System.Exception e){Debug.LogWarning("Neighbor route check: "+e.Message);}
  finally{rb.linearVelocity=Vector3.zero;rb.angularVelocity=Vector3.zero;rb.position=original;rb.rotation=rot;player.transform.SetPositionAndRotation(original,rot);Physics.simulationMode=mode;Physics.SyncTransforms();}
  if(success) Debug.Log("NeighborHouse1: Rigidbody route from entry to study and back passed.");
 }
 [MenuItem("Tools/Rebuild central villa")]
 static void Run(){
  var old=SceneManager.GetActiveScene();
  if(Application.isPlaying||old.name!="NeighborHouse1"||old.isDirty)return;
  var player=GameObject.FindWithTag("Player");if(!player){Debug.LogError("No tagged player");return;}
  models=Directory.GetFiles(Lib,"*.fbx",SearchOption.AllDirectories).ToDictionary(p=>Path.GetFileNameWithoutExtension(p),p=>p.Replace((char)92,'/'));
  cache.Clear();
  plaster=Mat("Pale olive plaster","DBDCD0");trim=Mat("Chalk ceiling","E7E6E2");baseboard=Mat("Clay limestone","B3A998");oak=Mat("Walnut trim","6A5141");accent=Mat("Ash stair stone","CBC2AE");rail=Mat("Bronze gray","4F5355");bedWall=Mat("Dusty blue","86969C");
  tile=Mat("Honed limestone");glass=Mat("Midnight windows");
  var scene=old;
  try{
   var hero=player; foreach(var root in scene.GetRootGameObjects())if(root!=hero)Object.DestroyImmediate(root);hero.transform.SetPositionAndRotation(new Vector3(0,.035f,1.25f),Quaternion.identity);
   SceneManager.MoveGameObjectToScene(hero,scene);hero.name="Player";hero.tag="Player";
   var cam=hero.GetComponentInChildren<Camera>();cam.farClipPlane=45;cam.transform.localRotation=Quaternion.identity;
   Build();Lighting();
   AssetDatabase.SaveAssets();
   if(!EditorSceneManager.SaveScene(scene,PathName))throw new System.Exception("Save failed");
   
   CheckRoute(scene,hero);
   EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
   var list=EditorBuildSettings.scenes.ToList();if(!list.Any(s=>s.path==PathName)){list.Add(new EditorBuildSettingsScene(PathName,true));EditorBuildSettings.scenes=list.ToArray();}
   SceneView.lastActiveSceneView?.LookAt(new Vector3(0,1.8f,5.4f),Quaternion.Euler(0,0,0),2.1f,false,true);
   Debug.Log("NeighborHouse1 saved, no guide, timer or puzzle logic.");
  }catch(System.Exception e){Debug.LogError(e);if(!File.Exists(PathName)){SceneManager.SetActiveScene(old);EditorSceneManager.CloseScene(scene,true);}}
 }
}


