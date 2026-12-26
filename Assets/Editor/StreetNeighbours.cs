using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.Animations;
using System.Linq;
using System.Collections.Generic;
using U=UnityEngine.Object;
using V=UnityEngine.Vector3;
using Q=UnityEngine.Quaternion;

public static class StreetNeighbours {
 const string D="Assets/RiyadhStreet/Neighbours";
 static Transform Bone(GameObject obj,string n)=>obj.GetComponentsInChildren<Transform>(true).First(t=>t.name.Split(':').Last()==n||t.name.EndsWith("mixamorig_"+n));
 static string PathOf(GameObject o,Transform b)=>AnimationUtility.CalculateTransformPath(b,o.transform);
 static AnimationClip Adapt(GameObject person,string id,bool talking=false){
  string src=talking?"Assets/Animations/Talking.fbx":"Assets/Animations/Idle.fbx";
  var clip=AssetDatabase.LoadAllAssetsAtPath(src).OfType<AnimationClip>().First(c=>!c.name.StartsWith("__"));
  var source=U.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(src));
  var test=U.Instantiate(person);
  try{
   test.transform.rotation=Q.identity;
   var names=new Dictionary<string,string>{{"Spine","Spine"},{"Chest","Spine1"},{"UpperChest","Spine2"},{"Neck","Neck"},{"Head","Head"}};
   foreach(string side in new[]{"Left","Right"}){
    string s=side=="Left"?".L":".R";
    names["Shoulder"+s]=side+"Shoulder";names["UpperArm"+s]=side+"Arm";
    names["LowerArm"+s]=side+"ForeArm";names["Hand"+s]=side+"Hand";
   }
   clip.SampleAnimation(source,0);
   var links=names.Select(k=>{
    var a=Bone(source,k.Value);var b=Bone(test,k.Key);
    return new {a,b,origin=a.localRotation,rest=b.localRotation,basis=Q.Inverse(b.parent.rotation)*a.parent.rotation,
     curves=new[]{new AnimationCurve(),new AnimationCurve(),new AnimationCurve(),new AnimationCurve()}};
   }).ToArray();
   var result=new AnimationClip{name=id+(talking?" Talking":" Idle"),frameRate=30,wrapMode=WrapMode.Loop};
   int frames=Mathf.RoundToInt(clip.length*30);
   float motion=0;
   for(int i=0;i<=frames;i++){
    float t=i*clip.length/frames;
    clip.SampleAnimation(source,t);
    float fade=1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(clip.length-.42f,clip.length,t));
    foreach(var l in links){
     var delta=l.basis*l.a.localRotation*Q.Inverse(l.origin)*Q.Inverse(l.basis);
     float angle=Q.Angle(Q.identity,delta);motion=Mathf.Max(angle,motion);
     float w=l.b.name.Contains("Arm")||l.b.name.Contains("Hand")?.58f:.9f;
     float cap=14f;if(talking){w=.9f;if(l.b.name.Contains("Arm"))cap=94f;else if(l.b.name.Contains("Hand"))cap=42;else cap=20;}
     var q=Q.Slerp(Q.identity,delta,fade*Mathf.Min(w,cap/Mathf.Max(angle,.01f)))*l.rest;
     for(int j=0;j<4;j++)l.curves[j].AddKey(t,q[j]);
    }
   }
   if(motion<.1f)throw new System.Exception("Idle sampling failed");
   foreach(var l in links)for(int j=0;j<4;j++)AnimationUtility.SetEditorCurve(result,EditorCurveBinding.FloatCurve(PathOf(test,l.b),typeof(Transform),"m_LocalRotation."+"xyzw"[j]),l.curves[j]);
   result.EnsureQuaternionContinuity();
   var settings=AnimationUtility.GetAnimationClipSettings(result);settings.loopTime=true;
   AnimationUtility.SetAnimationClipSettings(result,settings);
   Debug.Log($"Neighbour {id}: {motion} deg input, {result.length}s loop");
   return result;
  }finally{U.DestroyImmediate(source);U.DestroyImmediate(test);}
 }
 static Material Fabric(string id,bool second){
  var m=new Material(Shader.Find("Universal Render Pipeline/Lit"));
  m.mainTexture=AssetDatabase.LoadAssetAtPath<Texture2D>($"Assets/Models/Saudis/{id}/Muslim{id}_BaseColor.png");
  if(!m.mainTexture)throw new System.Exception("Missing character texture");
  m.color=!second?Color.white:id=="Man"?new Color(.91f,.955f,1):new Color(1.085f,1.01f,.955f);
  m.SetFloat("_Smoothness",0);m.SetFloat("_Metallic",0);m.SetFloat("_SpecularHighlights",0);m.EnableKeyword("_SPECULARHIGHLIGHTS_OFF");
  return m;
 }
 static void Record(Component c){if(PrefabUtility.IsPartOfPrefabInstance(c))PrefabUtility.RecordPrefabInstancePropertyModifications(c);}
 static void Place(GameObject g,Transform pair,bool man,bool second,AnimationClip clip){
  string id=man?"Man":"Woman",label=(second?"Yellow ":"Orange ")+id;
  var t=g.transform;t.SetParent(pair,false);
  t.localPosition=V.forward*(man?-.55f:.55f);
  t.localRotation=Q.identity;
  var forward=Bone(g,"Toes.L").position-Bone(g,"Foot.L").position;
  var yaw=man?-6f:188f;
  t.localRotation=Q.Euler(0,yaw+(forward.z<0?180:0),0);
  var r=g.GetComponentInChildren<SkinnedMeshRenderer>();
  var mesh=new Mesh();r.BakeMesh(mesh);
  var vertices=mesh.vertices.Select(p=>r.transform.TransformPoint(p)).ToArray();U.DestroyImmediate(mesh);
  float min=vertices.Min(v=>v.y),h=vertices.Max(v=>v.y)-min;
  float scale=(man?1.75f:1.65f)/h;
  t.localScale*=scale;t.position+=V.up*(.117f-t.position.y-(min-t.position.y)*scale);
  Record(t);
  var mat=AssetDatabase.LoadAssetAtPath<Material>(D+"/"+label+".mat");if(!mat){mat=Fabric(id,second);AssetDatabase.CreateAsset(mat,D+"/"+label+".mat");}r.sharedMaterial=mat;Record(r);
  var animator=g.GetComponent<Animator>();if(!animator)animator=g.AddComponent<Animator>();
  var controller=AssetDatabase.LoadAssetAtPath<AnimatorController>(D+"/"+label+".controller");if(!controller)controller=AnimatorController.CreateAnimatorControllerAtPath(D+"/"+label+".controller");
  var machine=controller.layers[0].stateMachine;var state=machine.defaultState;if(!state)state=machine.AddState("Idle");machine.defaultState=state;
  state.motion=clip;state.cycleOffset=second?(man?.53f:.81f):(man?0:.29f);
  state.speed=second?(man?.985f:1.03f):(man?1f:.96f);
  EditorUtility.SetDirty(state);EditorUtility.SetDirty(controller);animator.runtimeAnimatorController=controller;animator.applyRootMotion=false;animator.cullingMode=AnimatorCullingMode.CullUpdateTransforms;Record(animator);
  Debug.Log($"Neighbour {label} scale={scale}, feet={t.position}, forward={forward}");
 }
 [MenuItem("Tools/Place street neighbours")]
 public static void Setup(){
  var scene=EditorSceneManager.GetActiveScene();
  if(scene.name!="RiyadhStreet"||Application.isPlaying)return;
  var partial=GameObject.Find("09 Neighbours");
  if(partial){
   if(partial.GetComponentsInChildren<SkinnedMeshRenderer>().Length!=1||partial.GetComponentsInChildren<Animator>().Length!=0)return;
   U.DestroyImmediate(partial);
  }
  var m=GameObject.Find("MuslimMan_Rigged");var w=GameObject.Find("MuslimWoman_Rigged");
  var mc=AssetDatabase.LoadAssetAtPath<AnimationClip>(D+"/Man Idle.anim");var wc=AssetDatabase.LoadAssetAtPath<AnimationClip>(D+"/Woman Idle.anim");
  if(!mc&&!wc){
  mc=Adapt(m,"Man");wc=Adapt(w,"Woman");
  AssetDatabase.CreateFolder("Assets/RiyadhStreet","Neighbours");
  AssetDatabase.CreateAsset(mc,D+"/Man Idle.anim");AssetDatabase.CreateAsset(wc,D+"/Woman Idle.anim");
  }
  var root=new GameObject("09 Neighbours").transform;
  foreach(bool second in new[]{true,false}){
   var pair=new GameObject(second?"Yellow neighbours":"Orange neighbours").transform;pair.SetParent(root);
   pair.position=second?new V(-3.25f,.116f,5.38f):new V(9.23f,.116f,15.9f);pair.rotation=Q.Euler(0,second?90:0,0);
   var box=pair.gameObject.AddComponent<BoxCollider>();box.size=new V(.94f,1.8f,1.6f);box.center=V.up*.9f;
   GameObject Member(GameObject o)=>second?(GameObject)PrefabUtility.InstantiatePrefab(PrefabUtility.GetCorrespondingObjectFromSource(o)):o;
   Place(Member(m),pair,true,second,mc);Place(Member(w),pair,false,second,wc);
  }
  AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(scene);
  if(EditorSceneManager.SaveScene(scene)){EditorSceneManager.OpenScene(scene.path);Check();}
 }
 [MenuItem("Tools/Check street neighbours")]
 public static void Check(){
  Physics.SyncTransforms();
  var root=GameObject.Find("09 Neighbours");
  int blocked=0,open=0,animated=0;
  foreach(var box in root.GetComponentsInChildren<BoxCollider>()){
   var pair=box.transform;
   for(int i=0;i<=40;i++)for(int s=-1;s<=1;s+=2){
    bool Block(V point)=>Physics.CheckCapsule(point+V.up*.34f,point+V.up*1.42f,.3f,~0,QueryTriggerInteraction.Ignore);
    if(Block(pair.TransformPoint(.84f*s,0,(i-20)*.06f)))blocked++;
    if(Block(pair.TransformPoint((i-20)*.042f,0,1.2f*s)))blocked++;
   }
   if(!box.Raycast(new Ray(pair.position+V.up+pair.right*2,-pair.right),out _,4))open++;
  }
  foreach(var a in root.GetComponentsInChildren<Animator>()){
   var g=U.Instantiate(a.gameObject);
   try{
    var c=a.runtimeAnimatorController.animationClips.First();
    var bone=Bone(g,"Head");var anim=g.GetComponent<Animator>();anim.cullingMode=AnimatorCullingMode.AlwaysAnimate;anim.Rebind();anim.Update(0);var initial=bone.rotation;float motion=0;
    for(int i=1;i<=30;i++){anim.Update(c.length/25);motion=Mathf.Max(motion,Q.Angle(initial,bone.rotation));}
    if(c.isLooping&&motion>.05f)animated++;
    Debug.Log($"Idle check {a.name}: {motion} degrees, loop={c.isLooping}, height={a.GetComponentInChildren<SkinnedMeshRenderer>().bounds.size.y}");
   }finally{U.DestroyImmediate(g);}
  }
  Debug.Log($"Neighbour checks: {animated} animated, {blocked} blocked perimeter samples, {open} open centres");
 }

 [MenuItem("Tools/Move neighbours and assign talking")]
 public static void Talk(){
  var scene=EditorSceneManager.GetActiveScene();
  if(scene.name!="RiyadhStreet"||Application.isPlaying)return;
  var moved=GameObject.Find("Yellow neighbours");if(!moved)return;
  var other=GameObject.Find("Orange neighbours");
  var man=moved.GetComponentsInChildren<Animator>().Single(a=>a.name.StartsWith("MuslimMan"));
  var woman=other.GetComponentsInChildren<Animator>().Single(a=>a.name.StartsWith("MuslimWoman"));
  var mc=Adapt(man.gameObject,"Man",true);var wc=Adapt(woman.gameObject,"Woman",true);
  void Assign(Animator a,AnimationClip c,string id){
   AssetDatabase.CreateAsset(c,D+"/"+id+" Talking.anim");
   var ctrl=(AnimatorController)a.runtimeAnimatorController;
   var state=ctrl.layers[0].stateMachine.defaultState;
   state.motion=c;state.name="Talking";EditorUtility.SetDirty(state);EditorUtility.SetDirty(ctrl);
  }
  Assign(man,mc,"Man");Assign(woman,wc,"Woman");
  moved.transform.position=new V(-16.55f,.116f,5.38f);
  moved.name="House1 neighbours";
  AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(scene);
  if(!EditorSceneManager.SaveScene(scene))return;
  EditorSceneManager.OpenScene(scene.path);Check();
  foreach(var a in GameObject.Find("09 Neighbours").GetComponentsInChildren<Animator>()){
   var clip=a.runtimeAnimatorController.animationClips.First();
   var g=U.Instantiate(a.gameObject);
   try{
    var hand=Bone(g,"Hand.R");var anim=g.GetComponent<Animator>();anim.cullingMode=AnimatorCullingMode.AlwaysAnimate;anim.Rebind();anim.Update(0);
    float low=99,high=-99;
    for(int i=0;i<90;i++){anim.Update(clip.length/70);low=Mathf.Min(low,hand.position.y);high=Mathf.Max(high,hand.position.y);}
    Debug.Log($"Speaker check {a.transform.parent.name}: {a.name} {clip.name} loop={clip.isLooping}, hand range={high-low:F2}m");
   }finally{U.DestroyImmediate(g);}
  }
  var view=SceneView.lastActiveSceneView;if(view)view.LookAt(new V(-16.55f,1,5.38f),Q.Euler(12,-14,0),2.35f,false,true);
 }
}