using Godot;
using System;

[Tool]
[GlobalClass]
public partial class Player : CharacterBody3D
{
	[Export] public float Acceleration { get; set; }
	[Export] public float JumpForce { get; set; }
	[Export] public float Gravity { get; set; }
	[Export] public float MouseSensitivity { get; set; }
	[Export] public float RunSpeed { get; set; }
	[Export] public float WalkSpeed { get; set; }
	[Export] public float SnapTurnAngle { get; set; } = 45.0f;
	[Export] public string HeadBoneName { get; set; } = "Head";
	[Export] public Camera3D Camera { get; set; }

	[ExportGroup("Height & Collision")]
	[Export] public float HeadOffset { get; set; } = 0.1f;
	[Export] public float UpperBodyHeight { get; set; } = 0.8f;
	[Export] public float UpperBodyRadius { get; set; } = 0.25f;
	[Export] public RayCast3D FloorRaycast { get; set; }

	[ExportGroup("PID Controller")]
	[Export] public float PidKp { get; set; } = 25.0f;
	[Export] public float PidKi { get; set; } = 2.0f;
	[Export] public float PidKd { get; set; } = 4.0f;
	[Export] public float PidIntegralSaturation { get; set; } = 1.0f;

	[Export] public bool SnapTurn { get; set; } = false;
	[Export(PropertyHint.Range, "10.0,180.0,1.0,suffix:°/s")] public float SmoothTurnSpeed { get; set; } = 90.0f;
	[Export(PropertyHint.Range, "0.0,1.0,0.05")] public float VignetteStrength { get; set; } = 0.5f;

	private CollisionShape3D _bodyCollision;
	private Vignette _vignette;
	public AudioStreamPlayer3D ActionAudioStreamPlayer { get; private set; }
	public AnimationPlayer AnimationPlayer { get; private set; }
	public AudioStreamPlayer3D FootstepAudioStreamPlayer { get; private set; }
	public RayCast3D KickRaycast { get; private set; }
	public EquipmentComponent Equipment { get; private set; }
	public HealthComponent Health { get; private set; }
	public RayCast3D SelectRaycast { get; private set; }
	public AudioStreamPlayer3D VocalAudioStreamPlayer { get; private set; }
	public RayCast3D WeaponReachRaycast { get; private set; }

	public enum State { Moving, PickingUp, Throwing, Slashing, Kicking, Blocking, Hurt, Dying }
	public State CurrentState { get; private set; }
	public PlayerState StateNode { get; private set; }
	public PickableItem CurrentPickableFocusedItem { get; private set; }
	public Vector3 PushbackForce;

	private Vector2 _inputDir;
	private string _currentPossibleAction = "";
	private XRController3D _leftHand;
	private XRController3D _rightHand;
	private bool _canSnapTurn = false;

	private float _lastPlayerHeight = -1.0f;
	private float _lastUpperBodyHeight = -1.0f;
	private float _lastUpperBodyRadius = -1.0f;
	private float _lastHeadOffset = -1.0f;

	private float _integralAccum = 0.0f;
	private float _lastPidValue = 0.0f;
	private bool _hasLastPidValue = false;

	public override void _Ready()
	{
		_bodyCollision = GetNodeOrNull<CollisionShape3D>("BodyCollisionShape") ?? GetNodeOrNull<CollisionShape3D>("CollisionShape3D");
		FloorRaycast = GetNodeOrNull<RayCast3D>("FloorRayCast") ?? FloorRaycast;
		Camera = GetNodeOrNull<Camera3D>("XROrigin3D/XRCamera3D") ?? GetNodeOrNull<Camera3D>("%XRCamera3D") ?? Camera;
		_vignette = GetNodeOrNull<Vignette>("XROrigin3D/XRCamera3D/Vignette");

		if (FloorRaycast != null && FloorRaycast.CollisionMask == 1 && CollisionMask != 1)
		{
			FloorRaycast.CollisionMask = CollisionMask;
		}

		if (Engine.IsEditorHint())
		{
			UpdateCollisionAndRaycast(1.6f);
			return;
		}

		ActionAudioStreamPlayer = GetNodeOrNull<AudioStreamPlayer3D>("%ActionAudioStreamPlayer");
		AnimationPlayer = GetNodeOrNull<AnimationPlayer>("character/AnimationPlayer");
		FootstepAudioStreamPlayer = GetNodeOrNull<AudioStreamPlayer3D>("%FootstepAudioStreamPlayer");
		KickRaycast = GetNodeOrNull<RayCast3D>("%KickRaycast") ?? GetNodeOrNull<RayCast3D>("XROrigin3D/XRCamera3D/KickRaycast");
		Equipment = GetNodeOrNull<EquipmentComponent>("%EquipmentComponent");
		Health = GetNodeOrNull<HealthComponent>("%HealthComponent");
		SelectRaycast = GetNodeOrNull<RayCast3D>("%SelectRaycast") ?? GetNodeOrNull<RayCast3D>("XROrigin3D/XRCamera3D/SelectRaycast");
		VocalAudioStreamPlayer = GetNodeOrNull<AudioStreamPlayer3D>("%VocalAudioStreamPlayer");
		WeaponReachRaycast = GetNodeOrNull<RayCast3D>("WeaponReachRaycast") ?? GetNodeOrNull<RayCast3D>("%WeaponReachRaycast");

		_leftHand = GetNodeOrNull<XRController3D>("XROrigin3D/LeftHand");
		_rightHand = GetNodeOrNull<XRController3D>("XROrigin3D/RightHand");

		HideHeadBone();

		if (!GetViewport().UseXR)
		{
			Input.MouseMode = Input.MouseModeEnum.Captured;
		}

		GameState.Instance.RegisterPlayer(this);
		GameEvents.Instance.EmitSignal(GameEvents.SignalName.PlayerSpawned, this);
		GameEvents.Instance.CurrentKeysChanged += OnCurrentKeysChanged;
		SwitchState(State.Moving);
	}

	private void HideHeadBone()
	{
		var skeleton = GetNodeOrNull<Skeleton3D>("character/Armature/Skeleton3D");
		if (skeleton == null) return;

		int headBoneIdx = skeleton.FindBone(HeadBoneName);
		if (headBoneIdx != -1)
		{
			skeleton.SetBonePoseScale(headBoneIdx, Vector3.Zero);
		}
	}

	public override void _ExitTree()
	{
		if (!Engine.IsEditorHint())
		{
			GameEvents.Instance.CurrentKeysChanged -= OnCurrentKeysChanged;
		}
	}

	public override void _Process(double delta)
	{
		float playerHeight = 1.6f;
		if (Camera != null)
		{
			Transform3D cameraTransform = GlobalTransform.Inverse() * Camera.GlobalTransform;
			playerHeight = cameraTransform.Origin.Y + HeadOffset;
		}

		UpdateCollisionAndRaycast(playerHeight);

		if (Engine.IsEditorHint())
		{
			return;
		}

		Vector2 joyMove = _leftHand != null ? _leftHand.GetVector2("primary") : Vector2.Zero;
		if (joyMove.Length() > 0.15f)
		{
			_inputDir = joyMove;
		}
		else
		{
			_inputDir = Input.GetVector("strafe_left", "strafe_right", "backward", "forward");
		}

		if (SnapTurn) ProcessSnapTurn();
		else ProcessSmoothTurn(delta);	}

	private void UpdateCollisionAndRaycast(float playerHeight)
	{
		if (_bodyCollision == null) return;

		bool changed =
			!Mathf.IsEqualApprox(playerHeight, _lastPlayerHeight) ||
			!Mathf.IsEqualApprox(UpperBodyHeight, _lastUpperBodyHeight) ||
			!Mathf.IsEqualApprox(UpperBodyRadius, _lastUpperBodyRadius) ||
			!Mathf.IsEqualApprox(HeadOffset, _lastHeadOffset);

		if (!changed) return;

		_lastPlayerHeight = playerHeight;
		_lastUpperBodyHeight = UpperBodyHeight;
		_lastUpperBodyRadius = UpperBodyRadius;
		_lastHeadOffset = HeadOffset;

		if (_bodyCollision.Shape is CapsuleShape3D capsule)
		{
			capsule.Height = UpperBodyHeight;
			capsule.Radius = UpperBodyRadius;
		}

		float collisionCenterY = playerHeight - (UpperBodyHeight * 0.5f);
		Vector3 collisionPos = _bodyCollision.Position;
		collisionPos.Y = collisionCenterY;
		_bodyCollision.Position = collisionPos;

		if (FloorRaycast != null)
		{
			float bottomOfUpperBody = collisionCenterY - (UpperBodyHeight * 0.5f);
			Vector3 rayPos = FloorRaycast.Position;
			rayPos.Y = bottomOfUpperBody;
			FloorRaycast.Position = rayPos;
			FloorRaycast.TargetPosition = new Vector3(0.0f, -bottomOfUpperBody - 0.25f, 0.0f);
		}
	}

	private float ComputePid(double delta, float currentValue, float targetValue)
	{
		float dt = (float)delta;
		float error = targetValue - currentValue;

		float proportional = PidKp * error;

		_integralAccum = Mathf.Clamp(_integralAccum + error * dt, -PidIntegralSaturation, PidIntegralSaturation);
		float integral = PidKi * _integralAccum;

		float derivative = 0.0f;
		if (_hasLastPidValue)
		{
			float rateOfChange = (currentValue - _lastPidValue) / dt;
			derivative = -PidKd * rateOfChange;
		}
		else
		{
			_hasLastPidValue = true;
		}
		_lastPidValue = currentValue;

		return proportional + integral + derivative;
	}

	private void ProcessSnapTurn()
	{
		if (_rightHand == null) return;

		if (_vignette != null) _vignette.Radius = 1.0f;

		float turnX = _rightHand.GetVector2("primary").X;
		if (Mathf.Abs(turnX) > 0.65f && _canSnapTurn)
		{
			float angle = turnX > 0 ? -SnapTurnAngle : SnapTurnAngle;
			RotateY(Mathf.DegToRad(angle));
			_canSnapTurn = false;
		}
		else if (Mathf.Abs(turnX) < 0.25f)
		{
			_canSnapTurn = true;
		}
	}

	private void ProcessSmoothTurn(double delta)
	{
		if (_rightHand == null) return;

		float turnX = _rightHand.GetVector2("primary").X;
		float input = Mathf.Abs(turnX) > 0.1f ? -turnX : 0.0f;

		if (_vignette != null)
		{
			_vignette.Radius = 1.0f - (Mathf.Abs(input) * VignetteStrength);
		}

		if (input != 0.0f)
		{
			RotateY(input * Mathf.DegToRad(SmoothTurnSpeed) * (float)delta);
		}
	}

	public override void _PhysicsProcess(double delta)
	{
		if (Engine.IsEditorHint())
		{
			return;
		}

		if (!IsOnFloor())
		{
			Velocity -= new Vector3(0, Gravity * (float)delta, 0);
		}

		if (FloorRaycast != null && FloorRaycast.IsColliding())
		{
			Vector3 localHit = GlobalTransform.Inverse() * FloorRaycast.GetCollisionPoint();
			float pidValue = ComputePid(delta, -localHit.Y, 0.0f);
			Velocity += GlobalTransform.Basis.Y * pidValue * (float)delta;
		}

		PushbackForce = PushbackForce.MoveToward(Vector3.Zero, (float)delta * 15);
		Velocity += PushbackForce;
		MoveAndSlide();
		CheckForSelection();

		bool selectHit = SelectRaycast != null && SelectRaycast.IsColliding();
		bool kickDoorHit = KickRaycast != null && KickRaycast.IsColliding() && KickRaycast.GetCollider() is Door;
		string action = selectHit ? "[E] Pick Up" : kickDoorHit ? "[F] Open" : "";
		if (action != _currentPossibleAction) GameEvents.Instance.EmitSignal(GameEvents.SignalName.PossibleActionChanged, action);
		_currentPossibleAction = action;
	}

	public void ProcessMovement(double delta, float speedMultiplier = 1)
	{
		Vector3 forward = Camera != null ? -Camera.GlobalTransform.Basis.Z : -GlobalTransform.Basis.Z;
		Vector3 right = Camera != null ? Camera.GlobalTransform.Basis.X : GlobalTransform.Basis.X;
		forward.Y = 0;
		right.Y = 0;
		forward = forward.Normalized();
		right = right.Normalized();

		Vector3 desiredDir = (right * _inputDir.X + forward * _inputDir.Y);
		if (desiredDir.Length() > 1.0f) desiredDir = desiredDir.Normalized();

		float speed = (Input.IsActionPressed("run") ? RunSpeed : WalkSpeed) * speedMultiplier;
		var desired = desiredDir * speed;
		var velocity = Velocity;
		velocity.X = Mathf.MoveToward(velocity.X, desired.X, Acceleration * (float)delta);
		velocity.Z = Mathf.MoveToward(velocity.Z, desired.Z, Acceleration * (float)delta);
		Velocity = velocity;
	}

	public override void _Input(InputEvent @event)
	{
		if (Engine.IsEditorHint() || GetViewport().UseXR) return;
		if (@event is not InputEventMouseMotion motion || Camera == null) return;
		RotateY(-motion.Relative.X * MouseSensitivity);
		Camera.RotateX(-motion.Relative.Y * MouseSensitivity);
		var rotation = Camera.Rotation;
		rotation.X = Mathf.Clamp(rotation.X, Mathf.DegToRad(-70), Mathf.DegToRad(70));
		Camera.Rotation = rotation;
	}

	public void SwitchState(State state, PlayerStateData data = null)
	{
		if (StateNode != null)
		{
			StateNode.Deactivate();
			RemoveChild(StateNode);
			StateNode.QueueFree();
		}
		data ??= new PlayerStateData();
		StateNode = state switch
		{
			State.Moving => new PlayerStateMoving(), State.PickingUp => new PlayerStatePickingUp(),
			State.Throwing => new PlayerStateThrowing(), State.Slashing => new PlayerStateSlashing(),
			State.Kicking => new PlayerStateKicking(), State.Blocking => new PlayerStateBlocking(),
			State.Hurt => new PlayerStateHurt(), State.Dying => new PlayerStateDying(),
			_ => throw new ArgumentOutOfRangeException(nameof(state))
		};
		StateNode.Initialize(this, data);
		StateNode.Name = "State: " + state;
		CurrentState = state;
		AddChild(StateNode);
	}

	private void CheckForSelection()
	{
		var target = (SelectRaycast != null && SelectRaycast.IsColliding()) ? SelectRaycast.GetCollider() as PickableItem : null;
		if (target == CurrentPickableFocusedItem) return;
		if (IsInstanceValid(CurrentPickableFocusedItem) && !CurrentPickableFocusedItem.IsQueuedForDeletion()) CurrentPickableFocusedItem.Unhighlight();
		CurrentPickableFocusedItem = target;
		if (IsInstanceValid(target)) target.Highlight();
	}

	public void TryReceiveHit(Enemy source, int damage)
	{
		if (StateNode.CanGetHurt())
		{
			var data = new PlayerStateData().SetDamage(damage).SetImpactDirection(source.GlobalPosition.DirectionTo(GlobalPosition));
			AudioManager.Instance.Play("slash-hit", ActionAudioStreamPlayer);
			SwitchState(State.Hurt, data);
		}
		else if (CurrentState == State.Blocking)
		{
			AudioManager.Instance.Play("block", ActionAudioStreamPlayer);
			Equipment.ApplyShieldDamage(damage);
			source.TryStun();
		}
	}

	public bool CanPickupObject() => IsInstanceValid(CurrentPickableFocusedItem) && !CurrentPickableFocusedItem.IsQueuedForDeletion();
	public void TakeAcidDamage() { if (StateNode.CanDie()) SwitchState(State.Dying); }
	public void TakeSpikeDamage(SpikesTrap trap)
	{
		SwitchState(State.Hurt, new PlayerStateData().SetDamage(5).SetImpactDirection(trap.GlobalPosition.DirectionTo(GlobalPosition)));
	}
	private void OnCurrentKeysChanged(Door.KeyColor color) => AudioManager.Instance.Play(GameState.Instance.HasKey(color) ? "key-pickup" : "door-locked", VocalAudioStreamPlayer);
}