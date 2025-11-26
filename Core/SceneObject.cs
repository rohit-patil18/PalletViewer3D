using System;
using System.Numerics;

namespace PalletViewer3D.Rendering.Core;

/// <summary>
/// A 3D object in the scene with transform, mesh, and material.
/// </summary>
public class SceneObject : IDisposable
{
    private bool _disposed;
    // Indicates whether this SceneObject instance owns the Mesh/Material
    // and is responsible for disposing them. Ownership is set at construction
    // time via the constructor overload that accepts ownership flags.
    private bool _ownsMesh;
    private bool _ownsMaterial;
    private Vector3 _position = Vector3.Zero;
    private Quaternion _rotation = Quaternion.Identity;
    private Vector3 _scale = Vector3.One;
    private Matrix4x4 _worldMatrix = Matrix4x4.Identity;
    private bool _worldMatrixDirty = true;

    public string Name { get; set; } = "Object";
    public Mesh? Mesh { get; set; }
    public Material? Material { get; set; }
    public bool IsVisible { get; set; } = true;
    public bool IsSelected { get; set; }

    /// <summary>
    /// Custom data that can be attached to the object.
    /// </summary>
    public object? Tag { get; set; }

    /// <summary>
    /// Create a new <see cref="SceneObject"/>.
    /// </summary>
    /// <param name="mesh">Optional mesh to assign.</param>
    /// <param name="material">Optional material to assign.</param>
    /// <param name="ownsMesh">If true, this instance will dispose <paramref name="mesh"/> when disposed.</param>
    /// <param name="ownsMaterial">If true, this instance will dispose <paramref name="material"/> when disposed.</param>
    /// <remarks>
    /// By default ownership flags are false. If resources are shared between multiple
    /// <see cref="SceneObject"/> instances, do not set ownership to true here — delegate
    /// lifecycle to a shared resource manager or reference-counting system instead.
    /// </remarks>
    public SceneObject(Mesh? mesh = null, Material? material = null, bool ownsMesh = false, bool ownsMaterial = false)
    {
        Mesh = mesh;
        Material = material;
        _ownsMesh = ownsMesh;
        _ownsMaterial = ownsMaterial;
    }

    public Vector3 Position
    {
        get => _position;
        set { _position = value; _worldMatrixDirty = true; }
    }

    public Quaternion Rotation
    {
        get => _rotation;
        set { _rotation = value; _worldMatrixDirty = true; }
    }

    public Vector3 Scale
    {
        get => _scale;
        set { _scale = value; _worldMatrixDirty = true; }
    }

    /// <summary>
    /// Rotation in Euler angles (degrees).
    /// </summary>
    public Vector3 EulerAngles
    {
        get => QuaternionToEuler(_rotation);
        set => Rotation = Quaternion.CreateFromYawPitchRoll(
            value.Y * MathF.PI / 180f,
            value.X * MathF.PI / 180f,
            value.Z * MathF.PI / 180f);
    }

    public Matrix4x4 WorldMatrix
    {
        get
        {
            if (_worldMatrixDirty)
            {
                _worldMatrix = Matrix4x4.CreateScale(_scale) *
                               Matrix4x4.CreateFromQuaternion(_rotation) *
                               Matrix4x4.CreateTranslation(_position);
                _worldMatrixDirty = false;
            }
            return _worldMatrix;
        }
    }

    /// <summary>
    /// Get the bounding box in world space.
    /// </summary>
    public BoundingBox WorldBoundingBox
    {
        get
        {
            if (Mesh == null)
                return new BoundingBox(_position, _position);

            return Mesh.BoundingBox.Transform(WorldMatrix);
        }
    }

    public void SetTransform(Vector3 position, Quaternion rotation, Vector3 scale)
    {
        _position = position;
        _rotation = rotation;
        _scale = scale;
        _worldMatrixDirty = true;
    }

    public void LookAt(Vector3 target, Vector3 up)
    {
        var direction = Vector3.Normalize(target - _position);
        var right = Vector3.Normalize(Vector3.Cross(up, direction));
        var actualUp = Vector3.Cross(direction, right);

        var matrix = new Matrix4x4(
            right.X, right.Y, right.Z, 0,
            actualUp.X, actualUp.Y, actualUp.Z, 0,
            direction.X, direction.Y, direction.Z, 0,
            0, 0, 0, 1);

        _rotation = Quaternion.CreateFromRotationMatrix(matrix);
        _worldMatrixDirty = true;
    }

    private static Vector3 QuaternionToEuler(Quaternion q)
    {
        var sinrCosp = 2 * (q.W * q.X + q.Y * q.Z);
        var cosrCosp = 1 - 2 * (q.X * q.X + q.Y * q.Y);
        var roll = MathF.Atan2(sinrCosp, cosrCosp);

        var sinp = 2 * (q.W * q.Y - q.Z * q.X);
        var pitch = MathF.Abs(sinp) >= 1
            ? MathF.CopySign(MathF.PI / 2, sinp)
            : MathF.Asin(sinp);

        var sinyCosp = 2 * (q.W * q.Z + q.X * q.Y);
        var cosyCosp = 1 - 2 * (q.Y * q.Y + q.Z * q.Z);
        var yaw = MathF.Atan2(sinyCosp, cosyCosp);

        return new Vector3(
            pitch * 180f / MathF.PI,
            yaw * 180f / MathF.PI,
            roll * 180f / MathF.PI);
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;

        // Only dispose resources that this instance owns. Do not dispose
        // shared resources that may be used by other SceneObject instances.
        if (_ownsMesh)
        {
            try { Mesh?.Dispose(); } catch { }
            Mesh = null;
        }

        if (_ownsMaterial)
        {
            try { Material?.Dispose(); } catch { }
            Material = null;
        }
    }
}

