using UnityEngine;
using UnityEngine.Rendering;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using System.Linq;
using System.IO;
using System.Collections.Generic;
using Object=UnityEngine.Object;

public static class VillaDay {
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
 static void BuildShell(){
 G("01  Limestone and plaster");
 var tiles=Mat("Honed limestone","E4D5BF");
 if(!tiles.mainTexture){
 var tex=new Texture2D(256,256,TextureFormat.RGBA32,true);tex.wrapMode=TextureWrapMode.Repeat;
 for(int i=0;i<256;i++)for(int j=0;j<256;j++){
 float v=i==0||j==0?.72f:.95f+.045f*Mathf.PerlinNoise(i*.043f,j*.04f)+.005f*Mathf.Sin(i*13+j*87);
 tex.SetPixel(i,j,new Color(v,v,v));}
 tex.Apply();AssetDatabase.CreateAsset(tex,dir+"Tile.asset");tiles.mainTexture=tex;tiles.mainTextureScale=new Vector2(18,17);EditorUtility.SetDirty(tiles);}
 B("Tiled floor",0,-.1f,6.5f,14.2f,.2f,13.2f,tiles,true);
 B("Ceiling",0,3.35f,6.5f,14.2f,.2f,13.2f,trim,true);
 foreach(int s in new[]{-1,1}){
 Wall(s*3.745f,0,6.51f,.15f);
 Wall(s*7,1.15f,.2f,2.3f);Window(s,3.5f,true);
 Wall(s*1.35f,.68f,.18f,1.36f);
 Wall(s*1.35f,6.52f,.18f,1.96f);
 Wall(s*1.35f,3.45f,.18f,4.18f,2.68f);
 foreach(float z in new[]{1.36f,5.54f})B("Oak reveal",s*1.35f,1.34f,z,.25f,2.68f,.09f,wood,true);
 B("Oak lintel",s*1.35f,2.67f,3.45f,.25f,.12f,4.27f,wood);
 }
 Wall(-7,7.225f,.2f,5.05f);Window(-1,10.5f,false);Wall(-7,12.125f,.2f,1.75f);
 Wall(7,6.1f,.2f,2.8f);
 Wall(-2.825f,13,8.35f,.18f,0,3.25f,blue);
 Wall(1.35f,10.25f,.18f,5.5f);
 Wall(-3.9f,7.5f,6.2f,.16f);
 Wall(1.78f,7.5f,1.96f,.16f);Door(3.25f,7.5f,"Door_Bathroom_White",180);
 Wall(5.37f,7.5f,3.26f,.16f);
 Wall(0,7.5f,1.6f,.16f,2.46f);
 foreach(int s in new[]{-1,1})B("Bedroom jamb",.79f*s,1.23f,7.5f,.1f,2.46f,.24f,wood,true);
 B("Bedroom header",0,2.46f,7.5f,1.68f,.12f,.24f,wood);
 Door(0,0,"Door_Living_Dark",0);
 }
 static void Furnish(){
 G("02  Entrance and hall");
 P("Doormat_Entrance",0,.55f);P("Shoe_Cabinet",1,.73f,-90,0,true);
 P("Sandals_Saudi_Pair",.73f,1.1f,-35);P("Light_Switch_Double",-.79f,.08f,0,1.2f);
 P("Rug_Hallway_Runner",0,5.42f,0,.003f,false,1.24f);
 P("Console_Table_Hallway",-1.04f,6.48f,90,0,true);P("Mirror_Wall_Round",-1.25f,6.48f,90,1.03f);
 P("Vase_Small_Ceramic",-1.04f,6.82f,0,.78f);P("Keyring",-1,6.26f,0,.78f);
 P("Picture_Portrait_Frame",1.25f,6.52f,-90,1.08f);Lamp(0,1);Lamp(0,6.48f);
 G("03  Family lounge");
 P("Carpet_Traditional_Red",-4.25f,3.62f,0,.002f,false,1.42f);
 P("Sofa_Three_Seat",-4.23f,5.24f,180,0,true,1.17f);
 P("Sofa_Two_Seat",-5.97f,3.46f,90,0,true);
 P("Armchair",-2.53f,3.18f,-65,0,true);
 P("Lamp_Floor",-6.09f,5.14f,120,0,true);
 P("Side_Table_Round",-2.43f,5,0,0,true);P("Plant_Small_Potted",-2.43f,5,0,.52f);
 P("Coffee_Table_Rectangular",-4.24f,3.61f,0,.018f,true,1.15f);
 P("Serving_Tray_Round",-4.45f,3.6f,0,.501f);P("Dallah_Coffee_Pot",-4.5f,3.65f,20,.52f);
 P("Finjan_Coffee_Cup",-4.33f,3.51f,0,.52f);P("Dates_Bowl",-3.98f,3.65f,0,.501f);P("Dates_Group",-3.98f,3.65f,0,.546f);
 P("TV_Remote",-3.79f,3.42f,25,.501f);
 B("Walnut media wall",-4.2f,1.47f,.12f,3.5f,2.94f,.08f,wood);
 for(int i=0;i<6;i++)foreach(int s in new[]{-1,1})B("Fluting",-4.2f+s*(1.21f+i*.09f),1.47f,.18f,.045f,2.94f,.045f,stone);
 P("TV_Cabinet",-4.2f,.48f,0,0,true,1.2f);P("Television_55_Inch",-4.2f,.43f,0,.6f,false,1.35f);P("Soundbar",-4.2f,.67f,0,.6f);
 P("Palm_Indoor_Tall",-6.05f,1.05f);P("Bookshelf_Tall",-2.09f,.29f,0,0,true);
 P("AC_Split_Indoor",-4.2f,7.41f,180,2.46f);
 int k=0;foreach(var piece in new[]{"Left","Middle","Right"})P("Wall_Art_Triptych_"+piece,-3.47f-.73f*k++,7.41f,180,1.05f,false,1.32f);
 Lamp(-4.25f,3.6f,"Chandelier_Living",3.4f);
 G("04  Dining and kitchen");
 P("Dining_Table_Rectangular",4.26f,3.19f,0,0,true);P("Fruit_Bowl",4.26f,3.19f,0,.75f);
 foreach(int s in new[]{-1,1}){
 foreach(int i in new[]{-1,1})P("Dining_Chair_Upholstered",4.26f+.49f*i,3.19f+s*.78f,s==1?180:0,0,true);
 P("Dining_Chair_Upholstered",4.26f+s*1.24f,3.19f,-s*90,0,true);}
 Lamp(4.26f,3.19f,"Pendant_Dining",3);
 P("Dining_Sideboard",4.38f,.36f,0,0,true);P("Picture_Landscape_Frame",4.38f,.08f,0,1.12f,false,1.45f);
 P("Houseplant_Broad_Leaf",6.36f,.68f);P("Clock_Wall_Round",1.45f,6.53f,90,1.65f);
 P("Refrigerator",2.03f,6.99f,180,0,true);
 for(int i=0;i<2;i++){
 float x=4.44f+1.2f*i;P("Kitchen_Lower_120_Double",x,7.098f,180,0,true);
 P(i==0?"Countertop_120_Sink":"Countertop_120",x,7.098f,180,.86f);
 P("Kitchen_Upper_120_Double",x,7.24f,180,1.49f);}
 P("Sink_Double",4.44f,7.098f,180,.9f);P("Faucet_Kitchen_Curved",4.44f,7.343f,180,.9f);
 P("Electric_Kettle",5.43f,7.15f,180,.9f);P("Coffee_Mug",5.75f,7,0,.9f);
 P("Stove_With_Oven",6.55f,7.09f,180,0,true);P("Extractor_Hood",6.55f,7.25f,180,1.55f);Lamp(5.23f,6.15f);
 G("05  Bedroom");
 P("Rug_Large_Beige",-3.34f,10.63f,0,.002f,false,1.48f);
 P("Bed_King",-3.34f,11.76f,180,0,true);P("Blanket_King",-3.34f,11.76f,180,.27f);
 foreach(int s in new[]{-1,1}){
 P("Pillow_White",-3.34f+s*.43f,12.39f,180,.5f);
 float x=-3.34f+s*1.35f;
 P("Bedside_Table",x,12.57f,180,0,true);P("Lamp_Bedside",x,12.64f,180,.52f);
 B("Headboard trim",x,1.58f,12.89f,.035f,2.88f,.028f,stone);}
 P("Wall_Ornament_Geometric",-3.34f,12.89f,180,1.43f,false,1.55f);
 P("Slippers_Pair",-2.05f,11.34f,165,.019f);
 P("Wardrobe_Three_Door_Cream",-5.94f,7.94f,0,0,true);
 P("Wardrobe_Two_Door_Walnut",-4.66f,7.94f,0,0,true);
 P("Dressing_Table_With_Mirror",-2.71f,7.84f,0,0,true);
 P("Dressing_Stool",-2.71f,8.34f,180,0,true);
 P("Armchair",-6,12.16f,135,0,true);P("Lamp_Floor",-5.37f,12.41f);
 P("Dresser_Wide",.94f,11.34f,-90,0,true);P("Books_Stack",.94f,11.66f,-90,.78f);
 P("Plant_Small_Potted",.94f,10.89f,0,.78f);
 P("Picture_Landscape_Frame",0,12.89f,180,1.08f,false,1.42f);
 P("Houseplant_Broad_Leaf",-.96f,12.42f);P("AC_Split_Indoor",1.25f,10.17f,-90,2.53f);
 P("Light_Switch_Single",1.25f,8.15f,-90,1.22f);Lamp(-2.92f,10.1f,"Ceiling_Light_Round",3.3f);
 }
 [MenuItem("Tools/Create daytime villa")]
 static void Run(){
 var old=SceneManager.GetActiveScene();
 if(Application.isPlaying||old.isDirty||!old.name.StartsWith("RiyadhStreet")||File.Exists(path)){Debug.LogWarning("Open a saved street first. Existing houses are protected.");return;}
 var player=GameObject.FindWithTag("Player");
 if(!player)return;
 models=Directory.GetFiles(lib,"*.fbx",SearchOption.AllDirectories).ToDictionary(p=>Path.GetFileNameWithoutExtension(p),p=>p.Replace((char)92,'/'));
 if(!AssetDatabase.IsValidFolder("Assets/VillaFinishes"))AssetDatabase.CreateFolder("Assets","VillaFinishes");
 mats.Clear();
 var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Additive);SceneManager.SetActiveScene(scene);
 try{
 var hero=Object.Instantiate(player,new Vector3(0,.035f,1.02f),Quaternion.Euler(0,-23,0));
 SceneManager.MoveGameObjectToScene(hero,scene);hero.name="Player";
 var cam=hero.GetComponentInChildren<Camera>();cam.farClipPlane=45;
 plaster=Mat("Sand plaster","F3E1C8");trim=Mat("Ivory","FFF7E9");wood=Mat("Smoked oak","70432F");stone=Mat("Travertine","C6AA88");blue=Mat("Muted sage","75918A");light=Mat("Dayglass","FFF6E0");
 BuildShell();Furnish();
 G("06  Daylight");
 var sun=group.gameObject.AddComponent<Light>();sun.type=LightType.Directional;sun.shadows=LightShadows.Soft;sun.intensity=2.3f;sun.color=C("FFE1B4");group.rotation=Quaternion.Euler(29,67,0);
 RenderSettings.sun=sun;RenderSettings.ambientMode=AmbientMode.Trilight;RenderSettings.ambientSkyColor=C("E7E6E3");RenderSettings.ambientEquatorColor=C("C4B9AD");RenderSettings.ambientGroundColor=C("928172");RenderSettings.fog=false;
 Physics.SyncTransforms();
 Vector3 prev=Vector3.forward;
 foreach(var pt in new[]{new Vector3(0,0,9.1f),new Vector3(-2,0,9.1f),new Vector3(-2,0,11.14f)}){
 var v=pt-prev;
 foreach(var hit in Physics.CapsuleCastAll(prev+Vector3.up*.32f,prev+Vector3.up*1.4f,.3f,v.normalized,v.magnitude))
 if(hit.collider.gameObject.scene==scene&&!hit.transform.IsChildOf(hero.transform))throw new System.Exception("Route blocked by "+hit.collider.name);
 prev=pt;}
 AssetDatabase.SaveAssets();
 if(!EditorSceneManager.SaveScene(scene,path))throw new System.Exception("Save failed");
 EditorSceneManager.CloseScene(old,true);
 if(SceneView.lastActiveSceneView)SceneView.lastActiveSceneView.LookAt(new Vector3(-3,1.4f,4.6f),Quaternion.Euler(7,-48,0),2.5f,false,true);
 Debug.Log("Villa saved. Entrance to bedside capsule test passed. "+mats.Count+" shared finishes.");
 }catch{if(!File.Exists(path)){SceneManager.SetActiveScene(old);EditorSceneManager.CloseScene(scene,true);}throw;}
 }
}

