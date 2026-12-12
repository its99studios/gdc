using Godot;
using GDC.Mono.Runtime;

namespace GDC.Mono;

public static class GDC
{
	private static GDCDialogueLoader? _loader;

	public static GDCLoadResult Load(string pathOrUid)
	{
		ArgumentException.ThrowIfNullOrWhiteSpace(pathOrUid);
		return GetLoader().Load(pathOrUid);
	}

	public static void ClearCache()
	{
		_loader?.ClearCache();
	}

	private static GDCDialogueLoader GetLoader()
	{
		if (_loader is not null)
			return _loader;

		string projectRoot = ProjectSettings.GlobalizePath("res://");
		_loader = new GDCDialogueLoader(projectRoot, ResolveUid);
		return _loader;
	}

	private static string? ResolveUid(string uid)
	{
		string path = ResourceUid.EnsurePath(uid);
		return string.IsNullOrWhiteSpace(path) ? null : path;
	}
}
