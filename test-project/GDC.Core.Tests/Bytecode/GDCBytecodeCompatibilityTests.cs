using GDC.Core.Bytecode;
using Xunit;

namespace GDC.Core.Tests.Bytecode;

public class GDCBytecodeCompatibilityTests
{
	[Fact]
	public void IsSupported_ReturnsTrueForDeclaredVersions()
	{
		GDCBytecodeCompatibility compatibility = new([GDCBytecodeVersion.V1, 2]);

		Assert.True(compatibility.IsSupported(GDCBytecodeVersion.V1));
		Assert.True(compatibility.IsSupported(2));
	}

	[Fact]
	public void IsSupported_ReturnsFalseForUndeclaredVersions()
	{
		GDCBytecodeCompatibility compatibility = new([GDCBytecodeVersion.V1]);

		Assert.False(compatibility.IsSupported(2));
		Assert.False(compatibility.IsSupported(-1));
	}

	[Fact]
	public void Validate_UnsupportedVersion_ThrowsInvalidDataException()
	{
		GDCBytecodeCompatibility compatibility = new([GDCBytecodeVersion.V1]);

		Assert.Throws<InvalidDataException>(() => compatibility.Validate(2));
	}

	[Fact]
	public void Constructor_NegativeSupportedVersion_ThrowsArgumentOutOfRangeException()
	{
		Assert.Throws<ArgumentOutOfRangeException>(
			() => new GDCBytecodeCompatibility([GDCBytecodeVersion.V1, -1]));
	}

	[Fact]
	public void Reader_RejectsUnsupportedBytecodeVersion()
	{
		using MemoryStream stream = new();
		new GDCBytecodeWriter().Write(stream, [], 2);
		stream.Position = 0;

		GDCBytecodeReader reader = new(
			new GDCBytecodeCompatibility([GDCBytecodeVersion.V1]));

		Assert.Throws<InvalidDataException>(() => reader.Read(stream));
	}

	[Fact]
	public void Reader_AcceptsSupportedBytecodeVersion()
	{
		using MemoryStream stream = new();
		new GDCBytecodeWriter().Write(stream, [], GDCBytecodeVersion.CURRENT);
		stream.Position = 0;

		GDCBytecodeReader reader = new(
			new GDCBytecodeCompatibility([GDCBytecodeVersion.V1]));

		GDCBytecodeFile file = reader.Read(stream);

		Assert.Equal(GDCBytecodeVersion.CURRENT, file.bytecodeVersion);
	}
}
