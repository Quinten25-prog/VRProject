using Godot;
using System;

[GlobalClass]
public partial class PlayerStateKicking : PlayerState
{
    public override void _EnterTree()
    {
        Player.AnimationPlayer.Play("kick");
        OnAnimationFinished(() => Transition(Player.State.Moving));
        if (Player.KickRaycast.IsColliding())
        {
            if (Player.KickRaycast.GetCollider() is Door door)
            {
                if (door.DoorColor == Door.KeyColor.None || GameState.Instance.HasKey(door.DoorColor))
                {
                    AudioManager.Instance.Play("door-kick", Player.ActionAudioStreamPlayer);
                    door.Open(Player.GlobalTransform);
                    GameState.Instance.UseKey(door.DoorColor);
                }
                else AudioManager.Instance.Play("door-locked", Player.ActionAudioStreamPlayer);
            }
            else if (Player.KickRaycast.GetCollider() is Enemy enemy)
            {
                AudioManager.Instance.Play("kick", Player.ActionAudioStreamPlayer);
                enemy.TryReceiveKick(Player);
            }
        }
        else AudioManager.Instance.Play("kick-swoosh", Player.ActionAudioStreamPlayer);
    }
    public override void _PhysicsProcess(double delta) => Player.Velocity = Player.Velocity.MoveToward(Vector3.Zero, (float)delta * 10);
}
