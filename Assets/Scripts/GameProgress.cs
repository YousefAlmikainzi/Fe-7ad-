using UnityEngine;
using UnityEngine.SceneManagement;

public static class GameProgress
{
    public static Texture2D Ending { get; set; }
    public static string NightStreet { get; private set; } = "RiyadhStreetNight1";

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Initialize()
    {
        NightStreet = "RiyadhStreetNight1";
        Ending = null;
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    // Read the editor's starting scene even when it was restored additively.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void ReadStartingScene()
    {
        RecordStreet(SceneManager.GetActiveScene());
    }

    static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (mode == LoadSceneMode.Single) RecordStreet(scene);
    }

    static void RecordStreet(Scene scene)
    {

        // Preserve the outcome through both shared house interiors.
        switch (scene.name)
        {
            case "RiyadhStreet":
                if (Ending)
                {
                    Ending = null;
                    Object.FindFirstObjectByType<PlayerMovement>().gameObject.AddComponent<StreetMenu>();
                }
                NightStreet = "RiyadhStreetNight1";
                break;
            case "RiyadhStreetGood1":
            case "RiyadhStreetNight2Good":
                NightStreet = "RiyadhStreetNight2Good";
                break;
            case "RiyadhStreetBad1":
            case "RiyadhStreetNight2Bad":
                NightStreet = "RiyadhStreetNight2Bad";
                break;
        }
    }
}
