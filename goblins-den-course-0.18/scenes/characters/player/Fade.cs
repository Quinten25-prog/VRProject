using Godot;
using System;

[Tool]
[GlobalClass]
public partial class Fade : Node3D
{
	private MeshInstance3D _meshInstance3D;
	private float _fade = 0.0f;

	[Export(PropertyHint.Range, "0.0, 1.0, 0.01")]
	public float FadeValue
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

	public override void _Ready()
	{
		_meshInstance3D = GetNodeOrNull<MeshInstance3D>("MeshInstance3D");
		UpdateFade();
	}

	private void UpdateFade()
	{
		_meshInstance3D ??= GetNodeOrNull<MeshInstance3D>("MeshInstance3D");
		if (_meshInstance3D == null)
		{
			return;
		}

		if (_fade <= 0.0f)
		{
			_meshInstance3D.Visible = false;
		}
		else
		{
			_meshInstance3D.Visible = true;
			var material = (_meshInstance3D.GetSurfaceOverrideMaterial(0) ?? _meshInstance3D.MaterialOverride) as ShaderMaterial;
			if (material != null)
			{
				material.SetShaderParameter("alpha", _fade);
			}
		}
	}
}