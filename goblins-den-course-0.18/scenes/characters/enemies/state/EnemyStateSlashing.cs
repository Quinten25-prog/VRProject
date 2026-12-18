using Godot;
using System;

[GlobalClass]
public partial class EnemyStateSlashing : EnemyState
{
    private bool _hasEmittedDamage;
    private readonly ulong _slashStart = Time.GetTicksMsec();
    public override void _EnterTree()
    {
        Enemy.AnimationPlayer.Play("slash");
        OnAnimationFinished(() => Transition(Enemy.State.Moving));
    }
    public override void _Process(double delta)
    {
        if (_hasEmittedDamage || Time.GetTicksMsec() - _slashStart <= 200) return;
        _hasEmittedDamage = true;
        if (Enemy.WeaponReachRaycast.IsColliding())
        {
            if (Enemy.WeaponReachRaycast.GetCollider() is Player player)
                player.TryReceiveHit(Enemy, Enemy.Equipment.WeaponData.GetDamageDealt());
        }
        else AudioManager.Instance.Play("slash", Enemy.ActionAudioStreamPlayer);
    }
    public override bool CanGetStunned() => true;
}
