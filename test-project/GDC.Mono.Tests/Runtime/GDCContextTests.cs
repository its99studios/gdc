using GDC.Mono.Runtime;
using Xunit;

namespace GDC.Mono.Tests.Runtime;

public sealed class GDCContextTests
{
	[Fact]
	public void Constructor_InitializesDefaultContext()
	{
		GDCContext context = new();

		Assert.Equal(string.Empty, context.character);
		Assert.Equal(string.Empty, context.dialogueId);
		Assert.Empty(context.variables);
	}

	[Fact]
	public void Constructor_StoresCharacterAndDialogueId()
	{
		GDCContext context = new("Troy", "intro");

		Assert.Equal("Troy", context.character);
		Assert.Equal("intro", context.dialogueId);
	}

	[Fact]
	public void Constructor_RejectsNullCharacter()
	{
		Assert.Throws<ArgumentNullException>(() => new GDCContext(null!));
	}

	[Fact]
	public void Constructor_RejectsNullDialogueId()
	{
		Assert.Throws<ArgumentNullException>(() => new GDCContext("Troy", null!));
	}

	[Fact]
	public void Variables_StoresValuesOfDifferentTypes()
	{
		GDCContext context = new();

		context.variables["score"] = 42;
		context.variables["has_key"] = true;
		context.variables["player_name"] = "Troy";

		Assert.Equal(42, context.variables["score"]);
		Assert.Equal(true, context.variables["has_key"]);
		Assert.Equal("Troy", context.variables["player_name"]);
	}
}
