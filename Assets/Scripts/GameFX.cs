using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

// Visual effects: post processing, particle bursts and camera shake.
public class GameFX : MonoBehaviour
{
    public static GameFX Instance { get; private set; }

    Camera cam;
    Vector3 camBasePos;
    float shakeAmount;

    ParticleSystem sparks;
    ParticleSystem dust;

    Volume volume;
    Bloom bloom;
    ChromaticAberration chroma;
    Vignette vignette;
    LensDistortion lens;
    float chromaPulse;
    float lensPulse;
    float baseBloom = 1.5f;

    public static GameFX Create(Camera camera, bool withDust)
    {
        GameObject go = new GameObject("GameFX");
        GameFX fx = go.AddComponent<GameFX>();
        fx.Setup(camera, withDust);
        return fx;
    }

    void Setup(Camera camera, bool withDust)
    {
        Instance = this;
        cam = camera;
        camBasePos = cam.transform.position;

        // Make sure the camera draws post processing.
        UniversalAdditionalCameraData camData = cam.GetUniversalAdditionalCameraData();
        camData.renderPostProcessing = true;
        camData.antialiasing = AntialiasingMode.FastApproximateAntialiasing;
        cam.allowHDR = true;

        SetupPostProcessing();
        sparks = CreateSparkSystem();
        if (withDust) dust = CreateDustSystem();
    }

    // The scene has a global Volume using the GamePostProfile asset (made by ProjectSetup).
    // Here we grab its effects so hits and level ups can animate them.
    void SetupPostProcessing()
    {
        volume = FindAnyObjectByType<Volume>();
        if (volume == null)
        {
            Debug.LogWarning("No post processing Volume in the scene.");
            return;
        }

        VolumeProfile profile = volume.profile; // runtime copy, safe to change
        profile.TryGet(out bloom);
        profile.TryGet(out chroma);
        profile.TryGet(out vignette);
        profile.TryGet(out lens);
        if (bloom != null) baseBloom = bloom.intensity.value;
    }

    void Update()
    {
        // Camera shake that fades out. Uses unscaled time so it still settles during slow motion.
        if (shakeAmount > 0.001f)
        {
            Vector2 r = Random.insideUnitCircle * shakeAmount;
            cam.transform.position = camBasePos + new Vector3(r.x, 0f, r.y);
            shakeAmount = Mathf.MoveTowards(shakeAmount, 0f, Time.unscaledDeltaTime * 2.5f);
        }
        else
        {
            cam.transform.position = camBasePos;
        }

        chromaPulse = Mathf.MoveTowards(chromaPulse, 0f, Time.unscaledDeltaTime * 2f);
        lensPulse = Mathf.MoveTowards(lensPulse, 0f, Time.unscaledDeltaTime * 1.5f);
        if (chroma != null) chroma.intensity.value = 0.1f + chromaPulse;
        if (lens != null) lens.intensity.value = -lensPulse * 0.35f;
        if (bloom != null) bloom.intensity.value = Mathf.MoveTowards(bloom.intensity.value, baseBloom, Time.unscaledDeltaTime * 3f);
    }

    public void Shake(float amount)
    {
        shakeAmount = Mathf.Max(shakeAmount, amount);
    }

    // Big hit effect: shake, color split, lens warp.
    public void HitPulse()
    {
        Shake(0.6f);
        chromaPulse = 0.9f;
        lensPulse = 1f;
    }

    public void BloomFlash(float amount)
    {
        if (bloom != null) bloom.intensity.value = baseBloom + amount;
    }

    // Sparks flying out in every direction.
    public void Burst(Vector3 position, Color color, int count, float speed)
    {
        ParticleSystem.EmitParams p = new ParticleSystem.EmitParams();
        for (int i = 0; i < count; i++)
        {
            Vector2 dir = Random.insideUnitCircle.normalized;
            p.position = position + Vector3.up * 0.3f;
            p.velocity = new Vector3(dir.x, Random.Range(0.1f, 0.6f), dir.y) * speed * Random.Range(0.4f, 1f);
            p.startColor = color;
            p.startSize = Random.Range(0.08f, 0.22f);
            p.startLifetime = Random.Range(0.35f, 0.8f);
            sparks.Emit(p, 1);
        }
    }

    // A ring of sparks moving outward, used when switching color.
    public void Ring(Vector3 position, Color color, int count, float speed)
    {
        ParticleSystem.EmitParams p = new ParticleSystem.EmitParams();
        for (int i = 0; i < count; i++)
        {
            float a = i / (float)count * Mathf.PI * 2f;
            Vector3 dir = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
            p.position = position + Vector3.up * 0.2f + dir * 0.4f;
            p.velocity = dir * speed;
            p.startColor = color;
            p.startSize = 0.14f;
            p.startLifetime = 0.35f;
            sparks.Emit(p, 1);
        }
    }

    ParticleSystem CreateSparkSystem()
    {
        GameObject go = new GameObject("Sparks");
        go.transform.SetParent(transform);
        ParticleSystem ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        var main = ps.main;
        main.loop = false;
        main.playOnAwake = false;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.maxParticles = 2000;
        main.gravityModifier = 0.6f;

        var emission = ps.emission;
        emission.enabled = false;
        var shape = ps.shape;
        shape.enabled = false;

        var size = ps.sizeOverLifetime;
        size.enabled = true;
        size.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 1f), new Keyframe(1f, 0f)));

        var drag = ps.limitVelocityOverLifetime;
        drag.enabled = true;
        drag.drag = 2.5f;

        ParticleSystemRenderer r = go.GetComponent<ParticleSystemRenderer>();
        r.sharedMaterial = GameAssets.Particle;
        r.renderMode = ParticleSystemRenderMode.Billboard;

        ps.Play();
        return ps;
    }

    // Slow floating specks of light over the whole arena, for atmosphere.
    ParticleSystem CreateDustSystem()
    {
        GameObject go = new GameObject("Dust");
        go.transform.SetParent(transform);
        go.transform.position = new Vector3(0f, 1.5f, 0f);
        ParticleSystem ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        var main = ps.main;
        main.loop = true;
        main.startLifetime = 8f;
        main.startSpeed = 0.15f;
        main.startSize = new ParticleSystem.MinMaxCurve(0.04f, 0.1f);
        main.startColor = new Color(0.6f, 0.75f, 1f, 0.5f);
        main.maxParticles = 300;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.prewarm = true;

        var emission = ps.emission;
        emission.rateOverTime = 25f;

        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Box;
        shape.scale = new Vector3(26f, 2f, 22f);

        var color = ps.colorOverLifetime;
        color.enabled = true;
        Gradient g = new Gradient();
        g.SetKeys(
            new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
            new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.3f), new GradientAlphaKey(1f, 0.7f), new GradientAlphaKey(0f, 1f) });
        color.color = g;

        ParticleSystemRenderer r = go.GetComponent<ParticleSystemRenderer>();
        r.sharedMaterial = GameAssets.Particle;

        ps.Play();
        return ps;
    }
}
