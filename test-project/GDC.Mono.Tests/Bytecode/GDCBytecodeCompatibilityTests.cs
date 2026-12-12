using GDC.Mono.Bytecode;
using Xunit;

namespace GDC.Mono.Tests.Bytecode;

public class GDCBytecodeCompatibilityTests
{
	[Fact]
	public void IsSupported_ReturnsTrueForCurrentVersion()
	{
		Assert.True(GDCBytecodeCompatibility.IsSupported(GDCBytecodeVersion.CURRENT));
	}

	[Fact]
	public void IsSupported_ReturnsFalseForOtherVersions()
	{
		Assert.False(GDCBytecodeCompatibility.IsSupported(GDCBytecodeVersion.CURRENT + 1));
		Assert.False(GDCBytecodeCompatibility.IsSupported(GDCBytecodeVersion.CURRENT - 1));
		Assert.False(GDCBytecodeCompatibility.IsSupported(-1));
	}

	[Fact]
	public void Validate_UnsupportedVersion_ThrowsInvalidDataException()
	{
		Assert.Throws<InvalidDataException>(
			() => GDCBytecodeCompatibility.Validate(GDCBytecodeVersion.CURRENT + 1));
	}

	[Fact]
	public void Reader_RejectsUnsupportedBytecodeVersion()
	{
		using MemoryStream stream = new();
		new GDCBytecodeWriter().Write(stream, "Alex", [], GDCBytecodeVersion.CURRENT);
		stream.Position = 4;
		using (BinaryWriter writer = new(stream, System.Text.Encoding.UTF8, leaveOpen: true))
			writer.Write(GDCBytecodeVersion.CURRENT + 1);
		stream.Position = 0;

		GDCBytecodeReader reader = new();

		Assert.Throws<InvalidDataException>(() => reader.Read(stream));
	}

	[Fact]
	public void Reader_AcceptsCurrentBytecodeVersion()
	{
		using MemoryStream stream = new();
		new GDCBytecodeWriter().Write(stream, "Alex", [], GDCBytecodeVersion.CURRENT);
		stream.Position = 0;

		GDCBytecodeReader reader = new();
		GDCBytecodeFile file = reader.Read(stream);

		Assert.Equal(GDCBytecodeVersion.CURRENT, file.bytecodeVersion);
	}
}
