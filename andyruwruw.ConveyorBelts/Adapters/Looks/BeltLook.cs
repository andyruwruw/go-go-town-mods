using System;
using System.Collections.Generic;
using System.Linq;
using GoGoTownMods.ConveyorBelts.Core;
using UnityEngine;

namespace GoGoTownMods.ConveyorBelts;

/// <summary>
/// Meshes and materials of the pieces, all made in code. Pieces point along +Z from the middle of their cell.
/// </summary>
public sealed class BeltLook
{
    /// <summary>
    /// Height of the parcel shown for an item without a model, in cells.
    /// </summary>
    public const float ParcelHeight = 0.25f;

    /// <summary>
    /// How shiny the pieces are, from 0 to 1.
    /// </summary>
    private const float Smoothness = 0.15f;

    /// <summary>
    /// How sharp the belts are when seen from the side. Unity allows up to 16.
    /// </summary>
    private const int SideSharpness = 8;

    /// <summary>
    /// How bright lamps are, as a factor.
    /// </summary>
    private const float GlowStrength = 2.5f;

    /// <summary>
    /// How much white is in the light of lamps. Without any, dark colours wouldn't glow.
    /// </summary>
    private const float GlowWhite = 0.2f;

    /// <summary>
    /// How bright flashes are, as a factor.
    /// </summary>
    private const float FlashStrength = 7f;

    /// <summary>
    /// How much white is in flashes.
    /// </summary>
    private const float FlashWhite = 0.8f;

    /// <summary>
    /// Materials of the belts.
    /// </summary>
    private readonly Dictionary<BeltKind, Material> _belts = new();

    /// <summary>
    /// Materials of all other parts. Those in the colour of the piece have one for each look.
    /// </summary>
    private readonly Dictionary<(PartColor Color, BeltKind Kind, int Look), Material> _materials = new();

    /// <summary>
    /// Meshes for flaps that move, which no gate needs now.
    /// </summary>
    private readonly Stack<FlapMesh> _flaps = new();

    /// <summary>
    /// Meshes by what they show.
    /// </summary>
    private readonly Dictionary<object, Mesh> _meshes = new();

    /// <summary>
    /// The models the game has asked for and still has.
    /// </summary>
    private readonly List<PieceModel> _models = new();

    /// <summary>
    /// Material of the parcel shown for an item without a model.
    /// </summary>
    private Material _parcel;

    /// <summary>
    /// The shader of all materials.
    /// </summary>
    private Shader _shader;

    /// <summary>
    /// Adds a part without a mesh to an object and returns it.
    /// </summary>
    /// <param name="parent">The object to put it in.</param>
    /// <param name="name">The part's name in Unity.</param>
    /// <param name="material">Its material.</param>
    public static MeshFilter AddPart(
        Transform parent,
        string name,
        Material material
    )
    {
        var part = new GameObject(name);
        part.transform.SetParent(
            parent,
            false
        );
        part.AddComponent<MeshRenderer>().sharedMaterial = material;
        return part.AddComponent<MeshFilter>();
    }

    /// <summary>
    /// Copies a model into a mesh of the game.
    /// </summary>
    /// <param name="data">The model.</param>
    private static Mesh ToMesh(MeshData data)
    {
        var mesh = new Mesh
        {
            name = "ConveyorBelts",
            hideFlags = HideFlags.DontUnloadUnusedAsset,
            vertices = data.Vertices.Select(vertex => ToUnity(vertex.Position)).ToArray(),
            normals = data.Vertices.Select(vertex => ToUnity(vertex.Normal)).ToArray(),
            uv = data.Vertices.Select(vertex => new Vector2(
                vertex.Texture.X,
                vertex.Texture.Y
            )).ToArray(),
            triangles = data.Triangles.ToArray(),
        };
        mesh.RecalculateBounds();
        return mesh;
    }

    /// <summary>
    /// Copies a point or direction into Unity's type for it.
    /// </summary>
    /// <param name="vector">The point or direction.</param>
    private static Vector3 ToUnity(System.Numerics.Vector3 vector)
    {
        return new Vector3(
            vector.X,
            vector.Y,
            vector.Z
        );
    }

    /// <summary>
    /// Creates the texture of the belts.
    /// </summary>
    private static Texture2D CreateBeltPicture()
    {
        byte[] bytes = BeltPicture.Draw();
        var pixels = new Color32[BeltPicture.Width * BeltPicture.Height];
        for (int i = 0; i < pixels.Length; i++)
        {
            pixels[i] = new Color32(
                bytes[i * 4],
                bytes[(i * 4) + 1],
                bytes[(i * 4) + 2],
                bytes[(i * 4) + 3]
            );
        }

        var texture = new Texture2D(
            BeltPicture.Width,
            BeltPicture.Height,
            TextureFormat.RGBA32,
            true
        )
        {
            wrapMode = TextureWrapMode.Repeat,
            filterMode = FilterMode.Trilinear,
            anisoLevel = SideSharpness,
            hideFlags = HideFlags.DontUnloadUnusedAsset,
        };
        texture.SetPixels32(pixels);
        texture.Apply(true);
        return texture;
    }

    /// <summary>
    /// Material of the flaps.
    /// </summary>
    public Material Rubber { get; private set; }

    /// <summary>
    /// The shapes of the items that pass the flaps.
    /// </summary>
    public ItemShapes ItemShapes { get; } = new();

    /// <summary>
    /// Returns the material of the belt of a kind of piece.
    /// </summary>
    /// <param name="kind">The kind of piece.</param>
    public Material BeltOf(BeltKind kind)
    {
        return _belts[kind];
    }

    /// <summary>
    /// Moves the belts of all pieces of a kind forward.
    /// </summary>
    /// <param name="kind">The kind of piece.</param>
    /// <param name="cells">How many cells it moves.</param>
    public void Scroll(
        BeltKind kind,
        float cells
    )
    {
        if (_belts.TryGetValue(
            kind,
            out Material belt
        ))
        {
            belt.mainTextureOffset = new Vector2(
                0f,
                Mathf.Repeat(
                    belt.mainTextureOffset.y - cells,
                    1f
                )
            );
        }
    }

    /// <summary>
    /// Creates the model of a piece and returns it. The game moves and removes it.
    /// </summary>
    /// <param name="kind">The kind of piece.</param>
    /// <param name="look">The number of its look.</param>
    public GameObject Create(
        BeltKind kind,
        int look
    )
    {
        EnsureBuilt();
        var root = new GameObject(PieceIds.Of(kind));
        _models.Add(new PieceModel(
            this,
            root,
            kind,
            look
        ));
        return root;
    }

    /// <summary>
    /// Returns the models that the game shows now, and forgets those it has destroyed.
    /// </summary>
    public IEnumerable<PieceModel> ShownModels()
    {
        foreach (PieceModel gone in _models.Where(model => !model.Exists))
        {
            gone.Release();
        }

        _models.RemoveAll(model => !model.Exists);
        return _models.Where(model => model.IsShown);
    }

    /// <summary>
    /// Shows a parcel instead of an item's model.
    /// </summary>
    /// <param name="parent">The object to put it in.</param>
    public void AddParcel(Transform parent)
    {
        EnsureBuilt();
        AddPart(
            parent,
            "Parcel",
            _parcel
        ).sharedMesh = MeshOf(
            "Parcel",
            () => PieceMeshes.Parcel(ParcelHeight)
        );
    }

    /// <summary>
    /// Returns the mesh for something, and makes it the first time.
    /// </summary>
    /// <param name="key">What the mesh shows. Equal keys share a mesh.</param>
    /// <param name="model">Models it, or returns null when there is nothing to show.</param>
    public Mesh MeshOf(
        object key,
        Func<MeshData> model
    )
    {
        if (!_meshes.TryGetValue(
            key,
            out Mesh mesh
        ))
        {
            MeshData data = model();
            mesh = data == null ? null : ToMesh(data);
            _meshes.Add(
                key,
                mesh
            );
        }

        return mesh;
    }

    /// <summary>
    /// Adds parts to an object, each in its colour.
    /// </summary>
    /// <param name="parent">The object to put them in.</param>
    /// <param name="group">The name of the group of parts, in Unity and for the meshes.</param>
    /// <param name="parts">The parts. Their models depend on nothing but the kind and the look.</param>
    /// <param name="kind">The kind of piece.</param>
    /// <param name="look">The number of its look.</param>
    public void AddParts(
        Transform parent,
        string group,
        IEnumerable<PiecePart> parts,
        BeltKind kind,
        int look
    )
    {
        int number = 0;
        foreach (PiecePart part in parts)
        {
            AddPart(
                parent,
                $"{group} {part.Color}",
                MaterialOf(
                    part.Color,
                    kind,
                    look
                )
            ).sharedMesh = MeshOf(
                (group, kind, look, number++),
                () => part.Model
            );
        }
    }

    /// <summary>
    /// Returns the material of the parts in a colour.
    /// </summary>
    /// <param name="color">The colour.</param>
    /// <param name="kind">The kind of piece.</param>
    /// <param name="look">The number of its look.</param>
    public Material MaterialOf(
        PartColor color,
        BeltKind kind,
        int look
    )
    {
        (PartColor, BeltKind, int) key = color is PartColor.Housing or PartColor.Glow or PartColor.Flash ? (color, kind, look) : (color, default, 0);
        if (!_materials.TryGetValue(
            key,
            out Material material
        ))
        {
            material = color switch
            {
                PartColor.Glow => CreateGlow(
                    PieceColors.GlowOf(
                        kind,
                        look,
                        GlowWhite
                    ),
                    GlowStrength
                ),
                PartColor.Flash => CreateGlow(
                    PieceColors.GlowOf(
                        kind,
                        look,
                        FlashWhite
                    ),
                    FlashStrength
                ),
                _ => CreateMaterial(PieceColors.Of(
                    color,
                    kind,
                    look
                )),
            };
            _materials.Add(
                key,
                material
            );
        }

        return material;
    }

    /// <summary>
    /// Lends a mesh for flaps that move. Give it back with <see cref="Return"/>.
    /// </summary>
    public FlapMesh BorrowFlaps()
    {
        return _flaps.Count > 0 ? _flaps.Pop() : new FlapMesh(ToMesh(new FlapCurtain().ToMesh()));
    }

    /// <summary>
    /// Takes back a mesh for flaps.
    /// </summary>
    /// <param name="flaps">The mesh.</param>
    public void Return(FlapMesh flaps)
    {
        _flaps.Push(flaps);
    }

    /// <summary>
    /// Creates the materials that all pieces share, unless they already exist.
    /// </summary>
    private void EnsureBuilt()
    {
        if (Rubber != null)
        {
            return;
        }

        _shader = BeltShader.Find();
        Rubber = CreateMaterial(new Color(
            0.15f,
            0.16f,
            0.19f
        ));
        _parcel = CreateMaterial(new Color(
            0.72f,
            0.53f,
            0.34f
        ));
        Texture2D picture = CreateBeltPicture();
        foreach (BeltKind kind in Enum.GetValues<BeltKind>())
        {
            _belts[kind] = CreateMaterial(Color.white);
            _belts[kind].mainTexture = picture;
        }
    }

    /// <summary>
    /// Creates a material that glows in one colour, or an ordinary one when the game has none that glows.
    /// </summary>
    /// <param name="color">The colour.</param>
    /// <param name="strength">How bright it glows, as a factor.</param>
    private Material CreateGlow(
        Color color,
        float strength
    )
    {
        Material material = BeltShader.CreateGlow(
            color,
            strength
        );
        if (material == null)
        {
            return CreateMaterial(color);
        }

        material.hideFlags = HideFlags.DontUnloadUnusedAsset;
        return material;
    }

    /// <summary>
    /// Creates a material in one colour.
    /// </summary>
    /// <param name="color">The colour.</param>
    private Material CreateMaterial(Color color)
    {
        var material = new Material(_shader)
        {
            color = color,
            hideFlags = HideFlags.DontUnloadUnusedAsset,
        };
        material.SetFloat(
            "_Smoothness",
            Smoothness
        );
        return material;
    }
}
