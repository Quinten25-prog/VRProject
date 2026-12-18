using Godot;
using System;
[GlobalClass]
public partial class DirectMovementFunction : Node3D
{
	[Export] Vector2 maxSpeed = new Vector2(3.0f, 5.0f); 

	[Export(PropertyHint.Range, "1.0, 10.0, 0.1")] float lerpFactor = 3.0f;
	XRController3D controller;
	CharacterBody3D characterBody;
	// Called when the node enters the scene tree for the first time.
	public override void _EnterTree()
	{
		Node parent = GetParent<Node>();
		while (parent != null)
		{
			if(controller == null && parent is XRController3D)
			{
				controller = (XRController3D)parent;
			}
			else if(characterBody == null && parent is CharacterBody3D)
			{
				characterBody = (CharacterBody3D)parent;
			}
			parent = parent.GetParentOrNull<Node>();
		}
	}

	// Called every frame. 'delta' is the elapsed time since the previous frame.
	public override void _PhysicsProcess(double delta)
	{
		if(controller == null || characterBody == null){
			return;
		}

		Vector2 input = controller.GetVector2("primary") * new Vector2(1.0f, -1.0f); //kan iets anders zijn dan primary
		
		//deconstruct velocity for each direction
		Vector3 forwardVelocity = characterBody.Velocity.Project(characterBody.GlobalBasis.Z);
		Vector3 sidewaysVelocity = characterBody.Velocity.Project(characterBody.GlobalBasis.X);
		Vector3 verticalVelocity = characterBody.Velocity.Project(characterBody.GlobalBasis.Y);

		//desired velocities
		var forward = characterBody.GlobalBasis.Z * input.Y * maxSpeed.Y;
		var sideways = characterBody.GlobalBasis.X * input.X * maxSpeed.X;

		//construct new velocity
		characterBody.Velocity = verticalVelocity + forwardVelocity.Lerp(forward, (float)delta * lerpFactor) + sidewaysVelocity.Lerp(sideways, (float)delta * lerpFactor);

	}
}
