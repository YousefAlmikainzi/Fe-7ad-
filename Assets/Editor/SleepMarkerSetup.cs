using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using UnityEngine.Rendering;

public static class SleepMarkerSetup
{
    [MenuItem("Tools/Place sleep marker")]
    static void Place()
    {
        var scene=SceneManager.GetActiveScene();
        if(Application.isPlaying || scene.isDirty) return;
        const string path="Assets/Scenes/yourHouse.unity";
        if(scene.path!=path) scene=EditorSceneManager.OpenScene(path);
        if(GameObject.Find("SleepPoint")) return;
        var bed=GameObject.Find("Bed_King collision").GetComponent<BoxCollider>();
        var mesh=AssetDatabase.LoadAssetAtPath<Mesh>("Assets/RiyadhStreet/GateMarker.asset");
        var mat=AssetDatabase.LoadAssetAtPath<Material>("Assets/RiyadhStreet/DoorIndicator.mat");
        if(!mesh||!mat)return;
        var b=bed.bounds;
        var obj=new GameObject("SleepPoint",typeof(MeshFilter),typeof(MeshRenderer),typeof(BoxCollider));
        obj.transform.SetParent(bed.transform.parent);
        obj.transform.position=new Vector3(b.center.x,b.min.y+.77f,b.center.z+.35f);
        obj.transform.localScale=new Vector3(b.size.x+1.4f,1.5f,b.size.z+.8f);
        obj.GetComponent<MeshFilter>().sharedMesh=mesh;
        var r=obj.GetComponent<MeshRenderer>();
        r.sharedMaterial=mat;r.shadowCastingMode=ShadowCastingMode.Off;r.receiveShadows=false;
        var trigger=obj.GetComponent<BoxCollider>();trigger.isTrigger=true;trigger.size=Vector3.one;trigger.center=Vector3.zero;
        Physics.SyncTransforms();
        var p=new Vector3(b.min.x-.49f,b.min.y,b.center.z+.5f);
        bool clear=trigger.bounds.Contains(p+Vector3.up)&&!Physics.CheckCapsule(p+Vector3.up*.33f,p+Vector3.up*1.4f,.3f,~0,QueryTriggerInteraction.Ignore);
        EditorSceneManager.MarkSceneDirty(scene);
        if(EditorSceneManager.SaveScene(scene))Debug.Log("Daytime SleepPoint saved. Bedside clearance: "+clear);
        SceneView.lastActiveSceneView.LookAt(b.center,Quaternion.Euler(17,145,0),1.98f,false,true);
    }
}
