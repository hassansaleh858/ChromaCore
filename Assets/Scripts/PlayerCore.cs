using UnityEngine;
using UnityEngine.InputSystem;

// The CORE: the cube the player controls.
// WASD (or arrow keys) moves it around the arena, SPACE cycles its color.
public class PlayerCore : MonoBehaviour
{
    public float moveSpeed = 8f;
    public float acceleration = 60f;
    public float radius = 0.5f;
    public float invulnerableTime = 1f;

    public ChromaColor CurrentColor { get; private set; }
    public bool IsInvulnerable { get { return invulnerableTimer > 0f; } }

    // Turned off while paused or after game over so no inputs get through.
    public bool InputEnabled = true;

    // Used only when recording the gameplay GIF: a simple bot drives the CORE.
    [System.NonSerialized] public AutoPilot autoPilot;

    float arenaHalfSize;
    Vector3 velocity;
    float invulnerableTimer;
    float squash;

    Transform body;
    Material bodyMaterial;
    Transform innerCube;
    Material innerMaterial;
    Light glowLight;
    TrailRenderer trail;

    public static PlayerCore Create(float arenaHalfSize)
    {
        GameObject go = new GameObject("CORE");
        PlayerCore core = go.AddComponent<PlayerCore>();
        core.Build(arenaHalfSize);
        return core;
    }

    void Build(float arenaHalf)
    {
        arenaHalfSize = arenaHalf;
        transform.position = new Vector3(0f, 0.5f, 0f);

        // Outer glowing cube
        GameObject outer = GameAssets.GlowPrimitive(PrimitiveType.Cube, "Body", Color.white, transform);
        outer.transform.localScale = Vector3.one * 0.9f;
        body = outer.transform;
        bodyMaterial = outer.GetComponent<MeshRenderer>().sharedMaterial;

        // Smaller, brighter cube inside that spins the other way
        GameObject inner = GameAssets.GlowPrimitive(PrimitiveType.Cube, "Inner", Color.white, transform);
        inner.transform.localScale = Vector3.one * 0.45f;
        inner.transform.localPosition = Vector3.up * 0.35f;
        innerCube = inner.transform;
        innerMaterial = inner.GetComponent<MeshRenderer>().sharedMaterial;

        // Colored light that lights up the floor around the CORE
        GameObject lightGo = new GameObject("CoreLight");
        lightGo.transform.SetParent(transform, false);
        lightGo.transform.localPosition = Vector3.up * 1.2f;
        glowLight = lightGo.AddComponent<Light>();
        glowLight.type = LightType.Point;
        glowLight.range = 8f;
        glowLight.intensity = 14f;

        trail = GameAssets.AddTrail(gameObject, Color.white, 0.6f, 0.25f);

        CurrentColor = ChromaColor.Red;
        ApplyColor();
    }

    void Update()
    {
        Vector2 input = Vector2.zero;
        bool switchPressed = false;

        if (InputEnabled)
        {
            if (autoPilot != null)
            {
                input = autoPilot.GetMove();
                switchPressed = autoPilot.WantsSwitch();
            }
            else if (Keyboard.current != null)
            {
                Keyboard k = Keyboard.current;
                if (k.wKey.isPressed || k.upArrowKey.isPressed) input.y += 1f;
                if (k.sKey.isPressed || k.downArrowKey.isPressed) input.y -= 1f;
                if (k.dKey.isPressed || k.rightArrowKey.isPressed) input.x += 1f;
                if (k.aKey.isPressed || k.leftArrowKey.isPressed) input.x -= 1f;
                switchPressed = k.spaceKey.wasPressedThisFrame;
            }
        }

        if (input.sqrMagnitude > 1f) input.Normalize();

        // Smooth movement
        Vector3 targetVelocity = new Vector3(input.x, 0f, input.y) * moveSpeed;
        velocity = Vector3.MoveTowards(velocity, targetVelocity, acceleration * Time.deltaTime);
        Vector3 pos = transform.position + velocity * Time.deltaTime;

        // Stay inside the arena walls
        float limit = arenaHalfSize - radius - 0.2f;
        pos.x = Mathf.Clamp(pos.x, -limit, limit);
        pos.z = Mathf.Clamp(pos.z, -limit, limit);
        transform.position = pos;

        if (switchPressed) SwitchColor();

        AnimateBody();
    }

    void AnimateBody()
    {
        // Spin and lean in the direction of movement
        body.Rotate(0f, 90f * Time.deltaTime, 0f, Space.World);
        innerCube.Rotate(45f * Time.deltaTime, -150f * Time.deltaTime, 0f, Space.Self);

        // Squash after switching color
        squash = Mathf.MoveTowards(squash, 0f, Time.deltaTime * 5f);
        float s = 0.9f * (1f + squash * 0.35f);
        body.localScale = new Vector3(s, 0.9f * (1f - squash * 0.3f), s);

        // Flicker while invulnerable
        if (invulnerableTimer > 0f)
        {
            invulnerableTimer -= Time.deltaTime;
            bool visible = Mathf.Repeat(invulnerableTimer * 14f, 1f) > 0.5f;
            body.gameObject.SetActive(visible || invulnerableTimer <= 0f);
            innerCube.gameObject.SetActive(visible || invulnerableTimer <= 0f);
        }
    }

    public void SwitchColor()
    {
        CurrentColor = Palette.Next(CurrentColor);
        ApplyColor();
        squash = 1f;

        if (GameFX.Instance != null) GameFX.Instance.Ring(transform.position, Palette.Glow(CurrentColor, 3f), 24, 6f);
        if (AudioManager.Instance != null) AudioManager.Instance.PlaySwitch();
        if (GameManager.Instance != null) GameManager.Instance.OnPlayerSwitchedColor(CurrentColor);
    }

    void ApplyColor()
    {
        Color c = Palette.Get(CurrentColor);
        GameAssets.SetGlow(bodyMaterial, c * 1.5f);
        GameAssets.SetGlow(innerMaterial, Color.Lerp(c, Color.white, 0.15f) * 2.6f);
        glowLight.color = c;
        GameAssets.SetTrailColor(trail, c * 3f);
    }

    public void TakeHit()
    {
        invulnerableTimer = invulnerableTime;
    }

    public void SetVisible(bool visible)
    {
        body.gameObject.SetActive(visible);
        innerCube.gameObject.SetActive(visible);
        glowLight.enabled = visible;
        trail.emitting = visible;
    }
}
