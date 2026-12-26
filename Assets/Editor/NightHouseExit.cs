using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using UnityEngine.Rendering;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

[InitializeOnLoad]
public static class NightHouseExit
{
    const string Target = "RiyadhStreetNight1";
    const string Marker = "Night exit indicator";
    static int step;
    static float start;
    static bool faded;
    static NightHouseExit() {
        if (SessionState.GetBool("NightHouseExit.Test",false)) EditorApplication.update += Tick;
    }

    [MenuItem("Tools/Connect night house exit")]
    static void Setup() {
        var scene = SceneManager.GetActiveScene();
        if (scene.name != "yourHouseNight" || Application.isPlaying) { Debug.LogError("Open yourHouseNight first"); return; }
        var door = GameObject.Find("Door_Living_Dark");
        if (!door) { Debug.LogError("Front door missing"); return; }
        var mesh = AssetDatabase.LoadAssetAtPath<Mesh>("Assets/RiyadhStreet/GateMarker.asset");
        var mat = AssetDatabase.LoadAssetAtPath<Material>("Assets/RiyadhStreet/DoorIndicator.mat");
        if (!mesh || !mat || SceneUtility.GetBuildIndexByScenePath("Assets/Scenes/"+Target+".unity") < 0) { Debug.LogError("Exit dependencies missing"); return; }
        var marker = GameObject.Find(Marker);
        if (!marker) marker = new GameObject(Marker, typeof(MeshRenderer), typeof(MeshFilter), typeof(BoxCollider), typeof(DoorInteraction));
        marker.transform.position = new Vector3(0, .85f, .95f);
        marker.transform.localScale = new Vector3(1.35f, 1.7f, 1.25f);
        marker.GetComponent<MeshFilter>().sharedMesh = mesh;
        var r = marker.GetComponent<MeshRenderer>(); r.sharedMaterial = mat; r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false;
        var box = marker.GetComponent<BoxCollider>(); box.isTrigger=true; box.size=Vector3.one;
        var d = new SerializedObject(marker.GetComponent<DoorInteraction>());
        d.FindProperty("door").objectReferenceValue = door.transform;
        d.FindProperty("openAngle").floatValue = 0;
        d.FindProperty("destinationScene").stringValue = Target;
        d.FindProperty("fadeDuration").floatValue = .5f;
        d.ApplyModifiedProperties();
        EditorSceneManager.MarkSceneDirty(scene);
        if (!EditorSceneManager.SaveScene(scene)) return;
        Selection.activeGameObject = marker;
        SceneView.lastActiveSceneView?.LookAt(marker.transform.position + Vector3.up*.35f, Quaternion.Euler(12,180,0), 2.2f, false, true);
        Debug.Log("Night exit saved: Space -> "+Target);
    }

    [MenuItem("Tools/Test night house exit")]
    static void Test() {
        if (SceneManager.GetActiveScene().name != "yourHouseNight" || SceneManager.GetActiveScene().isDirty || !GameObject.Find(Marker) || Application.isPlaying) return;
        step=0; faded=false;
        SessionState.SetBool("NightHouseExit.Test",true);
        EditorApplication.update -= Tick; EditorApplication.update += Tick;
        EditorApplication.EnterPlaymode();
    }
    static void Finish(string result) {
        Debug.Log("Night exit test: "+result);
        SessionState.SetBool("NightHouseExit.Test",false); EditorApplication.update -= Tick;
        if(Application.isPlaying) EditorApplication.ExitPlaymode();
    }
    static void Tick() {
        if(!EditorApplication.isPlayingOrWillChangePlaymode) { SessionState.SetBool("NightHouseExit.Test",false); EditorApplication.update -= Tick; return; }
        if(!Application.isPlaying || Time.frameCount<3) return;
        if(step==0) {
            var player=GameObject.FindWithTag("Player");
            if(!player || !GameObject.Find(Marker)) return;
            player.GetComponent<Rigidbody>().position=new Vector3(0,.15f,.95f);
            start=Time.realtimeSinceStartup; step=1;
        }
        float elapsed=Time.realtimeSinceStartup-start;
        if(elapsed>12) { Finish("timeout"); return; }
        if(step==1 && elapsed>.8f) { InputSystem.QueueStateEvent(Keyboard.current,new KeyboardState(Key.Space)); step=2; }
        else if(step==2) { InputSystem.QueueStateEvent(Keyboard.current,new KeyboardState()); step=3; }
        var black=GameObject.Find("Door fade/Black");
        if(black) { float a=black.GetComponent<UnityEngine.UI.Image>().color.a; faded |= a>0 && a<1; }
        if(SceneManager.GetActiveScene().name==Target) Finish(Target+" loaded; fade="+faded);
    }
}
