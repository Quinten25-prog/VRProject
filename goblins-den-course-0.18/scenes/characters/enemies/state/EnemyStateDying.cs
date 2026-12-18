using Godot;
using System;

[GlobalClass]
public partial class EnemyStateDying : EnemyState
{
    public override void _EnterTree()
    {
        Enemy.Health.CurrentLife = 0;
        GameEvents.Instance.EmitSignal(GameEvents.SignalName.ImpactFelt, (int)GameEvents.ImpactIntensity.Medium);
        FxHelper.Instance.CreateBloodFx(Enemy.PhysicalBoneHead.GlobalTransform);
        AudioManager.Instance.Play("orc-die", Enemy.VocalAudioStreamPlayer);
        Enemy.Healthbar.Visible = false;
        Enemy.EmitSignal(Enemy.SignalName.Dead, Enemy.GlobalTransform);
        Enemy.Equipment.DropWeapon();
        Enemy.Equipment.DropShield();
        Enemy.PresenceLight.Visible = false;
        Enemy.CollisionShape.SetDeferred(CollisionShape3D.PropertyName.Disabled, true);
        Enemy.SkeletonSimulator.Active = true;
        Enemy.SkeletonSimulator.PhysicalBonesStartSimulation();
        Enemy.PhysicalBoneTorso.ApplyImpulse(Data.Impulse);
        After(3, () => Transition(Enemy.State.Dead));
    }
    public override bool CanDie() => false;
}
