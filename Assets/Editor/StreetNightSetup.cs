using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEditor;
using UnityEditor.SceneManagement;
using System.Linq;
using System.Collections.Generic;

public static class StreetNightSetup
{
    const string Path="Assets/Scenes/RiyadhStreetNight1.unity";
    static Color C(string hex){ColorUtility.TryParseHtmlString("#"+hex,out Color c);return c;}
    static Material Mat(string name,string color,bool emit=false){
        var file="Assets/RiyadhStreet/"+name+".mat";
        var m=AssetDatabase.LoadAssetAtPath<Material>(file);
        if(!m){m=new Material(Shader.Find("Universal Render Pipeline/Lit"));AssetDatabase.CreateAsset(m,file);}
        m.color=C(color);m.SetFloat("_Smoothness",.2f);
        if(emit){m.EnableKeyword("_EMISSION");m.SetColor("_EmissionColor",C(color)*2);}
        EditorUtility.SetDirty(m);return m;
    }
    static void Save(Object obj){if(PrefabUtility.IsPartOfPrefabInstance(obj))PrefabUtility.RecordPrefabInstancePropertyModifications(obj);}
    static Light LightAt(Transform parent,string name,Vector3 p,string color,float intensity,float range,bool spot=false,Vector3 direction=default){
        var l=new GameObject(name).AddComponent<Light>();l.transform.SetParent(parent,false);l.transform.position=p;
        l.type=spot?LightType.Spot:LightType.Point;l.color=C(color);l.intensity=intensity;l.range=range;l.shadows=LightShadows.None;
        if(spot){l.spotAngle=98;l.innerSpotAngle=53;l.transform.rotation=Quaternion.LookRotation(direction);}
        return l;
    }
    static void Block(Transform parent,string name,Vector3 center,Vector3 size){
        var g=new GameObject(name);g.transform.SetParent(parent);g.transform.position=center;
        g.AddComponent<BoxCollider>().size=size;
    }
    static Renderer Lens(Transform car,Vector3 pos,Vector3 size,Material mat){
        var g=GameObject.CreatePrimitive(PrimitiveType.Cube);g.name="Lamp lens";Object.DestroyImmediate(g.GetComponent<Collider>());
        g.transform.SetParent(car,false);g.transform.localPosition=pos;g.transform.localScale=size;
        var r=g.GetComponent<Renderer>();r.sharedMaterial=mat;r.shadowCastingMode=ShadowCastingMode.Off;return r;
    }
    static void Flicker(Transform target,float strength,float speed,Light[] lights,Renderer[] lenses,Color color,float intensity){
        var so=new SerializedObject(target.gameObject.AddComponent<MysteryFlicker>());
        so.FindProperty("strength").floatValue=strength;so.FindProperty("speed").floatValue=speed;
        so.FindProperty("glow").colorValue=color;so.FindProperty("glowIntensity").floatValue=intensity;
        var a=so.FindProperty("lights");a.arraySize=lights.Length;
        for(int i=0;i<lights.Length;i++)a.GetArrayElementAtIndex(i).objectReferenceValue=lights[i];
        a=so.FindProperty("glowing");a.arraySize=lenses.Length;
        for(int i=0;i<lenses.Length;i++)a.GetArrayElementAtIndex(i).objectReferenceValue=lenses[i];
        so.ApplyModifiedPropertiesWithoutUndo();
    }
    static void Marker(Transform parent,string name,Vector3 p,Vector3 scale){
        var g=new GameObject(name,typeof(MeshFilter),typeof(MeshRenderer),typeof(BoxCollider));
        g.transform.SetParent(parent);g.transform.position=p;g.transform.localScale=scale;
        g.GetComponent<MeshFilter>().sharedMesh=AssetDatabase.LoadAssetAtPath<Mesh>("Assets/RiyadhStreet/GateMarker.asset");
        var r=g.GetComponent<MeshRenderer>();r.sharedMaterial=AssetDatabase.LoadAssetAtPath<Material>("Assets/RiyadhStreet/DoorIndicator.mat");r.shadowCastingMode=ShadowCastingMode.Off;r.receiveShadows=false;
        g.GetComponent<BoxCollider>().isTrigger=true;
    }
    [MenuItem("Tools/Prepare first mystery night")]
    static void Run(){
        var scene=SceneManager.GetActiveScene();
        if(scene.isDirty||Application.isPlaying)return;
        if(scene.path!=Path)scene=EditorSceneManager.OpenScene(Path);
        if(GameObject.Find("10 Mystery night"))return;
        var house=GameObject.Find("02 Playable villas").transform.Find("House1");
        var gate=house.GetComponentsInChildren<MeshRenderer>().Single(r=>r.name=="Street_Door");
        var door=house.GetComponentsInChildren<MeshRenderer>().Single(r=>r.name=="House_Door");
        var gb=gate.bounds;var db=door.bounds;
        var setup=new GameObject("10 Mystery night").transform;
        GameObject.Find("09 Neighbours").SetActive(false);
        foreach(var n in new[]{"EnteringPoint1","EnteringPoint2"}){var o=scene.GetRootGameObjects().FirstOrDefault(g=>g.name==n);if(o)o.SetActive(false);}
        RenderSettings.skybox=AssetDatabase.LoadAssetAtPath<Material>("Assets/Skybox/Skybox2.mat");
        RenderSettings.ambientMode=AmbientMode.Trilight;
        RenderSettings.ambientSkyColor=C("52627D");RenderSettings.ambientEquatorColor=C("394555");RenderSettings.ambientGroundColor=C("303849");
        RenderSettings.reflectionIntensity=.14f;
        RenderSettings.fog=true;RenderSettings.fogColor=C("20283B");RenderSettings.fogMode=FogMode.Linear;RenderSettings.fogStartDistance=24;RenderSettings.fogEndDistance=105;
        foreach(var l in scene.GetRootGameObjects().SelectMany(o=>o.GetComponentsInChildren<Light>(true))){
            if(l.type==LightType.Directional){l.color=C("A9BFFF");l.intensity=.42f;l.transform.rotation=Quaternion.Euler(28,-126,0);}
            else l.enabled=false;
        }
        // Localized soft street-light pools only near the playable area.
        foreach(float x in new[]{-30.25f,-13.75f,2.75f,19.25f})
            LightAt(setup,"Street lamp pool",new Vector3(x,6.75f,-5.6f),"F5D2A0",12f,15f,true,new Vector3(0,-1,.58f));
        // The hinge is on the outside of the door leaf. Choose the swing into the courtyard.
        float hingeX=Mathf.Abs(gate.transform.position.x-gb.min.x)<Mathf.Abs(gate.transform.position.x-gb.max.x)?gb.min.x:gb.max.x;
        Vector3 pivot=new Vector3(hingeX,gb.center.y,gb.center.z);
        float angle=hingeX<gb.center.x?-94:94;
        gate.transform.RotateAround(pivot,Vector3.up,angle);Save(gate.transform);
        // Open the path through the former continuous invisible frontage wall.
        var front=GameObject.Find("House1 frontage").GetComponent<BoxCollider>();var fb=front.bounds;front.enabled=false;
        float left=gb.min.x-.02f,right=gb.max.x+.02f;
        if(left>fb.min.x)Block(setup,"Frontage left",new Vector3((left+fb.min.x)/2,fb.center.y,fb.center.z),new Vector3(left-fb.min.x,fb.size.y,fb.size.z));
        if(right<fb.max.x)Block(setup,"Frontage right",new Vector3((right+fb.max.x)/2,fb.center.y,fb.center.z),new Vector3(fb.max.x-right,fb.size.y,fb.size.z));
        foreach(var r in house.GetComponentsInChildren<MeshRenderer>()){
            if(r.name.ToLower().Contains("palm"))continue;
            var f=r.GetComponent<MeshFilter>();
            if(f&&f.sharedMesh&&!r.GetComponent<Collider>())r.gameObject.AddComponent<MeshCollider>().sharedMesh=f.sharedMesh;
        }
        // Keep the original inner house door closed and reserve its trigger for later puzzle work.
        float floor=.118f;
        Marker(setup,"Neighbor gate indicator",new Vector3(gb.center.x,floor+.75f,gb.center.z-.44f),new Vector3(Mathf.Min(1.35f,gb.size.x),1.5f,1.5f));
        Marker(setup,"Neighbor house indicator",new Vector3(db.center.x,floor+.75f,db.center.z-.55f),new Vector3(1.45f,1.5f,1.5f));
        // Warm ground light on the approach, moved onto the sidewalk as in the annotation.
        var fall=new GameObject("Flickering ground light").transform;fall.SetParent(setup);fall.position=new Vector3(-14.33f,.25f,5.35f);
        var light=LightAt(fall,"Ground glow",fall.position,"FFD49B",1.35f,4.5f);
        Flicker(fall,.77f,6.7f,new[]{light},new Renderer[0],C("FFD49B"),1);
        var cars=GameObject.Find("08 Parked cars").transform;
        var car=cars.Cast<Transform>().OrderBy(t=>Vector3.Distance(t.position,new Vector3(-17.9f,0,3.24f))).First();
        var headMat=Mat("Night sedan headlamp","E4EAF2",true);var tailMat=Mat("Night sedan tail lamp","D23B28",true);
        var h=new GameObject("Flickering headlights").transform;h.SetParent(setup);
        var tgroup=new GameObject("Flickering tail lamps").transform;tgroup.SetParent(setup);
        var heads=new List<Renderer>();var tails=new List<Renderer>();var lamps=new List<Light>();
        foreach(int s in new[]{-1,1}){
            heads.Add(Lens(car,new Vector3(2.27f,.718f,s*.635f),new Vector3(.032f,.104f,.40f),headMat));
            tails.Add(Lens(car,new Vector3(-2.27f,.712f,s*.621f),new Vector3(.032f,.13f,.47f),tailMat));
        }
        // One headlight pool and one rear light avoid excessive overlapping realtime lights.
        lamps.Add(LightAt(h,"Headlight spill",car.TransformPoint(new Vector3(2.28f,.73f,0)),"E1ECFF",3.2f,9,true,car.right-Vector3.up*.22f));
        var red=LightAt(tgroup,"Red spill",car.TransformPoint(new Vector3(-2.42f,.72f,0)),"FF4133",.9f,3.7f);
        Flicker(h,.24f,5.4f,lamps.ToArray(),heads.ToArray(),C("E4EAF2"),2.2f);
        Flicker(tgroup,.19f,4.2f,new[]{red},tails.ToArray(),C("D23B28"),1.7f);
        var player=GameObject.FindWithTag("Player");player.transform.SetPositionAndRotation(new Vector3(-6.74f,.16f,5.36f),Quaternion.Euler(0,-90,0));
        Physics.SyncTransforms();
        var testPoint=new Vector3(gb.center.x,.15f,gb.center.z);
        bool gateClear=!Physics.CheckCapsule(testPoint+Vector3.up*.34f,testPoint+Vector3.up*1.4f,.29f,~0,QueryTriggerInteraction.Ignore);
        var build=EditorBuildSettings.scenes.ToList();if(!build.Any(s=>s.path==Path)){build.Add(new EditorBuildSettingsScene(Path,true));EditorBuildSettings.scenes=build.ToArray();}
        EditorSceneManager.MarkSceneDirty(scene);AssetDatabase.SaveAssets();EditorSceneManager.SaveScene(scene);
        SceneView.lastActiveSceneView.LookAt(new Vector3(gb.center.x,1.3f,5.3f),Quaternion.Euler(12,-15,0),10,false,true);
        Debug.Log($"First mystery night saved. Gate {gb.center} size {gb.size}, inner door {db.center}, clearance={gateClear}.");
    }
}
