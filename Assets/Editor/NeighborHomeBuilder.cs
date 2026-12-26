using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using UnityEngine.Rendering;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Object=UnityEngine.Object;

public static class NeighborHomeBuilder {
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
 static void Ground(){
  Group("01 Ground floor architecture");
  Slab("Stone tile floor",-7.12f,7.12f,-.12f,14.12f,0,tile);
  XOpening(-7,7,0,0,1.05f);
  Prop("Door_Living_Dark",0,0,0,0,true);XWall(-7,7,14);
  ZWall(-7,0,14);ZWall(7,0,14);
  ZOpening(-1.6f,0,5.5f,3.35f,2.65f);
  ZOpening(1.6f,0,7.2f,3.3f,2.65f);
  ZOpening(1.6f,7.2f,14,8.95f,1.8f);
  XWall(-7,-1.6f,5.5f);
  XOpening(1.6f,7,7.2f,3.0f,1.75f);
  // Closed service room: visible, no unnecessary bathroom detail.
  XOpening(4.8f,7,11.4f,5.8f,.98f);
  ZWall(4.8f,11.4f,14);
  Prop("Door_Bathroom_White",5.8f,11.4f,180,0,true);
  // Front and side windows, dark panes against the outer shell.
  Prop("Window_Living_Large",-4.35f,.14f,0,.65f);
  Prop("Curtain_Rod_Living",-4.35f,.24f,0,2.52f);
  Prop("Curtain_Gray_Closed_Living",-4.35f,.25f);
  Prop("Window_Living_Large",4.35f,.14f,0,.65f);
  Prop("Curtain_Rod_Living",4.35f,.24f,0,2.52f);
  Prop("Curtain_Sheer_White_Living",4.35f,.25f);
  Prop("Window_Bedroom_Double",-.8f,13.84f,180,.95f);
  Prop("Window_Bedroom_Double",3.25f,13.84f,180,.95f);
  Group("02 Entrance and majlis");
  Prop("Doormat_Entrance",0,.55f);
  Prop("Entrance_Bench",1.15f,.77f,-90,0,true);
  Prop("Sandals_Saudi_Pair",.75f,1.15f,25,.015f);
  Prop("Light_Switch_Double",-.76f,.15f,0,1.18f);
  Prop("Rug_Hallway_Runner",0,4.7f,0,.004f,false,1.25f);
  Prop("Mirror_Wall_Round",-1.48f,1.05f,90,1.22f);
  Prop("Console_Table_Hallway",-1.16f,4.95f,90,0,true,.8f);
  Prop("Vase_Small_Ceramic",-1.16f,4.95f,0,.69f);
  Prop("Carpet_Traditional_Red",-4.3f,2.85f,0,.004f,false,1.24f);
  Prop("Majlis_Seat_2m",-4.3f,4.98f,180,0,true,1.12f);
  Prop("Majlis_Seat_2m",-6.36f,2.85f,90,0,true,1.1f);
  Prop("Majlis_Seat_1m",-6.36f,1.30f,90,0,true);
  Prop("Majlis_Seat_1m",-2.2f,4.72f,180,0,true);
  Prop("Majlis_Serving_Table",-4.1f,2.86f,0,0,true);
  Prop("Serving_Tray_Round",-4.1f,2.86f,0,.42f);
  Prop("Dallah_Coffee_Pot",-4.24f,2.88f,25,.44f);
  Prop("Finjan_Coffee_Cup",-3.99f,2.74f,0,.44f);
  Prop("Dates_Bowl",-3.88f,2.98f,0,.44f);
  Prop("Vase_Floor_Tall",-6.42f,5.08f);
  Prop("Picture_Landscape_Frame",-4.4f,5.37f,180,1.45f,false,1.4f);
  Prop("AC_Split_Indoor",-4.4f,5.35f,180,2.55f);
  Prop("Ceiling_Light_Round",-4.35f,2.8f,0,3.2f);
  Prop("Ceiling_Light_Square_Recessed",0,3,0,3.2f);
  Group("03 Dining and kitchen");
  Prop("Rug_Geometric_Gray",4.3f,3.8f,0,.004f,false,1.3f);
  Prop("Dining_Table_Round",4.45f,3.9f,0,0,true,1.15f);
  foreach(int i in new[]{0,1,2,3}){
   float a=i*90*Mathf.Deg2Rad;Prop("Dining_Chair_Wooden",4.45f+Mathf.Sin(a)*.95f,3.9f+Mathf.Cos(a)*.95f,i*90+180,0,true);
  }
  Prop("Fruit_Bowl",4.45f,3.9f,0,.76f);
  Prop("Dining_Sideboard",4.6f,6.69f,180,0,true);
  Prop("Picture_Portrait_Frame",4.55f,7.05f,180,1.18f,false,1.3f);
  Prop("Pendant_Dining",4.45f,3.9f,0,3.2f);
  Prop("Houseplant_Broad_Leaf",6.35f,1.05f);
  Prop("Refrigerator",6.42f,8.06f,-90,0,true);
  for(int i=0;i<2;i++){
   float z=9.6f+i*1.2f;
   Prop("Kitchen_Lower_120_Double",6.56f,z,-90,0,true);
   Prop(i==0?"Countertop_120_Sink":"Countertop_120",6.56f,z,-90,.86f);
   Prop("Kitchen_Upper_120_Double",6.72f,z,-90,1.49f);
  }
  Prop("Sink_Double",6.56f,9.6f,-90,.9f);Prop("Faucet_Kitchen_Curved",6.72f,9.6f,-90,.9f);
  Prop("Electric_Kettle",6.48f,10.7f,-90,.9f);
  Prop("Kitchen_Lower_120_Double",2.55f,13.55f,180,0,true);
  Prop("Countertop_120",2.55f,13.55f,180,.86f);
  Prop("Microwave",2.55f,13.55f,180,.9f);
  Prop("Clock_Wall_Square",3.85f,13.84f,180,1.55f);
  Prop("Ceiling_Light_Round",4.2f,9.7f,0,3.2f);
  Group("04 Ground floor family corner");
  // Quiet family area under the balcony, with open access to the stairs.
  Prop("Sofa_Two_Seat",-2.65f,13.25f,180,0,true);
  Prop("Rug_Large_Beige",-2.6f,11.45f,0,.004f,false,.85f);
  Prop("Coffee_Table_Round",-2.5f,11.56f,0,0,true);
  Prop("Book_Open",-2.5f,11.56f,0,.47f);
  Prop("Bookshelf_Small",-.6f,13.55f,180,0,true);
  Prop("Clock_Wall_Round",-.6f,13.85f,180,1.6f);
  Prop("Ceiling_Light_Round",-.9f,10.3f,0,3.2f);
 }
 static void Stairs(){
  Group("05 Staircase and upper floor");
  // Upper slab laid out around the stair opening.
  Slab("Upper floor main",-4.72f,7.12f,-.12f,14.12f,H,tile);
  Slab("Upper floor front",-7.12f,-4.72f,-.12f,Start,H,tile);
  Slab("Upper landing",-7.12f,-4.72f,End,14.12f,H,tile);
  Cube("Ground ceiling finish",1.20f,H-.202f,7.0f,11.84f,.012f,14.24f,trim,false);
  Cube("Majlis ceiling finish",-5.92f,H-.202f,3.29f,2.4f,.012f,6.82f,trim,false);
  Cube("Rear landing ceiling finish",-5.92f,H-.202f,13.31f,2.4f,.012f,1.62f,trim,false);
  float run=End-Start, angle=-Mathf.Atan(H/run)*Mathf.Rad2Deg, len=Mathf.Sqrt(run*run+H*H);
  var q=Quaternion.Euler(angle,0,0);
  var ramp=new GameObject("Stair slope collider");ramp.transform.SetParent(group);
  ramp.transform.SetPositionAndRotation(new Vector3(SX,H/2,(Start+End)/2)-q*Vector3.up*.08f,q);
  ramp.AddComponent<BoxCollider>().size=new Vector3(1.95f,.16f,len+.035f);
  for(int i=0;i<20;i++){
   float z=Start+run*(i+.5f)/20, ht=H*(i+1)/20;
   Cube("Tread",SX,ht-.045f,z,1.95f,.09f,run/20+.015f,baseboard,false);
   Cube("Step riser",SX,ht/2-.04f,z,1.95f,ht-.08f,run/20,accent,false);
  }
  // Sloping side rail is decorative, continuous solid guard stops walking off.
  float rx=-4.79f;
  var guard=Cube("Stair rail",rx,H/2+.82f,(Start+End)/2,.08f,.09f,len,oak,false);guard.transform.rotation=q;
  for(int i=0;i<=10;i++) {
   float t=i/10f;
   Cube("Baluster",rx,H*t+.46f,Start+run*t,.042f,.91f,.042f,rail,false);
  }
  // Upper guard at the open stair edge, left clear at landing.
  Cube("Upper stair guard",-4.73f,H+.48f,(Start+End)/2,.10f,.96f,run,rail,true);
  Cube("Upper stair guard cap",-4.73f,H+1.01f,(Start+End)/2,.16f,.11f,run+.08f,oak,false);
  Cube("Front stair guard",SX,H+.48f,Start,2.18f,.96f,.1f,rail,true);
  Cube("Front stair guard cap",SX,H+1.01f,Start,2.18f,.11f,.16f,oak,false);
  // Ground-level protection at stair edge below the upper guard.
  Cube("Stair side wall",rx,1.6f,(Start+End)/2,.12f,3.2f,run,plaster,true);
  // Complete enclosure upstairs.
  XWall(-7,7,0,H);XWall(-7,7,14,H);
  ZWall(-7,0,14,H);ZWall(7,0,14,H);
  XOpening(-7,7,6.35f,-3.2f,1.65f,H);
  XWall(.8f,7,7.6f,H,bedWall);
  ZOpening(.8f,7.6f,14,10.5f,1.7f,H);
  Slab("Roof",-7.12f,7.12f,-.12f,14.12f,H+3.4f,trim);
 }
 static void Upper(){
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
  Prop("Wardrobe_Three_Door_Cream",6.49f,4.7f,-90,H,true);
  Prop("Dresser_Wide",-5.75f,.56f,0,H,true);
  Prop("Picture_Landscape_Frame",-5.75f,.14f,0,H+1.3f,false,1.2f);
  Prop("Slippers_Pair",2.4f,2.28f,10,H+.01f);
  Prop("Laundry_Basket",5.95f,5.7f,0,H,true);
  Prop("Ceiling_Light_Round",1.5f,3.1f,0,H+3.2f);
  Group("07 Upper landing");
  Prop("Window_Bedroom_Double",-2.65f,13.85f,180,H+.95f);
  Prop("Rug_Hallway_Runner",-2.7f,9.0f,0,H+.003f,false,1.35f);
  Prop("Console_Table_Hallway",.36f,12.88f,-90,H,true,.8f);
  Prop("Picture_Portrait_Frame",.66f,12.85f,-90,H+1.24f);
  Prop("Houseplant_Broad_Leaf",-.12f,7.0f,0,H);
  Prop("Ceiling_Light_Round",-2.5f,10.4f,0,H+3.2f);
  Group("08 Study");
  // Ordinary study furniture only. The open center is free for later gameplay.
  Prop("Window_Bedroom_Double",4.2f,13.85f,180,H+.95f);
  Prop("Curtain_Rod_Bedroom",4.2f,13.73f,180,H+2.5f);
  Prop("Curtain_Gray_Closed_Bedroom",4.2f,13.72f,180,H);
  Prop("Study_Desk",4.9f,12.93f,180,H,true,1.25f);
  Prop("Computer_Monitor",4.9f,13.02f,180,H+.91f);
  Prop("Keyboard",4.9f,12.66f,180,H+.91f);
  Prop("Computer_Mouse",4.6f,12.63f,180,H+.91f);
  Prop("Desk_Lamp_Study",5.49f,13.06f,180,H+.91f);
  Prop("Notebook",4.24f,12.76f,180,H+.91f);
  Prop("Office_Chair",4.9f,11.95f,180,H,true);
  Prop("Bookshelf_Tall",6.52f,9.13f,-90,H,true);
  Prop("Bookshelf_Small",2.15f,13.46f,180,H,true);
  Prop("Armchair",6.13f,11.15f,-90,H,true);
  Prop("Rug_Geometric_Gray",3.65f,10.38f,0,H+.004f,false,1.35f);
  Prop("Backpack",2.1f,13.0f,10,H);
  Prop("Picture_Landscape_Frame",4.0f,7.73f,0,H+1.44f,false,1.35f);
  for(int i=0;i<6;i++)Cube("Study walnut slats",1.12f+i*.085f,H+1.58f,7.715f,.035f,2.92f,.055f,oak,false);
  Prop("Ceiling_Light_Square_Recessed",4.0f,10.8f,0,H+3.2f);
 }
 static void Lighting(){
  Group("09 Night ambient");
  var sun=new GameObject("Moonlight").AddComponent<Light>();sun.transform.SetParent(group);sun.type=LightType.Directional;sun.transform.rotation=Quaternion.Euler(30,65,0);sun.color=C("A9C5FF");sun.intensity=.4f;sun.shadows=LightShadows.Soft;
  RenderSettings.sun=sun;RenderSettings.skybox=null;RenderSettings.ambientMode=AmbientMode.Trilight;
  RenderSettings.ambientSkyColor=C("62728E");RenderSettings.ambientEquatorColor=C("485673");RenderSettings.ambientGroundColor=C("34415C");
  RenderSettings.reflectionIntensity=.08f;RenderSettings.fog=false;
  Pool("Majlis window ambient",-4.7f,1.85f,.9f,5.7f,.9f);
  Pool("Dining window ambient",4.8f,1.8f,1.1f,5.8f,.92f);
  Pool("Rear window ambient",-.3f,1.85f,12.85f,7.2f,.68f);
  Pool("Kitchen window ambient",3.25f,1.8f,12.95f,5.5f,.75f);
  Pool("Landing window ambient",-2.65f,H+1.85f,12.9f,7,.84f);
  Pool("Bedroom window ambient",3.6f,H+1.85f,1.04f,7,.95f);
  Pool("Study window ambient",4.2f,H+1.85f,12.8f,7,.86f);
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
 [MenuItem("Tools/Build neighbor house 1")]
 static void Run(){
  var old=SceneManager.GetActiveScene();
  if(Application.isPlaying||old.name!="RiyadhStreetNight1"||old.isDirty||File.Exists(PathName)){Debug.LogWarning("Open saved RiyadhStreetNight1; existing neighbor scene protected.");return;}
  var player=GameObject.FindWithTag("Player");if(!player){Debug.LogError("No tagged player");return;}
  models=Directory.GetFiles(Lib,"*.fbx",SearchOption.AllDirectories).ToDictionary(p=>Path.GetFileNameWithoutExtension(p),p=>p.Replace((char)92,'/'));
  cache.Clear();
  plaster=Mat("Pale olive plaster","DBDCD0");trim=Mat("Chalk ceiling","E7E6E2");baseboard=Mat("Clay limestone","B3A998");oak=Mat("Walnut trim","6A5141");accent=Mat("Ash stair stone","CBC2AE");rail=Mat("Bronze gray","4F5355");bedWall=Mat("Dusty blue","86969C");
  tile=Mat("Honed limestone");glass=Mat("Midnight windows");
  var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Additive);SceneManager.SetActiveScene(scene);
  try{
   var hero=Object.Instantiate(player,new Vector3(0,.035f,1.25f),Quaternion.identity);
   SceneManager.MoveGameObjectToScene(hero,scene);hero.name="Player";hero.tag="Player";
   var cam=hero.GetComponentInChildren<Camera>();cam.farClipPlane=45;cam.transform.localRotation=Quaternion.identity;
   Ground();Stairs();Upper();Lighting();
   AssetDatabase.SaveAssets();
   if(!EditorSceneManager.SaveScene(scene,PathName))throw new System.Exception("Save failed");
   EditorSceneManager.CloseScene(old,true);
   CheckRoute(scene,hero);
   EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
   var list=EditorBuildSettings.scenes.ToList();if(!list.Any(s=>s.path==PathName)){list.Add(new EditorBuildSettingsScene(PathName,true));EditorBuildSettings.scenes=list.ToArray();}
   SceneView.lastActiveSceneView?.LookAt(new Vector3(0,1.35f,3.4f),Quaternion.Euler(6,180,0),2.35f,false,true);
   Debug.Log("NeighborHouse1 saved, no guide, timer or puzzle logic.");
  }catch(System.Exception e){Debug.LogError(e);if(!File.Exists(PathName)){SceneManager.SetActiveScene(old);EditorSceneManager.CloseScene(scene,true);}}
 }
}

