using System;
using System.Collections.Generic;
using System.Numerics;
using System.Runtime.InteropServices;
using Veldrid;

namespace PalletViewer3D.Rendering.Core;

/// <summary>
/// Vertex structure for 3D meshes.
/// </summary>
[StructLayout(LayoutKind.Sequential)]
public struct Vertex
{
    public Vector3 Position;  // 12 bytes
    public Vector3 Normal;    // 12 bytes
    public Vector2 TexCoord;  // 8 bytes
    public Vector4 Color;     // 16 bytes

    public static uint SizeInBytes => 48;

    public static VertexLayoutDescription LayoutDescription => new(
        new VertexElementDescription("Position", VertexElementSemantic.TextureCoordinate, VertexElementFormat.Float3),
        new VertexElementDescription("Normal", VertexElementSemantic.TextureCoordinate, VertexElementFormat.Float3),
        new VertexElementDescription("TexCoord", VertexElementSemantic.TextureCoordinate, VertexElementFormat.Float2),
        new VertexElementDescription("Color", VertexElementSemantic.TextureCoordinate, VertexElementFormat.Float4)
    );

    public Vertex(Vector3 position, Vector3 normal, Vector2 texCoord, Vector4 color)
    {
        Position = position;
        Normal = normal;
        TexCoord = texCoord;
        Color = color;
    }
}

/// <summary>
/// A 3D mesh with vertices and indices.
/// </summary>
public class Mesh : IDisposable
{
    private bool _disposed;

    public string Name { get; set; } = "Mesh";
    public Vertex[] Vertices { get; private set; }
    public uint[] Indices { get; private set; }

    public DeviceBuffer? VertexBuffer { get; private set; }
    public DeviceBuffer? IndexBuffer { get; private set; }

    public BoundingBox BoundingBox { get; private set; }

    public Mesh(Vertex[] vertices, uint[] indices)
    {
        Vertices = vertices;
        Indices = indices;
        CalculateBoundingBox();
    }

    /// <summary>
    /// Upload mesh data to GPU.
    /// </summary>
    public void CreateBuffers(GraphicsDevice device)
    {
        var factory = device.ResourceFactory;

        VertexBuffer?.Dispose();
        IndexBuffer?.Dispose();

        VertexBuffer = factory.CreateBuffer(new BufferDescription(
            (uint)(Vertices.Length * Vertex.SizeInBytes),
            BufferUsage.VertexBuffer));

        IndexBuffer = factory.CreateBuffer(new BufferDescription(
            (uint)(Indices.Length * sizeof(uint)),
            BufferUsage.IndexBuffer));

        device.UpdateBuffer(VertexBuffer, 0, Vertices);
        device.UpdateBuffer(IndexBuffer, 0, Indices);
    }

    private void CalculateBoundingBox()
    {
        if (Vertices.Length == 0)
        {
            BoundingBox = new BoundingBox(Vector3.Zero, Vector3.Zero);
            return;
        }

        var min = new Vector3(float.MaxValue);
        var max = new Vector3(float.MinValue);

        foreach (var vertex in Vertices)
        {
            min = Vector3.Min(min, vertex.Position);
            max = Vector3.Max(max, vertex.Position);
        }

        BoundingBox = new BoundingBox(min, max);
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;

        VertexBuffer?.Dispose();
        IndexBuffer?.Dispose();
    }
}

/// <summary>
/// Axis-aligned bounding box.
/// </summary>
public readonly struct BoundingBox
{
    public Vector3 Min { get; }
    public Vector3 Max { get; }
    public Vector3 Center => (Min + Max) * 0.5f;
    public Vector3 Size => Max - Min;
    public Vector3 Extents => Size * 0.5f;

    public BoundingBox(Vector3 min, Vector3 max)
    {
        Min = min;
        Max = max;
    }

    public static BoundingBox CreateFromPoints(IEnumerable<Vector3> points)
    {
        var min = new Vector3(float.MaxValue);
        var max = new Vector3(float.MinValue);
        bool hasPoints = false;

        foreach (var point in points)
        {
            hasPoints = true;
            min = Vector3.Min(min, point);
            max = Vector3.Max(max, point);
        }

        if (!hasPoints)
            return new BoundingBox(Vector3.Zero, Vector3.Zero);

        return new BoundingBox(min, max);
    }

    public BoundingBox Transform(Matrix4x4 matrix)
    {
        var corners = new[]
        {
            Vector3.Transform(new Vector3(Min.X, Min.Y, Min.Z), matrix),
            Vector3.Transform(new Vector3(Max.X, Min.Y, Min.Z), matrix),
            Vector3.Transform(new Vector3(Min.X, Max.Y, Min.Z), matrix),
            Vector3.Transform(new Vector3(Max.X, Max.Y, Min.Z), matrix),
            Vector3.Transform(new Vector3(Min.X, Min.Y, Max.Z), matrix),
            Vector3.Transform(new Vector3(Max.X, Min.Y, Max.Z), matrix),
            Vector3.Transform(new Vector3(Min.X, Max.Y, Max.Z), matrix),
            Vector3.Transform(new Vector3(Max.X, Max.Y, Max.Z), matrix),
        };

        return CreateFromPoints(corners);
    }

    public bool Contains(Vector3 point)
    {
        return point.X >= Min.X && point.X <= Max.X &&
               point.Y >= Min.Y && point.Y <= Max.Y &&
               point.Z >= Min.Z && point.Z <= Max.Z;
    }

    public bool Intersects(BoundingBox other)
    {
        return Min.X <= other.Max.X && Max.X >= other.Min.X &&
               Min.Y <= other.Max.Y && Max.Y >= other.Min.Y &&
               Min.Z <= other.Max.Z && Max.Z >= other.Min.Z;
    }

    public static BoundingBox Merge(BoundingBox a, BoundingBox b)
    {
        return new BoundingBox(
            Vector3.Min(a.Min, b.Min),
            Vector3.Max(a.Max, b.Max));
    }
}

/// <summary>
/// Factory for creating primitive meshes.
/// </summary>
public static class MeshFactory
{
    /// <summary>
    /// Create a box mesh.
    /// </summary>
    public static Mesh CreateBox(float width, float height, float depth, Vector4 color)
    {
        var hw = width / 2;
        var hh = height / 2;
        var hd = depth / 2;

        var vertices = new List<Vertex>();
        var indices = new List<uint>();

        // Front face
        AddQuad(vertices, indices, color,
            new Vector3(-hw, -hh, hd), new Vector3(hw, -hh, hd),
            new Vector3(hw, hh, hd), new Vector3(-hw, hh, hd),
            Vector3.UnitZ);

        // Back face
        AddQuad(vertices, indices, color,
            new Vector3(hw, -hh, -hd), new Vector3(-hw, -hh, -hd),
            new Vector3(-hw, hh, -hd), new Vector3(hw, hh, -hd),
            -Vector3.UnitZ);

        // Top face
        AddQuad(vertices, indices, color,
            new Vector3(-hw, hh, hd), new Vector3(hw, hh, hd),
            new Vector3(hw, hh, -hd), new Vector3(-hw, hh, -hd),
            Vector3.UnitY);

        // Bottom face
        AddQuad(vertices, indices, color,
            new Vector3(-hw, -hh, -hd), new Vector3(hw, -hh, -hd),
            new Vector3(hw, -hh, hd), new Vector3(-hw, -hh, hd),
            -Vector3.UnitY);

        // Right face
        AddQuad(vertices, indices, color,
            new Vector3(hw, -hh, hd), new Vector3(hw, -hh, -hd),
            new Vector3(hw, hh, -hd), new Vector3(hw, hh, hd),
            Vector3.UnitX);

        // Left face
        AddQuad(vertices, indices, color,
            new Vector3(-hw, -hh, -hd), new Vector3(-hw, -hh, hd),
            new Vector3(-hw, hh, hd), new Vector3(-hw, hh, -hd),
            -Vector3.UnitX);

        return new Mesh(vertices.ToArray(), indices.ToArray()) { Name = "Box" };
    }

    /// <summary>
    /// Create a plane mesh.
    /// </summary>
    public static Mesh CreatePlane(float width, float depth, Vector4 color)
    {
        var hw = width / 2;
        var hd = depth / 2;

        var vertices = new[]
        {
            new Vertex(new Vector3(-hw, 0, -hd), Vector3.UnitY, new Vector2(0, 0), color),
            new Vertex(new Vector3(hw, 0, -hd), Vector3.UnitY, new Vector2(1, 0), color),
            new Vertex(new Vector3(hw, 0, hd), Vector3.UnitY, new Vector2(1, 1), color),
            new Vertex(new Vector3(-hw, 0, hd), Vector3.UnitY, new Vector2(0, 1), color),
        };

        var indices = new uint[] { 0, 1, 2, 0, 2, 3 };

        return new Mesh(vertices, indices) { Name = "Plane" };
    }

    /// <summary>
    /// Create a grid mesh for the floor.
    /// </summary>
    public static Mesh CreateGrid(float size, int divisions, Vector4 color)
    {
        var vertices = new List<Vertex>();
        var indices = new List<uint>();

        var step = size / divisions;
        var halfSize = size / 2;

        uint index = 0;

        // Create grid lines
        for (int i = 0; i <= divisions; i++)
        {
            var pos = -halfSize + i * step;

            // Lines along X
            vertices.Add(new Vertex(new Vector3(-halfSize, 0, pos), Vector3.UnitY, Vector2.Zero, color));
            vertices.Add(new Vertex(new Vector3(halfSize, 0, pos), Vector3.UnitY, Vector2.Zero, color));
            indices.Add(index++);
            indices.Add(index++);

            // Lines along Z
            vertices.Add(new Vertex(new Vector3(pos, 0, -halfSize), Vector3.UnitY, Vector2.Zero, color));
            vertices.Add(new Vertex(new Vector3(pos, 0, halfSize), Vector3.UnitY, Vector2.Zero, color));
            indices.Add(index++);
            indices.Add(index++);
        }

        return new Mesh(vertices.ToArray(), indices.ToArray()) { Name = "Grid" };
    }

    /// <summary>
    /// Create a skybox cube mesh.
    /// </summary>
    public static Mesh CreateSkybox()
    {
        var vertices = new[]
        {
            // Positions only for skybox
            new Vertex(new Vector3(-1, -1, -1), Vector3.Zero, Vector2.Zero, Vector4.One),
            new Vertex(new Vector3(1, -1, -1), Vector3.Zero, Vector2.Zero, Vector4.One),
            new Vertex(new Vector3(1, 1, -1), Vector3.Zero, Vector2.Zero, Vector4.One),
            new Vertex(new Vector3(-1, 1, -1), Vector3.Zero, Vector2.Zero, Vector4.One),
            new Vertex(new Vector3(-1, -1, 1), Vector3.Zero, Vector2.Zero, Vector4.One),
            new Vertex(new Vector3(1, -1, 1), Vector3.Zero, Vector2.Zero, Vector4.One),
            new Vertex(new Vector3(1, 1, 1), Vector3.Zero, Vector2.Zero, Vector4.One),
            new Vertex(new Vector3(-1, 1, 1), Vector3.Zero, Vector2.Zero, Vector4.One),
        };

        var indices = new uint[]
        {
            // Front
            0, 1, 2, 0, 2, 3,
            // Back
            5, 4, 7, 5, 7, 6,
            // Top
            3, 2, 6, 3, 6, 7,
            // Bottom
            4, 5, 1, 4, 1, 0,
            // Right
            1, 5, 6, 1, 6, 2,
            // Left
            4, 0, 3, 4, 3, 7
        };

        return new Mesh(vertices, indices) { Name = "Skybox" };
    }

    private static void AddQuad(List<Vertex> vertices, List<uint> indices, Vector4 color,
        Vector3 v0, Vector3 v1, Vector3 v2, Vector3 v3, Vector3 normal)
    {
        var baseIndex = (uint)vertices.Count;

        vertices.Add(new Vertex(v0, normal, new Vector2(0, 1), color));
        vertices.Add(new Vertex(v1, normal, new Vector2(1, 1), color));
        vertices.Add(new Vertex(v2, normal, new Vector2(1, 0), color));
        vertices.Add(new Vertex(v3, normal, new Vector2(0, 0), color));

        indices.Add(baseIndex);
        indices.Add(baseIndex + 1);
        indices.Add(baseIndex + 2);
        indices.Add(baseIndex);
        indices.Add(baseIndex + 2);
        indices.Add(baseIndex + 3);
    }
}

