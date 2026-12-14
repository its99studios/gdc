using Xunit;
using GDC.Mono.Language;

namespace GDC.Mono.Tests.Language;

public class GDCLanguageVersionTests
{
	[Fact]
	public void CurrentVersionIsSemanticVersionTwoPointZeroPointZero()
	{
		Assert.Equal("2.0.0", GDCLanguageVersion.current.ToString());
	}
}
