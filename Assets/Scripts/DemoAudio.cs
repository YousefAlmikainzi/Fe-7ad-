using UnityEngine;
using UnityEngine.SceneManagement;

// One persistent player keeps music and door tails intact across scene loads.
public sealed class DemoAudio : MonoBehaviour
{
    public AudioClip day, night, door, knocks, success, failure;
    [Range(0,1)] public float dayVolume = .21f, nightVolume = .24f;
    [Range(0,1)] public float doorVolume = .44f, knockVolume = .58f, resultVolume = .36f;
    static DemoAudio current;
    AudioSource music, effects;
    AudioClip singleKnock, target;
    float level;
    bool playingPuzzle;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        if (current) return;
        var prefab = Resources.Load<GameObject>("DemoAudio");
        if (prefab) Instantiate(prefab);
    }

    void Awake()
    {
        current = this;
        DontDestroyOnLoad(gameObject);
        music = gameObject.AddComponent<AudioSource>();
        music.loop = true;
        effects = gameObject.AddComponent<AudioSource>();
        // The next impact in the source recording starts around 180 ms.
        int frames = Mathf.RoundToInt(.16f * knocks.frequency);
        float[] data = new float[frames * knocks.channels];
        if (knocks.GetData(data,0))
        {
            int fade = data.Length / 6;
            for (int i=0;i<fade;i++) data[data.Length-1-i] *= (float)i/fade;
            singleKnock = AudioClip.Create("Single knock",frames,knocks.channels,knocks.frequency,false);
            singleKnock.SetData(data,0);
        }
        SceneManager.sceneLoaded += OnScene;
        OnScene(SceneManager.GetActiveScene(),LoadSceneMode.Single);
    }

    void OnDestroy()
    {
        SceneManager.sceneLoaded -= OnScene;
        if (singleKnock) Destroy(singleKnock);
        if (current == this) current = null;
    }

    void OnScene(Scene scene, LoadSceneMode mode)
    {
        if (mode != LoadSceneMode.Single) return;
        playingPuzzle = false;
        bool dark = scene.name.Contains("Night") || scene.name.StartsWith("NeighborHouse");
        SelectTrack(dark);
    }

    public static void Ending(bool bothSaved)
    {
        if (current) current.SelectTrack(!bothSaved);
    }

    void SelectTrack(bool dark)
    {
        target = dark ? night : day;
        level = dark ? nightVolume : dayVolume;
    }

    void Update()
    {
        if (music.clip != target && (music.volume <= 0 || !music.clip))
        {
            music.volume = 0;
            music.clip = target;
            music.Play();
        }
        float volume = music.clip == target ? level * (playingPuzzle ? .42f : 1f) : 0;
        music.volume = Mathf.MoveTowards(music.volume,volume,.38f * Time.unscaledDeltaTime);
    }

    public static void OpenDoor()
    {
        if (current) current.effects.PlayOneShot(current.door,current.doorVolume);
    }
    public static void BeginPuzzle()
    {
        if (current) current.playingPuzzle = true;
    }
    public static void Knock()
    {
        if (current && current.singleKnock) current.effects.PlayOneShot(current.singleKnock,current.knockVolume);
    }
    public static void Result(bool won)
    {
        if (current) current.effects.PlayOneShot(won ? current.success : current.failure,current.resultVolume);
    }
}
