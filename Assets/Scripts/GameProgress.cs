using UnityEngine;
using UnityEngine.SceneManagement;

public static class GameProgress
{
    public static string NightStreet { get; private set; } = "RiyadhStreetNight1";

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Initialize()
    {
        NightStreet = "RiyadhStreetNight1";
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
                NightStreet = "RiyadhStreetNight1";
                break;
            case "RiyadhStreetGood1":
                NightStreet = "RiyadhStreetNight2Good";
                break;
            case "RiyadhStreetBad1":
                NightStreet = "RiyadhStreetNight2Bad";
                break;
        }
    }
}
