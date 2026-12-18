using Godot;
using System;

[GlobalClass]
public partial class PlayerStateSlashing : PlayerState
{
    private bool _hasEmittedDamage;
    private readonly ulong _slashStart = Time.GetTicksMsec();
    public override void _EnterTree()
    {
        Player.AnimationPlayer.Play("slash");
        OnAnimationFinished(() => Transition(Player.State.Moving));
    }
    public override void _Process(double delta)
    {
        if (_hasEmittedDamage || Time.GetTicksMsec() - _slashStart <= 200) return;
        _hasEmittedDamage = true;
        if (Player.WeaponReachRaycast.IsColliding())
        {
            if (Player.WeaponReachRaycast.GetCollider() is Enemy enemy)
            {
                int damage = Player.Equipment.WeaponData.GetDamageDealt();
                Player.Equipment.ApplyWeaponDamage(2);
                enemy.TryReceiveHit(Player, damage);
            }
        }
        else AudioManager.Instance.Play("slash", Player.ActionAudioStreamPlayer);
    }
    public override void _PhysicsProcess(double delta) => Player.ProcessMovement(delta);
}
