using Godot;
using System;

public partial class xr_CharacterController : XROrigin3D
{
	[Export(PropertyHint.Range, "0.01f, 1.0f, 0.01f")] float maxDistance = 0.2f;
	[Export(PropertyHint.Range, "0.01f, 1.0f, 0.01f")] float fadeDistance = 0.1f;
	[Export(PropertyHint.Range, "0.05f, 0.5f, 0.01f")] float headRadius = 0.15f;
	[Export(PropertyHint.Range, "0.05f, 2.0f, 0.01f")] float headHeight = 1.6f;
	[Export] bool autoCalibrateHeight = true;

	bool calibratedHeight = false;
	float heightAdjustement = 0.0f;

	PhysicsShapeQueryParameters3D shapeQuery;
	[Export] Fade fade_effect;
	CharacterBody3D characterBody;
	XRCamera3D camera;

	public override void _Ready()
	{
		if (Engine.IsEditorHint())
		{
			return;
		}

		characterBody = GetParent<CharacterBody3D>();
		if (characterBody == null)
		{
			throw new ArgumentException("characterBody3D is leeg");
		}

		camera = GetNodeOrNull<XRCamera3D>("XRCamera3D");
		fade_effect ??= GetNodeOrNull<Fade>("XRCamera3D/fade");

		SphereShape3D shape = new SphereShape3D();
		shape.Radius = headRadius;

		shapeQuery = new PhysicsShapeQueryParameters3D();
		shapeQuery.CollisionMask = characterBody.CollisionMask;
		shapeQuery.Exclude = new Godot.Collections.Array<Rid> { characterBody.GetRid() };
		shapeQuery.Shape = shape;

		if (autoCalibrateHeight)
		{
			CalibrateHeight();
		}

		OpenXRInterface _openXRInterface = XRServer.FindInterface("OpenXR") as OpenXRInterface;
		if (_openXRInterface != null)
		{
			_openXRInterface.SessionVisible += OnSessionVisible;
			_openXRInterface.PoseRecentered += OnPoseRecenter;
		}
	}

	public void OnPoseRecenter()
	{
		if (autoCalibrateHeight)
		{
			CalibrateHeight();
		}
	}

	public void OnSessionVisible()
	{
		if (autoCalibrateHeight && !calibratedHeight)
		{
			CalibrateHeight();
		}
	}

	public void CalibrateHeight()
	{
		XRPositionalTracker headTracker = XRServer.GetTracker("head") as XRPositionalTracker;
		if (headTracker == null) return;
		

		XRPose headPose = headTracker.GetPose("default");
		if (headPose == null) return;
		if (!headPose.HasTrackingData) return;

		var headTransform = headPose.GetAdjustedTransform();
		var trackedHeadHeight = headTransform.Origin.Y;

		heightAdjustement = headHeight - trackedHeadHeight;

		Transform3D t = Transform;
		t.Origin = new Vector3(t.Origin.X, heightAdjustement, t.Origin.Z);
		Transform = t.Orthonormalized();
		calibratedHeight = true;
	}

	public override void _PhysicsProcess(double delta)
	{
		if (Engine.IsEditorHint())
		{
			return;
		}

		if (autoCalibrateHeight && !calibratedHeight)
		{
			CalibrateHeight();
		}

		characterBody ??= GetParent<CharacterBody3D>();
		if (characterBody == null || !IsInstanceValid(characterBody))
		{
			throw new ArgumentException("characterBody3D is leeg");
		}

		camera ??= GetNodeOrNull<XRCamera3D>("XRCamera3D");
		if (camera == null || !IsInstanceValid(camera))
		{
			return;
		}

		Transform3D cameraTransform = Transform * camera.Transform;

		Vector3 newPosition = cameraTransform.Origin * new Vector3(1.0f, 0.0f, 1.0f);
		newPosition = characterBody.GlobalTransform * newPosition;

		Vector3 originalPosition = characterBody.GlobalPosition;
		characterBody.MoveAndCollide(newPosition - originalPosition);

		Vector3 deltaMovement = characterBody.GlobalPosition - originalPosition;
		deltaMovement = characterBody.GlobalBasis.Inverse() * deltaMovement;
		Position -= deltaMovement;

		Vector3 forward = cameraTransform.Basis.Z * new Vector3(1.0f, 0.0f, 1.0f);
		if (forward.LengthSquared() > 0.0001f)
		{
			forward = forward.Normalized();
			cameraTransform.Origin = Vector3.Zero;
			Transform3D rotationTransform = cameraTransform.LookingAt(forward, Vector3.Up, true);

			if (Mathf.Abs(rotationTransform.Basis.Determinant()) > 0.0001f)
			{
				var bodyTransform = characterBody.Transform;
				bodyTransform.Basis = (rotationTransform.Basis * bodyTransform.Basis).Orthonormalized();
				characterBody.Transform = bodyTransform;

				Transform = (rotationTransform.AffineInverse() * Transform).Orthonormalized();
			}
		}

		Rid space = PhysicsServer3D.BodyGetSpace(characterBody.GetRid());
		var state = PhysicsServer3D.SpaceGetDirectState(space);
		if (state != null && shapeQuery != null)
		{
			Vector3 queryOrigin = characterBody.GlobalTransform * new Vector3(0.0f, headHeight, 0.0f);
			shapeQuery.Transform = new Transform3D(Basis.Identity, queryOrigin);
			shapeQuery.Motion = camera.GlobalPosition - queryOrigin;

			float[] collision = state.CastMotion(shapeQuery);
			bool isColliding = collision != null && collision.Length > 0 && collision[0] < 1.0f;

			float distance = (characterBody.GlobalPosition - newPosition).Length();
			float fade = Mathf.Clamp((distance - maxDistance) / fadeDistance, 0.0f, 1.0f);

			if (fade_effect != null)
			{
				fade_effect.FadeValue = isColliding ? 1.0f : fade;
			}
		}
	}
}