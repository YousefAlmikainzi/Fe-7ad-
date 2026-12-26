using UnityEngine;
using UnityEngine.Rendering;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using System.Linq;
using System.IO;
using System.Collections.Generic;
using Object=UnityEngine.Object;

public static class VillaStairs {
 const string dir="Assets/VillaFinishes/", lib="Assets/Models/Interior_Library", path="Assets/Scenes/yourHouse.unity";
 static Transform group;
 static Dictionary<string,string> models;
 static Dictionary<string,Material> mats=new Dictionary<string,Material>();
 static Material plaster,trim,wood,stone,blue,light;
 static Color C(string hex){ColorUtility.TryParseHtmlString("#"+hex,out var c);return c;}
 static Material Mat(string name,string color="FFFFFF",Material src=null){
 if(mats.TryGetValue(name,out var m))return m;
 var file=dir+name+".mat";
 m=AssetDatabase.LoadAssetAtPath<Material>(file);
 if(!m){
 m=new Material(Shader.Find("Universal Render Pipeline/Lit"));
 m.color=C(color);m.SetFloat("_Smoothness",.21f);
 if(src){
 var tex=AssetDatabase.LoadAssetAtPath<Texture2D>(lib+"/Textures/T_"+(name.StartsWith("Color_")?"Color_Palette":name)+".png");
 m.mainTexture=tex?tex:src.mainTexture;
 if(!m.mainTexture)m.color=src.color;
 if(name=="Brass"||name.Contains("Metal")||name=="Mirror"){m.SetFloat("_Metallic",.5f);m.SetFloat("_Smoothness",.6f);}
 }
 if(name=="Dayglass"||name=="Light_Emission"){m.EnableKeyword("_EMISSION");m.SetColor("_EmissionColor",C(name=="Dayglass"?"FFEFD5":"FFD59E")*1.45f);}
 AssetDatabase.CreateAsset(m,file);}
 return mats[name]=m;
 }
 static void G(string n){group=new GameObject(n).transform;}
 static GameObject B(string n,float x,float y,float z,float w,float h,float d,Material m,bool solid=false){
 var o=GameObject.CreatePrimitive(PrimitiveType.Cube);o.name=n;var t=o.transform;t.SetParent(group);t.position=new Vector3(x,y,z);t.localScale=new Vector3(w,h,d);
 o.GetComponent<Renderer>().sharedMaterial=m;if(!solid)Object.DestroyImmediate(o.GetComponent<Collider>());return o;}
 static Transform P(string n,float x,float z,float a=0,float y=0,bool solid=false,float scale=1){
 var o=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(models[n]));
 var t=o.transform;t.SetParent(group,true);t.position=new Vector3(x,y,z);t.rotation=Quaternion.Euler(0,a,0)*t.rotation;t.localScale*=scale;
 PrefabUtility.RecordPrefabInstancePropertyModifications(t);
 var rr=o.GetComponentsInChildren<Renderer>();var b=rr[0].bounds;
 foreach(var r in rr){
 b.Encapsulate(r.bounds);
 r.sharedMaterials=r.sharedMaterials.Select(m=>m?Mat(m.name,"FFFFFF",m):plaster).ToArray();
 if(n.StartsWith("Window")||n.StartsWith("Curtain"))r.shadowCastingMode=ShadowCastingMode.Off;
 PrefabUtility.RecordPrefabInstancePropertyModifications(r);}
 if(solid){
 var box=new GameObject(n+" collision").transform;box.SetParent(group);box.position=b.center;
 box.gameObject.AddComponent<BoxCollider>().size=b.size;}
 return t;}
 static void Wall(float x,float z,float w,float d,float bottom=0,float top=3.25f,Material m=null){
 B("Plaster",x,(bottom+top)/2,z,w,top-bottom,d,m?m:plaster,true);
 if(bottom==0)B("Stone base",x,.06f,z,w+.035f,.12f,d+.035f,stone);
 if(top==3.25f)B("Crown",x,3.155f,z,w+.13f,.15f,d+.13f,trim);}
 static void Window(int side,float z,bool big){
 float x=side*7,w=big?2.4f:1.5f,y=big?.56f:.96f,ang=-side*90;
 Wall(x,z,.2f,w,0,y);Wall(x,z,.2f,w,2.385f,3.25f);
 var pane=B("Daylight diffuser",side*7.12f,1.49f,z,.025f,2,w+.08f,light,true);
 pane.GetComponent<Renderer>().shadowCastingMode=ShadowCastingMode.Off;
 P(big?"Window_Living_Large":"Window_Bedroom_Double",x,z,ang,y);
 P("Curtain_Rod_"+(big?"Living":"Bedroom"),side*6.88f,z,ang,2.43f);
 P("Curtain_Beige_Open_"+(big?"Living":"Bedroom"),side*6.88f,z,ang);
 B("Limestone sill",side*6.98f,y-.035f,z,.35f,.07f,w+.14f,trim);}
 static void Door(float x,float z,string name,float a){
 Wall(x,z,.98f,.15f,2.15f);P(name,x,z,a,0,true);}
 
 static void Lamp(float x,float z,string n="Ceiling_Light_Round",float power=2.4f){
 P(n,x,z,0,3.25f);
 var go=new GameObject("Warm fill",typeof(Light));go.transform.SetParent(group);go.transform.position=new Vector3(x,2.48f,z);
 var l=go.GetComponent<Light>();l.type=LightType.Point;l.range=5.3f;l.color=C("FFE4BE");l.intensity=power;l.shadows=LightShadows.None;}
 const float H=3.45f, half=H/2, run=3.6f, start=7.6f, end=11.2f;
 static void Flight(float x,bool up){
 float sign=up?1:-1, first=up?start:end, baseY=up?0:half;
 float angle=-sign*Mathf.Atan(half/run)*Mathf.Rad2Deg;
 var rot=Quaternion.Euler(angle,0,0);
 var mid=new Vector3(x,baseY+half/2,9.4f);
 float len=Mathf.Sqrt(run*run+half*half);
 var ramp=new GameObject("Smooth stair ramp");ramp.transform.SetParent(group);
 ramp.transform.SetPositionAndRotation(mid-rot*Vector3.up*.08f,rot);
 ramp.AddComponent<BoxCollider>().size=new Vector3(1.8f,.16f,len+.05f);
 for(int i=0;i<10;i++){
 float z=first+sign*(i+.5f)*.36f,y=baseY+(i+1)*half/10;
 B("Limestone riser",x,y/2-.02f,z,1.82f,y-.04f,.36f,stone);
 B("Walnut tread",x,y-.02f,z,1.82f,.04f,.384f,wood);
 B("Brass inlay",x,y+.001f,z-sign*.15f,1.77f,.003f,.013f,brass);
 B("Baluster",-.925f,y+.44f,z,.045f,.94f,.045f,iron);
 }
 foreach(float off in new[]{-.81f,.81f}){
 var rail=B("Handrail",x+off,mid.y+1,9.4f,.078f,.075f,len+.12f,wood);
 rail.transform.rotation=rot;
 for(int i=0;i<=5;i++){
 float z=first+sign*i*.72f;
 B("Rail support",x+off,baseY+half*i/5+.5f,z,.038f,1,.038f,iron);}
 }
 }
 static Material brass,iron;
 static void Stairwell(){
 G("07  Staircase");
 Flight(0,true);Flight(-1.85f,false);
 B("Half landing",-.925f,half/2,12.1f,3.71f,half,1.8f,stone,true);
 for(int i=0;i<10;i++){float h=H-i*half/10;B("Central stringer",-.925f,h/2,7.78f+i*.36f,.1f,h,.36f,wood,true);}
 B("Centre safety",-.925f,2.22f,9.4f,.08f,4.44f,3.58f,wood,true).GetComponent<Renderer>().enabled=false;
 B("Centre post",-.925f,2.255f,7.58f,.14f,4.51f,.14f,wood,true);
 B("Landing newel",-.925f,half+.52f,11.21f,.13f,1.04f,.13f,wood,true);
 B("Outer stair wall",.99f,3.35f,10.25f,.18f,6.7f,5.5f,plaster,true);
 B("Inner stair wall",-2.84f,3.35f,10.25f,.18f,6.7f,5.5f,plaster,true);
 B("Stair feature wall",-.925f,3.35f,13,3.85f,6.7f,.18f,blue,true);
 B("Stair ceiling",-.925f,6.8f,10.25f,3.85f,.2f,5.6f,trim,true);
 for(int i=0;i<3;i++)P("Wall_Art_Triptych_"+new[]{"Left","Middle","Right"}[i],-.12f-i*.8f,12.9f,180,2.75f,false,1.64f);
 for(int i=0;i<5;i++){
 B("Wall batten",-2.6f+i*.068f,3.8f,12.88f,.034f,5.8f,.055f,wood);
 B("Wall batten",.47f+i*.068f,3.8f,12.88f,.034f,5.8f,.055f,wood);}
 P("Chandelier_Living",-.925f,11.92f,0,6.7f,false,1.38f);
 var fill=new GameObject("Stair pendant",typeof(Light));fill.transform.SetParent(group);fill.transform.position=new Vector3(-.925f,4.81f,11.7f);
 var l=fill.GetComponent<Light>();l.type=LightType.Point;l.range=6;l.intensity=5;l.color=C("FFE1BC");
 for(int i=0;i<3;i++)P("Picture_Portrait_Frame",.89f,8.22f+i*1.15f,-90,1.36f+i*.55f);
 B("Gallery parapet",0,H+.47f,7.56f,1.85f,.94f,.14f,plaster,true);
 B("Parapet cap",0,H+.97f,7.56f,1.88f,.07f,.19f,wood);
 }
 static void Upper(){
 G("08  Upstairs gallery");
 var tile=Mat("Honed limestone");
 B("Upper floor",-2.82f,-.025f,3.75f,8.36f,.05f,7.7f,tile,true);
 B("Upper ceiling",-2.82f,3.35f,3.75f,8.36f,.2f,7.7f,trim,true);
 Wall(-4.92f,7.5f,4.18f,.16f);
 Wall(1.35f,3.75f,.18f,7.5f);
 Wall(1.12f,7.5f,.46f,.16f);
 Wall(-2.825f,0,8.35f,.18f,0,3.25f,blue);
 Wall(-7,.875f,.2f,1.75f);Window(-1,2.5f,false);Wall(-7,5.375f,.2f,4.25f);
 Wall(-6.725f,5.5f,.55f,.16f);Wall(-1.75f,5.5f,6.2f,.16f);
 Wall(-5.65f,5.5f,1.6f,.16f,2.46f);
 foreach(int s in new[]{-1,1})B("Bedroom jamb",-5.65f+.79f*s,1.23f,5.5f,.1f,2.46f,.24f,wood,true);
 B("Bedroom header",-5.65f,2.46f,5.5f,1.68f,.12f,.24f,wood);
 P("Rug_Hallway_Runner",-3.84f,6.54f,90,.003f,false,1.46f);
 P("Picture_Landscape_Frame",-3.83f,5.59f,0,1.07f,false,1.45f);
 P("Houseplant_Broad_Leaf",-6.47f,6.94f);
 P("Bookshelf_Tall",1.07f,6.5f,-90,0,true);
 P("Console_Table_Hallway",-4.45f,7.21f,180,0,true);
 P("Books_Stack",-4.27f,7.2f,180,.78f);P("Vase_Small_Ceramic",-4.8f,7.2f,180,.78f);
 P("Clock_Wall_Round",-4.45f,7.41f,180,1.43f);
 Lamp(-4.97f,6.49f);Lamp(-1.13f,6.49f);
 group.position=Vector3.up*H;
 }
 static void Test(Scene scene){
 var player=GameObject.FindWithTag("Player");
 var rb=player.GetComponent<Rigidbody>();
 var pos=player.transform.position;var rot=player.transform.rotation;
 var mode=Physics.simulationMode;
 try{
 Physics.simulationMode=SimulationMode.Script;
 var physics=scene.GetPhysicsScene(); Physics.SyncTransforms();
 float dt=Time.fixedDeltaTime,speed=new SerializedObject(player.GetComponent<PlayerMovement>()).FindProperty("moveSpeed").floatValue;
 void Walk(float x,float z,float y){
 for(int i=0;i<300;i++){
 var d=new Vector3(x-rb.position.x,0,z-rb.position.z);
 var v=Vector3.ClampMagnitude(d/dt,speed);v.y=rb.linearVelocity.y;rb.linearVelocity=v;physics.Simulate(dt);
 if(d.magnitude<.06f&&Mathf.Abs(rb.position.y-y)<.09f)return;}
 throw new System.Exception("Blocked at "+rb.position+" toward "+x+","+z);}
 void Gallery(){Walk(-1.85f,6.52f,H);Walk(-5.65f,6.52f,H);}
 Walk(0,12,half);Walk(-1.85f,12,half);Gallery();Walk(-5.65f,3.8f,H);Walk(-3.66f,3.8f,H);Walk(-3.66f,1.72f,H);
 Walk(-3.66f,3.8f,H);Walk(-5.65f,3.8f,H);Walk(-5.65f,6.52f,H);Walk(-1.85f,6.52f,H);Walk(-1.85f,12,half);Walk(0,12,half);Walk(0,1,0);
 }finally{rb.linearVelocity=Vector3.zero;rb.position=pos;rb.rotation=rot;player.transform.SetPositionAndRotation(pos,rot);Physics.simulationMode=mode;Physics.SyncTransforms();}
 }
 [MenuItem("Tools/Add villa upper floor")]
 static void Run(){
 var scene=SceneManager.GetActiveScene();
 if(scene.path!=path||scene.isDirty||Application.isPlaying||GameObject.Find("07  Staircase")){Debug.LogWarning("Open the saved single floor yourHouse first.");return;}
 mats.Clear();models=Directory.GetFiles(lib,"*.fbx",SearchOption.AllDirectories).ToDictionary(p=>Path.GetFileNameWithoutExtension(p),p=>p.Replace((char)92,'/'));
 plaster=Mat("Sand plaster");trim=Mat("Ivory");wood=Mat("Smoked oak");stone=Mat("Travertine");blue=Mat("Muted sage");light=Mat("Dayglass");brass=Mat("Brass","D4AA65");iron=Mat("Bronzed steel","44322C");
 try{
 var shell=GameObject.Find("01  Limestone and plaster").transform;
 var bedroom=GameObject.Find("05  Bedroom").transform;
 bedroom.SetPositionAndRotation(new Vector3(-5.65f,H,13),Quaternion.Euler(0,180,0));bedroom.name="05  Upstairs bedroom";
 foreach(var item in shell.Cast<Transform>().ToArray()){
 if(item.position.z>7.59f||item.name=="Ceiling")Object.DestroyImmediate(item.gameObject);
 else if(item.name.StartsWith("Bedroom"))item.name=item.name.Replace("Bedroom","Stair hall");
 }
 group=shell;
 B("Ground floor ceiling",0,3.325f,3.75f,14.2f,.15f,7.7f,trim,true);
 B("Door reveal",0,3.325f,7.53f,1.65f,.15f,.16f,wood);
 Stairwell();Upper();
 Test(scene);
 AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(scene);
 if(!EditorSceneManager.SaveScene(scene))throw new System.Exception("Save failed");
 SceneView.lastActiveSceneView.LookAt(new Vector3(0,1.91f,9.64f),Quaternion.Euler(-7,0,0),1.96f,false,true);
 Debug.Log("Two floors saved. Rigidbody round trip from entry to bedside and back passed.");
 }catch{EditorSceneManager.OpenScene(path,OpenSceneMode.Single);throw;}
 }
}


