using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using System.Collections;

public sealed class StreetMenu : MonoBehaviour
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void AtLaunch()
    {
        if (SceneManager.GetActiveScene().name != "RiyadhStreet") return;
        var player = Object.FindFirstObjectByType<PlayerMovement>();
        if (player && player.GetComponentInChildren<CameraLook>())
            player.gameObject.AddComponent<StreetMenu>();
    }

    PlayerMovement move;
    CameraLook look;
    CanvasGroup panel;
    Canvas canvas;
    Texture2D shade;
    Light sun, porch;
    float daylight;
    Renderer marker;
    bool showMarker, leaving;
    readonly Graphic[] labels = new Graphic[2];
    RectTransform pointer;
    int selected;
    Vector2 mousePosition;
    readonly Color gold = new Color(1,.79f,.47f);

    T Element<T>(string label, float x,float y,float w,float h) where T:Graphic
    {
        var item=new GameObject(label,typeof(RectTransform),typeof(T)).GetComponent<T>();
        var r=item.rectTransform;
        r.SetParent(canvas.transform,false);
        r.anchorMin=r.anchorMax=r.pivot=new Vector2(0,.5f);
        r.anchoredPosition=new Vector2(x,y);
        r.sizeDelta=new Vector2(w,h);
        item.raycastTarget=false;
        return item;
    }

    void Start()
    {
        move=GetComponent<PlayerMovement>();
        look=GetComponentInChildren<CameraLook>();
        move.enabled=look.enabled=false;
        Cursor.lockState=CursorLockMode.None;
        Cursor.visible=true;
        marker=GameObject.Find("EnteringPoint1")?.GetComponent<Renderer>();
        if(marker){showMarker=marker.enabled;marker.enabled=false;}
        sun=GameObject.Find("Directional Light")?.GetComponent<Light>();
        if(sun){daylight=sun.intensity;sun.intensity=daylight*.17f;}
        porch=new GameObject("Menu porch glow").AddComponent<Light>();
        porch.type=LightType.Point;
        porch.transform.position=new Vector3(-8.35f,2.43f,6.04f);
        porch.range=3.6f;
        porch.color=new Color(1,.58f,.22f);
        porch.shadows=LightShadows.None;

        canvas=new GameObject("Title screen",typeof(Canvas)).GetComponent<Canvas>();
        canvas.renderMode=RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder=500;
        var scaler=canvas.gameObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution=new Vector2(1600,900);
        scaler.screenMatchMode=CanvasScaler.ScreenMatchMode.Expand;
        panel=canvas.gameObject.AddComponent<CanvasGroup>();

        shade=new Texture2D(256,128,TextureFormat.RGBA32,false);
        shade.wrapMode=TextureWrapMode.Clamp;
        for(int y=0;y<128;y++)
        for(int x=0;x<256;x++){
            float u=x/255f,v=y/127f;
            float a=.97f-.56f*Mathf.SmoothStep(0,1,(u-.08f)/.61f);
            a+=(1-a)*.64f*Mathf.Pow(Mathf.Abs(v-.51f)*2,2)+(1-a)*.4f*Mathf.SmoothStep(0,1,(u-.84f)/.16f);
            shade.SetPixel(x,y,new Color(.023f,.05f,.093f,Mathf.Clamp01(a)));
        }
        shade.Apply(false,true);
        var veil=Element<RawImage>("Dusk",0,0,0,0);
        veil.texture=shade;
        veil.rectTransform.anchorMin=Vector2.zero;
        veil.rectTransform.anchorMax=Vector2.one;
        veil.rectTransform.offsetMin=veil.rectTransform.offsetMax=Vector2.zero;
        var title=Resources.Load<Texture2D>("StreetTitle");
        if(title){
            var logo=Element<RawImage>("Title",143,120,460,287.5f);
            logo.texture=title;
            logo.uvRect=new Rect(0,0,2f/3f,1);
        }
        else{
            var alt=Element<Text>("Title",150,105,620,180);
            alt.font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            alt.fontSize=76;
            alt.color=gold;
            alt.text="Anyone Home?";
        }
        Element<Image>("Rule",150,-52,425,1).color=new Color(1,.8f,.5f,.36f);
        for(int i=0;i<2;i++){
            if(title){
                var option=Element<RawImage>(i==0?"Start":"Quit",180,-121-i*63,256,60);
                option.texture=title;
                option.uvRect=new Rect(2f/3f,(494-i*136)/640f,1f/3f,120/640f);
                labels[i]=option;
                continue;
            }
            var label=Element<Text>(i==0?"Start":"Quit",187,-121-i*63,290,60);
            label.font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            label.alignment=TextAnchor.MiddleLeft;
            labels[i]=label;
            label.fontSize=24;
            label.fontStyle=FontStyle.Bold;
            label.text=i==0?"S T A R T   G A M E":"Q U I T";
        }
        var pip=Element<Image>("Selection",153,-121,11,11);
        pip.color=gold;
        pointer=pip.rectTransform;
        pointer.pivot=new Vector2(.5f,.5f);
        pointer.localRotation=Quaternion.Euler(0,0,45);
        Select(0);
        if(Mouse.current!=null)mousePosition=Mouse.current.position.ReadValue();
    }

    void Select(int i)
    {
        selected=i;
        pointer.anchoredPosition=new Vector2(156,-121-i*63);
        for(int j=0;j<2;j++)labels[j].color=i==j?Color.white:new Color(.68f,.72f,.78f);
    }

    void Update()
    {
        if(leaving)return;
        porch.intensity=2.3f+.23f*Mathf.Sin(Time.unscaledTime*1.45f);
        var k=Keyboard.current;
        var m=Mouse.current;
        bool confirm=false;
        if(m!=null){
            var p=m.position.ReadValue();
            bool click=m.leftButton.wasPressedThisFrame;
            if(click||p!=mousePosition){
                for(int i=0;i<2;i++)
                    if(RectTransformUtility.RectangleContainsScreenPoint(labels[i].rectTransform,p)){
                        Select(i);
                        confirm=click;
                    }
                mousePosition=p;
            }
        }
        if(k!=null){
            if(k.upArrowKey.wasPressedThisFrame||k.downArrowKey.wasPressedThisFrame||
               k.wKey.wasPressedThisFrame||k.sKey.wasPressedThisFrame)Select(1-selected);
            confirm|=k.enterKey.wasPressedThisFrame||k.spaceKey.wasPressedThisFrame;
        }
        if(!confirm)return;
        if(selected==0)StartCoroutine(Begin());
        else{
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying=false;
#else
            Application.Quit();
#endif
        }
    }

    IEnumerator Begin()
    {
        leaving=true;
        Cursor.lockState=CursorLockMode.Locked;
        Cursor.visible=false;
        float start=Time.unscaledTime;
        while(Time.unscaledTime-start<.7f){
            float t=Mathf.SmoothStep(0,1,(Time.unscaledTime-start)/.7f);
            panel.alpha=1-t;
            if(sun)sun.intensity=daylight*Mathf.Lerp(.17f,1,t);
            porch.intensity=2.3f*(1-t);
            yield return null;
        }
        if(sun)sun.intensity=daylight;
        if(marker)marker.enabled=showMarker;
        move.enabled=look.enabled=true;
        Destroy(porch.gameObject);
        Destroy(canvas.gameObject);
        Destroy(shade);
        Destroy(this);
    }
}
