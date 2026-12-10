using Xunit;
using GDC.Core.Versioning;

namespace GDC.Core.Tests.Versioning;

public class SemVerTests
{
	[Theory]
	[InlineData("1.0.0")]
	[InlineData("2.1.3-alpha")]
	[InlineData("2.1.3-alpha.1")]
	[InlineData("2.1.3+build.15")]
	[InlineData("2.1.3-alpha.1+build.15")]
	[InlineData("999999999999999999999999.0.0")]
	public void ParsesValidVersions(string value)
	{
		SemVer version = SemVer.Parse(value);

		Assert.Equal(value, version.ToString());
	}

	[Theory]
	[InlineData("")]
	[InlineData("1")]
	[InlineData("1.2")]
	[InlineData("01.2.3")]
	[InlineData("1.02.3")]
	[InlineData("1.2.03")]
	[InlineData("1.2.3-")]
	[InlineData("1.2.3+")]
	[InlineData("1.2.3-alpha..1")]
	[InlineData("1.2.3-alpha_1")]
	[InlineData("1.2.3-01")]
	public void RejectsInvalidVersions(string value)
	{
		Assert.False(SemVer.TryParse(value, out _));
		Assert.Throws<FormatException>(() => SemVer.Parse(value));
	}

	[Fact]
	public void RejectsNegativeComponents()
	{
		Assert.Throws<ArgumentOutOfRangeException>(() => new SemVer(-1, 0, 0));
	}

	[Fact]
	public void BuildMetadataDoesNotAffectPrecedence()
	{
		SemVer first = SemVer.Parse("1.0.0+build.1");
		SemVer second = SemVer.Parse("1.0.0+build.2");

		Assert.Equal(0, first.CompareTo(second));
		Assert.NotEqual(first, second);
	}

	[Fact]
	public void StableReleaseHasHigherPrecedenceThanPrerelease()
	{
		Assert.True(SemVer.Parse("1.0.0") > SemVer.Parse("1.0.0-rc.1"));
	}

	[Fact]
	public void ComparesPrereleaseIdentifiersAccordingToSemVer()
	{
		string[] versions =
		[
			"1.0.0-alpha",
			"1.0.0-alpha.1",
			"1.0.0-alpha.beta",
			"1.0.0-beta",
			"1.0.0-beta.2",
			"1.0.0-beta.11",
			"1.0.0-rc.1",
			"1.0.0"
		];

		for (int i = 0; i < versions.Length - 1; i++)
			Assert.True(SemVer.Parse(versions[i]) < SemVer.Parse(versions[i + 1]));
	}

	[Fact]
	public void TryParseReturnsFalseForNull()
	{
		Assert.False(SemVer.TryParse(null, out _));
	}
}
