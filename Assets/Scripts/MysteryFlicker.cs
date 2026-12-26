using UnityEngine;

public class MysteryFlicker : MonoBehaviour
{
    [SerializeField, Range(0,1)] float strength = .22f;
    [SerializeField] float speed = 5f;
    [SerializeField] Light[] lights;
    [SerializeField] Renderer[] glowing;
    [SerializeField] Color glow = Color.white;
    [SerializeField] float glowIntensity = 2f;

    float[] levels;
    MaterialPropertyBlock block;
    void Awake()
    {
        levels = new float[lights.Length];
        for (int i=0;i<lights.Length;i++) levels[i]=lights[i].intensity;
        block = new MaterialPropertyBlock();
    }
    void Update()
    {
        float t = Time.time * speed;
        float n = Mathf.PerlinNoise(t, .37f);
        float shortDip = Mathf.PerlinNoise(t * 1.67f, 3.23f);
        float factor = 1f - strength * (shortDip < .24f ? 1f : n * .45f);
        for(int i=0;i<lights.Length;i++) lights[i].intensity=levels[i]*factor;
        foreach(var r in glowing) {
            r.GetPropertyBlock(block);
            block.SetColor("_EmissionColor",glow*glowIntensity*factor);
            r.SetPropertyBlock(block);
        }
    }
}
