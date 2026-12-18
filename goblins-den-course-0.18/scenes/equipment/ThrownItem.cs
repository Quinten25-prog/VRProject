using Godot;
using System;

[GlobalClass]
public partial class ThrownItem : RigidBody3D
{
    [Export] public FurnitureData FurnitureData { get; set; }
    [Export] public ShieldData ShieldData { get; set; }
    [Export] public WeaponData WeaponData { get; set; }
    public bool IsBeingDropped { get; set; }
    public Basis OriginalBasis { get; private set; }
    private bool _hasHitWorld;
    private bool _resolved;
    public override void _Ready()
    {
        OriginalBasis = GlobalBasis;
        var prefab = WeaponData?.GlbMesh ?? ShieldData?.GlbMesh ?? FurnitureData?.GlbMesh;
        if (prefab == null) return;
        var item = prefab.Instantiate<Node3D>();
        AddChild(item);
        GetNode<CollisionShape3D>("%CollisionShape").Shape = item.GetChild<MeshInstance3D>(0).Mesh.CreateConvexShape();
        if (!IsBeingDropped)
        {
            float speed = WeaponData?.ThrowMovementSpeed ?? FurnitureData?.ThrowMovementSpeed ?? 0;
            float rotation = WeaponData?.ThrowRotationSpeed ?? FurnitureData?.ThrowRotationSpeed ?? 0;
            GravityScale = WeaponData != null ? 0 : 0.8f;
            LinearVelocity = -GlobalBasis.Z * speed;
            AngularVelocity = -GlobalBasis.Y * rotation;
            if (WeaponData != null) AudioManager.Instance.Play("sword-fly", GetNode<AudioStreamPlayer3D>("%AudioStreamPlayer3D"));
        }
        BodyEntered += OnBodyEntered;
    }
    private void OnBodyEntered(Node body)
    {
        if (_resolved) return;
        // Physics callbacks cannot safely add/remove collision objects while queries are flushing.
        if (FurnitureData != null)
        {
            _resolved = true;
            Callable.From(() => BreakFurniture(body)).CallDeferred();
        }
        else if (WeaponData != null && body is Enemy enemy && !IsBeingDropped)
        {
            _resolved = true;
            Callable.From(() => { if (IsInstanceValid(enemy)) enemy.Impale(this, OriginalBasis); }).CallDeferred();
        }
        else
        {
            GravityScale = 1;
            if (_hasHitWorld) return;
            _hasHitWorld = true;
            SleepingStateChanged += OnSleep;
            if (WeaponData != null && !IsBeingDropped)
                AudioManager.Instance.Play("sword-hit-wall", GetNode<AudioStreamPlayer3D>("%AudioStreamPlayer3D"));
        }
    }
    private void BreakFurniture(Node body)
    {
        if (IsInstanceValid(body) && body is Enemy enemy && !IsBeingDropped) enemy.TryReceiveFurnitureImpact(this);
        var debris = GD.Load<PackedScene>("res://scenes/props/destructible_item.tscn").Instantiate<DestructibleItem>();
        debris.FurnitureData = FurnitureData;
        GameState.Instance.CurrentLevel.AddChild(debris);
        debris.GlobalTransform = GlobalTransform;
        debris.Explode();
        QueueFree();
    }
    private void OnSleep()
    {
        if (!Sleeping || _resolved) return;
        _resolved = true;
        Callable.From(() =>
        {
            var item = GD.Load<PackedScene>("res://scenes/equipment/pickable_item.tscn").Instantiate<PickableItem>();
            item.WeaponData = WeaponData;
            item.ShieldData = ShieldData;
            GameState.Instance.CurrentLevel.AddChild(item);
            item.GlobalTransform = GlobalTransform;
            QueueFree();
        }).CallDeferred();
    }
}
