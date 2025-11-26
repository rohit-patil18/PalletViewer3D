using System;
using System.Numerics;

namespace PalletViewer3D.Rendering.Core;

/// <summary>
/// Types of lights supported by the rendering engine.
/// </summary>
public enum LightType
{
    Directional,
    Point,
    Spot
}

/// <summary>
/// Base class for all light types.
/// </summary>
public abstract class Light
{
    public Vector3 Color { get; set; } = Vector3.One;
    public float Intensity { get; set; } = 1.0f;
    public bool IsEnabled { get; set; } = true;

    public abstract LightType Type { get; }

    /// <summary>
    /// Get the light data packed for GPU upload.
    /// </summary>
    public abstract LightData GetLightData();
}

/// <summary>
/// A directional light (like the sun).
/// </summary>
public class DirectionalLight : Light
{
    private Vector3 _direction = Vector3.Normalize(new Vector3(-0.5f, -1f, -0.5f));

    public Vector3 Direction
    {
        get => _direction;
        set
        {
            if (value.LengthSquared() < float.Epsilon)
                Console.WriteLine("Direction cannot be a zero vector.", nameof(value));
            else
                _direction = Vector3.Normalize(value);
        }
    }
    public override LightType Type => LightType.Directional;

    public override LightData GetLightData()
    {
        return new LightData
        {
            Position = Vector3.Zero,
            Direction = _direction,
            Color = Color,
            Intensity = Intensity,
            Type = (int)LightType.Directional,
            Range = 0,
            SpotAngle = 0,
            Padding = 0
        };
    }
}

/// <summary>
/// A point light that emits light in all directions.
/// </summary>
public class PointLight : Light
{
    public Vector3 Position { get; set; } = Vector3.Zero;
    public float Range { get; set; } = 10f;

    public override LightType Type => LightType.Point;

    public override LightData GetLightData()
    {
        return new LightData
        {
            Position = Position,
            Direction = Vector3.Zero,
            Color = Color,
            Intensity = Intensity,
            Type = (int)LightType.Point,
            Range = Range,
            SpotAngle = 0,
            Padding = 0
        };
    }
}

/// <summary>
/// A spotlight with a cone of light.
/// </summary>
public class SpotLight : Light
{
    private Vector3 _direction = -Vector3.UnitY;

    public Vector3 Position { get; set; } = Vector3.Zero;

    public Vector3 Direction
    {
        get => _direction;
        set => _direction = Vector3.Normalize(value);
    }

    public float Range { get; set; } = 10f;

    /// <summary>
    /// Spot angle in degrees.
    /// </summary>
    public float SpotAngle { get; set; } = 30f;

    public override LightType Type => LightType.Spot;

    public override LightData GetLightData()
    {
        return new LightData
        {
            Position = Position,
            Direction = _direction,
            Color = Color,
            Intensity = Intensity,
            Type = (int)LightType.Spot,
            Range = Range,
            SpotAngle = MathF.Cos(SpotAngle * MathF.PI / 180f),
            Padding = 0
        };
    }
}

/// <summary>
/// Light data structure for GPU upload (must be 16-byte aligned).
/// </summary>
public struct LightData
{
    public Vector3 Position;      // 12 bytes
    public float Range;           // 4 bytes
    public Vector3 Direction;     // 12 bytes
    public float SpotAngle;       // 4 bytes
    public Vector3 Color;         // 12 bytes
    public float Intensity;       // 4 bytes
    public int Type;              // 4 bytes
    public float Padding;         // 4 bytes (padding for alignment)
    public float Padding2;        // 4 bytes
    public float Padding3;        // 4 bytes
}

/// <summary>
/// Ambient lighting settings.
/// </summary>
public class AmbientLight
{
    public Vector3 SkyColor { get; set; } = new Vector3(0.5f, 0.6f, 0.8f);
    public Vector3 GroundColor { get; set; } = new Vector3(0.2f, 0.15f, 0.1f);
    public float Intensity { get; set; } = 0.3f;
}

