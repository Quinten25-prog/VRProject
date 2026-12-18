using Godot;
using System;

[Tool]
[GlobalClass]
public partial class BaseRoom : Node3D
{
    [Export] public MeshInstance3D EditorKeyIndicatorMesh { get; set; }
    private Door.KeyColor _keyColor;
    [Export] public Door.KeyColor KeyColor
    {
        get => _keyColor;
        set { _keyColor = value; EditorUpdateKeyIndicator(); }
    }
    public override void _Ready()
    {
        EditorUpdateKeyIndicator();
        if (Engine.IsEditorHint()) return;
        var floors = GetNode<GridMap>("%Floors");
        var ceilings = GetNode<GridMap>("%Ceilings");
        var openIds = new System.Collections.Generic.HashSet<int>();
        foreach (string name in new[] { "Ground", "Hole-Corner", "Hole-Side", "Hole-UTurn" })
            openIds.Add(floors.MeshLibrary.FindItemByName(name));
        foreach (var cell in floors.GetUsedCells())
            if (openIds.Contains(floors.GetCellItem(cell))) ceilings.SetCellItem(cell, 0);
        foreach (Enemy enemy in GetNode<Node3D>("%Enemies").GetChildren())
        {
            enemy.Screamed += OnScreamHeard;
            enemy.Dead += OnEnemyDeath;
        }
    }
    private void OnScreamHeard()
    {
        foreach (Enemy enemy in GetNode<Node3D>("%Enemies").GetChildren()) enemy.Player = GameState.Instance.CurrentPlayer;
    }
    private void OnEnemyDeath(Transform3D transform)
    {
        foreach (Enemy enemy in GetNode<Node3D>("%Enemies").GetChildren())
            if (!enemy.Health.IsDead()) return;
        if (KeyColor == Door.KeyColor.None) return;
        var key = GD.Load<PackedScene>("res://scenes/collectibles/dropped_key/dropped_key.tscn").Instantiate<DroppedKey>();
        key.Color = KeyColor;
        GameState.Instance.CurrentLevel.AddChild(key);
        key.GlobalTransform = transform;
        float angle = (float)GD.RandRange(0, Math.PI);
        key.ApplyCentralImpulse(new Vector3(Mathf.Cos(angle) * 2, 5, Mathf.Sin(angle) * 2));
    }
    private void EditorUpdateKeyIndicator()
    {
        if (!GodotObject.IsInstanceValid(EditorKeyIndicatorMesh)) return;
        EditorKeyIndicatorMesh.Visible = Engine.IsEditorHint() && KeyColor != Door.KeyColor.None;
        if (Engine.IsEditorHint() && KeyColor != Door.KeyColor.None)
        {
            var material = (StandardMaterial3D)EditorKeyIndicatorMesh.GetActiveMaterial(0).Duplicate();
            material.AlbedoColor = Door.ColorMap[KeyColor];
            EditorKeyIndicatorMesh.SetSurfaceOverrideMaterial(0, material);
        }
    }
}
