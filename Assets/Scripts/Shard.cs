using UnityEngine;

// A SHARD: a colored triangle that flies in a straight line toward
// where the CORE was when it spawned.
public class Shard : MonoBehaviour
{
    public ChromaColor Color { get; private set; }
    public Vector3 Direction { get; private set; }
    public float Speed { get; private set; }
    public float radius = 0.38f;

    float despawnDistance;
    Transform model;
    bool checkCollision;
    float wobbleOffset;

    public static Shard Spawn(ChromaColor color, Vector3 start, Vector3 target, float speed, float despawnDistance, bool checkCollision = true)
    {
        GameObject go = new GameObject("SHARD_" + color);
        Shard s = go.AddComponent<Shard>();
        s.Init(color, start, target, speed, despawnDistance, checkCollision);
        return s;
    }

    void Init(ChromaColor color, Vector3 start, Vector3 target, float speed, float despawn, bool collide)
    {
        Color = color;
        Speed = speed;
        despawnDistance = despawn;
        checkCollision = collide;
        wobbleOffset = Random.Range(0f, 10f);

        start.y = 0.35f;
        target.y = 0.35f;
        transform.position = start;
        Direction = (target - start).normalized;
        transform.rotation = Quaternion.LookRotation(Direction, Vector3.up);

        GameObject m = new GameObject("Model");
        m.transform.SetParent(transform, false);
        m.transform.localScale = Vector3.one * 1.1f;
        m.AddComponent<MeshFilter>().sharedMesh = GameAssets.Triangle;
        MeshRenderer r = m.AddComponent<MeshRenderer>();
        r.sharedMaterial = GameAssets.NewGlow(Palette.Glow(color, 3f));
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        model = m.transform;

        GameAssets.AddTrail(gameObject, Palette.Glow(color, 2.5f), 0.35f, 0.18f);
    }

    void Update()
    {
        transform.position += Direction * Speed * Time.deltaTime;

        // A little wobble so they feel alive
        model.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(Time.time * 12f + wobbleOffset) * 12f);

        // Gone once it has flown past the arena
        Vector3 p = transform.position;
        if (Mathf.Abs(p.x) > despawnDistance || Mathf.Abs(p.z) > despawnDistance)
        {
            Destroy(gameObject);
            return;
        }

        if (checkCollision && GameManager.Instance != null)
        {
            PlayerCore core = GameManager.Instance.Player;
            if (core != null)
            {
                Vector3 d = core.transform.position - p;
                d.y = 0f;
                float touch = core.radius + radius;
                if (d.sqrMagnitude < touch * touch)
                {
                    GameManager.Instance.OnShardTouched(this);
                }
            }
        }
    }
}
