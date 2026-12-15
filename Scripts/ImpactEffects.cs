using Godot;
using System.Collections.Generic;

namespace PadelArcade;

public partial class ImpactEffects : Node2D
{
	private struct BounceRing
	{
		public Vector2 ScreenPos;
		public Color BaseColor;
		public float Age;
		public float Duration;
		public float MaxRadius;
	}

	private struct Spark
	{
		public Vector2 ScreenPos;
		public Vector2 Velocity;
		public Color BaseColor;
		public float Age;
		public float Duration;
		public float Radius;
	}

	private struct FloatingCallout
	{
		public string Text;
		public Vector2 ScreenPos;
		public Vector2 DriftVelocity;
		public float Rotation;
		public Color BaseColor;
		public int FontSize;
		public float Age;
		public float Duration;
	}

	private readonly List<BounceRing> _rings = new List<BounceRing>();
	private readonly List<Spark> _sparks = new List<Spark>();
	private readonly List<FloatingCallout> _callouts = new List<FloatingCallout>();

	public bool IsTwoPlayersMode { get; set; }

	public void SpawnBounceRing(Vector2 meters, Color color, float maxRadius = 28f)
	{
		_rings.Add(new BounceRing
		{
			ScreenPos = CourtConfig.MetersToScreen(meters),
			BaseColor = color,
			Age = 0f,
			Duration = 0.35f,
			MaxRadius = maxRadius
		});
		QueueRedraw();
	}

	public void SpawnSparks(Vector2 meters, float heightZ, Color color, int count = 10)
	{
		Vector2 origin = CourtConfig.MetersToScreen(meters) + new Vector2(0f, -Mathf.Max(heightZ, 0f) * 10.5f);

		for (int i = 0; i < count; i++)
		{
			float angle = (float)GD.RandRange(0.0, Mathf.Tau);
			float speed = (float)GD.RandRange(90.0, 260.0);
			_sparks.Add(new Spark
			{
				ScreenPos = origin,
				Velocity = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * speed,
				BaseColor = color,
				Age = 0f,
				Duration = (float)GD.RandRange(0.18, 0.34),
				Radius = (float)GD.RandRange(2.2, 4.4)
			});
		}

		QueueRedraw();
	}

	public void SpawnCallout(string text, Vector2 meters, Color color, int fontSize = 24)
	{
		Vector2 screenPos = CourtConfig.MetersToScreen(meters);
		screenPos.X = Mathf.Clamp(screenPos.X, 130f, CourtConfig.ViewportWidth - 130f);
		screenPos.Y = Mathf.Clamp(screenPos.Y - 24f, 140f, CourtConfig.ViewportHeight - 180f);

		float rotation = 0f;
		Vector2 drift = new Vector2(0f, -34f);

		if (IsTwoPlayersMode)
		{
			if (Mathf.Abs(meters.Y) <= 0.6f)
			{
				rotation = -Mathf.Pi * 0.5f;
				drift = new Vector2(-24f, 0f);
			}
			else if (meters.Y < -0.6f)
			{
				rotation = Mathf.Pi;
				drift = new Vector2(0f, 34f);
			}
		}

		_callouts.Add(new FloatingCallout
		{
			Text = text,
			ScreenPos = screenPos,
			DriftVelocity = drift,
			Rotation = rotation,
			BaseColor = color,
			FontSize = fontSize,
			Age = 0f,
			Duration = 0.85f
		});

		QueueRedraw();
	}

	public override void _Process(double delta)
	{
		if (_rings.Count == 0 && _sparks.Count == 0 && _callouts.Count == 0)
		{
			return;
		}

		float dt = (float)delta;

		for (int i = _rings.Count - 1; i >= 0; i--)
		{
			BounceRing ring = _rings[i];
			ring.Age += dt;
			if (ring.Age >= ring.Duration)
			{
				_rings.RemoveAt(i);
			}
			else
			{
				_rings[i] = ring;
			}
		}

		for (int i = _sparks.Count - 1; i >= 0; i--)
		{
			Spark spark = _sparks[i];
			spark.Age += dt;
			if (spark.Age >= spark.Duration)
			{
				_sparks.RemoveAt(i);
			}
			else
			{
				spark.ScreenPos += spark.Velocity * dt;
				spark.Velocity *= Mathf.Exp(-6f * dt);
				_sparks[i] = spark;
			}
		}

		for (int i = _callouts.Count - 1; i >= 0; i--)
		{
			FloatingCallout callout = _callouts[i];
			callout.Age += dt;
			if (callout.Age >= callout.Duration)
			{
				_callouts.RemoveAt(i);
			}
			else
			{
				callout.ScreenPos += callout.DriftVelocity * dt;
				_callouts[i] = callout;
			}
		}

		QueueRedraw();
	}

	public override void _Draw()
	{
		for (int i = 0; i < _rings.Count; i++)
		{
			BounceRing ring = _rings[i];
			float t = ring.Age / ring.Duration;
			float radius = Mathf.Lerp(6f, ring.MaxRadius, 1f - Mathf.Pow(1f - t, 2f));
			float alpha = (1f - t) * 0.65f;
			Color color = new Color(ring.BaseColor.R, ring.BaseColor.G, ring.BaseColor.B, alpha);

			DrawSetTransform(ring.ScreenPos, 0f, new Vector2(1.0f, 0.72f));
			DrawCircle(Vector2.Zero, radius, color, false, 2.2f, true);
			DrawSetTransform(Vector2.Zero, 0f, Vector2.One);
		}

		for (int i = 0; i < _sparks.Count; i++)
		{
			Spark spark = _sparks[i];
			float t = spark.Age / spark.Duration;
			float alpha = 1f - t;
			Color color = new Color(spark.BaseColor.R, spark.BaseColor.G, spark.BaseColor.B, alpha);
			DrawCircle(spark.ScreenPos, spark.Radius * (1f - t * 0.45f), color, true, -1f, true);
		}

		Font font = ThemeDB.FallbackFont;
		for (int i = 0; i < _callouts.Count; i++)
		{
			FloatingCallout callout = _callouts[i];
			float t = callout.Age / callout.Duration;
			float alpha = t < 0.7f ? 1f : 1f - (t - 0.7f) / 0.3f;
			Color shadowColor = new Color(0f, 0f, 0f, alpha * 0.65f);
			Color textColor = new Color(callout.BaseColor.R, callout.BaseColor.G, callout.BaseColor.B, alpha);
			float baselineOffset = callout.FontSize * 0.35f;

			DrawSetTransform(callout.ScreenPos, callout.Rotation, Vector2.One);
			DrawString(font, new Vector2(-218f, baselineOffset + 2f), callout.Text, HorizontalAlignment.Center, 440f, callout.FontSize, shadowColor);
			DrawString(font, new Vector2(-220f, baselineOffset), callout.Text, HorizontalAlignment.Center, 440f, callout.FontSize, textColor);
			DrawSetTransform(Vector2.Zero, 0f, Vector2.One);
		}
	}
}
