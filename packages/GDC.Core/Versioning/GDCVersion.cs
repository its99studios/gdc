namespace GDC.Core.Versioning;

public readonly struct GDCVersion
{
	private readonly int _major;
	private readonly int _minor;
	private readonly int _patch;
	private readonly bool _isDevBuild;

	public int major => _major;
	public int minor => _minor;
	public int patch => _patch;
	public bool isDevBuild => _isDevBuild;

	public GDCVersion(int major, int minor, int patch, bool isDevBuild = false)
	{
		if (major < 0 || minor < 0 || patch < 0)
			throw new ArgumentOutOfRangeException(
				nameof(major),
				"Version components cannot be negative."
			);

		_major = major;
		_minor = minor;
		_patch = patch;
		_isDevBuild = isDevBuild;
	}

	public override string ToString()
	{
		string version = $"{_major}.{_minor}.{_patch}";
		return _isDevBuild ? $"{version}-dev" : version;
	}
}