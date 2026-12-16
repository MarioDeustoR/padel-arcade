using Godot;
using System.Collections.Generic;

namespace PadelArcade;

public static class AssetLoader
{
	private static readonly Dictionary<string, Texture2D?> Cache = new Dictionary<string, Texture2D?>();

	public static Texture2D? LoadTexture(string resPath)
	{
		if (Cache.TryGetValue(resPath, out Texture2D? cached))
		{
			return cached;
		}

		Texture2D? loaded = null;
		if (OS.HasFeature("editor"))
		{
			string globalPath = ProjectSettings.GlobalizePath(resPath);
			if (!string.IsNullOrEmpty(globalPath) && System.IO.File.Exists(globalPath))
			{
				Image img = new Image();
				if (img.Load(globalPath) == Error.Ok)
				{
					loaded = ImageTexture.CreateFromImage(img);
				}
			}
		}

		if (loaded == null && ResourceLoader.Exists(resPath))
		{
			loaded = GD.Load<Texture2D>(resPath);
		}

		Cache[resPath] = loaded;
		return loaded;
	}
}
