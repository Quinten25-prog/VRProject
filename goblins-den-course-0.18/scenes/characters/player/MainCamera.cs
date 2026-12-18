using Godot;
using System;

[GlobalClass]
public partial class MainCamera : XRCamera3D
{
    private bool _isShaking;
    private ulong _shakeStart;
    private Transform3D _initialTransform;
    private GameEvents.ImpactIntensity _intensity;
    public override void _Ready() => GameEvents.Instance.ImpactFelt += OnImpactFelt;
    public override void _ExitTree() => GameEvents.Instance.ImpactFelt -= OnImpactFelt;
    public override void _Process(double delta)
    {
        if (!_isShaking) return;
        ulong duration = _intensity switch { GameEvents.ImpactIntensity.Low => 140, GameEvents.ImpactIntensity.Medium => 200, _ => 260 };
        var transform = Transform;
        if (Time.GetTicksMsec() - _shakeStart < duration)
        {
            double intensity = _intensity switch { GameEvents.ImpactIntensity.Low => 0.05, GameEvents.ImpactIntensity.Medium => 0.1, _ => 0.15 };
            transform.Origin = _initialTransform.Origin + new Vector3((float)GD.RandRange(-intensity, intensity), (float)GD.RandRange(-intensity, intensity), 0);
        }
        else { transform.Origin = _initialTransform.Origin; _isShaking = false; }
        Transform = transform;
    }
    private void OnImpactFelt(GameEvents.ImpactIntensity intensity)
    {
        if (_isShaking) return;
        _isShaking = true;
        _shakeStart = Time.GetTicksMsec();
        _initialTransform = Transform;
        _intensity = intensity;
    }
}
