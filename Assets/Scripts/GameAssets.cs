using UnityEngine;

// Loads the shared materials from Resources and builds the simple meshes the game uses.
public static class GameAssets
{
    static Material glowBase;
    static Material particleMat;
    static Material floorMat;
    static Mesh triangleMesh;
    static Font font;

    // A new unlit material with an HDR color, so it glows under bloom.
    public static Material NewGlow(Color hdrColor)
    {
        if (glowBase == null) glowBase = Resources.Load<Material>("Materials/Glow");
        Material m = new Material(glowBase);
        m.SetColor("_BaseColor", hdrColor);
        return m;
    }

    public static void SetGlow(Material m, Color hdrColor)
    {
        m.SetColor("_BaseColor", hdrColor);
    }

    // Additive soft-dot material used by particles and trails.
    public static Material Particle
    {
        get
        {
            if (particleMat == null) particleMat = Resources.Load<Material>("Materials/ParticleAdd");
            return particleMat;
        }
    }

    public static Material Floor
    {
        get
        {
            if (floorMat == null) floorMat = Resources.Load<Material>("Materials/Floor");
            return floorMat;
        }
    }

    public static Font UIFont
    {
        get
        {
            if (font == null) font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            return font;
        }
    }

    // A flat triangular prism lying on the ground, pointing along +Z.
    // Seen from above it is a triangle, which is what a SHARD looks like.
    public static Mesh Triangle
    {
        get
        {
            if (triangleMesh != null) return triangleMesh;

            Vector3 tip = new Vector3(0f, 0f, 0.6f);
            Vector3 left = new Vector3(-0.42f, 0f, -0.38f);
            Vector3 right = new Vector3(0.42f, 0f, -0.38f);
            Vector3 up = new Vector3(0f, 0.3f, 0f);

            Vector3[] v =
            {
                // top
                tip + up, right + up, left + up,
                // bottom
                tip, left, right,
                // side tip-right
                tip, tip + up, right + up, right,
                // side right-left
                right, right + up, left + up, left,
                // side left-tip
                left, left + up, tip + up, tip
            };
            int[] t =
            {
                0, 1, 2,
                3, 4, 5,
                6, 7, 8, 6, 8, 9,
                10, 11, 12, 10, 12, 13,
                14, 15, 16, 14, 16, 17
            };

            triangleMesh = new Mesh { name = "ShardTriangle", vertices = v, triangles = t };
            triangleMesh.RecalculateNormals();
            triangleMesh.RecalculateBounds();
            return triangleMesh;
        }
    }

    // Helper to make a primitive with a glow material and no collider.
    public static GameObject GlowPrimitive(PrimitiveType type, string name, Color hdrColor, Transform parent)
    {
        GameObject go = GameObject.CreatePrimitive(type);
        go.name = name;
        Object.Destroy(go.GetComponent<Collider>());
        go.GetComponent<MeshRenderer>().sharedMaterial = NewGlow(hdrColor);
        go.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        if (parent != null) go.transform.SetParent(parent, false);
        return go;
    }

    // A trail that fades out, used behind the CORE and the SHARDS.
    public static TrailRenderer AddTrail(GameObject go, Color color, float width, float time)
    {
        TrailRenderer trail = go.AddComponent<TrailRenderer>();
        trail.sharedMaterial = Particle;
        trail.time = time;
        trail.minVertexDistance = 0.05f;
        trail.widthCurve = new AnimationCurve(new Keyframe(0f, width), new Keyframe(1f, 0f));
        trail.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        SetTrailColor(trail, color);
        return trail;
    }

    public static void SetTrailColor(TrailRenderer trail, Color color)
    {
        Gradient g = new Gradient();
        g.SetKeys(
            new[] { new GradientColorKey(color, 0f), new GradientColorKey(color, 1f) },
            new[] { new GradientAlphaKey(0.9f, 0f), new GradientAlphaKey(0f, 1f) });
        trail.colorGradient = g;
    }
}
