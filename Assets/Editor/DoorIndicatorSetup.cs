using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.Rendering;

public static class DoorIndicatorSetup
{
    const string Folder = "Assets/RiyadhStreet/";
    [MenuItem("Tools/Set up gate indicator")]
    public static void Setup()
    {
        var scene = EditorSceneManager.GetActiveScene();
        if (scene.name != "RiyadhStreet" || Application.isPlaying) return;
        var obj = GameObject.Find("EnteringPoint1");
        if (!obj || Vector3.Distance(obj.transform.position,new Vector3(-6.717f,.264f,5.979f))>.1f) return;
        var shader = AssetDatabase.LoadAssetAtPath<Shader>(Folder+"DoorIndicator.shader");
        if (!shader || ShaderUtil.ShaderHasError(shader)) throw new System.Exception("Check indicator shader");
        var mesh = new Mesh { name="Open gate marker" };
        var v = new Vector3[16];
        var uv = new Vector2[16];
        var tri = new int[24];
        for(int i=0;i<4;i++)
        {
            var r = Quaternion.Euler(0,i*90,0);
            int j=i*4;
            v[j]=r*new Vector3(-.5f,-.5f,-.5f);
            v[j+1]=r*new Vector3(-.5f,.5f,-.5f);
            v[j+2]=r*new Vector3(.5f,.5f,-.5f);
            v[j+3]=r*new Vector3(.5f,-.5f,-.5f);
            uv[j]=Vector2.zero;uv[j+1]=Vector2.up;uv[j+2]=Vector2.one;uv[j+3]=Vector2.right;
            new[]{j,j+1,j+2,j,j+2,j+3}.CopyTo(tri,6*i);
        }
        mesh.vertices=v;mesh.uv=uv;mesh.triangles=tri;mesh.RecalculateNormals();mesh.RecalculateBounds();
        var mat = new Material(shader);
        AssetDatabase.CreateAsset(mesh,Folder+"GateMarker.asset");
        AssetDatabase.CreateAsset(mat,Folder+"DoorIndicator.mat");
        
        obj.transform.position=new Vector3(-6.7f,1.141f,5.755f);
        obj.transform.localScale=new Vector3(1.45f,2.05f,1.5f);
        obj.GetComponent<MeshFilter>().sharedMesh=mesh;
        var r1=obj.GetComponent<MeshRenderer>();r1.sharedMaterial=mat;
        r1.shadowCastingMode=ShadowCastingMode.Off;r1.receiveShadows=false;
        var box=obj.GetComponent<BoxCollider>();box.center=Vector3.zero;box.size=Vector3.one;box.isTrigger=true;
        Physics.SyncTransforms();
        var p=new Vector3(-6.7f,.116f,5.755f);
        var clear=!Physics.CheckCapsule(p+Vector3.up*.32f,p+Vector3.up*1.4f,.3f,~0,QueryTriggerInteraction.Ignore);
        EditorSceneManager.MarkSceneDirty(scene);AssetDatabase.SaveAssets();
        if(!EditorSceneManager.SaveScene(scene))return;
        var view=SceneView.lastActiveSceneView;
        if(view)view.LookAt(p+Vector3.up,Quaternion.Euler(13,19,0),2.42f,false,true);
        Selection.activeObject=mat;
        Debug.Log($"Gate marker saved. Capsule clear={clear}, trigger={box.isTrigger}, size={box.bounds.size}");
    }
}