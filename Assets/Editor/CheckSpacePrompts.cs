using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using System.Linq;

[InitializeOnLoad]
static class CheckSpacePrompts
{
    const string Flag="CheckSpacePrompts.active";
    static int index, step, frame;
    static float start;
    static readonly string[] scenes={"RiyadhStreet","yourHouse","yourHouseNight"};
    static readonly string[] actions={"Open gate","Sleep","Open door"};
    static readonly Vector3[] spots={new(-6.7f,.16f,5.755f),new(-3.77f,3.49f,1.85f),new(0,.15f,.95f)};
    static CheckSpacePrompts(){if(SessionState.GetBool(Flag,false))EditorApplication.update+=Tick;}
    [MenuItem("Tools/Check Space prompts")]
    static void Run(){
        if(EditorApplication.isPlayingOrWillChangePlaymode||SceneManager.GetActiveScene().isDirty)return;
        step=index=0;
        SessionState.SetBool(Flag,true);
        EditorApplication.update-=Tick;
        EditorApplication.update+=Tick;
        EditorApplication.EnterPlaymode();
    }
    static void Finish(string result){
        Debug.Log("Prompt test "+result);
        EditorApplication.update-=Tick;
        SessionState.SetBool(Flag,false);
        if(Application.isPlaying)EditorApplication.ExitPlaymode();
    }
    static void Tick(){
        if(!EditorApplication.isPlayingOrWillChangePlaymode){Finish("cancelled");return;}
        if(!Application.isPlaying||Time.frameCount<4)return;
        float now=Time.realtimeSinceStartup;
        if(step==0){SceneManager.LoadSceneAsync(scenes[index]);start=now;step=1;return;}
        if(now-start>8){Finish("timeout "+index+" step "+step);return;}
        if(SceneManager.GetActiveScene().name!=scenes[index])return;
        var player=GameObject.FindWithTag("Player").GetComponent<Rigidbody>();
        bool visible=Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None).Any(c=>c.enabled&&c.name=="Interaction prompt"&&c.GetComponentInChildren<Text>().text=="[ SPACE ]   "+actions[index]);
        if(step==1){player.position=spots[index];step++;start=now;return;}
        if(step==5){
            if(Time.frameCount<=frame)return;
            InputSystem.QueueStateEvent(Keyboard.current,new KeyboardState());
            step++;return;
        }
        if(now-start<.28f)return;
        if(step==2&&visible){player.position=spots[index]+Vector3.up*5;step++;start=now;}
        else if(step==3&&!visible){player.position=spots[index];step++;start=now;}
        else if(step==4&&visible){
            InputSystem.QueueStateEvent(Keyboard.current,new KeyboardState(Key.Space));frame=Time.frameCount;step++;start=now;
        }
        else if(step==6&&!visible){
            Debug.Log("Prompt test passed "+actions[index]);
            if(++index==3)Finish("all passed");else step=0;
        }
    }
}
