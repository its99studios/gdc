using GDC.Core.Bytecode;
using Xunit;

namespace GDC.Core.Tests.Bytecode;

public class GDCInstructionTests
{
	[Fact]
	public void GDCInstruction_IsAbstract()
	{
		Assert.True(typeof(GDCInstruction).IsAbstract);
	}

	[Fact]
	public void SayInstruction_StoresItsProperties()
	{
		GDCSayInstruction instruction = new("Hello", "Player")
		{
			has_auto_advance = true,
			auto_advance_seconds = 2.5f
		};

		Assert.Equal("Hello", instruction.text);
		Assert.Equal("Player", instruction.speaker_override);
		Assert.True(instruction.has_auto_advance);
		Assert.Equal(2.5f, instruction.auto_advance_seconds);
	}

	[Fact]
	public void SetSpeakerInstruction_StoresSpeaker()
	{
		GDCSetSpeakerInstruction instruction = new("Player");

		Assert.Equal("Player", instruction.speaker);
	}

	[Fact]
	public void WaitInstruction_StoresFloatDuration()
	{
		GDCWaitInstruction instruction = new(1.5f);

		Assert.Equal(1.5f, instruction.duration);
	}

	[Fact]
	public void ChoiceInstruction_StoresOptions()
	{
		List<GDCChoiceOption> options = [new("Continue")];

		GDCChoiceInstruction instruction = new(options);

		Assert.Same(options, instruction.options);
		Assert.Equal("Continue", instruction.options[0].text);
	}

	[Fact]
	public void ChoiceOption_StoresNestedInstructions()
	{
		List<GDCInstruction> instructions = [new GDCWaitInstruction(1.0f)];

		GDCChoiceOption option = new("Wait", instructions);

		Assert.Equal("Wait", option.text);
		Assert.Same(instructions, option.instructions);
	}

	[Fact]
	public void EventInstruction_StoresIdentifier()
	{
		GDCEventInstruction instruction = new("open_door");

		Assert.Equal("open_door", instruction.identifier);
	}

	[Fact]
	public void ChoiceInstruction_DefaultsToEmptyOptions()
	{
		GDCChoiceInstruction instruction = new();

		Assert.Empty(instruction.options);
	}
}
