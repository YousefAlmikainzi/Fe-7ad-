using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEditor;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

[InitializeOnLoad]
public static class NightRouteTest
{
    const string KeyName="NightRouteTest.running";
    static readonly string[] starts={"RiyadhStreet","RiyadhStreetGood1","RiyadhStreetBad1","RiyadhStreet"};
    static readonly string[] ends={"RiyadhStreetNight1","RiyadhStreetNight2Good","RiyadhStreetNight2Bad","RiyadhStreetNight1"};
    static int index,step,frame;
    static float time;
    static NightRouteTest(){ if(SessionState.GetBool(KeyName,false))EditorApplication.update+=Tick; }

    [MenuItem("Tools/Test all night routes")]
    static void Run(){
        if(EditorApplication.isPlayingOrWillChangePlaymode||SceneManager.GetActiveScene().isDirty)return;
        index=step=0;
        SessionState.SetBool(KeyName,true);
        EditorApplication.update-=Tick;
        EditorApplication.update+=Tick;
        EditorApplication.EnterPlaymode();
    }
    static void Stop(string msg){
        Debug.Log("Night routes: "+msg);
        SessionState.SetBool(KeyName,false);
        EditorApplication.update-=Tick;
        if(Application.isPlaying)EditorApplication.ExitPlaymode();
    }
    static void Load(string scene,int next){
        step=next;
        time=Time.realtimeSinceStartup;
        SceneManager.LoadSceneAsync(scene);
    }
    static void Tick(){
        if(!EditorApplication.isPlayingOrWillChangePlaymode){Stop("cancelled");return;}
        if(!Application.isPlaying||Time.frameCount<4)return;
        string current=SceneManager.GetActiveScene().name;
        if(step!=0&&Time.realtimeSinceStartup-time>12){Stop("timeout "+step+" "+current);return;}
        switch(step){
            case 0:
                int direct=System.Array.IndexOf(starts,current);
                if(direct>=0){
                    Debug.Log("Night routes: direct start "+current+" -> "+GameProgress.NightStreet);
                    if(GameProgress.NightStreet!=ends[direct]){Stop("wrong direct route");return;}
                    Load("yourHouse",7);
                    SessionState.SetString(KeyName+".expected",ends[direct]);
                }else Load(starts[index],1);
                break;
            case 7:
                if(current=="yourHouse")Load("yourHouseNight",8);
                break;
            case 8:
                if(current!="yourHouseNight")return;
                if(GameProgress.NightStreet!=SessionState.GetString(KeyName+".expected","")){Stop("lost direct route");return;}
                step=3;index=-1;
                break;
            case 1:
                if(current!=starts[index])return;
                if(GameProgress.NightStreet!=ends[index]){Stop("wrong progress "+current);return;}
                Load("yourHouse",2);break;
            case 2:
                if(current=="yourHouse")Load("yourHouseNight",3);break;
            case 3:
                if(current!="yourHouseNight")return;
                var p=GameObject.FindWithTag("Player").GetComponent<Rigidbody>();
                p.position=new Vector3(0,.15f,.95f);
                time=Time.realtimeSinceStartup;step=4;break;
            case 4:
                if(Time.realtimeSinceStartup-time<.5f)return;
                InputSystem.QueueStateEvent(Keyboard.current,new KeyboardState(Key.Space));
                frame=Time.frameCount;step=5;break;
            case 5:
                if(Time.frameCount==frame)return;
                InputSystem.QueueStateEvent(Keyboard.current,new KeyboardState());
                step=6;break;
            case 6:
                if(current=="yourHouseNight")return;
                if(index==-1){
                    if(current!=SessionState.GetString(KeyName+".expected","")){Stop("wrong direct exit "+current);return;}
                    Debug.Log("Night routes: direct exit passed "+current);
                    index=0;Load(starts[index],1);return;
                }
                if(current!=ends[index]){Stop("wrong exit "+current);return;}
                Debug.Log("Night routes: "+starts[index]+" -> "+current+" passed");
                if(++index==starts.Length)Stop("all passed");else step=0;
                break;
        }
    }
}
