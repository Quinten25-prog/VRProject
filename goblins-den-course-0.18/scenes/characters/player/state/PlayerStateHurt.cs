using Godot;
using System;

[GlobalClass]
public partial class PlayerStateHurt : PlayerState
{
    private readonly ulong _hurtStart = Time.GetTicksMsec();
    public override void _EnterTree()
    {
        GameEvents.Instance.EmitSignal(GameEvents.SignalName.ImpactFelt, (int)GameEvents.ImpactIntensity.Medium);
        if (Player.Equipment.HasFurniture()) Player.Equipment.DropFurniture();
        Player.PushbackForce += Data.ImpactDirection * 2.5f;
        Player.Health.TakeDamage(Data.Damage);
        GameEvents.Instance.EmitSignal(GameEvents.SignalName.PlayerHurt, Player);
        if (Player.Health.IsDead()) Transition(Player.State.Dying);
        else AudioManager.Instance.Play("hurt", Player.VocalAudioStreamPlayer);
    }
    public override void _PhysicsProcess(double delta)
    {
        Player.ProcessMovement(delta);
        if (Time.GetTicksMsec() - _hurtStart > 200) Transition(Player.State.Moving);
    }
}
