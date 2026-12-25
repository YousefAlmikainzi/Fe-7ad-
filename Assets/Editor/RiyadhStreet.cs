using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using System.Collections.Generic;
using System.Linq;
using System.IO;
using U=UnityEngine.Object;
using V=UnityEngine.Vector3;

public static class RiyadhStreet {
 const string D="Assets/RiyadhStreet";
 const string M="Assets/Models/";
 static Dictionary<string,Material> mats=new();
 static Transform roads,trees,houses,far,details,edges;
 static Material asphalt,paving,curb,earth,ivory,paint;
 static V P(float x,float y,float z)=>new V(x,y,z);
 static T Load<T>(string path) where T:U => AssetDatabase.LoadAssetAtPath<T>(path);
 static Transform Group(string name,Transform parent=null){
  var t=new GameObject(name).transform;t.SetParent(parent,false);return t;
 }
 static Material Mat(string key,string tint,string path="",float gloss=.12f){
  if(mats.TryGetValue(key,out var m))return m;
  m=new Material(Shader.Find("Universal Render Pipeline/Lit"));
  ColorUtility.TryParseHtmlString("#"+tint,out var c);
  m.color=c;m.SetFloat("_Smoothness",gloss);
  if(path!="")m.mainTexture=Load<Texture2D>(path);
  AssetDatabase.CreateAsset(m,D+"/"+key+".mat");return mats[key]=m;
 }
 static GameObject Box(Transform parent,string name,V pos,V size,Material mat,bool solid=false,float angle=0){
  var o=mat?GameObject.CreatePrimitive(PrimitiveType.Cube):new GameObject();
  o.name=name;o.transform.SetParent(parent,false);o.transform.position=pos;o.transform.localScale=size;o.transform.rotation=Quaternion.Euler(0,angle,0);
  if(mat){o.GetComponent<Renderer>().sharedMaterial=mat;if(!solid)U.DestroyImmediate(o.GetComponent<Collider>());}
  else o.AddComponent<BoxCollider>();
  return o;
 }
 static GameObject Model(Transform p,string file,V pos,float yaw=0,float scale=1){
  var src=Load<GameObject>(M+file);
  if(!src)throw new System.Exception("Missing "+file);
  var g=(GameObject)PrefabUtility.InstantiatePrefab(src,p);
  g.transform.position=pos;g.transform.rotation=Quaternion.Euler(0,yaw,0)*g.transform.rotation;g.transform.localScale*=scale;
  return g;
 }
 static Bounds BoundsOf(GameObject g){
  var rs=g.GetComponentsInChildren<Renderer>();var b=rs[0].bounds;foreach(var r in rs)b.Encapsulate(r.bounds);return b;
 }
 static void Finish(GameObject g,bool white=false){
  foreach(var r in g.GetComponentsInChildren<MeshRenderer>()){
   var a=r.sharedMaterials;
   for(int i=0;i<a.Length;i++){
    if(!a[i])continue;
    string n=a[i].name.Split('.')[0];
    if(white && (n.Contains("Plaster")||n.Contains("Roof_Tiles")||n=="Stone")){a[i]=ivory;continue;}
    if(n=="Palm_Leaf"||n=="Palm_Trunk"){a[i]=Load<Material>(M+"Palm/Materials/"+n+".mat");continue;}
    string path=M+"New_Villas/Textures/T_"+n+".png";
    if(n=="Barrier"||n=="Road_Hole")path=M+"Barriers/Textures/T_"+n+"_BaseColor.png";
    var tex=Load<Texture2D>(path);
    string col=n.Contains("Glass")?"263743":n=="Plaster_Sand"?"DDBE91":n=="Plaster_Trim"?"E8D6B5":n.Contains("Metal")?"534539":"FFFFFF";
    if(tex||n.Contains("Plaster")||n.Contains("Glass")||n.Contains("Metal")){
     var mat=Mat("Villa_"+n,tex?"FFFFFF":col,path,n.Contains("Glass")?.38f:.13f);
     if(!tex && a[i].mainTexture && AssetDatabase.Contains(a[i].mainTexture))mat.mainTexture=a[i].mainTexture;
     a[i]=mat;
    }else if(a[i].shader.name=="Standard"){
     var mat=Mat("Detail_"+n,"FFFFFF");mat.color=a[i].color;mat.mainTexture=a[i].mainTexture;a[i]=mat;
    }
   }
   r.sharedMaterials=a;
  }
 }
 // Ground meshes share world-space UVs so tiling continues through the junction.
 static void Ground(string name,Material mat,float y,float period,params float[] rects){
  var v=new List<V>();var uv=new List<Vector2>();var tris=new List<int>();
  void Pt(float x,float z){v.Add(P(x,y,z));uv.Add(new Vector2(x/period,z/period));}
  for(int i=0;i<rects.Length;i+=4){
   int j=v.Count;float x=rects[i],z=rects[i+1],X=rects[i+2],Z=rects[i+3];
   Pt(x,z);Pt(x,Z);Pt(X,Z);Pt(X,z);tris.AddRange(new[]{j,j+1,j+2,j,j+2,j+3});
  }
  var mesh=new Mesh();mesh.SetVertices(v);mesh.SetUVs(0,uv);mesh.SetTriangles(tris,0);mesh.RecalculateNormals();mesh.RecalculateTangents();
  AssetDatabase.CreateAsset(mesh,D+"/"+name+".asset");
  var o=Group(name,roads).gameObject;o.AddComponent<MeshFilter>().sharedMesh=mesh;o.AddComponent<MeshRenderer>().sharedMaterial=mat;
 }
 static void Walk(float x,float z,float width,float depth,bool side=false,int flip=1){
  float X=x+width,Z=z+depth;
  var mid=P((X+x)/2,.057f,(Z+z)/2);
  Box(roads,"Pavement base",mid,P(width,.114f,depth),curb);
  var c=mid+ (side?V.right:V.forward)*(.15f*flip);
  Box(roads,"Walkable pavement",c,P(width-(side?.3f:0),.114f,depth-(side?0:.3f)),null);
  var lip=mid-(side?V.right:V.forward)*flip*((side?width:depth)/2-.075f);
  Box(roads,"Limestone curb",lip,P(side?.15f:width,.122f,side?depth:.15f),curb);
  var ramp=Box(roads,"Curb slope",lip+(side?V.right:V.forward)*(.044f*flip)-V.up*.031f,P(side?.39f:width,.06f,side?depth:.39f),null);
  ramp.transform.rotation=side?Quaternion.Euler(0,0,flip*17):Quaternion.Euler(-flip*17,0,0);
 }
 static void Palm(Transform t,float x,float z,float h,float rot,bool date=true,float y=.12f){
  var g=Model(t,date?"Palm/Date_Palm.fbx":"New_Villas/Palm_Tree.fbx",P(x,y,z),rot,h/6.4f);Finish(g);
  if(date && !g.GetComponentInChildren<LODGroup>())foreach(var r in g.GetComponentsInChildren<Renderer>())if(r.name.Contains("LOD1")||r.name.Contains("LOD2"))r.enabled=false;
 }
 static void Lamp(string id,V p,float yaw=0){
  var g=Model(details,"Riyadh_Lamps/"+id+".prefab",p,yaw);
  foreach(var l in g.GetComponentsInChildren<Light>())l.enabled=false;
 }
 static void Lot(int kind,float x,float z,int yaw,string name,bool white=false){
  var root=Group(name,white?far:houses);root.position=P(x,.118f,z);
  var g=Model(root,new[]{"House1/House1.fbx","New_Villas/Yellow_Villa.fbx","New_Villas/Orange_Villa.fbx"}[kind],root.position);
  var gate=g.GetComponentsInChildren<Renderer>().First(r=>r.name.Replace("_","").ToLower().Contains("streetdoor"));
  var b=BoundsOf(g);float turn=gate.bounds.center.z>b.center.z?180:0;
  g.transform.Rotate(V.up,turn+yaw,Space.World);
  b=BoundsOf(g);
  g.transform.position+=V.up*(.118f-b.min.y);
  Finish(g,white);
  bool side=yaw==90;
  if(white)return;
  Box(root,"Courtyard",P(x,.053f,z),side?P(20.2f,.124f,15):P(15,.124f,20.3f),Mat("Courtyard","D8C5A8"),true);
  foreach(var r in g.GetComponentsInChildren<MeshRenderer>()){
   if(!r.GetComponent<Collider>())r.gameObject.AddComponent<MeshCollider>();
  }
  V door=gate.bounds.center;Debug.Log(name+" gate "+door+" dimensions "+b.size);
  if(kind==0)Lamp("Wall_Lamp",P(door.x+1.44f,2.33f,6.37f),turn);
  if(kind==2)Palm(root,x-6,z+4,7.7f,32,false);
  if(kind==1)Palm(root,x+5,z-6.3f,7,160,false);
  if(kind==0)Palm(root,x-5.6f,z-5.7f,6.6f,91,false);
 }
 static void Closure(float x,int sign){
  var hole=Model(edges,"Barriers/Road_Hole.fbx",P(x,.006f,0),90,1.85f);Finish(hole);
  float line=x-sign*4;
  Box(edges,"Road closed",P(line,1.45f,.88f),P(.64f,3,11.35f),null);
  for(int j=-4;j<=5;j++){
   var barrier=Model(edges,"Barriers/Barrier.fbx",P(line+sign*.07f*(j%3),j==5?.12f:0,j+.15f),90+(j%2)*4);Finish(barrier);
  }
  Box(edges,"Excavation floor",P(x,-2.28f,0),P(6,.1f,8),earth);
 }
 static void Planting(){
  Box(trees,"Median curb",P(0,.08f,-6.3f),P(132,.16f,3.6f),curb);
  Box(trees,"Planting bed",P(0,.158f,-6.3f),P(132,.064f,3.14f),earth);
  Box(edges,"Median boundary",P(0,1.38f,-4.75f),P(132,3,.5f),null);
  var rng=new System.Random(432);
  float Rand(float min,float max)=>Mathf.Lerp(min,max,(float)rng.NextDouble());
  var bushes=Group("Low clipped shrubs",trees);
  var leaf=new[]{Mat("Olive","646F3D"),Mat("Laurel","445832"),Mat("Myrtle","516736")};
  var unit=GameObject.CreatePrimitive(PrimitiveType.Sphere);
  var src=unit.GetComponent<MeshFilter>().sharedMesh;U.DestroyImmediate(unit);
  for(int k=0;k<3;k++){
   var batch=new List<CombineInstance>();
   for(int j=-28;j<=28;j++){
    if((j+30)%3!=k)continue;
    for(int n=0;n<2;n++){
     float h=Rand(.88f,1.48f);
     batch.Add(new CombineInstance{mesh=src,transform=Matrix4x4.TRS(P(j*2.2f+Rand(-.48f,.48f),.12f+h*.34f,-6.22f+(n==0?.52f:-.52f)),Quaternion.Euler(0,Rand(-20,20),0),P(Rand(2.5f,3.3f),h,1.68f))});
    }
   }
   var mesh=new Mesh();mesh.CombineMeshes(batch.ToArray());AssetDatabase.CreateAsset(mesh,D+"/Shrub"+k+".asset");
   var obj=Group("Hedge "+k,bushes).gameObject;obj.AddComponent<MeshFilter>().sharedMesh=mesh;obj.AddComponent<MeshRenderer>().sharedMaterial=leaf[k];
  }
  for(int i=-11;i<=11;i++)Palm(trees,5.5f*i+Rand(-.35f,.35f),-6.3f+Rand(-.28f,.28f),Rand(6.7f,9.35f),Rand(0,360),i%3!=0,.18f);
  for(int i=-3;i<4;i++)Lamp("Street_Lamp",P(i*16.5f+2.75f,.18f,-6.3f),0);
 }
 [MenuItem("Tools/Build Riyadh Street")]
 public static void Build(){
  var old=EditorSceneManager.GetActiveScene();
  if(old.isDirty||old.name!="SampleScene"||AssetDatabase.IsValidFolder(D)){
   EditorUtility.DisplayDialog("Street","Start from the saved SampleScene with no existing RiyadhStreet folder.","OK");return;
  }
  mats.Clear();AssetDatabase.CreateFolder("Assets","RiyadhStreet");
  string path="Assets/Scenes/RiyadhStreet.unity";
  if(File.Exists(path))throw new System.Exception("Scene exists");
  if(!EditorSceneManager.SaveScene(old,path,true))return;
  var scene=EditorSceneManager.OpenScene(path);
  foreach(var obj in scene.GetRootGameObjects())if(obj.name=="House1"||obj.name=="street")U.DestroyImmediate(obj);
  roads=Group("01 Streets and paving");houses=Group("02 Playable villas");trees=Group("03 Date palm median");details=Group("04 Lighting fixtures");edges=Group("05 Roadworks and limits");far=Group("06 Background villas");
  const string tex="Assets/MaterialsStuff/";
  asphalt=Mat("Warm asphalt","F6F4F3",tex+"Street/asphalt_04_diff_2k.jpg",.08f);
  asphalt.SetTexture("_BumpMap",Load<Texture2D>(tex+"Street/asphalt_04_nor_gl_2k.jpg"));asphalt.SetFloat("_BumpScale",.55f);asphalt.EnableKeyword("_NORMALMAP");
  paving=Mat("Pavers","FFF3DF",tex+"Sidewalk/concrete_pavement_diff_2k.jpg");
  curb=Mat("Curb","C6B7A1");earth=Mat("Dry earth","967553");ivory=Mat("Chalk white","F2EDE2");paint=Mat("Faded paint","C5BB9E");
  Ground("Road surface",asphalt,0,4,-32,-4.5f,32,4.5f,3,4.5f,9,72,-82,-17.1f,82,-8.1f);
  foreach(int sign in new[]{-1,1}){
   float x=sign*34;
   Ground("End "+sign,asphalt,0,4,x-2,-4.5f,x+2,-2.68f,x-2,2.68f,x+2,4.5f,sign>0?36:-82,-4.5f,sign>0?82:-36,4.5f);
   Closure(x,sign);
  }
  Box(roads,"Main road collision",P(0,-.1f,0),P(64,.2f,9),null);
  Box(roads,"Side road collision",P(6,-.1f,15),P(6,.2f,21),null);
  Ground("Footpaths",paving,.116f,1.8f,-82,4.5f,3,6.5f,9,4.5f,82,6.5f,1.5f,6.5f,3,70,9,6.5f,10.5f,70,-82,-19,82,-17.1f);
  Walk(-82,4.5f,85,2);Walk(9,4.5f,73,2);
  Walk(1.5f,6.5f,1.5f,63.5f,true,-1);Walk(9,6.5f,1.5f,63.5f,true);
  Box(far,"Distant pavement",P(0,.05f,-18.06f),P(164,.11f,1.9f),curb);
  Box(far,"Ground beyond property lines",P(0,-.3f,30),P(190,.3f,50.98f),earth);
  Box(far,"Far ground",P(0,-.3f,-40),P(190,.3f,71),earth);
  for(int i=-13;i<=13;i++){
   Box(roads,"Faded lane dash",P(i*5,.005f,-.7f),P(1.35f,.006f,.09f),paint);
   Box(roads,"Far lane dash",P(i*5,.005f,-12.6f),P(1.35f,.006f,.09f),paint);
  }
  Lot(0,-21,16.5f,0,"House1");Lot(1,-6,16.5f,0,"Yellow Villa");Lot(2,20.75f,14,90,"Orange Villa");
  for(int i=-4;i<=4;i++)Lot((i+5)%3,i*15.3f,-29,180,"Across road "+i,true);
  for(int j=0;j<3;j++){
   Lot(j,-36.2f-j*15.2f,16.5f,0,"West "+j,true);
   Lot(2-j,38.8f+j*15.3f,16.5f,0,"East "+j,true);
   Lot(j,-8.8f,34.3f+15.3f*j,-90,"Side west "+j,true);
   Lot(2-j,20.8f,29.3f+15.3f*j,90,"Side east "+j,true);
  }
  Box(edges,"Side street closed",P(6,1.5f,21),P(9.45f,3,.7f),null);
  for(int j=2;j<=10;j++)Finish(Model(edges,"Barriers/Barrier.fbx",P(j,j==2||j==10?.12f:0,21+.08f*(j%2)),j%2==0?4:-4));
  Box(edges,"West property limit",P(-29,1.5f,16.6f),P(1,3,21),null);
  Box(edges,"Rear property limit",P(0,1.5f,26.7f),P(64,3,.5f),null);
  Box(edges,"Orange property limit",P(31,1.5f,15),P(.6f,3,23),null);
  Planting();
  var player=GameObject.Find("Player");player.transform.SetPositionAndRotation(P(-14,.04f,.9f),Quaternion.Euler(0,62,0));
  var cam=player.GetComponentInChildren<Camera>();cam.nearClipPlane=.055f;cam.farClipPlane=155;
  var sun=GameObject.Find("Directional Light").GetComponent<Light>();sun.transform.rotation=Quaternion.Euler(32,36,0);sun.color=new Color(1,.913f,.79f);sun.intensity=1.4f;sun.shadows=LightShadows.Soft;
  RenderSettings.ambientMode=UnityEngine.Rendering.AmbientMode.Trilight;
  RenderSettings.ambientSkyColor=new Color(.69f,.76f,.86f);RenderSettings.ambientEquatorColor=new Color(.64f,.58f,.48f);RenderSettings.ambientGroundColor=new Color(.46f,.38f,.3f);
  RenderSettings.fog=true;RenderSettings.fogMode=FogMode.Linear;RenderSettings.fogColor=new Color(.75f,.73f,.70f);RenderSettings.fogStartDistance=22;RenderSettings.fogEndDistance=78;
  foreach(var r in scene.GetRootGameObjects())foreach(var c in r.GetComponentsInChildren<Component>(true))if(c && PrefabUtility.IsPartOfPrefabInstance(c))PrefabUtility.RecordPrefabInstancePropertyModifications(c);
  EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();
  var view=SceneView.lastActiveSceneView;if(view)view.LookAt(P(1,1,2),Quaternion.Euler(52,15,0),38,false,true);
  Debug.Log("RiyadhStreet saved");
 }

 [MenuItem("Tools/Refine Riyadh Street")]
 public static void Refine(){
  var scene=EditorSceneManager.GetActiveScene();
  if(scene.name!="RiyadhStreet"||scene.isDirty||Application.isPlaying||GameObject.Find("07 Street boundary"))return;
  roads=GameObject.Find("01 Streets and paving").transform;
  houses=GameObject.Find("02 Playable villas").transform;
  edges=GameObject.Find("05 Roadworks and limits").transform;
  far=GameObject.Find("06 Background villas").transform;
  var ends=Group("End villas",far);
  void End(string source,string label,float x,float z,float yaw,float scale){
   var template=far.Find(source).GetChild(0).gameObject;
   var g=U.Instantiate(template,ends);g.name=label;
   g.transform.Rotate(V.up,yaw,Space.World);
   g.transform.localScale*=scale;
   var b=BoundsOf(g);
   g.transform.position+=P(x-b.center.x,-.01f-b.min.y,z-b.center.z);
   Debug.Log(label+" bounds "+BoundsOf(g));
  }
  End("West 2","West end villa",-86,-6,180,1.24f);
  End("East 0","East end villa",87,-6,0,1.24f);
  End("West 0","Side street end villa",6,83.4f,0,1.14f);
  foreach(var c in houses.GetComponentsInChildren<Collider>(true))U.DestroyImmediate(c);
  foreach(var c in far.GetComponentsInChildren<Collider>(true))U.DestroyImmediate(c);
  foreach(var c in edges.GetComponentsInChildren<BoxCollider>())if(!c.GetComponent<Renderer>())U.DestroyImmediate(c.gameObject);
  var boundary=Group("07 Street boundary");
  void Wall(string label,float minX,float minZ,float maxX,float maxZ){
   Box(boundary,label,P((minX+maxX)/2,1.85f,(minZ+maxZ)/2),P(maxX-minX,4,maxZ-minZ),null);
  }
  Wall("Palm median",-30.5f,-5,30.5f,-4.5f);
  Wall("West roadworks",-30.4f,-5,-29.68f,6.95f);
  Wall("East roadworks",29.68f,-5,30.4f,6.95f);
  Wall("Side roadworks",1,20.65f,11.3f,21.35f);
  Wall("House1 and yellow frontage",-30.5f,6.56f,1.56f,7);
  Wall("Orange frontage",10.46f,6.56f,30.5f,7);
  Wall("West return",1,6.56f,1.56f,21);
  Wall("East return",10.46f,6.56f,11.3f,21);
  foreach(var c in roads.GetComponentsInChildren<BoxCollider>()){
   var t=c.transform;var s=t.localScale;var p=t.position;
   if(c.name=="Main road collision")s.x=60;
   if(c.name=="Side road collision"){s.z=16.6f;p.z=12.75f;}
   if(c.name=="Curb slope"||c.name=="Walkable pavement"){
    if(s.x>60){s.x=p.x<0?33:21;p.x=p.x<0?-13.5f:19.5f;}
    else if(s.z>60){s.z=14.5f;p.z=13.75f;}
   }
   t.position=p;t.localScale=s;
  }
  RenderSettings.fog=true;RenderSettings.fogStartDistance=34;RenderSettings.fogEndDistance=125;
  EditorSceneManager.MarkSceneDirty(scene);
  if(!EditorSceneManager.SaveScene(scene))return;
  EditorSceneManager.OpenScene(scene.path);
  Verify();
 }
 [MenuItem("Tools/Check street boundary")]
 public static void Verify(){
  var root=GameObject.Find("07 Street boundary");
  if(!root)return;
  var walls=root.GetComponentsInChildren<BoxCollider>();
  Physics.SyncTransforms();
  int misses=0,tests=0;
  foreach(var start in new[]{P(-14,1,0),P(6,1,1),P(6,1,10),P(6,1,19),P(24,1,0),P(-29,1,6),P(29,1,6),P(2,1,20),P(10,1,20)}){
   for(int i=0;i<3600;i++){
    var ray=new Ray(start,Quaternion.Euler(0,i*.1f,0)*V.forward);
    tests++;
    bool found=false;
    foreach(var wall in walls)if(wall.enabled && wall.Raycast(ray,out _,72)){found=true;break;}
    if(!found)misses++;
   }
  }
  Debug.Log($"Street boundary: {misses} gaps in {tests} rays across {walls.Length} walls. End villas: {GameObject.Find("End villas").transform.childCount}");
 }
}