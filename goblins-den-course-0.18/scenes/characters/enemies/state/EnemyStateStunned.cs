using Godot;
using System;

[GlobalClass]
public partial class EnemyStateStunned : EnemyState
{
    private readonly ulong _start = Time.GetTicksMsec();
    public override void _EnterTree()
    {
        Enemy.AnimationPlayer.Play("stunned");
        float knockback = Data.KnockbackForce != 0 ? Data.KnockbackForce : 2;
        Enemy.PushbackForce += Data.ImpactDirection * knockback;
    }
    public override void _PhysicsProcess(double delta)
    {
        Enemy.Velocity = Enemy.Velocity.MoveToward(Vector3.Zero, (float)delta * 10);
        Enemy.ProcessMovement(delta);
        if (Time.GetTicksMsec() - _start > (ulong)Enemy.DurationStun)
        {
            Enemy.EmitSignal(Enemy.SignalName.Screamed);
            Transition(Enemy.State.Moving);
        }
    }
    public override bool CanGetHurt() => true;
    public override bool CanGetStunned() => true;
}
