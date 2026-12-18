using Godot;
using System;

[GlobalClass]
public partial class PlayerStatePickingUp : PlayerState
{
    private bool _isCarrying;
    public override void _EnterTree()
    {
        var item = Player.CurrentPickableFocusedItem;
        if (item.WeaponData != null)
        {
            Player.AnimationPlayer.Play("pickup");
            OnAnimationFinished(() => Transition(Player.State.Moving));
            Player.Equipment.EquipWeapon(item.WeaponData, item.GlobalTransform);
            AudioManager.Instance.Play("sword-pickup", Player.ActionAudioStreamPlayer);
        }
        else if (item.ShieldData != null)
        {
            Player.AnimationPlayer.Play("pickup");
            OnAnimationFinished(() => Transition(Player.State.Moving));
            Player.Equipment.EquipShield(item.ShieldData, item.GlobalTransform);
            AudioManager.Instance.Play("pick-up", Player.ActionAudioStreamPlayer);
        }
        else if (item.FurnitureData != null)
        {
            _isCarrying = true;
            AudioManager.Instance.Play("lift", Player.VocalAudioStreamPlayer);
            Player.AnimationPlayer.Play("lift");
            Player.Equipment.EquipFurniture(item.FurnitureData, item.GlobalTransform);
        }
        item.QueueFree();
    }
    public override void _PhysicsProcess(double delta) => Player.ProcessMovement(delta, 0.2f);
    public override void _Process(double delta)
    {
        if (Input.IsActionJustPressed("action") && _isCarrying) Transition(Player.State.Throwing);
    }
}
