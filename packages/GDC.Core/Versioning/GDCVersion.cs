using System.Reflection;

namespace GDC.Core.Versioning;

public readonly struct GDCVersion : IEquatable<GDCVersion>, IComparable<GDCVersion>
{
	public int major { get; }
	public int minor { get; }
	public int patch { get; }

	private static readonly bool _isDevBuild = ReadDevBuildStatus();

	public bool isDevBuild => _isDevBuild;

	private static bool ReadDevBuildStatus()
	{
		Assembly assembly = typeof(GDCVersion).Assembly;

		AssemblyMetadataAttribute? metadata =
			assembly.GetCustomAttributes<AssemblyMetadataAttribute>()
				.FirstOrDefault(attribute => attribute.Key == "GDCIsDevBuild");

		if (metadata is null || !bool.TryParse(metadata.Value, out bool result))
			throw new InvalidOperationException(
				"GDC development-build metadata is missing or invalid.");

		return result;
	}
	public GDCVersion(int major, int minor, int patch)
	{
		if (major < 0)
			throw new ArgumentOutOfRangeException(nameof(major));

		if (minor < 0)
			throw new ArgumentOutOfRangeException(nameof(minor));

		if (patch < 0)
			throw new ArgumentOutOfRangeException(nameof(patch));

		this.major = major;
		this.minor = minor;
		this.patch = patch;
	}

	public int CompareTo(GDCVersion other)
	{
		int result = major.CompareTo(other.major);
		if (result != 0) return result;

		result = minor.CompareTo(other.minor);
		if (result != 0) return result;

		result = patch.CompareTo(other.patch);
		if (result != 0) return result;

		return other.isDevBuild.CompareTo(isDevBuild);
	}

	public bool Equals(GDCVersion other)
	{
		return major == other.major
			&& minor == other.minor
			&& patch == other.patch
			&& isDevBuild == other.isDevBuild;
	}

	public override bool Equals(object? obj)
	{
		return obj is GDCVersion other && Equals(other);
	}

	public override int GetHashCode()
	{
		return HashCode.Combine(major, minor, patch, isDevBuild);
	}

	public override string ToString()
	{
		string version = $"{major}.{minor}.{patch}";
		return isDevBuild ? $"{version}-dev" : version;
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
