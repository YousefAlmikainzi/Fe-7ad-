using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

[InitializeOnLoad]
static class SleepCheck
{
    const string KeyName = "Villa.SleepCheck";
    static int step;
    static float start;
    static bool moving, reclined, fading, black;

    static SleepCheck()
    {
        if (SessionState.GetBool(KeyName, false)) EditorApplication.update += Check;
    }

    [MenuItem("Tools/Test sleep interaction")]
    static void Run()
    {
        var scene = SceneManager.GetActiveScene();
        if (scene.name != "yourHouse" || scene.isDirty || Application.isPlaying) return;
        var spot = GameObject.Find("SleepPoint");
        if (!spot.GetComponent<SleepInteraction>()) Undo.AddComponent<SleepInteraction>(spot);
        if (!EditorSceneManager.SaveScene(scene)) return;
        SessionState.SetBool(KeyName,true);
        EditorApplication.update -= Check;
        EditorApplication.update += Check;
        step = 0;
        moving = reclined = fading = black = false;
        EditorApplication.EnterPlaymode();
    }

    static void Stop(string result)
    {
        Debug.Log("Sleep test: " + result);
        SessionState.SetBool(KeyName,false);
        EditorApplication.update -= Check;
        EditorApplication.ExitPlaymode();
    }

    static void Check()
    {
        if (!EditorApplication.isPlayingOrWillChangePlaymode) {
            SessionState.SetBool(KeyName,false);
            EditorApplication.update -= Check;
            return;
        }
        if (!Application.isPlaying || Time.frameCount < 3) return;
        var hero=GameObject.FindWithTag("Player");
        if(!hero)return;
        var rb=hero.GetComponent<Rigidbody>();
        var cam=hero.GetComponentInChildren<Camera>();
        if (step == 0)
        {
            rb.position = new Vector3(-3.77f,3.49f,1.85f);
            rb.rotation = Quaternion.Euler(0,117,0);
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
        var image = GameObject.Find("Sleep fade/Black");
        if (SceneManager.GetActiveScene().name == "yourHouseNight") {
            bool ready=!image&&!rb.isKinematic&&hero.GetComponent<PlayerMovement>().enabled&&cam.GetComponent<CameraLook>().enabled;
            Stop($"motion={moving}, pillow={reclined}, fade={fading}, black={black}, night controls={ready}");
            return;
        }
        if(rb.isKinematic && !image && cam.transform.position.y<4.95f && cam.transform.position.y>4.35f) moving=true;
        if (image) {
            reclined |= Vector3.Distance(cam.transform.position,new Vector3(-2.74f,4.28f,.6225f))<.05f && cam.transform.forward.y>.95f;
            float a = image.GetComponent<UnityEngine.UI.Image>().color.a;
            fading |= a > 0 && a < 1;
            black |= a >= 1;
        }
    }
}
