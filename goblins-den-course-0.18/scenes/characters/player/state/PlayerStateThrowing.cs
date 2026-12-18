using Godot;
using System;

[GlobalClass]
public partial class PlayerStateThrowing : PlayerState
{
    private bool _hasThrownFurniture;
    public override void _EnterTree()
    {
        if (Player.Equipment.HasFurniture())
        {
            Player.AnimationPlayer.Play("throw_furniture");
            Player.Equipment.ThrowFurniture();
            _hasThrownFurniture = true;
        }
        else if (Player.Equipment.HasWeapon()) Player.AnimationPlayer.Play("throw_weapon");
        OnAnimationFinished(() =>
        {
            if (!_hasThrownFurniture && Player.Equipment.HasWeapon()) Player.Equipment.ThrowWeapon();
            Transition(Player.State.Moving);
        });
    }
    public override void _PhysicsProcess(double delta) => Player.ProcessMovement(delta);
}
