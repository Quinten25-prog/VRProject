using Godot;
using System;

[Tool]
[GlobalClass]
public partial class Door : StaticBody3D
{
    public enum KeyColor { None, Blue, Red, Yellow, Purple }
    public static readonly System.Collections.Generic.Dictionary<KeyColor, Color> ColorMap = new()
    {
        [KeyColor.Blue] = Colors.DarkBlue, [KeyColor.Red] = Colors.DarkRed,
        [KeyColor.Yellow] = Colors.DarkGoldenrod, [KeyColor.Purple] = Colors.DarkMagenta
    };
    private KeyColor _doorColor;
    [Export] public KeyColor DoorColor
    {
        get => _doorColor;
        set { _doorColor = value; EditorUpdateKeyIndicator(); }
    }
    [Export] public MeshInstance3D EditorKeyIndicator { get; set; }
    [Export] public MeshInstance3D FrameMesh { get; set; }
    public override void _Ready()
    {
        EditorUpdateKeyIndicator();
        if (!Engine.IsEditorHint())
        {
            GetNode<Node3D>("%Frame").Visible = DoorColor != KeyColor.None;
            if (DoorColor != KeyColor.None)
            {
                var material = (StandardMaterial3D)FrameMesh.GetSurfaceOverrideMaterial(0).Duplicate();
                material.AlbedoColor = ColorMap[DoorColor];
                material.EmissionEnabled = true;
                material.Emission = ColorMap[DoorColor];
                material.EmissionEnergyMultiplier = 3;
                FrameMesh.SetSurfaceOverrideMaterial(0, material);
            }
        }
    }
    public void Open(Transform3D sourceTransform)
    {
        GetNode<CollisionShape3D>("%CollisionShape3D").SetDeferred(CollisionShape3D.PropertyName.Disabled, true);
        float dot = (-GlobalBasis.Z).Dot(-sourceTransform.Basis.Z);
        GetNode<AnimationPlayer>("%AnimationPlayer").Play(dot > 0 ? "open-right" : "open-left");
        GetNode<Node3D>("%Frame").Hide();
    }
    private void EditorUpdateKeyIndicator()
    {
        if (!GodotObject.IsInstanceValid(EditorKeyIndicator)) return;
        EditorKeyIndicator.Visible = Engine.IsEditorHint() && DoorColor != KeyColor.None;
        if (Engine.IsEditorHint() && DoorColor != KeyColor.None)
        {
            var material = (StandardMaterial3D)EditorKeyIndicator.GetActiveMaterial(0).Duplicate();
            material.AlbedoColor = ColorMap[DoorColor];
            EditorKeyIndicator.SetSurfaceOverrideMaterial(0, material);
        }
    }
}
