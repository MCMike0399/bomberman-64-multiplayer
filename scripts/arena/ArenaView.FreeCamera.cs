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

    private readonly record struct CameraMark(Vector3 Pivot, float Yaw, float Pitch, float Distance, string? TargetId);
    private CameraMark? _shotStart, _shotEnd;
    private float? _shotProgress;

    public const float ShotSeconds = 4;
    public bool HasShotStart => _shotStart.HasValue;
    public bool HasShotEnd => _shotEnd.HasValue;
    public bool PlayingShot => _shotProgress.HasValue;

    public void MarkFreeCamera(bool start)
    {
        _shotProgress = null;
        var targetId = _freeCameraTarget is null ? null : _entities.FirstOrDefault(pair => pair.Value == _freeCameraTarget).Key;
        var mark = new CameraMark(_freeCameraPivot, _freeCameraYaw, _freeCameraPitch, _freeCameraDistance, targetId);
        if (start) _shotStart = mark;
        else _shotEnd = mark;
    }

    public void ToggleFreeCameraShot()
    {
        if (PlayingShot)
        {
            _shotProgress = null;
            return;
        }
        if (_shotStart is not { } start || _shotEnd is not { } end) return;
        _freeCameraTarget = start.TargetId is { } id && id == end.TargetId &&
            _entities.GetValueOrDefault(id) is BomberModel actor && _livingBombers.Contains(actor) ? actor : null;
        _shotProgress = 0;
        AdvanceFreeCameraShot(0);
    }

    public void AdvanceFreeCameraShot(float seconds)
    {
        if (_shotProgress is not { } progress || _shotStart is not { } start || _shotEnd is not { } end) return;
        progress = Mathf.Min(1, progress + seconds / ShotSeconds);
        _shotProgress = progress < 1 ? progress : null;
        float t = Mathf.SmoothStep(0, 1, progress);
        _freeCameraYaw = Mathf.LerpAngle(start.Yaw, end.Yaw, t);
        _freeCameraPitch = Mathf.Lerp(start.Pitch, end.Pitch, t);
        _freeCameraDistance = Mathf.Lerp(start.Distance, end.Distance, t);
        if (_freeCameraTarget is null)
        {
            _freeCameraPivot = start.Pivot.Lerp(end.Pivot, t);
            PlaceFreeCamera();
        }
        else UpdateFreeCamera();
    }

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
        ClearCameraShot();
        _terrain?.SetFreeCameraActive(false);
        _camera.MakeCurrent();
        UpdateNameplateVisibility();
    }

    private void ClearCameraShot()
    {
        _shotProgress = null;
        _shotStart = _shotEnd = null;
    }

    public void ResetFreeCamera()
    {
        _shotProgress = null;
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
        _shotProgress = null;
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
        _shotProgress = null;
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
            _shotProgress = null;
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
