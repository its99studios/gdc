using System.Globalization;
using System.Numerics;
using System.Text.RegularExpressions;

namespace GDC.Core.Versioning;

/// <summary>
/// Represents a Semantic Versioning 2.0.0 version.
/// </summary>
public readonly struct SemVer : IEquatable<SemVer>, IComparable<SemVer>
{
	private static readonly Regex _pattern = new(
		@"^(0|[1-9][0-9]*)\.(0|[1-9][0-9]*)\.(0|[1-9][0-9]*)(?:-([0-9A-Za-z-]+(?:\.[0-9A-Za-z-]+)*))?(?:\+([0-9A-Za-z-]+(?:\.[0-9A-Za-z-]+)*))?$",
		RegexOptions.CultureInvariant | RegexOptions.Compiled);

	public BigInteger major { get; }
	public BigInteger minor { get; }
	public BigInteger patch { get; }
	public string? prerelease { get; }
	public string? buildMetadata { get; }

	public SemVer(
		BigInteger major,
		BigInteger minor,
		BigInteger patch,
		string? prerelease = null,
		string? buildMetadata = null)
	{
		if (major < 0)
			throw new ArgumentOutOfRangeException(nameof(major));
		if (minor < 0)
			throw new ArgumentOutOfRangeException(nameof(minor));
		if (patch < 0)
			throw new ArgumentOutOfRangeException(nameof(patch));
		if (!IsValidIdentifiers(prerelease, allowLeadingZeroes: false))
			throw new ArgumentException("The prerelease value is not valid SemVer.", nameof(prerelease));
		if (!IsValidIdentifiers(buildMetadata, allowLeadingZeroes: true))
			throw new ArgumentException("The build metadata value is not valid SemVer.", nameof(buildMetadata));

		this.major = major;
		this.minor = minor;
		this.patch = patch;
		this.prerelease = prerelease;
		this.buildMetadata = buildMetadata;
	}

	public static SemVer Parse(string value)
	{
		ArgumentNullException.ThrowIfNull(value);

		Match match = _pattern.Match(value);
		if (!match.Success)
			throw new FormatException($"'{value}' is not a valid Semantic Version.");

		return new SemVer(
			BigInteger.Parse(match.Groups[1].Value, CultureInfo.InvariantCulture),
			BigInteger.Parse(match.Groups[2].Value, CultureInfo.InvariantCulture),
			BigInteger.Parse(match.Groups[3].Value, CultureInfo.InvariantCulture),
			match.Groups[4].Success ? match.Groups[4].Value : null,
			match.Groups[5].Success ? match.Groups[5].Value : null);
	}

	public static bool TryParse(string? value, out SemVer result)
	{
		result = default;
		if (value is null)
			return false;

		Match match = _pattern.Match(value);
		if (!match.Success)
			return false;

		result = new SemVer(
			BigInteger.Parse(match.Groups[1].Value, CultureInfo.InvariantCulture),
			BigInteger.Parse(match.Groups[2].Value, CultureInfo.InvariantCulture),
			BigInteger.Parse(match.Groups[3].Value, CultureInfo.InvariantCulture),
			match.Groups[4].Success ? match.Groups[4].Value : null,
			match.Groups[5].Success ? match.Groups[5].Value : null);
		return true;
	}

	private static bool IsValidIdentifiers(string? value, bool allowLeadingZeroes)
	{
		if (value is null)
			return true;
		if (value.Length == 0)
			return false;

		foreach (string identifier in value.Split('.'))
		{
			if (identifier.Length == 0)
				return false;

			foreach (char character in identifier)
			{
				if (!char.IsAsciiLetterOrDigit(character) && character != '-')
					return false;
			}

			if (!allowLeadingZeroes
				&& identifier.Length > 1
				&& identifier.All(char.IsAsciiDigit)
				&& identifier[0] == '0')
				return false;
		}

		return true;
	}

	public int CompareTo(SemVer other)
	{
		int result = major.CompareTo(other.major);
		if (result != 0) return result;

		result = minor.CompareTo(other.minor);
		if (result != 0) return result;

		result = patch.CompareTo(other.patch);
		if (result != 0) return result;

		if (prerelease is null)
			return other.prerelease is null ? 0 : 1;
		if (other.prerelease is null)
			return -1;

		string[] left = prerelease.Split('.');
		string[] right = other.prerelease.Split('.');
		int count = Math.Min(left.Length, right.Length);

		for (int i = 0; i < count; i++)
		{
			bool leftNumeric = BigInteger.TryParse(left[i], NumberStyles.None, CultureInfo.InvariantCulture, out BigInteger leftNumber);
			bool rightNumeric = BigInteger.TryParse(right[i], NumberStyles.None, CultureInfo.InvariantCulture, out BigInteger rightNumber);

			if (leftNumeric && rightNumeric)
				result = leftNumber.CompareTo(rightNumber);
			else if (leftNumeric != rightNumeric)
				result = leftNumeric ? -1 : 1;
			else
				result = string.CompareOrdinal(left[i], right[i]);

			if (result != 0)
				return result;
		}

		return left.Length.CompareTo(right.Length);
	}

	public bool Equals(SemVer other)
	{
		return major == other.major
			&& minor == other.minor
			&& patch == other.patch
			&& string.Equals(prerelease, other.prerelease, StringComparison.Ordinal)
			&& string.Equals(buildMetadata, other.buildMetadata, StringComparison.Ordinal);
	}

	public override bool Equals(object? obj) => obj is SemVer other && Equals(other);

	public override int GetHashCode()
		=> HashCode.Combine(major, minor, patch, prerelease, buildMetadata);

	public override string ToString()
	{
		string result = $"{major}.{minor}.{patch}";
		if (prerelease is not null)
			result += $"-{prerelease}";
		if (buildMetadata is not null)
			result += $"+{buildMetadata}";
		return result;
	}

	public static bool operator ==(SemVer left, SemVer right) => left.Equals(right);
	public static bool operator !=(SemVer left, SemVer right) => !left.Equals(right);
	public static bool operator <(SemVer left, SemVer right) => left.CompareTo(right) < 0;
	public static bool operator >(SemVer left, SemVer right) => left.CompareTo(right) > 0;
	public static bool operator <=(SemVer left, SemVer right) => left.CompareTo(right) <= 0;
	public static bool operator >=(SemVer left, SemVer right) => left.CompareTo(right) >= 0;
}
