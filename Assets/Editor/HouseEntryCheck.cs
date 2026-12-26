using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

[InitializeOnLoad]
static class HouseEntryCheck
{
    const string Test = "Villa.EntryTest";
    static int step;
    static float start;
    static bool partial, full;

    static HouseEntryCheck()
    {
        if (SessionState.GetBool(Test, false)) EditorApplication.update += Check;
    }

    [MenuItem("Tools/Check house entry")]
    static void Run()
    {
        var scene = SceneManager.GetActiveScene();
        if (scene.isDirty || Application.isPlaying) return;
        if (scene.name != "RiyadhStreet")
            scene = EditorSceneManager.OpenScene("Assets/Scenes/RiyadhStreet.unity");
        var door = new SerializedObject(GameObject.Find("EnteringPoint2").GetComponent<DoorInteraction>());
        door.FindProperty("destinationScene").stringValue = "yourHouse";
        door.ApplyModifiedProperties();
        if (!EditorSceneManager.SaveScene(scene)) return;
        SessionState.SetBool(Test,true);
        EditorApplication.update -= Check;
        EditorApplication.update += Check;
        step = 0;
        partial = full = false;
        EditorApplication.EnterPlaymode();
    }

    static void Stop(string result)
    {
        Debug.Log("Villa entry test: " + result);
        SessionState.SetBool(Test,false);
        EditorApplication.update -= Check;
        EditorApplication.ExitPlaymode();
    }

    static void Check()
    {
        if (!EditorApplication.isPlayingOrWillChangePlaymode) {
            SessionState.SetBool(Test,false);
            EditorApplication.update -= Check;
            return;
        }
        if (!Application.isPlaying || Time.frameCount < 3) return;
        if (step == 0)
        {
            var spot = GameObject.Find("EnteringPoint2");
            if (!spot) return;
            var rb = GameObject.FindWithTag("Player").GetComponent<Rigidbody>();
            var p = spot.GetComponent<BoxCollider>().bounds.center;
            rb.position = new Vector3(p.x, .2f, p.z);
            start = Time.realtimeSinceStartup;
            step = 1;
        }
        float elapsed = Time.realtimeSinceStartup - start;
        if (elapsed > 12) { Stop("timeout"); return; }
        if (step == 1 && elapsed > .6f)
        {
            InputSystem.QueueStateEvent(Keyboard.current, new KeyboardState(Key.Space));
            step = 2;
        }
        else if (step == 2)
        {
            InputSystem.QueueStateEvent(Keyboard.current, new KeyboardState());
            step = 3;
        }
        var image = GameObject.Find("Door fade/Black");
        if (image) {
            float a = image.GetComponent<UnityEngine.UI.Image>().color.a;
            partial |= a > 0 && a < 1;
            full |= a >= 1;
        }
        if (SceneManager.GetActiveScene().name == "yourHouse")
            Stop("yourHouse loaded, fading=" + partial + ", black=" + full + ", overlay removed=" + (image == null));
    }
}
