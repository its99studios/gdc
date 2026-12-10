using Xunit;
using GDC.Core.Language;

namespace GDC.Core.Tests.Language;

public class GDCLanguageVersionTests
{
	[Fact]
	public void CurrentVersionIsSemanticVersionTwoPointZeroPointZero()
	{
		Assert.Equal("2.0.0", GDCLanguageVersion.current.ToString());
	}
}
