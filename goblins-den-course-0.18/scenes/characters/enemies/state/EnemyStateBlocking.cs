using Godot;
using System;

[GlobalClass]
public partial class EnemyStateBlocking : EnemyState
{
    public override void _EnterTree()
    {
        Enemy.AnimationPlayer.Play("block");
        GameEvents.Instance.EmitSignal(GameEvents.SignalName.ImpactFelt, (int)GameEvents.ImpactIntensity.Low);
        FxHelper.Instance.CreateMetalSpark(Enemy.Equipment.ShieldPlaceholder.GlobalPosition);
        AudioManager.Instance.Play("block", Enemy.ActionAudioStreamPlayer);
        Enemy.PushbackForce += Data.ImpactDirection * 2;
    }
    public override void _PhysicsProcess(double delta)
    {
        Enemy.Velocity = Enemy.Velocity.MoveToward(Vector3.Zero, (float)delta * 10);
        Enemy.ProcessMovement(delta);
        if (Enemy.Velocity == Vector3.Zero) Transition(Enemy.State.Moving);
    }
}
