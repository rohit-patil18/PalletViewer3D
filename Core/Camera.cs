using System;
using System.Numerics;

namespace PalletViewer3D.Rendering.Core;

/// <summary>
/// 3D camera with orbit, pan, and zoom capabilities.
/// </summary>
public class Camera
{
    private Vector3 _position;
    private Vector3 _target;
    private Vector3 _up;
    private float _fov;
    private float _aspectRatio;
    private float _nearPlane;
    private float _farPlane;

    // Orbit parameters
    private float _orbitDistance;
    private float _orbitYaw;   // Horizontal angle (radians)
    private float _orbitPitch; // Vertical angle (radians)

    // Cached matrices
    private Matrix4x4 _viewMatrix;
    private Matrix4x4 _projectionMatrix;
    private bool _viewDirty = true;
    private bool _projectionDirty = true;

    public Vector3 Position
    {
        get => _position;
        set { _position = value; _viewDirty = true; }
    }

    public Vector3 Target
    {
        get => _target;
        set { _target = value; _viewDirty = true; }
    }

    public Vector3 Up
    {
        get => _up;
        set { _up = value; _viewDirty = true; }
    }

    public float FieldOfView
    {
        get => _fov;
        set { _fov = Math.Clamp(value, 1f, 179f); _projectionDirty = true; }
    }

    public float AspectRatio
    {
        get => _aspectRatio;
        set { _aspectRatio = value; _projectionDirty = true; }
    }

    public float NearPlane
    {
        get => _nearPlane;
        set
        {
            var newNear = Math.Max(0.001f, value);
            // Ensure near is strictly less than far; if the requested near would
            // be >= far, push the far plane out to preserve the caller's intent.
            if (newNear >= _farPlane)
            {
                _farPlane = newNear + 1f;
            }
            _nearPlane = newNear;
            _projectionDirty = true;
        }
    }

    public float FarPlane
    {
        get => _farPlane;
        set
        {
            // Ensure far is always at least 1 unit greater than near.
            _farPlane = Math.Max(_nearPlane + 1f, value);
            _projectionDirty = true;
        }
    }

    public float OrbitDistance
    {
        get => _orbitDistance;
        set { _orbitDistance = Math.Max(0.1f, value); UpdateOrbitPosition(); }
    }

    public float OrbitYaw
    {
        get => _orbitYaw;
        set { _orbitYaw = value; UpdateOrbitPosition(); }
    }

    public float OrbitPitch
    {
        get => _orbitPitch;
        set { _orbitPitch = Math.Clamp(value, -MathF.PI / 2 + 0.01f, MathF.PI / 2 - 0.01f); UpdateOrbitPosition(); }
    }

    public Matrix4x4 ViewMatrix
    {
        get
        {
            if (_viewDirty)
            {
                _viewMatrix = Matrix4x4.CreateLookAt(_position, _target, _up);
                _viewDirty = false;
            }
            return _viewMatrix;
        }
    }

    public Matrix4x4 ProjectionMatrix
    {
        get
        {
            if (_projectionDirty)
            {
                _projectionMatrix = Matrix4x4.CreatePerspectiveFieldOfView(
                    _fov * MathF.PI / 180f,
                    _aspectRatio,
                    _nearPlane,
                    _farPlane);
                _projectionDirty = false;
            }
            return _projectionMatrix;
        }
    }

    public Matrix4x4 ViewProjectionMatrix => ViewMatrix * ProjectionMatrix;

    /// <summary>
    /// Get the forward direction of the camera.
    /// </summary>
    /// <remarks>
    /// This is not normalized, so it is not a unit vector. If the camera is at the origin,
    /// the forward direction is the negative Z axis.
    /// </remarks>
    public Vector3 Forward
    {
        get
        {
            var dir = _target - _position;
            return dir.LengthSquared() > 1e-8f ? Vector3.Normalize(dir) : -Vector3.UnitZ;
        }
    }


    /// <summary>
    /// Get the right direction of the camera.
    /// </summary>
    public Vector3 Right => Vector3.Normalize(Vector3.Cross(Forward, _up));

    public Camera()
    {
        _position = new Vector3(0, 5, 10);
        _target = Vector3.Zero;
        _up = Vector3.UnitY;
        _fov = 45f;
        _aspectRatio = 16f / 9f;
        _nearPlane = 0.1f;
        _farPlane = 1000f;
        _orbitDistance = 10f;
        _orbitYaw = 0f;
        _orbitPitch = 0.3f;

        UpdateOrbitPosition();
    }

    /// <summary>
    /// Set the camera to orbit around the target point.
    /// </summary>
    public void SetOrbit(Vector3 target, float distance, float yaw, float pitch)
    {
        _target = target;
        _orbitDistance = Math.Max(0.1f, distance);
        _orbitYaw = yaw;
        _orbitPitch = Math.Clamp(pitch, -MathF.PI / 2 + 0.01f, MathF.PI / 2 - 0.01f);
        UpdateOrbitPosition();
    }

    /// <summary>
    /// Rotate the camera around the target (orbit).
    /// </summary>
    public void Orbit(float deltaYaw, float deltaPitch)
    {
        _orbitYaw += deltaYaw;
        _orbitPitch = Math.Clamp(_orbitPitch + deltaPitch, -MathF.PI / 2 + 0.01f, MathF.PI / 2 - 0.01f);
        UpdateOrbitPosition();
    }

    /// <summary>
    /// Zoom in/out by adjusting orbit distance.
    /// </summary>
    public void Zoom(float delta)
    {
        _orbitDistance = Math.Max(0.1f, _orbitDistance * (1f - delta * 0.1f));
        UpdateOrbitPosition();
    }

    /// <summary>
    /// Pan the camera (move target and position together).
    /// </summary>
    public void Pan(float deltaX, float deltaY)
    {
        var right = Right;
        var up = Vector3.Normalize(Vector3.Cross(right, Forward));

        var panSpeed = _orbitDistance * 0.002f;
        var offset = right * (-deltaX * panSpeed) + up * (deltaY * panSpeed);

        _target += offset;
        UpdateOrbitPosition();
    }

    /// <summary>
    /// Reset camera to default position.
    /// </summary>
    public void Reset()
    {
        _target = Vector3.Zero;
        _orbitDistance = 10f;
        _orbitYaw = 0f;
        _orbitPitch = 0.3f;
        UpdateOrbitPosition();
    }

    /// <summary>
    /// Frame a bounding box to fit it in view.
    /// </summary>
    public void FrameBoundingBox(Vector3 min, Vector3 max)
    {
        var center = (min + max) * 0.5f;
        var size = max - min;
        var maxDimension = Math.Max(Math.Max(size.X, size.Y), size.Z);

        _target = center;
        _orbitDistance = Math.Max(0.1f, maxDimension * 2f);
        UpdateOrbitPosition();
    }
    private void UpdateOrbitPosition()
    {
        // Calculate position from spherical coordinates
        var x = MathF.Cos(_orbitPitch) * MathF.Sin(_orbitYaw);
        var y = MathF.Sin(_orbitPitch);
        var z = MathF.Cos(_orbitPitch) * MathF.Cos(_orbitYaw);

        _position = _target + new Vector3(x, y, z) * _orbitDistance;
        _viewDirty = true;
    }

    /// <summary>
    /// Convert screen coordinates to a world ray.
    /// </summary>
    public Ray ScreenToWorldRay(float screenX, float screenY, float screenWidth, float screenHeight)
    {
        // Convert to normalized device coordinates
        var ndcX = (2f * screenX / screenWidth) - 1f;
        var ndcY = 1f - (2f * screenY / screenHeight);

        // Create inverse matrices
        Matrix4x4.Invert(ProjectionMatrix, out var invProj);
        Matrix4x4.Invert(ViewMatrix, out var invView);

        if (invProj == Matrix4x4.Identity || invView == Matrix4x4.Identity)
        {
            Console.WriteLine("Camera matrices are non-invertible");

            // Return a ray
            return new Ray(new Vector3(0, 0, 0), Vector3.Normalize(new Vector3(0, 0, -1)));
        }

        // Transform to view space
        var rayClip = new Vector4(ndcX, ndcY, -1f, 1f);
        var rayEye = Vector4.Transform(rayClip, invProj);
        rayEye = new Vector4(rayEye.X, rayEye.Y, -1f, 0f);

        // Transform to world space
        var rayWorld = Vector4.Transform(rayEye, invView);
        var rayDirection = Vector3.Normalize(new Vector3(rayWorld.X, rayWorld.Y, rayWorld.Z));

        return new Ray(_position, rayDirection);
    }
}

/// <summary>
/// A ray in 3D space.
/// </summary>
public readonly struct Ray
{
    public Vector3 Origin { get; }
    public Vector3 Direction { get; }

    public Ray(Vector3 origin, Vector3 direction)
    {
        Origin = origin;
        Direction = Vector3.Normalize(direction);
    }

    public Vector3 GetPoint(float distance) => Origin + Direction * distance;

    /// <summary>
    /// Test intersection with an axis-aligned bounding box.
    /// </summary>
    public bool IntersectsAABB(Vector3 min, Vector3 max, out float distance)
    {
        distance = 0;
        var tmin = float.NegativeInfinity;
        var tmax = float.PositiveInfinity;

        for (int i = 0; i < 3; i++)
        {
            var origin = i switch { 0 => Origin.X, 1 => Origin.Y, _ => Origin.Z };
            var dir = i switch { 0 => Direction.X, 1 => Direction.Y, _ => Direction.Z };
            var minVal = i switch { 0 => min.X, 1 => min.Y, _ => min.Z };
            var maxVal = i switch { 0 => max.X, 1 => max.Y, _ => max.Z };

            if (MathF.Abs(dir) < 1e-8f)
            {
                if (origin < minVal || origin > maxVal)
                    return false;
            }
            else
            {
                var t1 = (minVal - origin) / dir;
                var t2 = (maxVal - origin) / dir;

                if (t1 > t2) (t1, t2) = (t2, t1);

                tmin = MathF.Max(tmin, t1);
                tmax = MathF.Min(tmax, t2);

                if (tmin > tmax)
                    return false;
            }
        }

        distance = tmin >= 0 ? tmin : tmax;
        return distance >= 0;
    }
}

