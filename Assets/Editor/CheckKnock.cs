using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using System.Reflection;
using System.Linq;

[InitializeOnLoad]
static class CheckKnock
{
    const string Flag="CheckKnock.running";
    static int route,stage,frame;
    static float start;
    static Texture2D expected;
    static readonly string[] names={"A Morning Welcome","Riyadh Villa","One Villa","Mysterious underground"};
    static CheckKnock(){ if(SessionState.GetBool(Flag,false)) EditorApplication.update+=Tick; }
    [MenuItem("Tools/Test Knock endings")]
    static void Run()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode || SceneManager.GetActiveScene().isDirty)return;
        stage=route=0;
        SessionState.SetBool(Flag,true);
        EditorApplication.update-=Tick;
        EditorApplication.update+=Tick;
        EditorApplication.EnterPlaymode();
    }
    static void End(string message)
    {
        Debug.Log("Knock test "+message+" route "+route+" stage "+stage);
        EditorApplication.update-=Tick;
        SessionState.SetBool(Flag,false);
        if(Application.isPlaying) EditorApplication.ExitPlaymode();
    }
    static void SendSpace(bool down)=>InputSystem.QueueStateEvent(Keyboard.current,down?new KeyboardState(Key.Space):new KeyboardState());
    static void Tick()
    {
        if(!EditorApplication.isPlayingOrWillChangePlaymode){End("cancelled");return;}
        if(!Application.isPlaying||Time.frameCount<4)return;
        try{Step();}catch(System.Exception e){End(e.ToString());}
    }
    static void Step()
    {
        var scene=SceneManager.GetActiveScene().name;
        string night=route<2?"RiyadhStreetNight2Good":"RiyadhStreetNight2Bad";
        string morning=route%2==0?"yourHouseGood1":"yourHouseBad1";
        if(stage!=0 && Time.realtimeSinceStartup-start>30){End("timeout "+scene);return;}
        if(Time.frameCount<frame)return;
        frame=Time.frameCount+2;
        switch(stage)
        {
            case 0:
                start=Time.realtimeSinceStartup;
                SceneManager.LoadSceneAsync(night);
                break;
            case 1:
                if(scene!=night)return;
                if(GameProgress.NightStreet!=night){End("night mismatch");return;}
                SceneManager.LoadSceneAsync("NeighborHouse2");
                break;
            case 2:
                if(scene!="NeighborHouse2")return;
                var puzzle=Object.FindFirstObjectByType<KnockPuzzle>();
                GameObject.FindWithTag("Player").GetComponent<Rigidbody>().position=puzzle.transform.position-Vector3.up*.74f;
                frame+=8;
                break;
            case 3:
                if(!GameObject.Find("Interaction prompt"))return;
                SendSpace(true);break;
            case 4:
                SendSpace(false);break;
            case 5:
                var p=Object.FindFirstObjectByType<KnockPuzzle>();
                const BindingFlags flags=BindingFlags.Instance|BindingFlags.NonPublic;
                object Field(string n)=>typeof(KnockPuzzle).GetField(n,flags).GetValue(p);
                if(Field("phase").ToString()=="Waiting"){End("laptop failed");return;}
                if(route==3)typeof(KnockPuzzle).GetField("remaining",flags).SetValue(p,0f);
                else
                {
                    for(int i=0;i<(route==1?3:12);i++)
                    {
                        int next=((int[])Field("pattern"))[(int)Field("step")];
                        typeof(KnockPuzzle).GetMethod("Choose",flags).Invoke(p,new object[]{(next+(route==1?1:0))%4});
                    }
                }
                break;
            case 6:
                if(scene!=morning)return;
                expected=GameProgress.Ending;
                if(!expected||!expected.name.StartsWith(names[route])){End("art mismatch");return;}
                var door=Object.FindFirstObjectByType<DoorInteraction>();
                GameObject.FindWithTag("Player").GetComponent<Rigidbody>().position=door.GetComponent<Collider>().bounds.center;
                frame+=10;
                break;
            case 7:
                if(!GameObject.Find("Interaction prompt"))return;
                SendSpace(true);break;
            case 8:
                SendSpace(false);break;
            case 9:
                if(!GameObject.Find("Epilogue"))return;
                if(scene!=morning||GameObject.Find("Final morning").GetComponent<RawImage>().texture!=expected){End("wrong display");return;}
                var audio = Object.FindFirstObjectByType<DemoAudio>();
                var music = audio.GetComponents<AudioSource>().Single(source => source.loop);
                if (!music.isPlaying || music.clip != (route == 0 ? audio.day : audio.night))
                { End("wrong ending music"); return; }
                Debug.Log("Ending track " + music.clip.name);
                Debug.Log("Knock test "+night+" -> "+scene+" -> "+expected.name);
                SendSpace(true);break;
            case 10:
                SendSpace(false);break;
            case 11:
                if(scene!="RiyadhStreet"||!GameObject.Find("Title screen"))return;
                if(GameProgress.Ending||GameProgress.NightStreet!="RiyadhStreetNight1"){End("reset failed");return;}
                if(++route==4){End("PASS");return;}
                stage=0;return;
        }
        stage++;
    }
}
