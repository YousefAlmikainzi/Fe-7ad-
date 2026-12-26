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
  var walls=root.GetComponentsInChildren<BoxCollider>();var homeWalls=GameObject.Find("Home walls");if(homeWalls)walls=walls.Concat(homeWalls.GetComponentsInChildren<BoxCollider>()).ToArray();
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
 
 static void Cars(Transform parent){
  var verts=new List<V>();var uv=new List<Vector2>();var idx=new List<int>();
  void Face(int color, V outDir, params V[] points){
   int i=verts.Count;
   if(V.Dot(V.Cross(points[1]-points[0],points[2]-points[0]),outDir)<0)System.Array.Reverse(points);
   foreach(var p in points){verts.Add(p);uv.Add(new Vector2((color+.5f)/16,.5f));}
   for(int j=2;j<points.Length;j++)idx.AddRange(new[]{i,i+j-1,i+j});
  }
  V X=V.right,Y=V.up,Z=V.forward;
  void Band(int col,float a,float b,float y,float w,float c,float d,float top,float r){
   foreach(int s in new[]{-1,1}){
    Face(col,Z*s,P(a,y,w*s),P(b,y,w*s),P(d,top,r*s),P(c,top,r*s));
    float u=s<0?a:b,v=s<0?c:d;
    Face(col,X*s,P(u,y,-w),P(u,y,w),P(v,top,r),P(v,top,-r));
   }
   Face(col,Y,P(c,top,-r),P(c,top,r),P(d,top,r),P(d,top,-r));
  }
  void Block(int col,float x,float y,float z,float l,float h,float w){
   int start=verts.Count; Band(col,-l/2,l/2,-h/2,w/2,-l/2,l/2,h/2,w/2);
   for(int i=start;i<verts.Count;i++)verts[i]+=P(x,y,z);
  }
  Band(1,-2.13f,2.12f,.16f,.79f,-2.23f,2.24f,.31f,.87f);
  Band(0,-2.23f,2.24f,.31f,.87f,-2.26f,2.26f,.66f,.91f);
  Band(0,-2.26f,2.26f,.66f,.91f,-2.17f,2.17f,.81f,.86f);
  Band(0,-2.17f,2.17f,.81f,.86f,-1.56f,1.31f,.94f,.82f);
  Band(2,-1.56f,1.31f,.94f,.82f,-.95f,.57f,1.423f,.67f);
  Band(0,-.96f,.58f,1.423f,.68f,-.85f,.49f,1.48f,.605f);
  foreach(int s in new[]{-1,1}){
   V W(float x,float t)=>P(x,.94f+.483f*t,s*(.823f-.15f*t));
   Face(1,s*Z,W(-.23f,0),W(-.13f,0),W(-.16f,1),W(-.26f,1));
   Face(0,s*Z,W(-1.56f,0),W(-1.32f,0),W(-.8f,1),W(-.95f,1));
   Face(0,s*Z,W(1.22f,0),W(1.31f,0),W(.57f,1),W(.5f,1));
   Block(1,1,.973f,s*.905f,.19f,.115f,.22f);
   Block(0,1,1.006f,s*.94f,.2f,.075f,.19f);
   Block(4,2.226f,.718f,s*.635f,.066f,.113f,.42f);
   Block(5,-2.23f,.712f,s*.621f,.068f,.139f,.49f);
   foreach(float x in new[]{-.97f,.035f})Block(3,x,.77f,s*.89f,.165f,.03f,.023f);
   foreach(float x in new[]{-1.44f,1.44f}){
    V R(int i,float r,float z)=>P(x+Mathf.Cos(i*Mathf.PI/8)*r,.333f+Mathf.Sin(i*Mathf.PI/8)*r,z*s);
    for(int j=0;j<16;j++){
     var p=R(j,.333f,.955f);var q=R(j+1,.333f,.955f);
     Face(1,p-R(0,0,.955f),p,q,R(j+1,.333f,.744f),R(j,.333f,.744f));
     Face(1,Z*s,p,q,R(j+1,.215f,.957f),R(j,.215f,.957f));
     Face(j%2==0?3:6,Z*s,R(j,.215f,.957f),R(j+1,.215f,.957f),R(0,0,.957f));
    }
   }
  }
  Block(1,2.26f,.545f,0,.048f,.205f,.88f);
  foreach(int s in new[]{-1,1})Block(4,s*2.288f,.473f,0,.018f,.118f,.39f);
  var mesh=new Mesh{name="Sedan"};mesh.SetVertices(verts);mesh.SetUVs(0,uv);mesh.SetTriangles(idx,0);mesh.RecalculateNormals();mesh.RecalculateBounds();
  AssetDatabase.CreateAsset(mesh,D+"/Sedan.asset");
  var paints=new List<Material>();
  foreach(string body in new[]{"F3EFE4","526270","B5AFA4"}){
   var tex=new Texture2D(16,1,TextureFormat.RGBA32,false);tex.filterMode=FilterMode.Point;
   var colors=new[]{body,"222329","344655","B8BEC2","E6E7D9","982E27","686F74"};
   for(int i=0;i<16;i++){ColorUtility.TryParseHtmlString("#"+colors[i%7],out var c);tex.SetPixel(i,0,c);}
   tex.Apply();AssetDatabase.CreateAsset(tex,D+"/Paint "+body+".asset");
   var mat=Mat("Sedan "+body,"FFFFFF","",.31f);mat.mainTexture=tex;paints.Add(mat);
  }
  void Park(float x,float z,float angle,int color,bool near=false){
   var g=Group("Parked sedan",parent);g.position=P(x,.003f,z);g.rotation=Quaternion.Euler(0,angle,0);
   g.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;g.gameObject.AddComponent<MeshRenderer>().sharedMaterial=paints[color];
   if(near){var b=g.gameObject.AddComponent<BoxCollider>();b.center=P(0,.7f,0);b.size=P(4.51f,1.4f,1.85f);}
  }
  Park(17,3.22f,179,0,true);Park(-17.9f,3.24f,181,1,true);
  Park(-9,-15.84f,1,0);Park(25,-15.82f,-1,2);Park(35,-15.84f,0,0);Park(-34,-15.8f,2,1);
  Park(4.22f,30,-89,2);Park(46,3.16f,182,1);
 }

 [MenuItem("Tools/Polish Riyadh Street")]
 public static void Polish(){
  var scene=EditorSceneManager.GetActiveScene();
  if(scene.name!="RiyadhStreet"||scene.isDirty||Application.isPlaying||GameObject.Find("08 Parked cars"))return;
  trees=GameObject.Find("03 Date palm median").transform;
  details=GameObject.Find("04 Lighting fixtures").transform;
  far=GameObject.Find("06 Background villas").transform;
  edges=GameObject.Find("05 Roadworks and limits").transform;
  roads=GameObject.Find("01 Streets and paving").transform;
  var old=trees.Find("Low clipped shrubs");if(!old)return;
  mats.Clear();
  var rng=new System.Random(754);
  float R(float a,float b)=>Mathf.Lerp(a,b,(float)rng.NextDouble());
  void Save(Component c){if(PrefabUtility.IsPartOfPrefabInstance(c))PrefabUtility.RecordPrefabInstancePropertyModifications(c);}
  var bushMat=Mat("Median foliage","FFFFFF",M+"Bushes/Textures/T_Bush.png",.065f);
  bushMat.SetFloat("_Cull",0);bushMat.doubleSidedGI=true;
  var shrubs=Group("Flower beds",trees);
  var sources=new[]{"Grass","Flowers","Round"}.Select(n=>Model(shrubs,"Bushes/Bush_"+n+".fbx",V.zero)).ToArray();
  int before=old.GetComponentsInChildren<MeshFilter>().Sum(f=>f.sharedMesh.triangles.Length/3),after=0;
  for(int k=0;k<6;k++){
   var batch=new List<CombineInstance>();
   for(int j=0;j<15;j++){
    int t=j%5==0?1:(j+k)%2==0?0:2;
    var g=sources[t];float x=-62+k*21+j*1.4f+R(-.22f,.22f);
    float z=-6.3f+((j+k)%2==0?.69f:-.67f)+R(-.19f,.19f);
    var scale=R(.88f,1.35f)*(t==1?1.04f:1);
    var b=BoundsOf(g);
    var tr=Matrix4x4.TRS(P(x,.155f,z),Quaternion.Euler(0,R(0,360),0),V.one*(scale/b.size.y))*Matrix4x4.Translate(-P(b.center.x,b.min.y,b.center.z));
    foreach(var f in g.GetComponentsInChildren<MeshFilter>())for(int n=0;n<f.sharedMesh.subMeshCount;n++)batch.Add(new CombineInstance{mesh=f.sharedMesh,subMeshIndex=n,transform=tr*f.transform.localToWorldMatrix});
   }
   var mesh=new Mesh{name="Planting "+k};mesh.CombineMeshes(batch.ToArray());mesh.RecalculateBounds();
   if(mesh.vertexCount==0||!bushMat.mainTexture)throw new System.Exception("Check bush mesh and texture");
   after+=mesh.triangles.Length/3;AssetDatabase.CreateAsset(mesh,D+"/Planting "+k+".asset");
   var bed=Group("Median bed "+(k+1),shrubs).gameObject;bed.AddComponent<MeshFilter>().sharedMesh=mesh;
   var renderer=bed.AddComponent<MeshRenderer>();renderer.sharedMaterial=bushMat;
   renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
  }
  foreach(var g in sources)U.DestroyImmediate(g);
  U.DestroyImmediate(old.gameObject);
  var whites=new[]{Mat("Limestone","E9E2D6"),Mat("Pearl","F5F1E8"),Mat("Oyster","E1DFD7")};
  int count=0;
  foreach(Transform lot in far){
   if(!lot.name.Contains("road")&&!lot.name.StartsWith("Side ")&&!lot.name.StartsWith("West ")&&!lot.name.StartsWith("East "))continue;
   var tint=whites[count++%3];
   foreach(var r in lot.GetComponentsInChildren<MeshRenderer>()){
    var slots=r.sharedMaterials;bool dirty=false;
    for(int i=0;i<slots.Length;i++)if(slots[i]&&slots[i].name=="Chalk white"){slots[i]=tint;dirty=true;}
    if(dirty){r.sharedMaterials=slots;Save(r);}
   }
  }
  var pavers=Load<Material>(D+"/Pavers.mat");
  pavers.color=new Color(1.19f,1.145f,1.065f);pavers.SetFloat("_Smoothness",.06f);EditorUtility.SetDirty(pavers);
  var curbMat=Load<Material>(D+"/Curb.mat");curbMat.color=new Color(.82f,.782f,.704f);EditorUtility.SetDirty(curbMat);
  int poles=0;
  foreach(Transform lamp in details){
   if(!lamp.name.StartsWith("Street_Lamp"))continue;
   var f=lamp.GetComponent<MeshFilter>();var r=lamp.GetComponent<MeshRenderer>();
   if(!f.sharedMesh || r.bounds.size.y<3f){
    r.enabled=false;Save(r);
    var fixedLamp=Model(lamp,"Riyadh_Lamps/Models/Street_Lamp.fbx",lamp.position);
    var rr=fixedLamp.GetComponentInChildren<MeshRenderer>();rr.sharedMaterial=r.sharedMaterial;Save(rr);
    var b=BoundsOf(fixedLamp);fixedLamp.transform.localScale*=8.14f/b.size.y;
    fixedLamp.transform.position+=V.up*(.18f-BoundsOf(fixedLamp).min.y);Save(fixedLamp.transform);
   }
   lamp.localScale=P(1.19f,1.14f,1.16f);lamp.position=P((poles++-3)*16.5f+2.75f,.18f,-6.05f);Save(lamp);
   foreach(var l in lamp.GetComponentsInChildren<Light>()){l.enabled=false;Save(l);}
  }
  foreach(Transform t in edges)if(t.name.StartsWith("Barrier")){
   bool side=t.position.z>16;float d=side?t.position.x:t.position.z;
   t.position+=(side?V.forward:V.right)*(.16f*Mathf.Sin(d*.88f)+R(-.047f,.047f));
   t.Rotate(V.up,R(-5,5),Space.World);Save(t);
  }
  var sun=GameObject.Find("Directional Light").GetComponent<Light>();
  sun.transform.rotation=Quaternion.Euler(29,46,0);sun.color=new Color(1,.924f,.829f);sun.intensity=1.48f;sun.shadowStrength=.87f;
  RenderSettings.ambientSkyColor=new Color(.705f,.78f,.89f);
  RenderSettings.ambientEquatorColor=new Color(.678f,.636f,.568f);
  RenderSettings.ambientGroundColor=new Color(.485f,.419f,.356f);
  Cars(Group("08 Parked cars"));
  EditorSceneManager.MarkSceneDirty(scene);AssetDatabase.SaveAssets();if(!EditorSceneManager.SaveScene(scene))return;
  EditorSceneManager.OpenScene(scene.path);Verify();
  var view=SceneView.lastActiveSceneView;if(view)view.LookAt(P(1,1,1),Quaternion.Euler(21,59,0),16,false,true);
  Debug.Log($"Street polish: foliage {before} to {after} triangles, {poles} lamps, {count} villa variations. Missing meshes: "+GameObject.Find("04 Lighting fixtures").GetComponentsInChildren<MeshRenderer>().Count(r=>r.enabled&&!r.GetComponent<MeshFilter>().sharedMesh));
 }

 [MenuItem("Tools/Clear orange villa approach")]
 public static void ClearApproach(){
  var scene=EditorSceneManager.GetActiveScene();
  if(scene.name!="RiyadhStreet"||Application.isPlaying)return;
  var stop=GameObject.Find("Side roadworks").transform;
  if(Mathf.Abs(stop.position.z-21)>.01f)return;
  var row=GameObject.Find("05 Roadworks and limits").transform.Cast<Transform>().Where(t=>t.name.StartsWith("Barrier")&&Mathf.Abs(t.position.z-21)<.6f).ToArray();
  var palm=GameObject.Find("Orange Villa").transform.Cast<Transform>().Single(t=>t.name.StartsWith("Palm"));
  var extend=GameObject.Find("01 Streets and paving").GetComponentsInChildren<BoxCollider>().Where(c=>c.name=="Side road collision"||((c.name=="Walkable pavement"||c.name=="Curb slope")&&c.transform.localScale.z>10)).Select(c=>c.transform).Concat(new[]{GameObject.Find("West return").transform,GameObject.Find("East return").transform}).ToArray();
  if(row.Length!=9||extend.Length!=7)throw new System.Exception("Check side street dimensions");
  var changed=row.Concat(extend).Concat(new[]{stop,palm}).ToArray();
  Undo.RecordObjects(changed,"Clear orange villa approach");
  const float dz=3.5f;
  foreach(var t in row)t.position+=V.forward*dz;
  stop.position+=V.forward*dz;
  foreach(var t in extend){t.position+=V.forward*(dz/2);t.localScale+=V.forward*dz;}
  palm.position=P(13.3f,palm.position.y,10.15f);
  foreach(var t in changed)if(PrefabUtility.IsPartOfPrefabInstance(t))PrefabUtility.RecordPrefabInstancePropertyModifications(t);
  Physics.SyncTransforms();
  int issues=0;
  for(int j=0;j<=20;j++){
   var p=P(9.9f,0,17.5f+j*.3f);
   if(!Physics.Raycast(p+V.up*2,V.down,2.1f)||Physics.CheckCapsule(p+V.up*.46f,p+V.up*1.52f,.3f))issues++;
  }
  Verify();
  EditorSceneManager.MarkSceneDirty(scene);
  if(EditorSceneManager.SaveScene(scene))Debug.Log($"Orange gate clearance checks: {issues} issues. Closure Z {stop.position.z}, palm {palm.position}");
 }

 [MenuItem("Tools/Set up yellow villa collision")]
 public static void Home(){
  var scene=EditorSceneManager.GetActiveScene();
  if(scene.name!="RiyadhStreet"||Application.isPlaying||GameObject.Find("Home walls"))return;
  var home=GameObject.Find("Yellow Villa").transform;
  var all=home.GetComponentsInChildren<Transform>();
  Transform Find(string n)=>all.Single(t=>t.name==n);
  var gate=Find("Yellow_StreetDoor");var door=Find("Yellow_HouseDoor");
  var palm=Find("Palm_Tree");var floor=Find("Courtyard");
  var front=GameObject.Find("House1 and yellow frontage").transform;
  if(V.Distance(home.position,P(-6,.118f,16.5f))>.01f)return;
  var group=Group("Home walls",home);
  void Wall(string n,float x,float z,float X,float Z){
   Box(group,n,P((x+X)/2,1.5f,(z+Z)/2),P(X-x,3,Z-z),null);
  }
  front.name="House1 frontage";front.position=P(-21.9f,1.85f,6.78f);front.localScale=P(17.2f,4,.44f);
  Wall("Garage and west gate post",-13.37f,6.66f,-7.44f,7.05f);
  Wall("East gate post and wall",-5.96f,6.66f,1.56f,7.05f);
  Wall("West garden wall",-13.35f,6.7f,-13.15f,26.35f);
  Wall("East garden wall",1.15f,6.7f,1.35f,26.35f);
  Wall("Rear garden wall",-13.35f,26.15f,1.35f,26.35f);
  Wall("Front wing",-10.6f,13.3f,-3.6f,17.95f);
  Wall("West wing",-11.6f,14.9f,-10.6f,22.1f);
  Wall("West exterior",-10.6f,17.95f,-10.35f,24.5f);
  Wall("East exterior",-.65f,17.7f,-.4f,24.5f);
  Wall("Rear exterior",-10.6f,24.25f,-.4f,24.5f);
  Wall("Left entry jamb",-3.61f,17.65f,-2.64f,17.95f);
  Wall("Right entry jamb",-1.36f,17.65f,-.4f,17.95f);
  if(!floor.GetComponent<BoxCollider>())floor.gameObject.AddComponent<BoxCollider>();
  foreach(var t in new[]{gate,door}){
   var b=t.GetComponent<MeshFilter>().sharedMesh.bounds;
   var box=t.gameObject.AddComponent<BoxCollider>();box.center=b.center;box.size=b.size;
  }
  var trunk=Group("Trunk collision",palm);trunk.position=palm.position+V.up*1.5f;trunk.rotation=Quaternion.identity;
  var sc=trunk.lossyScale;trunk.localScale=P(1/Mathf.Abs(sc.x),1/Mathf.Abs(sc.y),1/Mathf.Abs(sc.z));
  var cap=trunk.gameObject.AddComponent<CapsuleCollider>();cap.radius=.29f;cap.height=3;
  EditorSceneManager.MarkSceneDirty(scene);
  if(EditorSceneManager.SaveScene(scene)){EditorSceneManager.OpenScene(scene.path);TestHome();}
 }
 [MenuItem("Tools/Test yellow villa doors")]
 public static void TestHome(){
  var home=GameObject.Find("Yellow Villa").transform;
  var parts=home.GetComponentsInChildren<Transform>();var gate=parts.Single(t=>t.name=="Yellow_StreetDoor");var door=parts.Single(t=>t.name=="Yellow_HouseDoor");
  var g=gate.rotation;var d=door.rotation;
  bool Blocked(V p)=>Physics.CheckCapsule(p+V.up*.33f,p+V.up*1.4f,.30f,~0,QueryTriggerInteraction.Ignore);
  Physics.SyncTransforms();
  bool closed=Blocked(P(-6.7f,.116f,7.07f))&&Blocked(P(-2,.116f,17.85f));
  int hits=0,holes=0;
  try{
   foreach(var t in new[]{gate,door}){
    var b=t.GetComponent<BoxCollider>();var dir=b.bounds.center.x-t.position.x;
    t.rotation=Quaternion.AngleAxis(dir>0?-90:90,V.up)*t.rotation;
   }
   Physics.SyncTransforms();
   var route=new[]{P(-6.7f,.116f,5.5f),P(-6.7f,.116f,11.7f),P(-2,.116f,11.7f),P(-2,.116f,20)};
   for(int k=1;k<route.Length;k++)for(int i=0;i<=100;i++){
    V p=V.Lerp(route[k-1],route[k],i*.01f);
    if(Blocked(p)){if(hits++==0)Debug.LogWarning("Home obstruction "+p);}
    if(!Physics.Raycast(p+V.up*.2f,V.down,.24f))holes++;
   }
  }finally{gate.rotation=g;door.rotation=d;Physics.SyncTransforms();}
  Verify();Debug.Log($"Home check: closed={closed}, open route obstructions={hits}, floor gaps={holes}, gate={gate.position}, door={door.position}");
 }

}