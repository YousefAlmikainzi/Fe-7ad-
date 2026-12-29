using UnityEditor;
using UnityEngine;

public static class SetupDemoAudio
{
    static AudioClip Clip(string file,bool stream=false)
    {
        string path="Assets/Audio/"+file;
        var importer=(AudioImporter)AssetImporter.GetAtPath(path);
        var settings=importer.defaultSampleSettings;
        settings.loadType=stream?AudioClipLoadType.Streaming:AudioClipLoadType.DecompressOnLoad;
        settings.preloadAudioData=!stream;
        importer.defaultSampleSettings=settings;
        importer.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<AudioClip>(path) ?? throw new System.Exception(path);
    }

    [MenuItem("Tools/Install demo audio")]
    static void Setup()
    {
        const string path="Assets/Resources/DemoAudio.prefab";
        if(AssetDatabase.LoadAssetAtPath<GameObject>(path))return;
        var root=new GameObject("DemoAudio");
        try
        {
            var audio=root.AddComponent<DemoAudio>();
            audio.day=Clip("Porch%20Swing%20Days%20-%20slower.mp3",true);
            audio.night=Clip("Immersed.mp3",true);
            audio.knocks=Clip("mixkit-knocking-on-a-thick-wooden-door-197.wav");
            audio.door=Clip("mixkit-creaky-door-open-195.wav");
            audio.success=Clip("mixkit-correct-answer-tone-2870.wav");
            audio.failure=Clip("mixkit-wrong-answer-fail-notification-946.wav");
            if(PrefabUtility.SaveAsPrefabAsset(root,path))Debug.Log("Demo audio installed: six clips");
        }
        finally{Object.DestroyImmediate(root);}
    }
}
