using Godot;
using System;

[GlobalClass]
public partial class PlayerStateDying : PlayerState
{
    public override void _EnterTree()
    {
        Player.Equipment.DropShield();
        Player.Equipment.DropWeapon();
        AudioManager.Instance.Play("player-death", Player.VocalAudioStreamPlayer);
        GameEvents.Instance.EmitSignal(GameEvents.SignalName.PlayerDead);
    }
    public override void _Process(double delta)
    {
        if (Input.IsActionJustPressed("restart"))
            Callable.From(() => GameEvents.Instance.EmitSignal(GameEvents.SignalName.LevelRestarted)).CallDeferred();
    }
    public override bool CanGetHurt() => false;
    public override bool CanDie() => false;
}
