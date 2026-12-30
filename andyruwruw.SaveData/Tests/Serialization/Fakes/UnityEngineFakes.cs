#pragma warning disable IDE1006 // Unity's member names are lowercase.

namespace UnityEngine;

/// <summary>
/// Stand-ins for Unity types, shaped like the real ones (fields or lowercase properties, plus computed members).
/// </summary>
public struct Vector2
{
    public float x;
    public float y;

    public Vector2(
        float x,
        float y
    )
    {
        this.x = x;
        this.y = y;
    }

    public Vector2 Normalized => new(
        x,
        y
    );
}

public struct Vector3
{
    public float x;
    public float y;
    public float z;

    public Vector3(
        float x,
        float y,
        float z
    )
    {
        this.x = x;
        this.y = y;
        this.z = z;
    }

    public float Magnitude => x + y + z;

    public Vector3 Normalized => new(
        x,
        y,
        z
    );
}

public struct Vector4
{
    public float x;
    public float y;
    public float z;
    public float w;
}

public struct Quaternion
{
    public float x;
    public float y;
    public float z;
    public float w;

    public Quaternion Inverse => new()
    {
        x = -x,
        y = -y,
        z = -z,
        w = w,
    };
}

public struct Color
{
    public float r;
    public float g;
    public float b;
    public float a;

    public Color Grayscale => new()
    {
        r = r,
        g = r,
        b = r,
        a = a,
    };
}

public struct Color32
{
    public byte r;
    public byte g;
    public byte b;
    public byte a;
}

public struct Vector2Int
{
    private int m_X;
    private int m_Y;

    public int x
    {
        get => m_X;
        set => m_X = value;
    }

    public int y
    {
        get => m_Y;
        set => m_Y = value;
    }

    public Vector2Int Doubled => new()
    {
        x = m_X * 2,
        y = m_Y * 2,
    };
}

public struct Vector3Int
{
    private int m_X;
    private int m_Y;
    private int m_Z;

    public int x
    {
        get => m_X;
        set => m_X = value;
    }

    public int y
    {
        get => m_Y;
        set => m_Y = value;
    }

    public int z
    {
        get => m_Z;
        set => m_Z = value;
    }
}

public struct Rect
{
    private float m_XMin;
    private float m_YMin;
    private float m_Width;
    private float m_Height;

    public float x
    {
        get => m_XMin;
        set => m_XMin = value;
    }

    public float y
    {
        get => m_YMin;
        set => m_YMin = value;
    }

    public float width
    {
        get => m_Width;
        set => m_Width = value;
    }

    public float height
    {
        get => m_Height;
        set => m_Height = value;
    }

    public Vector2 center => new(
        m_XMin + (m_Width / 2),
        m_YMin + (m_Height / 2)
    );
}

public struct RectInt
{
    public int x { get; set; }

    public int y { get; set; }

    public int width { get; set; }

    public int height { get; set; }
}

public struct Bounds
{
    private Vector3 m_Center;
    private Vector3 m_Extents;

    public Vector3 center
    {
        get => m_Center;
        set => m_Center = value;
    }

    public Vector3 extents
    {
        get => m_Extents;
        set => m_Extents = value;
    }

    public Vector3 size => new(
        m_Extents.x * 2,
        m_Extents.y * 2,
        m_Extents.z * 2
    );
}

public struct BoundsInt
{
    public Vector3Int position { get; set; }

    public Vector3Int size { get; set; }
}

public struct Matrix4x4
{
    public float m00;
}

public class Object
{
    public string name { get; set; }
}

public class Transform : Object
{
}

public class AnimationCurve
{
    public float[] keys { get; set; }
}
