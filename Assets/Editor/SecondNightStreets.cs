using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEditor;
using UnityEditor.SceneManagement;
using System.Linq;
using System.Collections.Generic;

public static class SecondNightStreets
{
    static Color C(string hex){ColorUtility.TryParseHtmlString("#"+hex,out Color c);return c;}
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

    [MenuItem("Tools/Build second night streets")]
    static void Build(){
        if(Application.isPlaying||SceneManager.sceneCount!=1||SceneManager.GetActiveScene().isDirty)return;
        foreach(string route in new[]{"Good","Bad"}){
            string path="Assets/Scenes/RiyadhStreetNight2"+route+".unity";
            if(AssetDatabase.LoadAssetAtPath<SceneAsset>(path))continue;
            var day=EditorSceneManager.OpenScene("Assets/Scenes/RiyadhStreet"+route+"1.unity");
            if(!EditorSceneManager.SaveScene(day,path,true))return;
            Setup(EditorSceneManager.OpenScene(path));
            var build=EditorBuildSettings.scenes.ToList();
            if(!build.Any(s=>s.path==path))build.Add(new EditorBuildSettingsScene(path,true));
            EditorBuildSettings.scenes=build.ToArray();
        }
        AssetDatabase.SaveAssets();
        SceneView.lastActiveSceneView?.LookAt(new Vector3(6,1,6),Quaternion.Euler(33,57,0),10f,false,true);
    }
    static void Setup(Scene scene){
        foreach(var root in scene.GetRootGameObjects())
            if(new[]{"Morning gate trigger","Courtyard exit indicator","EnteringPoint1","EnteringPoint2"}.Contains(root.name))Object.DestroyImmediate(root);
        var house=GameObject.Find("Orange Villa").transform;
        var gate=house.GetComponentsInChildren<MeshRenderer>().Single(r=>r.name=="Orange_StreetDoor");
        var door=house.GetComponentsInChildren<MeshRenderer>().Single(r=>r.name=="Orange_HouseDoor");
        var gb=gate.bounds;var db=door.bounds;
        var setup=new GameObject("10 Mystery night").transform;
        GameObject.Find("09 Neighbours").SetActive(false);
        RenderSettings.skybox=AssetDatabase.LoadAssetAtPath<Material>("Assets/RiyadhStreet/Mystery night sky.mat");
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
        bool low=gate.transform.position.z<gb.center.z;
        gate.transform.RotateAround(new Vector3(gb.center.x,gb.center.y,low?gb.min.z:gb.max.z),Vector3.up,low?94:-94);
        Save(gate.transform);
        var front=GameObject.Find("East return").GetComponent<BoxCollider>();
        var fb=front.bounds;front.enabled=false;
        void Side(string name,float a,float b){
            if(b>a)Block(setup,name,new Vector3(fb.center.x,fb.center.y,(a+b)/2),new Vector3(fb.size.x,fb.size.y,b-a));
        }
        Side("South gate wall",fb.min.z,gb.min.z-.03f);
        Side("North gate wall",gb.max.z+.03f,fb.max.z);
        var floor=house.Find("Courtyard");
        if(!floor.GetComponent<Collider>()) floor.gameObject.AddComponent<BoxCollider>();
        foreach(var r in house.GetComponentsInChildren<MeshRenderer>()){
            if(!r.name.StartsWith("Orange_")||r.GetComponent<Collider>())continue;
            var f=r.GetComponent<MeshFilter>();
            if(f&&f.sharedMesh)r.gameObject.AddComponent<MeshCollider>().sharedMesh=f.sharedMesh;
        }
        var goal=new Vector3(db.min.x-1.03f,.16f,db.center.z);
        Marker(setup,"Neighbor house indicator",goal+Vector3.up*.72f,new Vector3(1.5f,1.5f,1.45f));
        var bin=GameObject.Find("Corner bin").transform;
        bin.rotation=Quaternion.AngleAxis(90,new Vector3(.35f,0,.94f))*bin.rotation;
        var bb=bin.GetComponentsInChildren<MeshRenderer>().Select(r=>r.bounds).Aggregate((a,b)=>{a.Encapsulate(b);return a;});
        bin.position+=new Vector3(3.95f-bb.center.x,.01f-bb.min.y,5.36f-bb.center.z);Save(bin);
        var car=GameObject.Find("08 Parked cars").transform.Cast<Transform>().Single(t=>Vector3.Distance(t.position,new Vector3(17,.003f,3.22f))<.2f);
        car.SetPositionAndRotation(new Vector3(7.2f,.003f,2.08f),Quaternion.Euler(0,228,0));
        var headMat=AssetDatabase.LoadAssetAtPath<Material>("Assets/RiyadhStreet/Night sedan headlamp.mat");
        var tailMat=AssetDatabase.LoadAssetAtPath<Material>("Assets/RiyadhStreet/Night sedan tail lamp.mat");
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
        var player=GameObject.FindWithTag("Player");player.transform.SetPositionAndRotation(new Vector3(-6.74f,.16f,5.36f),Quaternion.Euler(0,103,0));
        Physics.SyncTransforms();

        string Check(Vector3 p)=>string.Join(",",Physics.OverlapCapsule(p+Vector3.up*.31f,p+Vector3.up*1.39f,.3f,~0,QueryTriggerInteraction.Ignore).Where(c=>!c.CompareTag("Player")).Select(c=>c.name));
        var obstacles=new HashSet<string>();
        for(float x=9.45f;x<13;x+=.1f){
            var hit=Check(new Vector3(x,.16f,gb.center.z));if(hit!="")obstacles.Add(hit);
        }
        var q=new Queue<Vector2Int>();var seen=new HashSet<Vector2Int>();
        q.Enqueue(new Vector2Int(38,Mathf.RoundToInt(gb.center.z*4)));
        bool reached=false;
        while(q.Count>0){
            var cell=q.Dequeue();
            if(cell.x<36||cell.x>122||cell.y<27||cell.y>96||!seen.Add(cell))continue;
            var p=new Vector3(cell.x*.25f,.16f,cell.y*.25f);
            if(Check(p)!=""||!Physics.Raycast(p+Vector3.up*.1f,Vector3.down,.32f,~0,QueryTriggerInteraction.Ignore))continue;
            if(Vector3.Distance(p,goal)<.35f){reached=true;break;}
            q.Enqueue(cell+Vector2Int.right);q.Enqueue(cell+Vector2Int.up);q.Enqueue(cell+Vector2Int.down);q.Enqueue(cell+Vector2Int.left);
        }
        EditorSceneManager.MarkSceneDirty(scene);
        if(!EditorSceneManager.SaveScene(scene))throw new System.Exception(scene.path);
        Debug.Log($"Night2 saved {scene.name}: gate={gb}, door={db}, path={reached}, gateHits={string.Join("/",obstacles)}, spawn={Check(player.transform.position)}, goal={Check(goal)}, car={car.GetComponent<Renderer>().bounds}, bin={bin.GetComponentInChildren<Collider>().bounds}");
    }
}
