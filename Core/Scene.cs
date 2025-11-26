using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;

namespace PalletViewer3D.Rendering.Core;

/// <summary>
/// A 3D scene containing objects, lights, and environment settings.
/// </summary>
public class Scene : IDisposable
{
    private bool _disposed;
    private readonly List<SceneObject> _objects = new();
    private readonly List<Light> _lights = new();

    public IReadOnlyList<SceneObject> Objects => _objects;
    public IReadOnlyList<Light> Lights => _lights;

    public Camera Camera { get; } = new();
    public AmbientLight AmbientLight { get; } = new();

    // Environment settings
    public Vector4 BackgroundColor { get; set; } = new(0.15f, 0.17f, 0.22f, 1.0f);
    public bool ShowGrid { get; set; } = true;
    public bool ShowSkybox { get; set; } = true;
    public SceneObject? GridObject { get; set; }
    public SceneObject? SkyboxObject { get; set; }

    /// <summary>
    /// Add an object to the scene.
    /// </summary>
    public void AddObject(SceneObject obj)
    {
        _objects.Add(obj);
    }

    /// <summary>
    /// Remove an object from the scene.
    /// </summary>
    public bool RemoveObject(SceneObject obj)
    {
        return _objects.Remove(obj);
    }

    /// <summary>
    /// Clear all objects from the scene.
    /// </summary>
    public void ClearObjects()
    {
        foreach (var obj in _objects.ToList())
        {
            obj.Dispose();
        }
        _objects.Clear();
    }

    /// <summary>
    /// Add a light to the scene.
    /// </summary>
    public void AddLight(Light light)
    {
        _lights.Add(light);
    }

    /// <summary>
    /// Remove a light from the scene.
    /// </summary>
    public bool RemoveLight(Light light)
    {
        return _lights.Remove(light);
    }

    /// <summary>
    /// Get all visible objects for rendering.
    /// </summary>
    public IEnumerable<SceneObject> GetVisibleObjects()
    {
        return _objects.Where(o => o.IsVisible);
    }

    /// <summary>
    /// Get all enabled lights.
    /// </summary>
    public IEnumerable<Light> GetEnabledLights()
    {
        return _lights.Where(l => l.IsEnabled);
    }

    /// <summary>
    /// Calculate the bounding box of all objects in the scene.
    /// </summary>
    public BoundingBox CalculateBoundingBox()
    {
        if (_objects.Count == 0)
            return new BoundingBox(Vector3.Zero, Vector3.One);

        var bounds = _objects[0].WorldBoundingBox;

        for (int i = 1; i < _objects.Count; i++)
        {
            bounds = BoundingBox.Merge(bounds, _objects[i].WorldBoundingBox);
        }

        return bounds;
    }

    /// <summary>
    /// Perform ray picking to find the closest object.
    /// </summary>
    public SceneObject? PickObject(Ray ray)
    {
        SceneObject? closestObject = null;
        var closestDistance = float.MaxValue;

        foreach (var obj in _objects.Where(o => o.IsVisible))
        {
            var bounds = obj.WorldBoundingBox;

            if (ray.IntersectsAABB(bounds.Min, bounds.Max, out var distance))
            {
                if (distance < closestDistance)
                {
                    closestDistance = distance;
                    closestObject = obj;
                }
            }
        }

        return closestObject;
    }

    /// <summary>
    /// Frame all objects in the camera view.
    /// </summary>
    public void FrameAll()
    {
        if (_objects.Count == 0)
        {
            Camera.Reset();
            return;
        }

        var bounds = CalculateBoundingBox();
        Camera.FrameBoundingBox(bounds.Min, bounds.Max);
    }

    /// <summary>
    /// Set up default lighting for the scene.
    /// </summary>
    public void SetupDefaultLighting()
    {
        _lights.Clear();

        // Main directional light (sun-like)
        AddLight(new DirectionalLight
        {
            Direction = Vector3.Normalize(new Vector3(-0.5f, -1f, -0.3f)),
            Color = new Vector3(1.0f, 0.98f, 0.95f),
            Intensity = 1.0f
        });

        // Fill light from opposite side
        AddLight(new DirectionalLight
        {
            Direction = Vector3.Normalize(new Vector3(0.5f, -0.5f, 0.5f)),
            Color = new Vector3(0.7f, 0.8f, 1.0f),
            Intensity = 0.3f
        });

        // Rim/back light
        AddLight(new DirectionalLight
        {
            Direction = Vector3.Normalize(new Vector3(0f, -0.3f, 1f)),
            Color = new Vector3(1.0f, 0.95f, 0.9f),
            Intensity = 0.2f
        });

        // Set ambient light
        AmbientLight.SkyColor = new Vector3(0.4f, 0.45f, 0.6f);
        AmbientLight.GroundColor = new Vector3(0.2f, 0.18f, 0.15f);
        AmbientLight.Intensity = 0.25f;
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;

        foreach (var light in _lights)
        {
            (light as IDisposable)?.Dispose();
        }
        _lights.Clear();

        foreach (var obj in _objects)
        {
            obj.Dispose();
        }
        _objects.Clear();

        GridObject?.Dispose();
        SkyboxObject?.Dispose();

        (AmbientLight as IDisposable)?.Dispose();
        (Camera as IDisposable)?.Dispose();
    }
}

