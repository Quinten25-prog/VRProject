using Godot;
using System;

[GlobalClass]
public partial class EnemyStateMoving : EnemyState
{
    public override void _EnterTree() => Enemy.AnimationPlayer.Play("idle");
    public override void _PhysicsProcess(double delta)
    {
        if (Enemy.HasRegisteredPlayer())
        {
            var target = Enemy.Player.GlobalPosition;
            target.Y = Enemy.GlobalPosition.Y;
            if (!Enemy.GlobalPosition.IsEqualApprox(target))
            {
                var transform = Enemy.GlobalTransform.LookingAt(target);
                Enemy.GlobalBasis = Enemy.GlobalBasis.Slerp(transform.Basis, (float)delta * 10);
            }
            if (Enemy.IsPlayerWithinReach())
            {
                Enemy.AnimationPlayer.Play("idle");
                Enemy.Velocity = new Vector3(0, Enemy.Velocity.Y, 0);
                if (Time.GetTicksMsec() - Enemy.TimeSinceLastAttack > (ulong)Enemy.DurationBetweenAttacks)
                {
                    Enemy.TimeSinceLastAttack = Time.GetTicksMsec();
                    Transition(Enemy.State.Slashing);
                }
            }
            else
            {
                Enemy.AnimationPlayer.Play("run");
                if (NavigationServer3D.MapGetIterationId(Enemy.NavAgent.GetNavigationMap()) > 0)
                {
                    Enemy.NavAgent.TargetPosition = target;
                    var next = Enemy.NavAgent.GetNextPathPosition();
                    Enemy.Velocity = Enemy.GlobalPosition.DirectionTo(next) * Enemy.Speed;
                }
            }
        }
        Enemy.ProcessMovement(delta);
    }
}
