using Godot;
using System;

[Tool]
[GlobalClass]
public partial class Vignette : Node3D
{
	private float _radius = 1.0f;
	private float _fade = 0.0f;

	[Export(PropertyHint.Range, "0.0, 1.0, 0.01")]
	public float Radius
	{
		get => _radius;
		set
		{
			_radius = value;
			if (IsInsideTree())
			{
				UpdateRadius();
			}
		}
	}

	[Export(PropertyHint.Range, "0.0, 1.0, 0.01")]
	public float Fade
	{
		get => _fade;
		set
		{
			_fade = value;
			if (IsInsideTree())
			{
				UpdateFade();
			}
		}
	}

	[Export]
	public bool UpdateMeshNow
	{
		get => false;
		set
		{
			if (value)
			{
				UpdateMesh();
			}
		}
	}

	public void UpdateMesh()
	{
		var meshInstance = GetNodeOrNull<MeshInstance3D>("MeshInstance3D");
		if (meshInstance == null)
		{
			return;
		}

		int steps = 32;
		Vector3[] vertices = new Vector3[steps * 2];
		int[] indices = new int[steps * 6];

		for (int i = 0; i < steps; i++)
		{
			Vector3 v = Vector3.Right.Rotated(Vector3.Forward, Mathf.Tau * i / steps);
			vertices[i] = v;
			vertices[i + steps] = v * 2.0f;

			int off = i * 6;
			int i2 = (i + 1) % steps;

			indices[off + 0] = steps + i;
			indices[off + 1] = steps + i2;
			indices[off + 2] = i2;
			indices[off + 3] = steps + i;
			indices[off + 4] = i2;
			indices[off + 5] = i;
		}

		var arrMesh = new ArrayMesh();
		var arrays = new Godot.Collections.Array();
		arrays.Resize((int)Mesh.ArrayType.Max);
		arrays[(int)Mesh.ArrayType.Vertex] = vertices;
		arrays[(int)Mesh.ArrayType.Index] = indices;

		arrMesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, arrays);
		meshInstance.Mesh = arrMesh;
	}

	public override void _Ready()
	{
		UpdateRadius();
		UpdateFade();
	}

	public void UpdateRadius()
	{
		var meshInstance = GetNodeOrNull<MeshInstance3D>("MeshInstance3D");
		if (meshInstance?.MaterialOverride is ShaderMaterial material)
		{
			material.SetShaderParameter("radius", _radius * Mathf.Sqrt(2.0f));
			meshInstance.Visible = _radius < 1.0f;
		}
	}

	public void UpdateFade()
	{
		var meshInstance = GetNodeOrNull<MeshInstance3D>("MeshInstance3D");
		if (meshInstance?.MaterialOverride is ShaderMaterial material)
		{
			material.SetShaderParameter("fade", _fade);
		}
	}
}