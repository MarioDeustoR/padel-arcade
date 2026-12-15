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
		if (ResourceLoader.Exists(resPath))
		{
			loaded = GD.Load<Texture2D>(resPath);
		}

		if (loaded == null)
		{
			string globalPath = ProjectSettings.GlobalizePath(resPath);
			if (FileAccess.FileExists(resPath) || System.IO.File.Exists(globalPath))
			{
				Image img = new Image();
				if (img.Load(globalPath) == Error.Ok)
				{
					loaded = ImageTexture.CreateFromImage(img);
				}
			}
		}

		Cache[resPath] = loaded;
		return loaded;
	}
}
