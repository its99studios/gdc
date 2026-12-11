using GDC.Core.Bytecode;
using GDC.Core.Language.Syntax;

namespace GDC.Core.Language;

public sealed class GDCBytecodeLowerer
{
	private readonly List<GDCBytecodeLoweringDiagnostic> _diagnostics = [];

	public GDCBytecodeLoweringResult Lower(GDCFileSyntax file)
	{
		ArgumentNullException.ThrowIfNull(file);
		_diagnostics.Clear();

		List<GDCBytecodeDialogue> dialogues = [];

		foreach (GDCDialogueSyntax dialogue in file.dialogues)
		{
			List<GDCInstruction> instructions = LowerInstructions(
				dialogue.instructions,
				nested: false);

			dialogues.Add(new GDCBytecodeDialogue(instructions, dialogue.identifier, dialogue.speakerOverride));
		}

		return new GDCBytecodeLoweringResult(dialogues, _diagnostics);
	}

	private List<GDCInstruction> LowerInstructions(
		IEnumerable<GDCInstructionSyntax> syntaxInstructions,
		bool nested)
	{
		List<GDCInstruction> instructions = [];

		foreach (GDCInstructionSyntax syntax in syntaxInstructions)
		{
			switch (syntax)
			{
				case GDCSaySyntax say:
					instructions.Add(LowerSay(say));
					break;

				case GDCSetSpeakerSyntax setSpeaker:
					instructions.Add(new GDCSetSpeakerInstruction(setSpeaker.speakerName));
					break;

				case GDCWaitSyntax wait:
					GDCInstruction? loweredWait = LowerWait(wait);
					if (loweredWait is not null)
						instructions.Add(loweredWait);
					break;

				case GDCChoiceSyntax choice:
					instructions.Add(LowerChoice(choice));
					break;

				case GDCEventSyntax eventSyntax:
					instructions.Add(new GDCEventInstruction(eventSyntax.eventName));
					break;

				case GDCSwitchSyntax switchSyntax:
					instructions.Add(new GDCSwitchInstruction(switchSyntax.dialogueIdentifier));
					break;

				case GDCEndSyntax:
					if (nested)
					{
						Report(
							"LWR001",
						"The end instruction cannot appear inside a choice option.",
						syntax.location);
						break;
					}

					instructions.Add(new GDCEndInstruction());
					break;

				default:
					Report(
						"LWR002",
						$"Syntax node '{syntax.GetType().Name}' cannot be lowered to bytecode.",
						syntax.location);
					break;
			}
		}

		return instructions;
	}

	private GDCSayInstruction LowerSay(GDCSaySyntax syntax)
	{
		GDCSayInstruction instruction = new(
			syntax.text,
			syntax.speakerOverride ?? string.Empty);

		if (syntax.autoAdvance.HasValue)
		{
			instruction.has_auto_advance = true;
			instruction.auto_advance_unit = syntax.autoAdvanceUnit switch
			{
				GDCWaitUnitSyntax.SECONDS => GDCWaitUnit.Seconds,
				GDCWaitUnitSyntax.FRAMES => GDCWaitUnit.Frames,
				GDCWaitUnitSyntax.PHYSICS_FRAMES => GDCWaitUnit.PhysicsFrames,
				_ => throw new InvalidOperationException($"Auto-advance unit '{syntax.autoAdvanceUnit}' is not supported.")
			};

			if (instruction.auto_advance_unit == GDCWaitUnit.Seconds)
			{
				float seconds = (float)syntax.autoAdvance.Value;
				if (!float.IsFinite(seconds))
				{
					Report("LWR003", "Automatic advance duration exceeds the range supported by GDCB float32 values.", syntax.location);
					return new GDCSayInstruction(syntax.text, syntax.speakerOverride ?? string.Empty);
				}
				instruction.auto_advance_seconds = seconds;
			}
			else
				instruction.auto_advance_frames = checked((uint)syntax.autoAdvance.Value);
		}

		return instruction;
	}

	private GDCInstruction? LowerWait(GDCWaitSyntax syntax)
	{
		switch (syntax.unit)
		{
			case GDCWaitUnitSyntax.SECONDS:
				float seconds = (float)syntax.duration;

				if (!float.IsFinite(seconds))
				{
					Report(
						"LWR004",
						"Wait duration exceeds the range supported by GDCB float32 values.",
						syntax.location);
					return null;
				}

				return new GDCWaitInstruction(seconds);

			case GDCWaitUnitSyntax.FRAMES:
				return new GDCWaitInstruction(checked((uint)syntax.duration));

			case GDCWaitUnitSyntax.PHYSICS_FRAMES:
				return new GDCWaitInstruction(
					checked((uint)syntax.duration),
					GDCWaitUnit.PhysicsFrames);

			default:
				Report(
					"LWR005",
					$"Wait unit '{syntax.unit}' is not supported.",
					syntax.location);
				return null;
		}
	}

	private GDCChoiceInstruction LowerChoice(GDCChoiceSyntax syntax)
	{
		List<GDCChoiceOption> options = [];

		foreach (GDCChoiceOptionSyntax option in syntax.options)
		{
			List<GDCInstruction> nestedInstructions = LowerInstructions(
				option.instructions,
				nested: true);

			options.Add(new GDCChoiceOption(option.text, nestedInstructions));
		}

		return new GDCChoiceInstruction(options);
	}

	private void Report(string code, string message, GDCSourceLocation location) =>
		_diagnostics.Add(new GDCBytecodeLoweringDiagnostic(code, message, location));
}
