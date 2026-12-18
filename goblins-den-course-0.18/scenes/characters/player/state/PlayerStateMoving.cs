using Godot;
using System;

[GlobalClass]
public partial class PlayerStateMoving : PlayerState
{
    private ulong _lastFootstep = Time.GetTicksMsec();
    public override void _Process(double delta)
    {
        if (Input.IsActionJustPressed("use") && Player.CanPickupObject()) Transition(Player.State.PickingUp);
        else if (Input.IsActionJustPressed("throw") && Player.Equipment.HasWeapon()) Transition(Player.State.Throwing);
        else if (Input.IsActionJustPressed("action") && Player.Equipment.HasWeapon()) Transition(Player.State.Slashing);
        else if (Input.IsActionJustPressed("kick")) Transition(Player.State.Kicking);
        else if (Input.IsActionJustPressed("block") && Player.Equipment.HasShield()) Transition(Player.State.Blocking);
        else if (Player.IsOnFloor() && Input.IsActionJustPressed("jump"))
        {
            Player.Velocity = new Vector3(Player.Velocity.X, Player.JumpForce, Player.Velocity.Z);
            AudioManager.Instance.Play("jump", Player.VocalAudioStreamPlayer);
        }
    }
    public override void _PhysicsProcess(double delta)
    {
        Player.ProcessMovement(delta);
        var horizontal = new Vector3(Player.Velocity.X, 0, Player.Velocity.Z);
        if (horizontal.LengthSquared() > 0.1 && Player.IsOnFloor())
        {
            Player.AnimationPlayer.Play("run");
            ulong duration = Input.IsActionPressed("run") ? 300UL : 500UL;
            if (Time.GetTicksMsec() - _lastFootstep > duration)
            {
                AudioManager.Instance.Play("footstep", Player.FootstepAudioStreamPlayer);
                _lastFootstep = Time.GetTicksMsec();
            }
        }
        else Player.AnimationPlayer.Play("idle");
    }
}
