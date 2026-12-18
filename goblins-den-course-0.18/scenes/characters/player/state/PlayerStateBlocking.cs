using Godot;
using System;

[GlobalClass]
public partial class PlayerStateBlocking : PlayerState
{
    public override void _EnterTree()
    {
        Player.AnimationPlayer.Play("block");
        OnAnimationFinished(() => Transition(Player.State.Moving));
    }
    public override void _PhysicsProcess(double delta) => Player.Velocity = Player.Velocity.MoveToward(Vector3.Zero, (float)delta * 10);
    public override bool CanGetHurt() => false;
}
