using Godot;
using System;

public partial class HitStopServer : Node
{
    private bool _isPaused;
    private ulong _pauseStart;
    private GameEvents.ImpactIntensity _intensity;
    public override void _Ready()
    {
        ProcessMode = ProcessModeEnum.Always;
        GameEvents.Instance.ImpactFelt += OnImpactFelt;
    }
    public override void _ExitTree() => GameEvents.Instance.ImpactFelt -= OnImpactFelt;
    private void OnImpactFelt(GameEvents.ImpactIntensity intensity)
    {
        GetTree().Paused = true;
        _pauseStart = Time.GetTicksMsec();
        _isPaused = true;
        _intensity = intensity;
    }
    public override void _Process(double delta)
    {
        ulong duration = _intensity switch { GameEvents.ImpactIntensity.Low => 50, GameEvents.ImpactIntensity.Medium => 70, _ => 100 };
        if (_isPaused && Time.GetTicksMsec() - _pauseStart > duration)
        {
            _isPaused = false;
            GetTree().Paused = false;
        }
    }
}
