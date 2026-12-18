using Godot;
using System;

[GlobalClass]
public partial class EnemyStateHurt : EnemyState
{
    public override void _EnterTree()
    {
        Enemy.Health.TakeDamage(Data.Damage);
        Enemy.HealthIndicator.Refresh(Enemy.Health.CurrentLife, Enemy.Health.MaxLife);
        Enemy.PushbackForce += Data.ImpactDirection * 2;
        if (Enemy.Health.IsDead())
        {
            AudioManager.Instance.Play("hit-kill", Enemy.ActionAudioStreamPlayer);
            Transition(Enemy.State.Dying, new EnemyStateData().SetImpulse(Data.ImpactDirection * 120 + Vector3.Up * 80));
        }
        else
        {
            AudioManager.Instance.Play("slash-hit", Enemy.ActionAudioStreamPlayer);
            GameEvents.Instance.EmitSignal(GameEvents.SignalName.ImpactFelt, (int)GameEvents.ImpactIntensity.Low);
            FxHelper.Instance.CreateBloodFx(Enemy.PhysicalBoneHead.GlobalTransform, false);
            Enemy.AnimationPlayer.Play("hurt");
            OnAnimationFinished(() => Transition(Enemy.State.Moving));
        }
    }
    public override void _PhysicsProcess(double delta) => Enemy.ProcessMovement(delta);
}
