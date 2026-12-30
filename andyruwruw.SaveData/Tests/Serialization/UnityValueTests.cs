using System.Collections.Generic;
using GoGoTownMods.SaveData.Core.Serialization;
using UnityEngine;
using Xunit;

namespace GoGoTownMods.Tests.SaveData.Serialization;

public class UnityValueTests
{
    private readonly SaveDataSerializer _serializer = new();

    [Fact]
    public void Vector3_IsWrittenAsItsFieldsOnly()
    {
        string json = _serializer.Serialize(
            typeof(Vector3),
            new Vector3(
                1,
                2,
                3
            )
        );

        Assert.Equal(
            "{\"x\":1,\"y\":2,\"z\":3}",
            json
        );
        Assert.Equal(
            2,
            RoundTrip(new Vector3(
                1,
                2,
                3
            )).y
        );
    }

    [Fact]
    public void FieldTypes_RoundTrip()
    {
        Assert.Equal(
            2,
            RoundTrip(new Vector2(
                1,
                2
            )).y
        );
        Assert.Equal(
            4,
            RoundTrip(new Vector4
            {
                x = 1,
                y = 2,
                z = 3,
                w = 4,
            }).w
        );
        Assert.Equal(
            -1,
            RoundTrip(new Quaternion
            {
                x = 0,
                y = 0,
                z = 0,
                w = -1,
            }).w
        );
        Assert.Equal(
            0.25f,
            RoundTrip(new Color
            {
                r = 0.25f,
                g = 0.5f,
                b = 0.75f,
                a = 1,
            }).r
        );
        Assert.Equal(
            200,
            RoundTrip(new Color32
            {
                r = 10,
                g = 20,
                b = 30,
                a = 200,
            }).a
        );
    }

    [Fact]
    public void PropertyTypes_RoundTrip()
    {
        Vector2Int grid = RoundTrip(new Vector2Int
        {
            x = 3,
            y = -4,
        });
        Vector3Int cell = RoundTrip(new Vector3Int
        {
            x = 1,
            y = 2,
            z = 3,
        });
        Rect rect = RoundTrip(new Rect
        {
            x = 1,
            y = 2,
            width = 30,
            height = 40,
        });
        RectInt rectInt = RoundTrip(new RectInt
        {
            x = 1,
            y = 2,
            width = 3,
            height = 4,
        });

        Assert.Equal(
            -4,
            grid.y
        );
        Assert.Equal(
            3,
            cell.z
        );
        Assert.Equal(
            30,
            rect.width
        );
        Assert.Equal(
            2,
            rect.y
        );
        Assert.Equal(
            4,
            rectInt.height
        );
        Assert.Equal(
            "{\"x\":3,\"y\":-4}",
            _serializer.Serialize(
                typeof(Vector2Int),
                grid
            )
        );
    }

    [Fact]
    public void NestedUnityValues_RoundTrip()
    {
        Bounds bounds = RoundTrip(new Bounds
        {
            center = new Vector3(
                1,
                2,
                3
            ),
            extents = new Vector3(
                4,
                5,
                6
            ),
        });
        BoundsInt boundsInt = RoundTrip(new BoundsInt
        {
            position = new Vector3Int { x = 1 },
            size = new Vector3Int { z = 9 },
        });

        Assert.Equal(
            2,
            bounds.center.y
        );
        Assert.Equal(
            6,
            bounds.extents.z
        );
        Assert.Equal(
            1,
            boundsInt.position.x
        );
        Assert.Equal(
            9,
            boundsInt.size.z
        );
        Assert.Equal(
            "{\"center\":{\"x\":1,\"y\":2,\"z\":3},\"extents\":{\"x\":4,\"y\":5,\"z\":6}}",
            _serializer.Serialize(
                typeof(Bounds),
                bounds
            )
        );
    }

    [Fact]
    public void NullableAndListsOfUnityValues_RoundTrip()
    {
        Vector3? some = RoundTrip<Vector3?>(new Vector3(
            1,
            1,
            1
        ));
        Vector3? none = RoundTrip<Vector3?>(null);
        List<Vector3> path = RoundTrip(new List<Vector3>
        {
            new(
                1,
                0,
                0
            ),
            new(
                0,
                1,
                0
            ),
        });

        Assert.Equal(
            1,
            some.Value.x
        );
        Assert.Null(none);
        Assert.Equal(
            1,
            path[1].y
        );
    }

    [Fact]
    public void NaN_InUnityValues_RoundTrips()
    {
        Vector3 read = RoundTrip(new Vector3(
            float.NaN,
            float.PositiveInfinity,
            0
        ));

        Assert.True(float.IsNaN(read.x));
        Assert.True(float.IsPositiveInfinity(read.y));
    }

    [Fact]
    public void MissingAndUnknownMembers_AreTolerated()
    {
        var read = (Vector3)_serializer.Deserialize(
            typeof(Vector3),
            "{\"X\":5,\"w\":9}"
        );

        Assert.Equal(
            5,
            read.x
        );
        Assert.Equal(
            0,
            read.z
        );
    }

    [Fact]
    public void SupportedTypes_AreListed()
    {
        Assert.True(UnityValueConverterFactory.IsSupported(typeof(Vector3)));
        Assert.False(UnityValueConverterFactory.IsSupported(typeof(Matrix4x4)));
        Assert.Contains(
            "UnityEngine.BoundsInt",
            UnityValueConverterFactory.SupportedTypeNames
        );
    }

    private T RoundTrip<T>(T value)
    {
        return (T)_serializer.Deserialize(
            typeof(T),
            _serializer.Serialize(
                typeof(T),
                value
            )
        );
    }
}
