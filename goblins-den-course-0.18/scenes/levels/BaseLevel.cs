using Godot;
using System;

[GlobalClass]
public partial class BaseLevel : Node3D
{
    public override void _Ready()
    {
        var player = GD.Load<PackedScene>("res://scenes/characters/player/player.tscn").Instantiate<Player>();
        AddChild(player);
        player.GlobalTransform = GetNode<Node3D>("%PlayerSpawn").GlobalTransform;
    }
}
