using System;
using System.Numerics;
using Veldrid;

namespace PalletViewer3D.Rendering.Core;

/// <summary>
/// Material properties for physically-based rendering.
/// </summary>
public class Material : IDisposable
{
    private bool _disposed;

    public string Name { get; set; } = "Default";

    // PBR properties
    public Vector4 BaseColor { get; set; } = Vector4.One;
    public float Metallic { get; set; } = 0.0f;
    public float Roughness { get; set; } = 0.5f;
    public float AmbientOcclusion { get; set; } = 1.0f;
    public Vector3 EmissiveColor { get; set; } = Vector3.Zero;
    public float EmissiveIntensity { get; set; } = 0.0f;

    // Textures (optional)
    public Texture? AlbedoTexture { get; set; }
    public Texture? NormalTexture { get; set; }
    public Texture? MetallicRoughnessTexture { get; set; }
    public Texture? EmissiveTexture { get; set; }

    // Texture views
    public TextureView? AlbedoTextureView { get; set; }
    public TextureView? NormalTextureView { get; set; }
    public TextureView? MetallicRoughnessTextureView { get; set; }
    public TextureView? EmissiveTextureView { get; set; }

    // Rendering properties
    public bool DoubleSided { get; set; } = false;
    public float AlphaCutoff { get; set; } = 0.5f;
    public BlendMode BlendMode { get; set; } = BlendMode.Opaque;

    /// <summary>
    /// Get the material data packed for GPU upload.
    /// </summary>
    public MaterialData GetMaterialData()
    {
        return new MaterialData
        {
            BaseColor = BaseColor,
            Metallic = Metallic,
            Roughness = Roughness,
            AmbientOcclusion = AmbientOcclusion,
            Padding1 = 0,
            EmissiveColor = EmissiveColor,
            EmissiveIntensity = EmissiveIntensity,
            HasAlbedoTexture = AlbedoTexture != null ? 1 : 0,
            HasNormalTexture = NormalTexture != null ? 1 : 0,
            HasMetallicRoughnessTexture = MetallicRoughnessTexture != null ? 1 : 0,
            HasEmissiveTexture = EmissiveTexture != null ? 1 : 0,
            AlphaCutoff = AlphaCutoff,
            Padding2 = 0
        };
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;

        AlbedoTextureView?.Dispose();
        NormalTextureView?.Dispose();
        MetallicRoughnessTextureView?.Dispose();
        EmissiveTextureView?.Dispose();

        AlbedoTexture?.Dispose();
        NormalTexture?.Dispose();
        MetallicRoughnessTexture?.Dispose();
        EmissiveTexture?.Dispose();
    }
}

/// <summary>
/// Blend modes for materials.
/// </summary>
public enum BlendMode
{
    Opaque,
    AlphaBlend,
    Additive
}

/// <summary>
/// Material data structure for GPU upload (must be 16-byte aligned).
/// </summary>
public struct MaterialData
{
    public Vector4 BaseColor;           // 16 bytes
    public float Metallic;              // 4 bytes
    public float Roughness;             // 4 bytes
    public float AmbientOcclusion;      // 4 bytes
    public float Padding1;              // 4 bytes
    public Vector3 EmissiveColor;       // 12 bytes
    public float EmissiveIntensity;     // 4 bytes
    public int HasAlbedoTexture;        // 4 bytes
    public int HasNormalTexture;        // 4 bytes
    public int HasMetallicRoughnessTexture; // 4 bytes
    public int HasEmissiveTexture;      // 4 bytes
    public float AlphaCutoff;           // 4 bytes
    public float Padding2;              // 4 bytes
}
/// <summary>
/// Factory for creating common material presets.
/// </summary>
public static class MaterialPresets
{
    public static Material CreateWood()
    {
        return new Material
        {
            Name = "Wood",
            BaseColor = new Vector4(0.55f, 0.35f, 0.2f, 1.0f),
            Metallic = 0.0f,
            Roughness = 0.8f
        };
    }

    public static Material CreateCardboard()
    {
        return new Material
        {
            Name = "Cardboard",
            BaseColor = new Vector4(0.76f, 0.60f, 0.42f, 1.0f),
            Metallic = 0.0f,
            Roughness = 0.9f
        };
    }

    public static Material CreatePlastic(Vector4 color)
    {
        return new Material
        {
            Name = "Plastic",
            BaseColor = color,
            Metallic = 0.0f,
            Roughness = 0.4f
        };
    }

    public static Material CreateMetal(Vector4 color)
    {
        return new Material
        {
            Name = "Metal",
            BaseColor = color,
            Metallic = 1.0f,
            Roughness = 0.3f
        };
    }

    public static Material CreateGlass()
    {
        return new Material
        {
            Name = "Glass",
            BaseColor = new Vector4(0.9f, 0.95f, 1.0f, 0.3f),
            Metallic = 0.0f,
            Roughness = 0.1f,
            BlendMode = BlendMode.AlphaBlend
        };
    }

    public static Material CreatePallet()
    {
        return new Material
        {
            Name = "Pallet",
            BaseColor = new Vector4(0.6f, 0.45f, 0.25f, 1.0f),
            Metallic = 0.0f,
            Roughness = 0.85f
        };
    }

    public static Material CreateBox(int index)
    {
        // Generate varied colors for different boxes
        var colors = new[]
        {
            new Vector4(0.76f, 0.60f, 0.42f, 1.0f), // Cardboard brown
            new Vector4(0.8f, 0.65f, 0.45f, 1.0f),  // Light brown
            new Vector4(0.7f, 0.55f, 0.38f, 1.0f),  // Medium brown
            new Vector4(0.85f, 0.7f, 0.5f, 1.0f),   // Tan
            new Vector4(0.65f, 0.5f, 0.35f, 1.0f),  // Dark brown
        };

        return new Material
        {
            Name = $"Box_{index}",
            BaseColor = colors[index % colors.Length],
            Metallic = 0.0f,
            Roughness = 0.85f
        };
    }
}

