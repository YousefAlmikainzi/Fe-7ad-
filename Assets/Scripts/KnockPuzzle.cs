using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

public sealed class KnockPuzzle : MonoBehaviour
{
    [Min(1)] public int startingLives = 3;
    [Min(1)] public float seconds = 60;
    public Texture2D windows, pane, people;
    public Texture2D bothSaved, firstSaved, secondSaved, neitherSaved;
    public GameObject marker;

    enum Phase { Waiting, Watch, Repeat, Result }
    Phase phase;
    readonly InteractionPrompt prompt = new();
    readonly int[] pattern = new int[5];
    int lastBeat, lives, round, step, lit = -1;
    float remaining, elapsed, glow;
    bool near, mistake, won, loading;
    GUIStyle label;

    void OnTriggerEnter(Collider other)
    {
        if (!other.CompareTag("Player") || phase != Phase.Waiting) return;
        near = true;
        prompt.Show("Use laptop");
    }

    void OnTriggerExit(Collider other)
    {
        if (!other.CompareTag("Player")) return;
        near = false;
        prompt.Hide();
    }

    void OnDestroy() => prompt.Clear();

    void Begin()
    {
        prompt.Hide();
        if (marker) marker.SetActive(false);
        var player = FindFirstObjectByType<PlayerMovement>();
        player.enabled = false;
        player.GetComponentInChildren<CameraLook>().enabled = false;
        player.GetComponent<Rigidbody>().linearVelocity = Vector3.zero;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        DemoAudio.BeginPuzzle();
        remaining = seconds;
        lives = startingLives;
        Watch(false);
    }

    void Watch(bool retry)
    {
        if (!retry)
            for (int i = 0; i < round + 3; ++i)
                pattern[i] = Random.Range(0,4);
        phase = Phase.Watch;
        mistake = retry;
        lastBeat = -1;
        step = 0;
        elapsed = -.95f;
    }

    void Choose(int index)
    {
        lit = index;
        glow = .19f;
        if (index != pattern[step])
        {
            if (--lives == 0) Finish(false);
            else Watch(true);
        }
        else if (++step == round + 3)
        {
            if (++round == 3) Finish(true);
            else Watch(false);
        }
    }

    void Finish(bool success)
    {
        DemoAudio.Result(success);
        phase = Phase.Result;
        elapsed = 0;
        won = success;
        Cursor.visible = false;
        bool first = GameProgress.NightStreet != "RiyadhStreetNight2Bad";
        GameProgress.Ending = first ? (won ? bothSaved : firstSaved) : (won ? secondSaved : neitherSaved);
    }

    static Rect Window(int i) => new Rect(433 + 512*(i%2),224 + 311*(i/2),293,198);
    float Scale => Mathf.Min(Screen.width/1672f, Screen.height/941f);
    Vector2 Origin => new Vector2(Screen.width - 1672*Scale, Screen.height - 941*Scale)*.5f;
    Vector2 Pointer
    {
        get
        {
            if (Mouse.current == null) return Vector2.zero;
            var p = Mouse.current.position.ReadValue();
            return (new Vector2(p.x,Screen.height-p.y)-Origin)/Scale;
        }
    }

    void Update()
    {
        if (phase == Phase.Waiting)
        {
            if (near && Keyboard.current != null && Keyboard.current.spaceKey.wasPressedThisFrame) Begin();
            return;
        }
        float dt = Time.unscaledDeltaTime;
        elapsed += dt;
        glow -= dt;
        if (glow <= 0) lit = -1;
        if (phase == Phase.Result)
        {
            if (!loading && elapsed >= 2)
            {
                loading = true;
                SceneManager.LoadSceneAsync(won ? "yourHouseGood1" : "yourHouseBad1");
            }
            return;
        }
        remaining -= dt;
        if (remaining <= 0) { Finish(false); return; }
        if (phase == Phase.Watch)
        {
            if (elapsed < 0) return;
            int beat = (int)(elapsed / .8f);
            if (beat >= round + 3) phase = Phase.Repeat;
            else if (elapsed % .8f < .52f)
            {
                lit = pattern[beat];
                if (lastBeat != beat)
                {
                    lastBeat = beat;
                    DemoAudio.Knock();
                }
            }
            return;
        }
        if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
            for (int i = 0; i < 4; i++)
                if (Window(i).Contains(Pointer)) { Choose(i); return; }
    }

    void Fill(Rect rect, Color color)
    {
        GUI.color = color;
        GUI.DrawTexture(rect,Texture2D.whiteTexture);
        GUI.color = Color.white;
    }

    void OnGUI()
    {
        if (phase == Phase.Waiting || Event.current.type != EventType.Repaint) return;
        label ??= new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontSize = 40, fontStyle = FontStyle.Bold };
        label.normal.textColor = Color.white;
        var old = GUI.matrix;
        Rect screen = new Rect(0,0,Screen.width,Screen.height);
        Fill(screen,Color.black);
        GUI.matrix = Matrix4x4.TRS(Origin,Quaternion.identity,Vector3.one*Scale);
        GUI.DrawTexture(new Rect(0,0,1672,941),windows);
        for (int i = 0; i < 4; ++i)
        {
            Rect r = Window(i);
            if (lit == i || i < round)
            {
                GUI.color = lit == i ? Color.white : new Color(.46f,.46f,.56f);
                GUI.DrawTexture(r,pane);
                GUI.color = Color.white;
                if (i < round)
                    GUI.DrawTextureWithTexCoords(new Rect(r.center.x-91,r.yMax-182,182,182),people,new Rect(i/3f,0,1f/3,1));
            }
            if (phase == Phase.Repeat && r.Contains(Pointer)) Fill(r,new Color(1,.84f,.5f,.18f));
        }
        Fill(new Rect(0,0,1672,94),new Color(.025f,.03f,.09f,.88f));
        GUI.Label(new Rect(0,0,410,94),"LIVES   " + lives,label);
        GUI.Label(new Rect(410,0,852,94),"KNOCK KNOCK     /     " + Mathf.Min(round+1,3) + " OF 3",label);
        int s = Mathf.Max(0,Mathf.CeilToInt(remaining));
        GUI.Label(new Rect(1262,0,410,94),$"{s/60:00}:{s%60:00}",label);
        string hint = phase == Phase.Result ? (won ? "They answered." : "No answer.")
            : phase == Phase.Repeat ? $"Click the windows in order     {step} / {round+3}"
            : mistake && elapsed < 0 ? "Try again" : "Watch the windows";
        GUI.Label(new Rect(0,823,1672,90),hint,label);
        GUI.matrix = old;
        if (phase == Phase.Result) Fill(screen,new Color(0,0,0,Mathf.Clamp01(elapsed-1)));
    }
}
