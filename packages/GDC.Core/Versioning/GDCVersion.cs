namespace GDC.Core.Versioning;

public readonly struct GDCVersion : IEquatable<GDCVersion>, IComparable<GDCVersion>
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
		if (major < 0)
			throw new ArgumentOutOfRangeException(nameof(major));

		if (minor < 0)
			throw new ArgumentOutOfRangeException(nameof(minor));

		if (patch < 0)
			throw new ArgumentOutOfRangeException(nameof(patch));

		_major = major;
		_minor = minor;
		_patch = patch;
		_isDevBuild = isDevBuild;
	}

	public int CompareTo(GDCVersion other)
	{
		int result = _major.CompareTo(other._major);
		if (result != 0) return result;

		result = _minor.CompareTo(other._minor);
		if (result != 0) return result;

		result = _patch.CompareTo(other._patch);
		if (result != 0) return result;

		return _isDevBuild.CompareTo(other._isDevBuild);
	}

	public bool Equals(GDCVersion other)
	{
		return _major == other._major
			&& _minor == other._minor
			&& _patch == other._patch
			&& _isDevBuild == other._isDevBuild;
	}

	public override bool Equals(object? obj)
	{
		return obj is GDCVersion other && Equals(other);
	}

	public override int GetHashCode()
	{
		return HashCode.Combine(_major, _minor, _patch, _isDevBuild);
	}

	public override string ToString()
	{
		string version = $"{_major}.{_minor}.{_patch}";
		return _isDevBuild ? $"{version}-dev" : version;
	}

	public static bool operator ==(GDCVersion left, GDCVersion right)
		=> left.Equals(right);

	public static bool operator !=(GDCVersion left, GDCVersion right)
		=> !left.Equals(right);

	public static bool operator <(GDCVersion left, GDCVersion right)
		=> left.CompareTo(right) < 0;

	public static bool operator >(GDCVersion left, GDCVersion right)
		=> left.CompareTo(right) > 0;

	public static bool operator <=(GDCVersion left, GDCVersion right)
		=> left.CompareTo(right) <= 0;

	public static bool operator >=(GDCVersion left, GDCVersion right)
		=> left.CompareTo(right) >= 0;
}
