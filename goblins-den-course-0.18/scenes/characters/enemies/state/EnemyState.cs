using Godot;
using System;

[GlobalClass]
public partial class EnemyState : Node
{
    protected Enemy Enemy { get; private set; }
    protected EnemyStateData Data { get; private set; }
    private Action _animationCallback;
    private SceneTreeTimer _timer;
    private Action _timerCallback;
    protected bool Active { get; private set; } = true;
    public void Initialize(Enemy actor, EnemyStateData data) { Enemy = actor; Data = data; }
    protected void Transition(Enemy.State state, EnemyStateData data = null)
    {
        if (Active) Callable.From(() => { if (Active) Enemy.SwitchState(state, data); }).CallDeferred();
    }
    protected void OnAnimationFinished(Action callback)
    {
        _animationCallback = callback;
        Enemy.AnimationPlayer.AnimationFinished += HandleAnimationFinished;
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
        if (_animationCallback != null && IsInstanceValid(Enemy.AnimationPlayer))
            Enemy.AnimationPlayer.AnimationFinished -= HandleAnimationFinished;
        if (IsInstanceValid(_timer)) _timer.Timeout -= HandleTimeout;
        SetProcess(false);
        SetPhysicsProcess(false);
    }
    public override void _ExitTree() => Deactivate();
    public virtual bool CanGetHurt() => false;
    public virtual bool CanDie() => true;
    public virtual bool CanGetStunned() => false;
}
