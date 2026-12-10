using UnityEngine;

// The square arena: a grid floor surrounded by four glowing walls.
// The walls slowly take on the CORE's current color.
public class Arena : MonoBehaviour
{
    public const float HalfSize = 9f;

    Material[] wallMaterials;
    Material[] cornerMaterials;
    Color currentTint = Color.white;
    Color targetTint = Color.white;

    public static Arena Build()
    {
        GameObject go = new GameObject("Arena");
        Arena arena = go.AddComponent<Arena>();
        arena.Create();
        return arena;
    }

    void Create()
    {
        float size = HalfSize * 2f;

        // Floor
        GameObject floor = GameObject.CreatePrimitive(PrimitiveType.Quad);
        floor.name = "Floor";
        Destroy(floor.GetComponent<Collider>());
        floor.transform.SetParent(transform);
        floor.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
        floor.transform.localScale = new Vector3(size, size, 1f);
        floor.GetComponent<MeshRenderer>().sharedMaterial = GameAssets.Floor;

        // Dark ground outside the arena so the edges read clearly
        GameObject outside = GameObject.CreatePrimitive(PrimitiveType.Quad);
        outside.name = "Outside";
        Destroy(outside.GetComponent<Collider>());
        outside.transform.SetParent(transform);
        outside.transform.position = new Vector3(0f, -0.02f, 0f);
        outside.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
        outside.transform.localScale = new Vector3(80f, 80f, 1f);
        Material dark = GameAssets.NewGlow(new Color(0.012f, 0.012f, 0.03f));
        outside.GetComponent<MeshRenderer>().sharedMaterial = dark;

        // Walls
        wallMaterials = new Material[4];
        float t = 0.22f;
        float h = 0.35f;
        Vector3[] positions =
        {
            new Vector3(0f, h / 2f, HalfSize),
            new Vector3(0f, h / 2f, -HalfSize),
            new Vector3(HalfSize, h / 2f, 0f),
            new Vector3(-HalfSize, h / 2f, 0f)
        };
        Vector3[] scales =
        {
            new Vector3(size, h, t),
            new Vector3(size, h, t),
            new Vector3(t, h, size),
            new Vector3(t, h, size)
        };
        for (int i = 0; i < 4; i++)
        {
            GameObject wall = GameAssets.GlowPrimitive(PrimitiveType.Cube, "Wall" + i, Color.white, transform);
            wall.transform.position = positions[i];
            wall.transform.localScale = scales[i];
            wallMaterials[i] = wall.GetComponent<MeshRenderer>().sharedMaterial;
        }

        // Bright corner posts
        cornerMaterials = new Material[4];
        int c = 0;
        for (int x = -1; x <= 1; x += 2)
        {
            for (int z = -1; z <= 1; z += 2)
            {
                GameObject post = GameAssets.GlowPrimitive(PrimitiveType.Cube, "Corner", Color.white, transform);
                post.transform.position = new Vector3(x * HalfSize, 0.3f, z * HalfSize);
                post.transform.localScale = new Vector3(0.5f, 0.6f, 0.5f);
                cornerMaterials[c++] = post.GetComponent<MeshRenderer>().sharedMaterial;
            }
        }

        ApplyTint(Color.white);
    }

    public void SetTint(Color c)
    {
        targetTint = c;
    }

    void Update()
    {
        currentTint = Color.Lerp(currentTint, targetTint, Time.unscaledDeltaTime * 4f);
        ApplyTint(currentTint);
    }

    void ApplyTint(Color c)
    {
        Color wall = Color.Lerp(Color.white, c, 0.7f) * 1.6f;
        Color corner = Color.Lerp(Color.white, c, 0.5f) * 4f;
        foreach (Material m in wallMaterials) GameAssets.SetGlow(m, wall);
        foreach (Material m in cornerMaterials) GameAssets.SetGlow(m, corner);
    }

    // A random point on the inside edge of the arena (where SHARDS appear).
    public static Vector3 RandomEdgePoint()
    {
        float edge = HalfSize - 0.4f;
        float along = Random.Range(-edge, edge);
        switch (Random.Range(0, 4))
        {
            case 0: return new Vector3(along, 0f, edge);
            case 1: return new Vector3(along, 0f, -edge);
            case 2: return new Vector3(edge, 0f, along);
            default: return new Vector3(-edge, 0f, along);
        }
    }
}
