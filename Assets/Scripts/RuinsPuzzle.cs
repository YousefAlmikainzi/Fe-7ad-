using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using System.Collections.Generic;

public class RuinsPuzzle : MonoBehaviour
{
    [SerializeField, Min(1)] int startingLives = 3;
    [SerializeField, Min(1)] float puzzleSeconds = 60;
    [SerializeField, Range(0, 15)] float lightRange = 5f; // CHANGED: how far the lights reach (was about 2.2)
    [SerializeField, Range(0, 10)] float lightBrightness = 2.5f; // CHANGED: 1 = old brightness
    public Texture2D hero, tiles, ruins;
    public Rigidbody player;
    public Transform screen;
    const float Speed = 212, Gravity = 960, Jump = 510, Stride = 550;
    const int Count = 8;
    struct Ledge { public float x, y, end, spike; }
    Ledge[] map = new Ledge[Count];
    List<RawImage> hearts = new();
    RectTransform world;
    RawImage avatar, fade;
    Text clock, notice, prompt;
    Canvas hud;
    [SerializeField] GameObject puzzleIndicator;
    Light[] lamps = System.Array.Empty<Light>();
    bool inside, active, ending, won, grounded;
    float x, y, vy, scroll, left, buffer, grace, message, elapsed, finish, respawn;
    int lives, face = 1;
    static readonly Color Mint = new Color(.33f, 1, .82f);
    static readonly Color Gold = new Color(1, .76f, .28f);
    static Rect Crop(int l, int t, int r, int b) => new Rect(l / 1254f, 1 - b / 1254f, (r - l) / 1254f, (b - t) / 1254f);
    Rect[] poses = { Crop(217, 93, 429, 559), Crop(800, 97, 1063, 560), Crop(176, 722, 449, 1186), Crop(786, 694, 1093, 1109) };
    Rect stone = Crop(104, 111, 574, 581), thorn = Crop(668, 147, 1136, 583), portal = Crop(138, 675, 547, 1141), heart = Crop(668, 723, 1137, 1140);
    T Ui<T>(Transform parent, string title, float px, float py, float w, float h) where T : Graphic
    {
        var g = new GameObject(title, typeof(RectTransform), typeof(CanvasRenderer)).AddComponent<T>();
        var rt = g.rectTransform; rt.SetParent(parent, false); rt.anchorMin = rt.anchorMax = rt.pivot = Vector2.zero;
        rt.sizeDelta = new Vector2(w, h); rt.anchoredPosition = new Vector2(px, py); g.raycastTarget = false; return g;
    }
    RawImage Pic(Transform p, float a, float b, float w, float h, Texture tex = null, Rect? uv = null, Color? color = null)
    {
        var g = Ui<RawImage>(p, "Art", a, b, w, h); g.texture = tex; g.uvRect = uv ?? new Rect(0, 0, 1, 1); g.color = color ?? Color.white; return g;
    }
    Text Label(Transform p, string s, float a, float b, float w, int size)
    {
        var t = Ui<Text>(p, "Label", a, b, w, 42); t.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"); t.fontSize = size; t.alignment = TextAnchor.MiddleCenter; t.text = s;
        t.gameObject.AddComponent<Shadow>().effectDistance = new Vector2(1, -2); return t;
    }
    void Start()
    {
        hud = new GameObject("Ruins HUD", typeof(Canvas)).GetComponent<Canvas>(); hud.renderMode = RenderMode.ScreenSpaceOverlay; hud.sortingOrder = 310;
        var scaler = hud.gameObject.AddComponent<CanvasScaler>(); scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; scaler.referenceResolution = new Vector2(1280, 720); scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
        prompt = Label(hud.transform, "[ SPACE ]   Play", 0, 70, 340, 23); prompt.rectTransform.anchorMin = prompt.rectTransform.anchorMax = new Vector2(.5f, 0); prompt.rectTransform.pivot = new Vector2(.5f, 0); prompt.enabled = false;
        if (puzzleIndicator) return;
        Vector3[] path = { new(-.79f, 4.12f, 9.84f), screen.position + new Vector3(0, .45f, .54f) };
        lamps = new Light[path.Length];
        for (int i = 0; i < path.Length; i++)
        {
            var lamp = new GameObject("Guide light " + (i + 1)).AddComponent<Light>();
            lamps[i] = lamp; lamp.transform.SetParent(transform); lamp.transform.position = path[i];
            lamp.type = LightType.Point; lamp.shadows = LightShadows.None; // CHANGED: range is now set in Update
            lamp.color = Color.Lerp(new Color(.46f, .81f, 1f), Mint, i / (path.Length - 1f)); lamp.intensity = 0f;
        }
    }
    void OnTriggerEnter(Collider c) { if (c.attachedRigidbody == player) inside = true; }
    void OnTriggerExit(Collider c) { if (c.attachedRigidbody == player) inside = false; }
    void Enter()
    {
        if (puzzleIndicator) puzzleIndicator.SetActive(false);
        DemoAudio.BeginPuzzle();
        active = true; foreach (var lamp in lamps) lamp.enabled = false; prompt.enabled = false;
        player.GetComponent<PlayerMovement>().enabled = false; player.GetComponentInChildren<CameraLook>().enabled = false;
        player.linearVelocity = Vector3.zero; player.isKinematic = true;
        var shade = Pic(hud.transform, 0, 0, 0, 0, null, null, new Color(0, 0, 0, .79f)); Stretch(shade);
        var box = Pic(hud.transform, 0, 0, 1148, 648, null, null, new Color(.28f, .42f, .52f)).rectTransform;
        box.anchorMin = box.anchorMax = box.pivot = Vector2.one * .5f; box.anchoredPosition = Vector2.zero;
        var panel = Pic(box, 2, 2, 1144, 644, ruins); panel.gameObject.AddComponent<RectMask2D>();
        world = new GameObject("Level", typeof(RectTransform)).GetComponent<RectTransform>(); world.SetParent(panel.transform, false); world.anchorMin = world.anchorMax = world.pivot = Vector2.zero;
        Build();
        avatar = Pic(world, 0, 0, 32, 70, hero, poses[0]); avatar.rectTransform.pivot = new Vector2(.5f, 0);
        Pic(panel.transform, 0, 588, 1144, 56, null, null, new Color(.025f, .05f, .1f, .93f));
        lives = startingLives; left = puzzleSeconds;
        float pitch = Mathf.Min(38, 370f / lives);
        for (int i = 0; i < lives; i++) hearts.Add(Pic(panel.transform, 20 + pitch * i, 617 - pitch * .36f, pitch * .81f, pitch * .72f, tiles, heart));
        clock = Label(panel.transform, "", 978, 595, 153, 29);
        Label(panel.transform, "A / D    Move       SPACE    Jump", 377, 596, 390, 19);
        notice = Label(panel.transform, "Reach the golden door", 172, 511, 800, 25); message = 4;
        fade = Pic(hud.transform, 0, 0, 0, 0, null, null, Color.clear); Stretch(fade); ResetHero();
    }
    void Stretch(RawImage img) { var r = img.rectTransform; r.anchorMax = Vector2.one; r.offsetMin = r.offsetMax = Vector2.zero; }
    void Build()
    {
        int[] levels = { 0, 0, 1, 2, 1, 2, 3, 2, 1, 0, 1, 2, 3, 4, 3, 2, 1, 2, 1, 0 };
        for (int i = 0; i < Count; i++)
        {
            float a = Stride * i, h = 135 + levels[i % 20] * 48, gap = 76 + ((i * 7) % 4) * 9 + (i / 20) * 9;
            float end = a + Stride - gap;
            bool danger = i > 1 && i < Count - 1 && (i % 3 == 0 || i % 5 == 2);
            map[i] = new Ledge { x = a, y = h, end = end, spike = danger ? a + 220 : -1 };
            Pic(world, a, h - 85, end - a, 21, null, null, new Color(.13f, .17f, .24f));
            for (int k = 0; k < 7; k++) Pic(world, a + k * (end - a) / 7, h - 65, (end - a) / 7 + .3f, 65, tiles, stone);
            if (danger) Pic(world, a + 198, h, 44, 43, tiles, thorn);
            if (i == Count - 1) { finish = a + 325; Pic(world, finish - 47, h, 94, 114, tiles, portal); }
        }
    }
    void ResetHero()
    {
        var l = map[0]; x = l.x + 100; y = l.y; vy = 0; grounded = true; face = 1; buffer = 0; grace = .11f; scroll = x - 230;
    }
    void Finish(bool success)
    {
        DemoAudio.Result(success);
        ending = true; won = success; elapsed = 0; notice.enabled = true; notice.text = success ? "Door reached" : left <= 0 ? "Time up" : "No lives left"; notice.color = success ? Mint : Gold;
    }
    void Hurt()
    {
        hearts[--lives].color = new Color(.3f, .32f, .4f, .5f);
        if (lives == 0) { Finish(false); return; }
        ResetHero(); respawn = .45f; message = 1.25f; notice.text = "Try again"; notice.color = Color.white;
    }
    void Step(float dt, int dir)
    {
        if (grounded) grace = .11f; else grace -= dt;
        if (buffer > 0 && grace > 0) { vy = Jump; grace = buffer = 0; grounded = false; }
        buffer -= dt;
        x = Mathf.Clamp(x + dir * Speed * dt, 14, map[Count - 1].end - 14);
        float old = y; vy -= Gravity * dt; y += vy * dt; grounded = false;
        int index = Mathf.Clamp((int)((x + 10) / Stride), 0, Count - 1);
        var p = map[index];
        if (x >= p.x - 10 && x <= p.end + 10 && old >= p.y && y <= p.y && vy <= 0) { y = p.y; vy = 0; grounded = true; }
        if (y < -80 || (p.spike > 0 && Mathf.Abs(x - p.spike) < 25 && y < p.y + 35 && y + 65 > p.y)) { Hurt(); return; }
        if (index == Count - 1 && x >= finish - 30 && grounded) Finish(true);
    }
    void Update()
    {
        var kb = Keyboard.current; float dt = Time.unscaledDeltaTime;
        if (!active)
        {
            var pos = player.position + Vector3.up * .75f;
            for (int i = 0; i < lamps.Length; i++)
            {
                var lamp = lamps[i];
                float distance = Vector3.Distance(pos, lamp.transform.position);
                float close = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(6, .75f, distance));
                float progress = i / (lamps.Length - 1f);
                float target = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(2.85f, 3.37f, player.position.y)) * (.24f + close * 1.28f) * (1 + progress * .8f);
                if (i == lamps.Length - 1) target *= 1.55f;
                lamp.range = lightRange * (i == lamps.Length - 1 ? 1.2f : 1f); // CHANGED: bigger light (last one is a bit bigger)
                lamp.intensity = Mathf.Lerp(lamp.intensity, target * lightBrightness, 1 - Mathf.Exp(-5 * dt)); // CHANGED: brighter
            }
            prompt.enabled = inside;
            if (inside && kb != null && kb.spaceKey.wasPressedThisFrame) Enter(); else return;
            dt = 0;
        }
        if (ending)
        {
            elapsed += dt; fade.color = new Color(0, 0, 0, Mathf.SmoothStep(0, 1, (elapsed - .65f) / .65f));
            if (elapsed > 1.35f) { enabled = false; SceneManager.LoadSceneAsync(won ? "yourHouseGood1" : "yourHouseBad1"); }
            return;
        }
        left = Mathf.Max(0, left - dt); int seconds = Mathf.CeilToInt(left);
        clock.text = $"{seconds / 60:00}:{seconds % 60:00}"; if (left < 30) clock.color = Gold;
        if (left <= 0) { Finish(false); return; }
        message -= dt; notice.enabled = message > 0; respawn -= dt;
        int dir = kb == null ? 0 : ((kb.dKey.isPressed || kb.rightArrowKey.isPressed) ? 1 : 0) - ((kb.aKey.isPressed || kb.leftArrowKey.isPressed) ? 1 : 0);
        if (dt > 0 && kb != null && kb.spaceKey.wasPressedThisFrame && respawn <= 0) buffer = .13f;
        if (dir != 0) face = dir;
        for (float t = Mathf.Min(dt, .2f); t > 0 && respawn <= 0 && !ending; t -= 1f / 120) Step(Mathf.Min(t, 1f / 120), dir);
        scroll = Mathf.Clamp(x - 310, 0, map[Count - 1].end - 1144); world.anchoredPosition = new Vector2(-scroll, 0);
        int frame = !grounded ? 3 : dir == 0 ? 0 : ((int)(x / 32) % 2 == 0 ? 1 : 2);
        avatar.uvRect = poses[frame]; avatar.rectTransform.anchoredPosition = new Vector2(x, y); avatar.rectTransform.sizeDelta = new Vector2(frame == 0 ? 32 : frame == 3 ? 46 : 40, frame == 3 ? 62 : 70);
        avatar.rectTransform.localScale = new Vector3(face, 1, 1);
    }
}
