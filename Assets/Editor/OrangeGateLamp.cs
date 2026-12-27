using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEditor;
using UnityEditor.SceneManagement;
using System.Linq;
using System.Collections.Generic;

public static class OrangeGateLamp
{
    static Color C(string hex){ColorUtility.TryParseHtmlString("#"+hex,out Color c);return c;}
    static Light LightAt(Transform parent,string name,Vector3 p,string color,float intensity,float range,bool spot=false,Vector3 direction=default){
        var l=new GameObject(name).AddComponent<Light>();l.transform.SetParent(parent,false);l.transform.position=p;
        l.type=spot?LightType.Spot:LightType.Point;l.color=C(color);l.intensity=intensity;l.range=range;l.shadows=LightShadows.None;
        if(spot){l.spotAngle=98;l.innerSpotAngle=53;l.transform.rotation=Quaternion.LookRotation(direction);}
        return l;
    }
    static Renderer Lens(Transform car,string name,Vector3 pos,Vector3 size,Material mat){
        var g=GameObject.CreatePrimitive(PrimitiveType.Cube);g.name=name;Object.DestroyImmediate(g.GetComponent<Collider>());
        SceneManager.MoveGameObjectToScene(g,car.gameObject.scene);g.transform.SetParent(car,false);g.transform.localPosition=pos;g.transform.localScale=size;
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

    static Material Glass(string style,Color tint,float glow){
        string path="Assets/RiyadhStreet/Gate glass "+style+".mat";
        var m=AssetDatabase.LoadAssetAtPath<Material>(path);
        if(m)return m;
        m=new Material(Shader.Find("Universal Render Pipeline/Lit"));
        m.color=C("E4CEAB");m.SetFloat("_Smoothness",.25f);
        if(glow>0){m.EnableKeyword("_EMISSION");m.SetColor("_EmissionColor",tint*glow);}
        AssetDatabase.CreateAsset(m,path);
        return m;
    }

    [MenuItem("Tools/Position orange gate lamps")]
    static void Install(){
        if(Application.isPlaying||SceneManager.sceneCount!=1||SceneManager.GetActiveScene().isDirty){Debug.LogWarning("Gate lamp requires saved scene");return;}
        var metal=AssetDatabase.LoadAssetAtPath<Material>("Assets/RiyadhStreet/Villa_Metal_Dark.mat");
        if(!metal)throw new System.Exception("Missing gate metal");
        Vector3 mount=Vector3.zero;
        foreach(var suffix in new[]{"","Good1","Bad1","Night1","Night2Good","Night2Bad"," 4"}){
            string path="Assets/Scenes/RiyadhStreet"+suffix+".unity";
            var scene=SceneManager.GetSceneByPath(path);
            bool opened=!scene.isLoaded;
            if(opened) scene=EditorSceneManager.OpenScene(path,OpenSceneMode.Additive);
            try{
                var house=scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<Transform>(true)).Single(t=>t.name=="Orange Villa");
                if(suffix==""){
                    var gate=house.GetComponentsInChildren<MeshRenderer>().Single(r=>r.name=="Orange_StreetDoor").bounds;
                    var origin=new Vector3(gate.min.x-2,gate.max.y+.66f,gate.center.z);
                    float face=float.MaxValue;
                    var ray=new Ray(origin,Vector3.right);
                    foreach(var r in house.GetComponentsInChildren<MeshRenderer>().Where(r=>r.bounds.IntersectRay(ray))){
                        var mesh=r.GetComponent<MeshFilter>();
                        if(!mesh||!mesh.sharedMesh)continue;
                        var temp=new GameObject("Measure lintel");
                        SceneManager.MoveGameObjectToScene(temp,scene);
                        try{
                            temp.transform.SetPositionAndRotation(r.transform.position,r.transform.rotation);
                            temp.transform.localScale=r.transform.lossyScale;
                            var c=temp.AddComponent<MeshCollider>();c.sharedMesh=mesh.sharedMesh;
                            if(c.Raycast(ray,out var hit,2.4f))face=Mathf.Min(face,hit.point.x);
                        }finally{Object.DestroyImmediate(temp);}
                    }
                    Debug.Log($"Gate lamp measured {gate} face {face}");
                    if(face==float.MaxValue)face=gate.min.x-.08f;
                    mount=new Vector3(face,origin.y,origin.z)-house.position;
                }
                const string label="Orange villa - gate lamp";
                var existing=house.Find(label);
                if(existing){
                    var target=house.position+mount;
                    var p=existing.position;
                    p.y=target.y;
                    existing.position=p;
                    EditorSceneManager.MarkSceneDirty(scene);
                    if(!EditorSceneManager.SaveScene(scene))throw new System.Exception(path);
                    Debug.Log($"Raised lamp {scene.name} {existing.position}");
                    continue;
                }
                bool flash=suffix.StartsWith("Night2"),night=suffix.StartsWith("Night");
                var root=new GameObject(label).transform;
                SceneManager.MoveGameObjectToScene(root.gameObject,scene);
                root.SetParent(house,true);root.position=house.position+mount;
                Color amber=C("FFA64A");
                Lens(root,"Backplate",new Vector3(.04f,0,0),new Vector3(.22f,.21f,.5f),metal);
                Lens(root,"Hood",new Vector3(-.103f,.094f,0),new Vector3(.32f,.045f,.55f),metal);
                Lens(root,"Lower rim",new Vector3(-.112f,-.095f,0),new Vector3(.24f,.025f,.49f),metal);
                var glass=Glass(flash?"signal":night?"warm":"day",amber,flash?4:night?1.2f:0);
                var lens=Lens(root,"Frosted glass",new Vector3(-.14f,-.006f,0),new Vector3(.16f,.155f,.46f),glass);
                var light=LightAt(root,"Gate spill",root.position+new Vector3(-.55f,-.32f,0),"FFA64A",flash?4.8f:1.15f,flash?5.4f:3.6f);
                light.enabled=night;
                if(flash)Flicker(root,.88f,4.2f,new[]{light},new[]{lens},amber,4);
                EditorSceneManager.MarkSceneDirty(scene);
                if(!EditorSceneManager.SaveScene(scene))throw new System.Exception(path);
                Debug.Log($"Gate lamp saved {scene.name} at {root.position} flicker={flash}");
            }finally{if(opened)EditorSceneManager.CloseScene(scene,true);}
        }
        AssetDatabase.SaveAssets();
        Debug.Log("Gate lamps complete");
    }
}
