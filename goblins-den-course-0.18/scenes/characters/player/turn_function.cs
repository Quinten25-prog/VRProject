using Godot;
using System;

[GlobalClass]
public partial class turn_function : Node3D
{
	[Export(PropertyHint.Range, "1.0,90.0,0.1,radians_as_degrees,suffix:°/s")]
	public float Speed = Mathf.DegToRad(45.0f);

	[Export(PropertyHint.Range, "1.0,45.0,0.1,radians_as_degrees,suffix:°")]
	public float step_angle = Mathf.DegToRad(10.0f);

	[Export]
	public Vignette VignetteNode;

	[Export(PropertyHint.Range, "0.0,1.0,0.05")]
	public float VignetteStrength = 0.5f;

	private XRController3D controller;
	private CharacterBody3D characterBody;
	private float rotationAngle = 0.0f;

	public override void _EnterTree()
	{
		controller = null;
		characterBody = null;

		Node parent = GetParent();
		while (parent != null)
		{
			if (controller == null && parent is XRController3D xrController)
			{
				controller = xrController;
			}
			else if (characterBody == null && parent is CharacterBody3D body)
			{
				characterBody = body;
			}

			parent = parent.GetParent();
		}
	}

	public override void _PhysicsProcess(double delta)
	{
		if (controller == null || characterBody == null)
		{
			return;
		}

		float input = -controller.GetVector2("primary").X;

		if (VignetteNode != null)
		{
			VignetteNode.Radius = 1.0f - (Mathf.Abs(input) * VignetteStrength);
		}

		rotationAngle += input * Speed * (float)delta;

		if (Mathf.Abs(rotationAngle) >= step_angle)
		{
			Basis new_basis = characterBody.Transform.Basis;
			new_basis = new_basis.Rotated(Vector3.Up, rotationAngle);
			characterBody.Basis = new_basis;
			rotationAngle = 0.0f;
		}
	}
}