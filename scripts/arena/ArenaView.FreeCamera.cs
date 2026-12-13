using Godot;
using BlastCircuit.Arena.Models;

namespace BlastCircuit.Arena;

public partial class ArenaView
{
    private const uint BattleAnnotationLayer = 1u << 19;
    private Camera3D _freeCamera = null!;
    private BomberModel? _freeCameraTarget;
    private Vector3 _freeCameraPivot;
    private float _freeCameraYaw, _freeCameraPitch, _freeCameraDistance;

    public string? FreeCameraSubject => _freeCameraTarget?.DisplayName;

    public void OpenFreeCamera()
    {
        if (_freeCamera is null)
        {
            _freeCamera = new Camera3D
            {
                Name = "FreeCamera", Fov = _camera.Fov, Near = _camera.Near,
                CullMask = _camera.CullMask & ~BattleAnnotationLayer
            };
            AddChild(_freeCamera);
        }
        ResetFreeCamera();
        _freeCamera.MakeCurrent();
        UpdateNameplateVisibility();
    }

    public void CloseFreeCamera()
    {
        _freeCameraTarget = null;
        _terrain?.SetFreeCameraActive(false);
        _camera.MakeCurrent();
        UpdateNameplateVisibility();
    }

    public void ResetFreeCamera()
    {
        _freeCameraTarget = null;
        _terrain!.SetFreeCameraActive(true);
        _freeCamera.Far = _camera.Far;
        var view = _camera.GetCameraTransform();
        var center = _stageAssembly.ToGlobal(new Vector3(_terrain!.Width / 2f, 2, _terrain.Depth / 2f));
        _freeCameraDistance = (view.Origin - center).Dot(view.Basis.Z);
        _freeCameraPivot = view.Origin - view.Basis.Z * _freeCameraDistance;
        _freeCameraYaw = Mathf.Atan2(view.Basis.Z.X, view.Basis.Z.Z);
        _freeCameraPitch = Mathf.Asin(view.Basis.Z.Y);
        PlaceFreeCamera();
    }

    public void CycleFreeCameraSubject(int direction)
    {
        int previous = _freeCameraTarget is null ? 0 : _livingBombers.IndexOf(_freeCameraTarget) + 1;
        int next = (previous + direction + _livingBombers.Count + 1) % (_livingBombers.Count + 1);
        if (next == 0)
        {
            ResetFreeCamera();
            return;
        }
        if (previous == 0) _freeCameraDistance = 6.2f;
        _freeCameraTarget = _livingBombers[next - 1];
        UpdateFreeCamera();
    }

    public void MoveFreeCamera(Vector2 orbit, Vector2 pan, float zoom)
    {
        if (orbit == Vector2.Zero && pan == Vector2.Zero && zoom == 0) return;
        _freeCameraYaw = Mathf.Wrap(_freeCameraYaw + orbit.X, -Mathf.Pi, Mathf.Pi);
        _freeCameraPitch = Mathf.Clamp(_freeCameraPitch + orbit.Y, Mathf.DegToRad(16), Mathf.DegToRad(82));
        _freeCameraDistance = Mathf.Clamp(_freeCameraDistance * Mathf.Exp(zoom), 2.8f,
            Mathf.Max(_terrain!.Width, _terrain.Depth) * 3.5f);
        if (pan != Vector2.Zero)
        {
            _freeCameraTarget = null;
            var right = new Vector3(Mathf.Cos(_freeCameraYaw), 0, -Mathf.Sin(_freeCameraYaw));
            var back = new Vector3(-right.Z, 0, right.X);
            var point = _freeCameraPivot + (right * pan.X + back * pan.Y) * _freeCameraDistance;
            point.X = Mathf.Clamp(point.X, -3, _terrain.Width + 3);
            point.Z = Mathf.Clamp(point.Z, -3, _terrain.Depth + 3);
            _freeCameraPivot = point;
        }
        PlaceFreeCamera();
    }

    private void UpdateFreeCamera()
    {
        if (_freeCameraTarget is null) return;
        if (!_livingBombers.Contains(_freeCameraTarget))
        {
            _freeCameraTarget = null;
            return;
        }
        _freeCameraPivot = _freeCameraTarget.ToGlobal(new Vector3(0, .78f, 0));
        PlaceFreeCamera();
    }

    private void PlaceFreeCamera()
    {
        float horizontal = Mathf.Cos(_freeCameraPitch);
        var direction = new Vector3(Mathf.Sin(_freeCameraYaw) * horizontal, Mathf.Sin(_freeCameraPitch),
            Mathf.Cos(_freeCameraYaw) * horizontal);
        var eye = _freeCameraPivot + direction * _freeCameraDistance;
        var localEye = _stageAssembly.ToLocal(eye);
        float floor = _terrain!.Surface(localEye.X, localEye.Z);
        float minHeight = _stageAssembly.ToGlobal(new Vector3(localEye.X, floor + .35f, localEye.Z)).Y;
        eye.Y = Mathf.Max(eye.Y, minHeight);
        _freeCamera.LookAtFromPosition(eye, _freeCameraPivot);
    }
}
