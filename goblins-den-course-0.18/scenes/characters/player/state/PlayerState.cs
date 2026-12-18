using Godot;
using System;

[GlobalClass]
public partial class PlayerState : Node
{
    protected Player Player { get; private set; }
    protected PlayerStateData Data { get; private set; }
    private Action _animationCallback;
    private SceneTreeTimer _timer;
    private Action _timerCallback;
    protected bool Active { get; private set; } = true;
    public void Initialize(Player actor, PlayerStateData data) { Player = actor; Data = data; }
    protected void Transition(Player.State state, PlayerStateData data = null)
    {
        if (Active) Callable.From(() => { if (Active) Player.SwitchState(state, data); }).CallDeferred();
    }
    protected void OnAnimationFinished(Action callback)
    {
        _animationCallback = callback;
        Player.AnimationPlayer.AnimationFinished += HandleAnimationFinished;
    }
    private void HandleAnimationFinished(StringName name) { if (Active) _animationCallback?.Invoke(); }
    protected void After(double seconds, Action callback)
    {
        _timer = GetTree().CreateTimer(seconds);
        _timerCallback = callback;
        _timer.Timeout += HandleTimeout;
    }
    private void HandleTimeout() { if (Active) _timerCallback?.Invoke(); }
    public void Deactivate()
    {
        if (!Active) return;
        Active = false;
        if (_animationCallback != null && IsInstanceValid(Player.AnimationPlayer))
            Player.AnimationPlayer.AnimationFinished -= HandleAnimationFinished;
        if (IsInstanceValid(_timer)) _timer.Timeout -= HandleTimeout;
        SetProcess(false);
        SetPhysicsProcess(false);
    }
    public override void _ExitTree() => Deactivate();
    public virtual bool CanGetHurt() => true;
    public virtual bool CanDie() => true;
    
}
