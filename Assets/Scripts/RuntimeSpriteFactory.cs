using UnityEngine;

/// <summary>
/// Tạo các Sprite 2D sắc nét trong bộ nhớ cho hiệu ứng kỹ năng tự động.
/// </summary>
public static class RuntimeSpriteFactory
{
    private static Sprite softOrbSprite;
    private static Sprite ringSprite;
    private static Sprite bladeSprite;
    private static Sprite crescentSprite;
    private static Sprite whiteSquareSprite;

    public static Sprite GetSoftOrb()
    {
        if (softOrbSprite != null) return softOrbSprite;

        const int size = 64;
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Bilinear;
        float half = (size - 1) * 0.5f;

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dx = (x - half) / half;
                float dy = (y - half) / half;
                float dist = Mathf.Sqrt(dx * dx + dy * dy);
                float alpha = Mathf.Clamp01(1f - dist);
                alpha = Mathf.Pow(alpha, 1.6f);
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
            }
        }
        tex.Apply();
        softOrbSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 64f);
        return softOrbSprite;
    }

    public static Sprite GetRing()
    {
        if (ringSprite != null) return ringSprite;

        const int size = 128;
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Bilinear;
        float half = (size - 1) * 0.5f;

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dx = (x - half) / half;
                float dy = (y - half) / half;
                float dist = Mathf.Sqrt(dx * dx + dy * dy);
                float ringAlpha = Mathf.Clamp01(1f - Mathf.Abs(dist - 0.84f) / 0.14f);
                float innerFill = dist < 0.84f ? 0.12f : 0f;
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.Max(ringAlpha, innerFill)));
            }
        }
        tex.Apply();
        ringSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 64f);
        return ringSprite;
    }

    public static Sprite GetBlade()
    {
        if (bladeSprite != null) return bladeSprite;

        const int w = 32;
        const int h = 64;
        Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Point;

        Color clear = new Color(0, 0, 0, 0);
        Color edge = new Color(0.85f, 0.95f, 1f, 1f);
        Color core = new Color(0.45f, 0.8f, 1f, 1f);
        Color hilt = new Color(0.95f, 0.78f, 0.25f, 1f);

        for (int y = 0; y < h; y++)
        {
            for (int x = 0; x < w; x++)
            {
                Color c = clear;
                float nx = Mathf.Abs(x - (w * 0.5f - 0.5f));
                if (y >= 16)
                {
                    float taper = y > 48 ? (1f - (y - 48) / 16f) * 4.5f : 4.5f;
                    if (nx <= taper)
                    {
                        c = nx <= taper * 0.45f ? edge : core;
                    }
                }
                else if (y >= 12 && y < 16 && nx <= 9f)
                {
                    c = hilt;
                }
                else if (y >= 4 && y < 12 && nx <= 2.2f)
                {
                    c = hilt;
                }
                tex.SetPixel(x, y, c);
            }
        }
        tex.Apply();
        bladeSprite = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 48f);
        return bladeSprite;
    }

    public static Sprite GetCrescent()
    {
        if (crescentSprite != null) return crescentSprite;

        const int size = 64;
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Bilinear;
        float half = (size - 1) * 0.5f;

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dx = (x - half) / half;
                float dy = (y - half) / half;
                float dOuter = Mathf.Sqrt(dx * dx + dy * dy);
                float dInner = Mathf.Sqrt((dx + 0.35f) * (dx + 0.35f) + dy * dy);
                float alpha = (dx > -0.1f && dOuter <= 0.95f && dInner >= 0.55f)
                    ? Mathf.Clamp01((0.95f - dOuter) * 4f) * Mathf.Clamp01((dInner - 0.55f) * 4f)
                    : 0f;
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
            }
        }
        tex.Apply();
        crescentSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 48f);
        return crescentSprite;
    }

    public static Sprite GetWhiteSquare()
    {
        if (whiteSquareSprite != null) return whiteSquareSprite;

        Texture2D tex = new Texture2D(4, 4, TextureFormat.RGBA32, false);
        Color[] colors = new Color[16];
        for (int i = 0; i < 16; i++) colors[i] = Color.white;
        tex.SetPixels(colors);
        tex.Apply();
        whiteSquareSprite = Sprite.Create(tex, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f), 4f);
        return whiteSquareSprite;
    }
}
