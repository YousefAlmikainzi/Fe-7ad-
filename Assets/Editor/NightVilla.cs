using UnityEngine;
using UnityEngine.Rendering;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using System.Linq;

public static class NightVilla
{
    const string Path = "Assets/Scenes/yourHouseNight.unity";
    static Color Tint(string rgb) { ColorUtility.TryParseHtmlString("#" + rgb, out var c); return c; }
    static Material Finish(string key, string baseTint, string glow)
    {
        string file = "Assets/VillaFinishes/" + key + ".mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(file);
        if (!m) {
            m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            AssetDatabase.CreateAsset(m, file);
        }
        m.color = Tint(baseTint);
        m.SetFloat("_Smoothness", .18f);
        m.EnableKeyword("_EMISSION");
        m.SetColor("_EmissionColor", Tint(glow).linear);
        EditorUtility.SetDirty(m);
        return m;
    }

    [MenuItem("Tools/Set villa night lighting")]
    static void Run()
    {
        if (Application.isPlaying || SceneManager.GetActiveScene().isDirty) return;
        var scene = SceneManager.GetActiveScene();
        if (scene.path != Path) scene = EditorSceneManager.OpenScene(Path);
        var roots = scene.GetRootGameObjects();
        var pane = Finish("Midnight windows","34496B","486394");
        var shade = Finish("Unlit fittings","BEB6A8","000000");
        var guide = Finish("Low stair glow","FFCF92","EDAC6B");
        foreach (var r in roots.SelectMany(o=>o.GetComponentsInChildren<MeshRenderer>(true))) {
            var mats = r.sharedMaterials;
            bool changed = false;
            for (int i=0;i<mats.Length;i++) {
                if (!mats[i]) continue;
                switch(mats[i].name) {
                    case "Glass_Window": case "Dayglass": mats[i]=pane; break;
                    case "Light_Emission": mats[i]=r.transform.root.name.StartsWith("07  ")?guide:shade; break;
                    default: continue;
                }
                changed=true;
            }
            if (!changed) continue;
            r.sharedMaterials=mats;
            if (PrefabUtility.IsPartOfPrefabInstance(r)) PrefabUtility.RecordPrefabInstancePropertyModifications(r);
        }
        RenderSettings.skybox=null;
        RenderSettings.ambientMode=AmbientMode.Trilight;
        RenderSettings.ambientSkyColor=Tint("536384");
        RenderSettings.ambientEquatorColor=Tint("374365");
        RenderSettings.ambientGroundColor=Tint("26283F");
        RenderSettings.reflectionIntensity=.08f;
        foreach (var l in roots.SelectMany(o=>o.GetComponentsInChildren<Light>())) {
            if (l.type==LightType.Directional) {
                l.gameObject.name="06  Moonlight";
                l.color=Tint("9DBAFF");l.intensity=.52f;
                l.transform.rotation=Quaternion.Euler(23,72,0);
                continue;
            }
            if (l.name=="Stair pendant") {
                l.intensity=1.05f;l.color=Tint("FFB56D");l.range=5.8f;
            } else if (l.name=="Warm fill") {
                l.enabled=false;
            }
        }
        var group=new GameObject("09  Night accents").transform;
        void Pool(string name,float x,float y,float z,float power,float range,string color) {
            var l=new GameObject(name).AddComponent<Light>();
            l.transform.SetParent(group);l.transform.position=new Vector3(x,y,z);
            l.type=LightType.Point;l.shadows=LightShadows.None;
            l.color=Tint(color);l.range=range;l.intensity=power;
        }
        Pool("Bedroom window",-6.36f,5.22f,2.52f,.94f,5.8f,"8BBAFF");
        Pool("Lounge window",-6.28f,1.64f,3.5f,1.05f,6.2f,"8BBAFF");
        Pool("Kitchen window",6.22f,1.78f,3.5f,.91f,5.8f,"91BAFF");
        Pool("Landing spill",-2.05f,4.66f,6.88f,.32f,4.25f,"FFC288");
        Pool("Light under front door",0,.27f,.31f,.19f,3.5f,"FFBF7C");
        var player=roots.Single(o=>o.CompareTag("Player"));
        player.transform.SetPositionAndRotation(new Vector3(-3.77f,3.49f,1.85f),Quaternion.Euler(0,-27,0));
        Physics.SyncTransforms();
        var p=player.transform.position;
        if (Physics.OverlapCapsule(p+Vector3.up*.3f,p+Vector3.up*1.4f,.3f).Any(c=>!c.isTrigger&&!c.transform.IsChildOf(player.transform))) {
            Debug.LogError("Night spawn obstructed");return;
        }
        var list=EditorBuildSettings.scenes.ToList();
        if (!list.Any(s=>s.path==Path)) list.Add(new EditorBuildSettingsScene(Path,true));
        foreach(var s in list.Where(s=>s.path==Path))s.enabled=true;
        EditorBuildSettings.scenes=list.ToArray();
        AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(scene);
        if(!EditorSceneManager.SaveScene(scene))return;
        var view=SceneView.lastActiveSceneView;
        view.sceneLighting=true;
        view.LookAt(new Vector3(-2.49f,4.71f,1.58f),Quaternion.Euler(10,145,0),1.55f,false,true);
        Debug.Log("Night villa saved. Bedside spawn clear. Build index "+SceneUtility.GetBuildIndexByScenePath(Path));
    }
}
