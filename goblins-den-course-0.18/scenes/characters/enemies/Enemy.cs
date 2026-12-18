using Godot;
using System;

[GlobalClass]
public partial class Enemy : CharacterBody3D
{
    [Signal] public delegate void DeadEventHandler(Transform3D deathTransform);
    [Signal] public delegate void ScreamedEventHandler();
    [Export] public int DurationBetweenAttacks { get; set; }
    [Export] public int DurationStun { get; set; }
    [Export] public Player Player { get; set; }
    [Export] public float Speed { get; set; }
    public AudioStreamPlayer3D ActionAudioStreamPlayer { get; private set; }
    public AnimationPlayer AnimationPlayer { get; private set; }
    public CollisionShape3D CollisionShape { get; private set; }
    public EquipmentComponent Equipment { get; private set; }
    public HealthComponent Health { get; private set; }
    public Sprite3D Healthbar { get; private set; }
    public StatIndicator HealthIndicator { get; private set; }
    public NavigationAgent3D NavAgent { get; private set; }
    public PhysicalBoneSimulator3D SkeletonSimulator { get; private set; }
    public PhysicalBone3D PhysicalBoneHead { get; private set; }
    public PhysicalBone3D PhysicalBoneTorso { get; private set; }
    public OmniLight3D PresenceLight { get; private set; }
    public AudioStreamPlayer3D VocalAudioStreamPlayer { get; private set; }
    public RayCast3D WeaponReachRaycast { get; private set; }
    public enum State { Moving, Impaling, Dying, Dead, Slashing, Hurt, Blocking, Stunned }
    public State CurrentState { get; private set; }
    public EnemyState StateNode { get; private set; }
    public Vector3 PushbackForce;
    public ulong TimeSinceLastAttack;
    public override void _Ready()
    {
        ActionAudioStreamPlayer = GetNode<AudioStreamPlayer3D>("%ActionAudioStreamPlayer");
        AnimationPlayer = GetNode<AnimationPlayer>("character/AnimationPlayer");
        CollisionShape = GetNode<CollisionShape3D>("%CollisionShape");
        Equipment = GetNode<EquipmentComponent>("%EquipmentComponent");
        Health = GetNode<HealthComponent>("%HealthComponent");
        Healthbar = GetNode<Sprite3D>("%Healthbar");
        HealthIndicator = GetNode<StatIndicator>("%HealthIndicator");
        NavAgent = GetNode<NavigationAgent3D>("%NavigationAgent3D");
        SkeletonSimulator = GetNode<PhysicalBoneSimulator3D>("%PhysicalBoneSimulator3D");
        PhysicalBoneHead = GetNode<PhysicalBone3D>("%Physical Bone Head");
        PhysicalBoneTorso = GetNode<PhysicalBone3D>("%Physical Bone Torso");
        PresenceLight = GetNode<OmniLight3D>("%PresenceLight");
        VocalAudioStreamPlayer = GetNode<AudioStreamPlayer3D>("%VocalAudioStreamPlayer");
        WeaponReachRaycast = GetNode<RayCast3D>("%WeaponReachRaycast");
        GetNode<Area3D>("%PlayerDetectionArea").BodyEntered += body => { if (body is Player player) Player = player; };
        HealthIndicator.Refresh(Health.CurrentLife, Health.MaxLife);
        SwitchState(State.Moving);
    }
    public void SwitchState(State state, EnemyStateData data = null)
    {
        if (StateNode != null)
        {
            StateNode.Deactivate();
            RemoveChild(StateNode);
            StateNode.QueueFree();
        }
        StateNode = state switch
        {
            State.Moving => new EnemyStateMoving(), State.Impaling => new EnemyStateImpaling(),
            State.Dying => new EnemyStateDying(), State.Dead => new EnemyStateDead(),
            State.Slashing => new EnemyStateSlashing(), State.Hurt => new EnemyStateHurt(),
            State.Blocking => new EnemyStateBlocking(), State.Stunned => new EnemyStateStunned(),
            _ => throw new ArgumentOutOfRangeException(nameof(state))
        };
        StateNode.Initialize(this, data ?? new EnemyStateData());
        StateNode.Name = "State: " + state;
        CurrentState = state;
        AddChild(StateNode);
    }
    public void Impale(ThrownItem item, Basis basis)
    {
        var data = new EnemyStateData().SetThrownItem(item).SetThrownItemBasis(basis);
        if (Player == null || !Equipment.HasShield() || StateNode.CanGetHurt()) SwitchState(State.Impaling, data);
        else SwitchState(State.Blocking, data.SetImpactDirection(item.GlobalPosition.DirectionTo(GlobalPosition)));
        EmitSignal(SignalName.Screamed);
    }
    public void TryReceiveFurnitureImpact(ThrownItem item)
    {
        if (Equipment.HasShield())
        {
            Equipment.DropShield();
            SwitchState(State.Stunned, new EnemyStateData().SetImpactDirection(item.GlobalPosition.DirectionTo(GlobalPosition)).SetKnockbackForce(2.5f));
        }
        else SwitchState(State.Dying);
    }
    public bool HasRegisteredPlayer() => IsInstanceValid(Player);
    public bool IsPlayerWithinReach() => HasRegisteredPlayer() && Equipment.HasWeapon() && WeaponReachRaycast.IsColliding();
    public void TryReceiveHit(Player source, int damage)
    {
        Player = source;
        EmitSignal(SignalName.Screamed);
        var data = new EnemyStateData().SetDamage(damage).SetImpactDirection(source.GlobalPosition.DirectionTo(GlobalPosition));
        SwitchState(!Equipment.HasShield() || StateNode.CanGetHurt() ? State.Hurt : State.Blocking, data);
    }
    public void TryReceiveKick(Player source)
    {
        Player = source;
        EmitSignal(SignalName.Screamed);
        var data = new EnemyStateData().SetImpactDirection(source.GlobalPosition.DirectionTo(GlobalPosition));
        if (StateNode.CanGetStunned() || !Equipment.HasShield())
        {
            if (CurrentState == State.Stunned) data.SetKnockbackForce(2.5f);
            SwitchState(State.Stunned, data);
        }
        else SwitchState(State.Blocking, data);
    }
    public void TryStun() { if (StateNode.CanGetStunned()) SwitchState(State.Stunned); }
    public void ProcessMovement(double delta)
    {
        if (!IsOnFloor()) Velocity -= new Vector3(0, 20 * (float)delta, 0);
        PushbackForce = PushbackForce.MoveToward(Vector3.Zero, 20 * (float)delta);
        Velocity += PushbackForce;
        MoveAndSlide();
    }
    public void TakeAcidDamage() { if (StateNode.CanDie()) SwitchState(State.Dying); }
    public void TakeSpikeDamage(SpikesTrap trap)
    {
        if (!StateNode.CanDie()) return;
        AudioManager.Instance.Play("spikes", ActionAudioStreamPlayer);
        SwitchState(State.Dying);
    }
}
