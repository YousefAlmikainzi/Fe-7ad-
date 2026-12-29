using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using System.Linq;

public static class SetupKnock
{
    [MenuItem("Tools/Install Knock Puzzle")]
    static void Install()
    {
        var scene = SceneManager.GetSceneByName("NeighborHouse2");
        bool temporary = !scene.isLoaded;
        if (temporary) scene = EditorSceneManager.OpenScene("Assets/Scenes/NeighborHouse2.unity",OpenSceneMode.Additive);
        if (scene.isDirty) throw new System.Exception("Save NeighborHouse2 first");
        try
        {
            var objects = scene.GetRootGameObjects().SelectMany(o => o.GetComponentsInChildren<Transform>(true)).ToArray();
            var area = objects.Single(t=>t.name=="Laptop puzzle area").gameObject;
            var puzzle = area.GetComponent<KnockPuzzle>() ?? area.AddComponent<KnockPuzzle>();
            puzzle.marker = objects.Single(t=>t.name=="Laptop diamond").gameObject;
            puzzle.windows = Art("2DAssets/Four Dark Windows at Midnight-5");
            puzzle.pane = Art("2DAssets/Luminous amber pixel window pane-7");
            puzzle.people = Art("2DAssets/Three Saudi silhouette game sprites-6");
            puzzle.bothSaved = Art("Endings/A Morning Welcome in Riyadh-3");
            puzzle.firstSaved = Art("Endings/Riyadh Villa Beside a Vast Sinkhole-2");
            puzzle.secondSaved = Art("Endings/One Villa, One Gaping Sinkhole-4");
            puzzle.neitherSaved = Art("Endings/Mysterious underground pixel ruins-3");
            EditorSceneManager.MarkSceneDirty(scene);
            if (EditorSceneManager.SaveScene(scene)) Debug.Log("Knock installed with seven images");
        }
        finally { if (temporary) EditorSceneManager.CloseScene(scene,true); }
    }

    static Texture2D Art(string path) => AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/"+path+".png") ?? throw new System.Exception(path);
}
