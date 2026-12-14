using System.Reflection;

namespace GDC.Mono.Versioning;

public readonly struct GDCVersion : IEquatable<GDCVersion>, IComparable<GDCVersion>
{
	public int major { get; }
	public int minor { get; }
	public int patch { get; }

	private static readonly bool _isDevBuild = ReadDevBuildStatus();

	public bool isDevBuild => _isDevBuild;
	public SemVer semVer => new(major, minor, patch, isDevBuild ? "dev" : null);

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

	public int CompareTo(GDCVersion other) => semVer.CompareTo(other.semVer);

	public bool Equals(GDCVersion other) => semVer.Equals(other.semVer);

	public override bool Equals(object? obj) => obj is GDCVersion other && Equals(other);

	public override int GetHashCode() => semVer.GetHashCode();

	public override string ToString() => semVer.ToString();

	public static bool operator ==(GDCVersion left, GDCVersion right) => left.Equals(right);
	public static bool operator !=(GDCVersion left, GDCVersion right) => !left.Equals(right);
	public static bool operator <(GDCVersion left, GDCVersion right) => left.CompareTo(right) < 0;
	public static bool operator >(GDCVersion left, GDCVersion right) => left.CompareTo(right) > 0;
	public static bool operator <=(GDCVersion left, GDCVersion right) => left.CompareTo(right) <= 0;
	public static bool operator >=(GDCVersion left, GDCVersion right) => left.CompareTo(right) >= 0;
}
