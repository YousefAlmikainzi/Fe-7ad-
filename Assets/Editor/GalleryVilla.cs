using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using UnityEngine.Rendering;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Object=UnityEngine.Object;

public static class GalleryVilla {
 const string PathName="Assets/Scenes/NeighborHouse2.unity", Lib="Assets/Models/Interior_Library", Finish="Assets/VillaFinishes/";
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

 static Bounds BoundsOf(Transform t)=>t.GetComponentsInChildren<MeshRenderer>().Select(r=>r.bounds).Aggregate((a,b)=>{a.Encapsulate(b);return a;});
 static void Beacon(Transform device, Transform parent){
  var b=BoundsOf(device);
  var o=GameObject.CreatePrimitive(PrimitiveType.Quad);o.name="Laptop diamond";
  Object.DestroyImmediate(o.GetComponent<Collider>());
  o.transform.SetParent(parent,true);o.transform.position=b.center+Vector3.up*(b.extents.y+.2f);
  var r=o.GetComponent<MeshRenderer>();r.shadowCastingMode=ShadowCastingMode.Off;r.receiveShadows=false;
  r.sharedMaterial=MatBeacon();
  Debug.Log("Laptop diamond "+device.name+" bounds "+b+" marker "+o.transform.position);
 }
 static Material MatBeacon(){
  var path=Finish+"Laptop Beacon.mat";
  var m=AssetDatabase.LoadAssetAtPath<Material>(path);
  if(!m){m=new Material(Shader.Find("Mystery/Laptop Beacon"));AssetDatabase.CreateAsset(m,path);}
  return m;
 }
 static void Ground(){
  Group("01 Sandstone villa");
  Slab("Limestone",-7.12f,7.12f,-.12f,14.12f,0,tile);
  XOpening(-7,7,0,-2.15f,1.05f);
  Prop("Door_Living_Dark",-2.15f,0,0,0,true);
  XWall(-7,7,14);ZWall(-7,0,14);ZWall(7,0,14);
  ZOpening(-3.65f,0,4.85f,2.6f,2.05f);XWall(-7,-3.65f,4.85f);
  ZOpening(.25f,0,5.35f,3.1f,2.8f);XWall(.25f,7,5.35f);
  ZOpening(2.42f,5.35f,14,7.04f,2.02f);
  Group("02 Foyer and guest sitting room");
  Prop("Doormat_Entrance",-2.15f,.55f);
  Prop("Rug_Hallway_Runner",-2.15f,3.15f,0,.005f,false,1.32f);
  Prop("Shoe_Cabinet",-.18f,1.05f,-90,0,true);
  Prop("Mirror_Wall_Round",.11f,1,-90,1.3f);
  Prop("Shoes_Regular_Pair",-.8f,.79f,15);
  Prop("Light_Switch_Double",-1.32f,.15f,0,1.19f);
  Prop("Ceiling_Light_Round",-2,2.5f,0,3.2f);
  Prop("Window_Bedroom_Double",-5.36f,.14f,0,.91f);
  Prop("Carpet_Traditional_Red",-5.42f,2.48f,0,.004f,false,.84f);
  Prop("Majlis_Seat_2m",-6.43f,2.37f,90,0,true);
  Prop("Majlis_Seat_2m",-5.19f,4.29f,180,0,true);
  Prop("Majlis_Seat_1m",-5.24f,.67f,0,0,true);
  var tray=Prop("Majlis_Serving_Table",-5.27f,2.46f,90,0,true,.82f);
  float ty=BoundsOf(tray).max.y;
  Prop("Dallah_Coffee_Pot",-5.25f,2.57f,25,ty);
  Prop("Finjan_Coffee_Cup",-5.22f,2.28f,0,ty);
  Prop("Picture_Landscape_Frame",-5.25f,4.7f,180,1.46f);
  Prop("Ceiling_Light_Round",-5.3f,2.4f,0,3.2f);
  Group("03 Dining room");
  Prop("Window_Living_Large",3.52f,.14f,0,.65f);
  Prop("Curtain_Rod_Living",3.52f,.25f,0,2.52f);
  Prop("Curtain_Beige_Open_Living",3.52f,.28f);
  Prop("Rug_Geometric_Gray",3.6f,2.63f,0,.006f,false,1.28f);
  var dining=Prop("Dining_Table_Rectangular",3.6f,2.65f,0,0,true);
  foreach(int i in new[]{-1,1}){
    foreach(float x in new[]{3.07f,4.13f})Prop("Dining_Chair_Upholstered",x,2.65f+i*.92f,i>0?180:0,0,true);
    Prop("Dining_Chair_Upholstered",3.6f+1.42f*i,2.65f,-90*i,0,true);
  }
  Prop("Fruit_Bowl",3.6f,2.65f,0,BoundsOf(dining).max.y);
  Prop("Pendant_Dining",3.6f,2.65f,0,3.2f);
  Prop("Dining_Sideboard",3.54f,4.87f,180,0,true);
  Prop("Picture_Landscape_Frame",3.54f,5.21f,180,1.35f,false,1.55f);
  Prop("Palm_Indoor_Tall",6.25f,1);
  Group("04 Kitchen");
  Prop("Refrigerator",6.42f,8.06f,-90,0,true);
  for(int i=0;i<2;i++){
   float z=9.6f+i*1.2f;
   Prop("Kitchen_Lower_120_Double",6.56f,z,-90,0,true);
   Prop(i==0?"Countertop_120_Sink":"Countertop_120",6.56f,z,-90,.86f);
   Prop("Kitchen_Upper_120_Double",6.72f,z,-90,1.49f);
  }
  Prop("Sink_Double",6.56f,9.6f,-90,.9f);Prop("Faucet_Kitchen_Curved",6.72f,9.6f,-90,.9f);
  Prop("Electric_Kettle",6.48f,10.7f,-90,.9f);
  Prop("Kitchen_Lower_120_Double",3.4f,13.55f,180,0,true);
  Prop("Countertop_120",3.4f,13.55f,180,.86f);
  Prop("Microwave",3.4f,13.55f,180,.9f);
  Prop("Ceiling_Light_Round",4.2f,9.7f,0,3.2f);

  Prop("Kitchen_Pantry_Tall_60",6.52f,11.85f,-90,0,true);
  Prop("Window_Bedroom_Double",5.22f,13.84f,180,1.02f);
  Prop("Bookshelf_Small",3.0f,10.16f,90,0,true);
  Prop("Clock_Wall_Round",4.6f,5.5f,0,1.58f);

  Group("05 Double height living room");
  Prop("Rug_Large_Beige",-1.22f,10.08f,0,.008f,false,1.46f);
  Prop("Sofa_Three_Seat",-1.22f,12.49f,180,0,true,1.16f);
  Prop("Sofa_Two_Seat",-3.83f,10,90,0,true);
  Prop("Armchair",1.09f,11.76f,-125,0,true);
  Prop("Lamp_Floor",-3.76f,12.62f);
  Prop("Palm_Indoor_Tall",1.66f,13.18f);
  Prop("Ceiling_Light_Round",-1.18f,10,0,H+3.2f);
  Prop("Window_Living_Large",-1.2f,13.84f,180,.71f);
  Prop("Curtain_Rod_Living",-1.2f,13.75f,180,2.52f);
  Prop("Curtain_Sheer_White_Living",-1.2f,13.65f,180);
  Prop("Window_Living_Large",-1.2f,13.84f,180,H+.73f);
  Prop("AC_Split_Indoor",2.27f,11,-90,2.67f);
  var cab=Prop("TV_Cabinet",1.93f,9.82f,-90,0,true);
  Prop("Television_55_Inch",1.93f,9.82f,-90,BoundsOf(cab).max.y);
  for(int i=0;i<24;i++)Cube("Walnut batten",2.29f,1.56f,8.28f+i*.132f,.077f,3.04f,.067f,oak,false);
  Prop("Picture_Landscape_Frame",-4.67f,9.66f,90,1.28f,false,1.55f);
  Prop("Vase_Floor_Tall",-4.15f,7.34f);
  var table=Prop("Coffee_Table_Rectangular",-1.19f,9.91f,0,0,true,1.18f);
  var top=BoundsOf(table).max.y;
  Prop("Books_Stack",-.62f,9.96f,12,top,false,.8f);
  Prop("Coffee_Mug",-1.7f,9.8f,30,top);
  var laptop=Prop("Laptop_Open",-1.23f,9.88f,172,top,false,1.3f);
  Beacon(laptop,group);
  Group("Laptop puzzle area");
  group.position=new Vector3(-1.19f,.9f,9.91f);
  var trigger=group.gameObject.AddComponent<BoxCollider>();trigger.isTrigger=true;trigger.size=new Vector3(3.34f,1.8f,3.3f);
 }
 static void Stairs(){
  Group("06 Stair hall and gallery");
  Slab("Upper front",-7.12f,7.12f,-.12f,Start,H,tile);
  Slab("Upper landing",-7.12f,-4.72f,End,14.12f,H,tile);
  Cube("Gallery fascia",-1.1f,3.3f,14,4.6f,.24f,.21f,oak,false);
  Cube("Stair fascia",-7,3.3f,9.6f,.2f,.24f,5.84f,plaster,false);
  Slab("West gallery",-4.72f,-3.05f,Start,14.12f,H,tile);
  Slab("East gallery",1.5f,7.12f,Start,14.12f,H,tile);
  Slab("Bridge",-3.05f,1.5f,Start,8.1f,H,tile);
  void Rail(float x,float z,float w,float d){
    Cube("Gallery handrail",x,H+1,z,w,.092f,d,oak,false);
    Cube("Lower rail",x,H+.09f,z,w,.09f,d,oak,false);
    int count=Mathf.CeilToInt(Mathf.Max(w,d)/.21f);
    for(int i=0;i<=count;i++)Cube("Spindle",x+(w-.1f)*(i/(float)count-.5f),H+.54f,z+(d-.1f)*(i/(float)count-.5f),.038f,.94f,.038f,rail,false);
    var g=new GameObject("Gallery safety");g.transform.SetParent(group);g.transform.position=new Vector3(x,H+.55f,z);g.AddComponent<BoxCollider>().size=new Vector3(w,1.1f,d);
  }
  Rail(-3.1f,11, .1f,5.9f);Rail(1.55f,11,.1f,5.9f);Rail(-.78f,8.05f,4.7f,.1f);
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

  XOpening(-7,7,5.65f,-2.3f,1.68f,H);
  ZOpening(-.12f,0,5.65f,3.33f,1.6f,H);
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
  Prop("Wardrobe_Three_Door_Cream",6.49f,3.7f,-90,H,true);
  Prop("Dresser_Wide",-5.75f,.56f,0,H,true);
  Prop("Picture_Landscape_Frame",-5.75f,.14f,0,H+1.3f,false,1.2f);
  Prop("Slippers_Pair",2.4f,2.28f,10,H+.01f);
  Prop("Laundry_Basket",5.95f,5.04f,0,H,true);
  Prop("Ceiling_Light_Round",1.5f,3.1f,0,H+3.2f);

  Prop("Rug_Geometric_Gray",-3.45f,2.8f,0,H+.005f,false,1.25f);
  Prop("Sofa_Two_Seat",-6.31f,2.97f,90,H,true);
  Prop("Bookshelf_Tall",-.59f,1.38f,-90,H,true);
  Prop("Window_Bedroom_Double",-3.3f,.14f,0,H+.94f);
  Group("08 Upstairs reading room");
  Prop("Window_Bedroom_Double",4.24f,13.84f,180,H+.95f);
  Prop("Window_Bedroom_Double",-5.76f,13.84f,180,H+.95f);
  Prop("Rug_Geometric_Gray",4.22f,10.4f,0,H+.006f,false,1.25f);
  Prop("Bookshelf_Tall",6.49f,10.72f,-90,H,true);
  Prop("Bookshelf_Tall",6.49f,9.34f,-90,H,true);
  Prop("Armchair",3.25f,12.4f,154,H,true);
  Prop("Armchair",4.94f,12.4f,204,H,true);
  var t=Prop("Coffee_Table_Round",4.02f,10.92f,0,H,true);
  Prop("Book_Open",4.02f,10.92f,10,BoundsOf(t).max.y);
  Prop("Houseplant_Broad_Leaf",6.23f,13.13f,0,H);
  Prop("Lamp_Floor",2.24f,13.1f,0,H);
  Prop("Picture_Landscape_Frame",3.1f,5.79f,0,H+1.32f,false,1.45f);
  Prop("Ceiling_Light_Round",4.18f,10,0,H+3.2f);
 }
 static void Lighting(){
  Group("09 Night ambient");
  var sun=new GameObject("Moonlight").AddComponent<Light>();sun.transform.SetParent(group);sun.type=LightType.Directional;sun.transform.rotation=Quaternion.Euler(30,65,0);sun.color=C("A9C5FF");sun.intensity=.4f;sun.shadows=LightShadows.Soft;
  RenderSettings.sun=sun;RenderSettings.skybox=null;RenderSettings.ambientMode=AmbientMode.Trilight;
  RenderSettings.ambientSkyColor=C("707D95");RenderSettings.ambientEquatorColor=C("555F75");RenderSettings.ambientGroundColor=C("34415C");
  RenderSettings.reflectionIntensity=.08f;RenderSettings.fog=false;

  Pool("Foyer window",-4.85f,1.8f,1.13f,6,.97f);
  Pool("Dining window",3.5f,1.84f,1,6,1.15f);
  Pool("High window",-1.24f,3.3f,12.9f,7.5f,2.26f);
  Pool("Kitchen window",5.23f,1.8f,12.8f,5.6f,.92f);
  Pool("Stair window",-5.76f,4.78f,12.7f,6.6f,1.35f);
  Pool("Bedroom window",3.5f,5,1.2f,6,.9f);
  Pool("Library window",4.24f,5,12.9f,6,.95f);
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
   Walk(-2.15f,6,0);Walk(-1.23f,8.85f,0);
   Debug.Log("Gallery villa laptop reached "+rb.position);
   Walk(-2.15f,5.86f,0); Walk(SX,5.86f,0);Walk(SX,13.24f,H);Walk(-3.95f,13.24f,H);Walk(-3.95f,7.26f,H);Walk(3.72f,7.26f,H);
   success=true;
  } catch(System.Exception e){Debug.LogWarning("Neighbor route check: "+e.Message);}
  finally{rb.linearVelocity=Vector3.zero;rb.angularVelocity=Vector3.zero;rb.position=original;rb.rotation=rot;player.transform.SetPositionAndRotation(original,rot);Physics.simulationMode=mode;Physics.SyncTransforms();}
  if(success) Debug.Log("Gallery villa: stairs to library passed.");
 }

 [MenuItem("Tools/Finish gallery trim")]
 static void FinishGallery(){
  var s=SceneManager.GetActiveScene();
  if(s.name!="NeighborHouse2"||Application.isPlaying||s.isDirty||GameObject.Find("Gallery fascia"))return;
  group=GameObject.Find("06 Stair hall and gallery").transform;
  Cube("Gallery fascia",-1.1f,3.3f,14,4.6f,.24f,.21f,Mat("Walnut trim"),false);
  Cube("Stair fascia",-7,3.3f,9.6f,.2f,.24f,5.84f,Mat("Clay plaster"),false);
  EditorSceneManager.MarkSceneDirty(s);EditorSceneManager.SaveScene(s);
  var first=EditorSceneManager.OpenScene("Assets/Scenes/NeighborHouse1.unity",OpenSceneMode.Additive);
  try{
    var puzzle=first.GetRootGameObjects().Single(x=>x.name=="Laptop puzzle").GetComponent<RuinsPuzzle>();
    var indicator=(GameObject)new SerializedObject(puzzle).FindProperty("puzzleIndicator").objectReferenceValue;
    Debug.Log("First house diamond verified "+indicator.activeInHierarchy+" shader "+indicator.GetComponent<Renderer>().sharedMaterial.shader.name+" seconds "+new SerializedObject(puzzle).FindProperty("puzzleSeconds").floatValue);
  }finally{EditorSceneManager.CloseScene(first,true);}
 }
 [MenuItem("Tools/Build gallery villa")]
 static void Build(){
  if(Application.isPlaying||SceneManager.sceneCount!=1||SceneManager.GetActiveScene().isDirty)return;
  if(!File.Exists(PathName)){
  var old=EditorSceneManager.OpenScene("Assets/Scenes/NeighborHouse1.unity");
  var player=GameObject.FindWithTag("Player");
  models=Directory.GetFiles(Lib,"*.fbx",SearchOption.AllDirectories).ToDictionary(p=>Path.GetFileNameWithoutExtension(p),p=>p.Replace((char)92,'/'));
  cache.Clear();
  plaster=Mat("Clay plaster","E0C6AC");trim=Mat("Chalk ceiling","E7E6E2");baseboard=Mat("Clay limestone","B3A998");oak=Mat("Walnut trim","6A5141");accent=Mat("Ash stair stone","CBC2AE");rail=Mat("Bronze gray","4F5355");bedWall=Mat("Dusty blue","86969C");
  tile=Mat("Honed limestone");glass=Mat("Midnight windows");
  var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Additive);SceneManager.SetActiveScene(scene);
  try{
   var hero=Object.Instantiate(player,new Vector3(-2.15f,.035f,1.25f),Quaternion.identity);
   SceneManager.MoveGameObjectToScene(hero,scene);hero.name="Player";hero.tag="Player";
   var cam=hero.GetComponentInChildren<Camera>();cam.farClipPlane=45;cam.transform.localRotation=Quaternion.identity;
   Ground();Stairs();Upper();Lighting();StairStorage();
   AssetDatabase.SaveAssets();
   if(!EditorSceneManager.SaveScene(scene,PathName))throw new System.Exception("Save failed");
   EditorSceneManager.CloseScene(old,true);
   CheckRoute(scene,hero);
   EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);

  }catch{EditorSceneManager.CloseScene(scene,true);throw;}
  }
  var list=EditorBuildSettings.scenes.ToList();
  if(!list.Any(s=>s.path==PathName))list.Add(new EditorBuildSettingsScene(PathName,true));
  EditorBuildSettings.scenes=list.ToArray();
  foreach(string branch in new[]{"Good","Bad"}){
    var street=EditorSceneManager.OpenScene("Assets/Scenes/RiyadhStreetNight2"+branch+".unity");
    var door=GameObject.Find("Orange Villa").GetComponentsInChildren<MeshRenderer>().Single(r=>r.name=="Orange_HouseDoor");
    var marker=GameObject.Find("Neighbor house indicator");
    var link=marker.GetComponent<DoorInteraction>()??marker.AddComponent<DoorInteraction>();
    var so=new SerializedObject(link);
    so.FindProperty("door").objectReferenceValue=door.transform;
    so.FindProperty("openAngle").floatValue=door.transform.position.z<=door.bounds.center.z?5:-5;
    so.FindProperty("openSpeed").floatValue=10;
    so.FindProperty("fadeDuration").floatValue=.5f;
    so.FindProperty("destinationScene").stringValue="NeighborHouse2";
    so.ApplyModifiedPropertiesWithoutUndo();
    EditorSceneManager.MarkSceneDirty(street);EditorSceneManager.SaveScene(street);
  }
  var first=EditorSceneManager.OpenScene("Assets/Scenes/NeighborHouse1.unity");
  var puzzle=GameObject.Find("Laptop puzzle").GetComponent<RuinsPuzzle>();
  if(!GameObject.Find("Laptop diamond"))Beacon(puzzle.screen,puzzle.transform);
  var settings=new SerializedObject(puzzle);
  settings.FindProperty("puzzleIndicator").objectReferenceValue=GameObject.Find("Laptop diamond");
  settings.ApplyModifiedPropertiesWithoutUndo();
  EditorSceneManager.MarkSceneDirty(first);EditorSceneManager.SaveScene(first);
  EditorSceneManager.OpenScene(PathName);
  SceneView.lastActiveSceneView?.LookAt(new Vector3(-1.18f,1.25f,9.9f),Quaternion.Euler(8,8,0),2.45f,false,true);
  Debug.Log("Gallery villa ready");
 }

 static void StairStorage(){
  Group("Stair hall built-ins");
  Cube("Storage recess",-5.98f,1.6f,13.2f,1.82f,3.2f,1.44f,plaster,false);
  Cube("Walnut backing",-5.05f,1.6f,13.2f,.055f,3.2f,1.43f,oak,false);
  foreach(float z in new[]{12.53f,13.865f})Cube("Cabinet side",-4.91f,1.6f,z,.37f,3.2f,.095f,oak,false);
  Cube("Lower cupboard",-4.91f,.395f,13.2f,.35f,.79f,1.29f,rail,false);
  Cube("Upper cupboard",-4.91f,2.75f,13.2f,.35f,.9f,1.29f,rail,false);
  foreach(int side in new[]{-1,1}){
    foreach(float y in new[]{.423f,2.74f}){
     Cube("Walnut door",-4.72f,y,13.2f+side*.316f,.036f,y<1?.714f:.84f,.615f,oak,false);
     Cube("Pull",-4.686f,y<1?.62f:2.49f,13.2f+side*.069f,.035f,.153f,.026f,accent,false);
    }
  }
  foreach(float y in new[]{.81f,1.54f,2.28f})Cube("Shelf",-4.88f,y,13.2f,.37f,.05f,1.31f,oak,false);
  Prop("Books_Stack",-4.88f,12.94f,90,.835f,false,.84f);
  Prop("Vase_Small_Ceramic",-4.88f,13.53f,0,.835f);
  Prop("Plant_Small_Potted",-4.88f,13.21f,0,1.565f);
  var c=new GameObject("Fitted cupboard collision");c.transform.SetParent(group);
  c.transform.position=new Vector3(-5.8f,1.6f,13.2f);c.AddComponent<BoxCollider>().size=new Vector3(2.22f,3.2f,1.44f);
  Prop("Entrance_Bench",-6.59f,5.83f,90,0,true,.83f);
  Prop("Picture_Portrait_Frame",-6.84f,5.83f,90,1.22f,false,1.23f);
  Prop("Sandals_Saudi_Pair",-6.19f,5.42f,69,.005f);
 }
 [MenuItem("Tools/Fit gallery stair storage")]
 static void Fit(){
  var scene=SceneManager.GetActiveScene();
  if(scene.name!="NeighborHouse2"||scene.isDirty||Application.isPlaying||GameObject.Find("Stair hall built-ins"))return;
  models=Directory.GetFiles(Lib,"*.fbx",SearchOption.AllDirectories).ToDictionary(p=>Path.GetFileNameWithoutExtension(p),p=>p.Replace((char)92,'/'));
  cache.Clear();
  plaster=Mat("Clay plaster","E0C6AC");trim=Mat("Chalk ceiling","E7E6E2");baseboard=Mat("Clay limestone","B3A998");oak=Mat("Walnut trim","6A5141");accent=Mat("Ash stair stone","CBC2AE");rail=Mat("Bronze gray","4F5355");bedWall=Mat("Dusty blue","86969C");
  tile=Mat("Honed limestone");glass=Mat("Midnight windows");

  StairStorage();
  CheckRoute(scene,GameObject.FindWithTag("Player"));
  EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
  SceneView.lastActiveSceneView?.LookAt(new Vector3(-4.75f,1.55f,13.2f),Quaternion.Euler(4,-69,0),1.49f,false,true);
 }
}
