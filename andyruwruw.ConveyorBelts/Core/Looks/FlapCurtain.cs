using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;

namespace GoGoTownMods.ConveyorBelts.Core;

/// <summary>
/// The rubber strips in a gate. Each hangs down like a chain of short links, falls and swings by itself, and slides
/// over the real shape of whatever passes below it.
/// </summary>
public sealed class FlapCurtain
{
    /// <summary>
    /// Number of corners of the model.
    /// </summary>
    public const int Corners = Strips * StripCorners;

    /// <summary>
    /// Number of strips next to each other. They overlap a little, so the curtain has no gap.
    /// </summary>
    private const int Strips = 6;

    /// <summary>
    /// Number of points of a strip, from the gate down.
    /// </summary>
    private const int Points = 8;

    /// <summary>
    /// Number of corners of a strip: two along each of its four long faces, and four at its end.
    /// </summary>
    private const int StripCorners = (8 * Points) + 4;

    /// <summary>
    /// Half the width of the curtain, just inside the posts of the gate.
    /// </summary>
    private const float HalfWidth = 0.347f;

    /// <summary>
    /// How far strips reach behind the next one.
    /// </summary>
    private const float Overlap = 0.008f;

    /// <summary>
    /// How far every second strip hangs behind the others.
    /// </summary>
    private const float Behind = 0.007f;

    /// <summary>
    /// Half as thick as a strip.
    /// </summary>
    private const float HalfThickness = 0.004f;

    /// <summary>
    /// How far a strip stays away from an item, so no edge shows through between two of its points.
    /// </summary>
    private const float Clearance = 0.01f;

    /// <summary>
    /// The height strips hang down from, a little inside the gate.
    /// </summary>
    private const float Top = BeltSizes.GateBottom + 0.01f;

    /// <summary>
    /// The lowest height of a strip, just above the belt.
    /// </summary>
    private const float Lowest = BeltSizes.Surface + 0.012f;

    /// <summary>
    /// The length of a link.
    /// </summary>
    private const float Link = (Top - Lowest - 0.006f) / (Points - 1);

    /// <summary>
    /// Length of a step, in seconds.
    /// </summary>
    private const float Step = 1f / 90f;

    /// <summary>
    /// Steps to make up for at most after a slow frame.
    /// </summary>
    private const int MaxSteps = 5;

    /// <summary>
    /// How much faster things fall, in cells per second and second.
    /// </summary>
    private const float Gravity = 9f;

    /// <summary>
    /// How much of its speed a strip keeps from step to step.
    /// </summary>
    private const float Swing = 0.982f;

    /// <summary>
    /// How much a strip straightens per step. The less, the limper it is.
    /// </summary>
    private const float Stiffness = 0.02f;

    /// <summary>
    /// How much of its speed along an item a strip loses at every contact.
    /// </summary>
    private const float Friction = 0.15f;

    /// <summary>
    /// How often links and contacts are corrected per step.
    /// </summary>
    private const int Corrections = 6;

    /// <summary>
    /// How far a point is pushed at a time to find the way out of an item.
    /// </summary>
    private const float Push = 0.012f;

    /// <summary>
    /// The farthest a point is pushed.
    /// </summary>
    private const float MaxPush = 0.6f;

    /// <summary>
    /// How far a point may move per step to count as still.
    /// </summary>
    private const float StillWay = 0.0006f;

    /// <summary>
    /// How far points may be from where they hang at rest to come to rest.
    /// </summary>
    private const float StillDistance = 0.012f;

    /// <summary>
    /// Seconds it has to be still to come to rest.
    /// </summary>
    private const float StillSeconds = 0.25f;

    /// <summary>
    /// The points of all strips: how far outside of the gate, and how high.
    /// </summary>
    private readonly Vector2[] _points = new Vector2[Strips * Points];

    /// <summary>
    /// The same points one step before.
    /// </summary>
    private readonly Vector2[] _before = new Vector2[Strips * Points];

    /// <summary>
    /// Time that no step was made for yet, in seconds.
    /// </summary>
    private float _late;

    /// <summary>
    /// For how long nothing has moved, in seconds.
    /// </summary>
    private float _still;

    /// <summary>
    /// Creates a curtain at rest.
    /// </summary>
    public FlapCurtain()
    {
        Rest();
    }

    /// <summary>
    /// Writes two corners that face the same way.
    /// </summary>
    /// <param name="places">Gets their places.</param>
    /// <param name="normals">Gets the directions they face.</param>
    /// <param name="corner">The number of the first one.</param>
    /// <param name="a">The place of the first one.</param>
    /// <param name="b">The place of the second one.</param>
    /// <param name="normal">The direction.</param>
    private static void Set(
        Span<Vector3> places,
        Span<Vector3> normals,
        int corner,
        Vector3 a,
        Vector3 b,
        Vector3 normal
    )
    {
        places[corner] = a;
        places[corner + 1] = b;
        normals[corner] = normal;
        normals[corner + 1] = normal;
    }

    /// <summary>
    /// Adds the two triangles between two corners and the two below them.
    /// </summary>
    /// <param name="mesh">The model.</param>
    /// <param name="a">The number of the upper left corner, seen from outside.</param>
    /// <param name="b">The number of the upper right corner.</param>
    /// <param name="c">The number of the lower left corner.</param>
    /// <param name="d">The number of the lower right corner.</param>
    private static void AddQuad(
        MeshData mesh,
        int a,
        int b,
        int c,
        int d
    )
    {
        mesh.Triangles.AddRange(new[] { a, c, b, b, c, d });
    }

    /// <summary>
    /// Returns where a point hangs at rest.
    /// </summary>
    /// <param name="number">The number of the point.</param>
    private static Vector2 RestOf(int number)
    {
        return new Vector2(
            number / Points % 2 == 0 ? Behind / 2f : -Behind / 2f,
            Top - (number % Points * Link)
        );
    }

    /// <summary>
    /// Returns the left and right edge of a strip.
    /// </summary>
    /// <param name="strip">Its number from the left.</param>
    private static (float Left, float Right) EdgesOf(int strip)
    {
        const float Width = 2f * HalfWidth / Strips;
        float left = -HalfWidth + (strip * Width);
        return (Math.Max(
            -HalfWidth,
            left - Overlap
        ), Math.Min(
            HalfWidth,
            left + Width + Overlap
        ));
    }

    /// <summary>
    /// True while it hangs straight down and nothing touches it. Then it needs no time.
    /// </summary>
    public bool IsResting { get; private set; }

    /// <summary>
    /// Lets it hang straight down at once.
    /// </summary>
    public void Rest()
    {
        for (int i = 0; i < _points.Length; i++)
        {
            _points[i] = RestOf(i);
            _before[i] = _points[i];
        }

        _late = 0f;
        _still = 0f;
        IsResting = true;
    }

    /// <summary>
    /// Moves it.
    /// </summary>
    /// <param name="seconds">Seconds since the last time.</param>
    /// <param name="things">The items around it.</param>
    public void Move(
        float seconds,
        IReadOnlyList<FlapThing> things
    )
    {
        List<FlapThing> near = things.Where(IsNear).ToList();
        if (IsResting && near.Count == 0)
        {
            return;
        }

        IsResting = false;
        _late = Math.Min(
            _late + seconds,
            MaxSteps * Step
        );
        while (_late >= Step)
        {
            _late -= Step;
            bool isStill = MoveStep(near);
            _still = isStill && near.Count == 0 ? _still + Step : 0f;
        }

        if (_still >= StillSeconds)
        {
            Rest();
        }
    }

    /// <summary>
    /// Returns the model as it hangs now. Its origin is on the floor below the middle of the curtain.
    /// </summary>
    public MeshData ToMesh()
    {
        var places = new Vector3[Corners];
        var normals = new Vector3[Corners];
        Write(
            places,
            normals
        );
        var mesh = new MeshData();
        for (int i = 0; i < Corners; i++)
        {
            mesh.Vertices.Add(new MeshVertex(
                places[i],
                normals[i],
                Vector2.Zero
            ));
        }

        for (int strip = 0; strip < Strips; strip++)
        {
            int first = strip * StripCorners;
            for (int face = 0; face < 4; face++)
            {
                for (int point = 1; point < Points; point++)
                {
                    int corner = first + (2 * ((face * Points) + point));
                    AddQuad(
                        mesh,
                        corner - 2,
                        corner - 1,
                        corner,
                        corner + 1
                    );
                }
            }

            int end = first + (8 * Points);
            AddQuad(
                mesh,
                end,
                end + 1,
                end + 2,
                end + 3
            );
        }

        return mesh;
    }

    /// <summary>
    /// Writes the corners of the model as it hangs now.
    /// </summary>
    /// <param name="places">Gets their places.</param>
    /// <param name="normals">Gets the directions they face.</param>
    public void Write(
        Span<Vector3> places,
        Span<Vector3> normals
    )
    {
        for (int strip = 0; strip < Strips; strip++)
        {
            (float left, float right) = EdgesOf(strip);
            int first = strip * StripCorners;
            for (int point = 0; point < Points; point++)
            {
                int number = (strip * Points) + point;
                Vector2 middle = _points[number];
                Vector2 down = Vector2.Normalize(_points[point == Points - 1 ? number : number + 1] - _points[point == 0 ? number : number - 1]);
                var front = new Vector3(
                    0f,
                    down.X,
                    -down.Y
                );
                var a = new Vector3(
                    left,
                    middle.Y,
                    middle.X
                );
                var b = new Vector3(
                    right,
                    middle.Y,
                    middle.X
                );
                Vector3 half = front * HalfThickness;
                int corner = first + (2 * point);
                Set(
                    places,
                    normals,
                    corner,
                    a + half,
                    b + half,
                    front
                );
                Set(
                    places,
                    normals,
                    corner + (2 * Points),
                    b - half,
                    a - half,
                    -front
                );
                Set(
                    places,
                    normals,
                    corner + (4 * Points),
                    a - half,
                    a + half,
                    -Vector3.UnitX
                );
                Set(
                    places,
                    normals,
                    corner + (6 * Points),
                    b + half,
                    b - half,
                    Vector3.UnitX
                );
                if (point == Points - 1)
                {
                    var end = new Vector3(
                        0f,
                        down.Y,
                        down.X
                    );
                    Set(
                        places,
                        normals,
                        first + (8 * Points),
                        a + half,
                        b + half,
                        end
                    );
                    Set(
                        places,
                        normals,
                        first + (8 * Points) + 2,
                        a - half,
                        b - half,
                        end
                    );
                }
            }
        }
    }

    /// <summary>
    /// Returns true when something can touch the curtain where it is now.
    /// </summary>
    /// <param name="thing">The thing.</param>
    private bool IsNear(FlapThing thing)
    {
        float reach = thing.Shape.Radius + (IsResting ? 0.02f : Top - Lowest);
        return thing.Place.Y < Top && Math.Abs(thing.Place.Z) < reach && Math.Abs(thing.Place.X) < HalfWidth + thing.Shape.Radius;
    }

    /// <summary>
    /// Makes one step, and returns true when it hardly moved and hangs almost straight down.
    /// </summary>
    /// <param name="things">The items it can touch.</param>
    private bool MoveStep(List<FlapThing> things)
    {
        bool isStill = true;
        for (int i = 0; i < _points.Length; i++)
        {
            if (i % Points == 0)
            {
                continue;
            }

            Vector2 point = _points[i];
            Vector2 way = (point - _before[i]) * Swing;
            isStill &= way.Length() < StillWay && Vector2.Distance(
                point,
                RestOf(i)
            ) < StillDistance;
            _before[i] = point;
            _points[i] = point + way - new Vector2(
                0f,
                Gravity * Step * Step
            );
        }

        for (int strip = 0; strip < Strips; strip++)
        {
            Straighten(strip);
            for (int i = 0; i < Corrections; i++)
            {
                HoldTogether(strip);
                Collide(
                    strip,
                    things
                );
            }
        }

        return isStill;
    }

    /// <summary>
    /// Bends the points of a strip a little towards a straight line.
    /// </summary>
    /// <param name="strip">Its number.</param>
    private void Straighten(int strip)
    {
        int first = strip * Points;
        for (int i = first + 1; i < first + Points; i++)
        {
            Vector2 above = i == first + 1 ? new Vector2(
                0f,
                -Link
            ) : _points[i - 1] - _points[i - 2];
            _points[i] += (_points[i - 1] + above - _points[i]) * Stiffness;
        }
    }

    /// <summary>
    /// Pulls the points of a strip back to the length of its links.
    /// </summary>
    /// <param name="strip">Its number.</param>
    private void HoldTogether(int strip)
    {
        int first = strip * Points;
        for (int i = first + 1; i < first + Points; i++)
        {
            Vector2 link = _points[i] - _points[i - 1];
            float length = Math.Max(
                1e-5f,
                link.Length()
            );
            Vector2 change = link * ((length - Link) / length);
            if (i == first + 1)
            {
                _points[i] -= change;
            }
            else
            {
                _points[i - 1] += change / 2f;
                _points[i] -= change / 2f;
            }
        }
    }

    /// <summary>
    /// Pushes the points of a strip out of the belt and out of items, by the shortest way.
    /// </summary>
    /// <param name="strip">Its number.</param>
    /// <param name="things">The items it can touch.</param>
    private void Collide(
        int strip,
        List<FlapThing> things
    )
    {
        (float left, float right) = EdgesOf(strip);
        for (int i = (strip * Points) + 1; i < (strip + 1) * Points; i++)
        {
            Vector2 point = _points[i];
            foreach (FlapThing thing in things)
            {
                float TopAt(float outwards)
                {
                    return Clearance + Math.Max(
                        thing.TopAt(
                            (left + right) / 2f,
                            outwards
                        ),
                        Math.Max(
                            thing.TopAt(
                                left + Overlap,
                                outwards
                            ),
                            thing.TopAt(
                                right - Overlap,
                                outwards
                            )
                        )
                    );
                }

                float up = TopAt(point.X) - point.Y;
                if (up <= 0f || point.Y < thing.Place.Y)
                {
                    continue;
                }

                float limit = Math.Min(
                    up,
                    MaxPush
                );
                var push = new Vector2(
                    0f,
                    up
                );
                for (float way = Push; way < limit; way += Push)
                {
                    bool isOutside = TopAt(point.X + way) <= point.Y;
                    if (isOutside || TopAt(point.X - way) <= point.Y)
                    {
                        push = new Vector2(
                            isOutside ? way : -way,
                            0f
                        );
                        break;
                    }
                }

                // Without speed towards the item, so the strip lies down on it instead of bouncing off.
                point += push;
                _before[i] = push.X == 0f ? new Vector2(
                    _before[i].X + ((point.X - _before[i].X) * Friction),
                    point.Y
                ) : new Vector2(
                    point.X,
                    _before[i].Y + ((point.Y - _before[i].Y) * Friction)
                );
            }

            point.Y = Math.Max(
                point.Y,
                Lowest
            );
            _points[i] = point;
        }
    }
}
