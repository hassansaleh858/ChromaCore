using UnityEngine;

// The three colors the CORE and the SHARDS can be.
public enum ChromaColor
{
    Red = 0,
    Blue = 1,
    Green = 2
}

public static class Palette
{
    public static Color Get(ChromaColor c)
    {
        switch (c)
        {
            case ChromaColor.Red: return new Color(1f, 0.05f, 0.12f);
            case ChromaColor.Blue: return new Color(0.06f, 0.3f, 1f);
            default: return new Color(0.05f, 1f, 0.2f);
        }
    }

    // HDR version of the color so it glows with bloom.
    public static Color Glow(ChromaColor c, float intensity)
    {
        return Get(c) * intensity;
    }

    // SPACE cycles red -> blue -> green -> red.
    public static ChromaColor Next(ChromaColor c)
    {
        return (ChromaColor)(((int)c + 1) % 3);
    }

    public static ChromaColor RandomColor()
    {
        return (ChromaColor)Random.Range(0, 3);
    }

    public static string Name(ChromaColor c)
    {
        return c.ToString().ToUpper();
    }
}
