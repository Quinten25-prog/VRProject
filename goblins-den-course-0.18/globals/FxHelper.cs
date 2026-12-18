using Godot;
using System;

public partial class FxHelper : Node
{
    public static FxHelper Instance { get; private set; }
    private static readonly PackedScene BloodPrefab = GD.Load<PackedScene>("res://fx/blood_spurt.tscn");
    private static readonly PackedScene SparkPrefab = GD.Load<PackedScene>("res://fx/metal_spark.tscn");
    public override void _EnterTree() => Instance = this;
    public void CreateMetalSpark(Vector3 position)
    {
        var spark = SparkPrefab.Instantiate<MetalSpark>();
        GameState.Instance.CurrentLevel.AddChild(spark);
        spark.GlobalPosition = position;
    }
    public void CreateBloodFx(Transform3D transform, bool showSparks = true)
    {
        var blood = BloodPrefab.Instantiate<BloodSpurt>();
        blood.IsSparksShown = showSparks;
        GameState.Instance.CurrentLevel.AddChild(blood);
        blood.GlobalTransform = transform;
    }
}
