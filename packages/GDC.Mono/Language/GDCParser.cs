using System.Globalization;
using GDC.Mono.Language.Syntax;

namespace GDC.Mono.Language;

public sealed class GDCParser
{
	private readonly List<GDCParserDiagnostic> _diagnostics = [];
	private IReadOnlyList<GDCToken> _tokens = [];
	private int _position;

	public GDCParseResult Parse(string source)
	{
		ArgumentNullException.ThrowIfNull(source);
		GDCLexerResult lexed = new GDCLexer().Tokenize(source);
		_diagnostics.Clear();
		_tokens = lexed.tokens;
		_position = 0;

		GDCFileSyntax? file = ParseFile();
		return new GDCParseResult(file, _diagnostics, lexed.diagnostics);
	}

	private GDCFileSyntax? ParseFile()
	{
		SkipNewlines();
		GDCToken start = Current;
		List<string> parents = [];
		if (MatchKeyword("extends"))
		{
			GDCToken? firstParent = ConsumeName("Expected at least one parent character name.");
			if (firstParent is not null) parents.Add(firstParent.lexeme);
			while (Match(GDCTokenType.COMMA))
			{
				GDCToken? parent = ConsumeName("Expected a parent character name after ','.");
				if (parent is not null)
					{
						if (parents.Contains(parent.lexeme))
							Report("PAR016", $"Parent character '{parent.lexeme}' is listed more than once.", parent);
						else
							parents.Add(parent.lexeme);
					}
			}
			ConsumeLineEnd();
			SkipNewlines();
		}
		if (!MatchKeyword("character"))
		{
			Report("PAR001", "A file must begin with a character declaration.", Current);
			return null;
		}

		GDCToken? character = ConsumeName("Expected a character name after 'character'.");
		ConsumeLineEnd();
		if (character is null) return null;

		List<GDCDialogueSyntax> dialogues = [];
		HashSet<string> identifiers = new(StringComparer.Ordinal);
		while (!Check(GDCTokenType.EOF))
		{
			SkipNewlines();
			if (Check(GDCTokenType.EOF)) break;

			// A dialogue block can leave a dedent at the file level during error recovery.
			// Consume it here so the top-level parser always makes progress.
			if (Match(GDCTokenType.DEDENT)) continue;

			if (!MatchKeyword("dialogue"))
			{
				Report("PAR002", "Expected a dialogue declaration.", Current);
				RecoverLine();
				continue;
			}

			GDCToken declaration = Previous;
			GDCToken? identifier = ConsumeName("Expected a dialogue identifier.");
			if (identifier is null) { RecoverLine(); continue; }
			if (!identifiers.Add(identifier.lexeme))
				Report("PAR003", $"Dialogue '{identifier.lexeme}' is declared more than once.", identifier);

			string? speakerOverride = null;
			if (Check(GDCTokenType.IDENTIFIER) && Current.lexeme == "as")
			{
				Advance();
				if (Check(GDCTokenType.STRING))
				{
					string value = (string)Advance().value!;
					if (string.IsNullOrWhiteSpace(value))
						Report("PAR017", "A dialogue speaker override cannot be empty.", Previous);
					else
						speakerOverride = value;
				}
				else
				{
					GDCToken? speaker = ConsumeName("Expected a speaker name after 'as'.");
					if (speaker is not null) speakerOverride = speaker.lexeme;
				}
			}

			Consume(GDCTokenType.COLON, "Expected ':' after the dialogue declaration.");
			ConsumeLineEnd();
			if (!Consume(GDCTokenType.INDENT, "Expected an indented dialogue body."))
			{
				RecoverLine();
				continue;
			}

			bool ended = false;
			List<GDCInstructionSyntax> instructions = ParseInstructionBlock(false, ref ended);
			if (!ended)
				Report("PAR004", $"Dialogue '{identifier.lexeme}' is missing its 'end' instruction.", declaration);

			dialogues.Add(new GDCDialogueSyntax(
				identifier.lexeme, instructions,
				new GDCSourceLocation(declaration.line, declaration.column),
				speakerOverride));
		}

		return new GDCFileSyntax(
			character.lexeme, dialogues,
			new GDCSourceLocation(start.line, start.column),
			parents);
	}

	private List<GDCInstructionSyntax> ParseInstructionBlock(bool nested, ref bool ended)
	{
		List<GDCInstructionSyntax> instructions = [];
		while (!Check(GDCTokenType.EOF) && !Check(GDCTokenType.DEDENT))
		{
			SkipNewlines();
			if (Check(GDCTokenType.DEDENT) || Check(GDCTokenType.EOF)) break;

			GDCToken token = Current;
			if (MatchKeyword("say"))
			{
				GDCToken? text = ConsumeToken(GDCTokenType.STRING, "Expected quoted dialogue text.");
				if (text is not null)
					instructions.Add(new GDCSaySyntax((string)text.value!, null, null, Location(token)));
				ConsumeLineEnd();
			}
			else if (MatchKeyword("speaker"))
			{
				GDCToken? name = ConsumeName("Expected a speaker name.");
				if (name is not null && MatchKeyword("say"))
				{
					GDCToken? text = ConsumeToken(GDCTokenType.STRING, "Expected quoted dialogue text.");
					if (text is not null)
						instructions.Add(new GDCSaySyntax((string)text.value!, name.lexeme, null, Location(token)));
				}
				else if (name is not null)
				{
					instructions.Add(new GDCSetSpeakerSyntax(name.lexeme, Location(token)));
				}
				ConsumeLineEnd();
			}
			else if (MatchKeyword("autoadvance"))
			{
				GDCToken? number = ConsumeToken(GDCTokenType.NUMBER, "Expected an auto-advance duration.");
				double? duration = ParseNumber(number);
				GDCWaitUnitSyntax unit = GDCWaitUnitSyntax.SECONDS;
				bool validUnit = true;
				if (Match(GDCTokenType.IDENTIFIER))
				{
					unit = Previous.lexeme switch
					{
						"f" => GDCWaitUnitSyntax.FRAMES,
						"pf" => GDCWaitUnitSyntax.PHYSICS_FRAMES,
						_ => GDCWaitUnitSyntax.SECONDS
					};
					if (Previous.lexeme is not ("f" or "pf"))
					{
						validUnit = false;
						Report("PAR018", "Supported autoadvance suffixes are 'f' for process frames and 'pf' for physics frames.", Previous);
					}
				}
				if (duration is not null)
				{
					if (instructions.Count == 0 || instructions[^1] is not GDCSaySyntax previous || previous.autoAdvance.HasValue)
						Report("PAR005", "'autoadvance' must follow a 'say' instruction and may only be specified once.", token);
					else if (validUnit)
					{
						try { instructions[^1] = new GDCSaySyntax(previous.text, previous.speakerOverride, duration, previous.location, unit); }
						catch (ArgumentOutOfRangeException) { Report("PAR019", "Frame auto-advance durations must be whole numbers within the uint range.", token); }
					}
				}
				ConsumeLineEnd();
			}
			else if (MatchKeyword("wait"))
			{
				GDCToken? number = ConsumeToken(GDCTokenType.NUMBER, "Expected a wait duration.");
				double? duration = ParseNumber(number);
				GDCWaitUnitSyntax unit = GDCWaitUnitSyntax.SECONDS;
				if (Match(GDCTokenType.IDENTIFIER))
				{
					unit = Previous.lexeme switch
					{
						"f" => GDCWaitUnitSyntax.FRAMES,
						"pf" => GDCWaitUnitSyntax.PHYSICS_FRAMES,
						_ => unit
					};

					if (Previous.lexeme is not ("f" or "pf"))
						Report("PAR006", "Supported wait suffixes are 'f' for process frames and 'pf' for physics frames.", Previous);
				}
				if (duration is not null)
				{
					try { instructions.Add(new GDCWaitSyntax(duration.Value, unit, Location(token))); }
					catch (ArgumentOutOfRangeException) { Report("PAR007", "Frame waits must be whole numbers within the uint range.", token); }
				}
				ConsumeLineEnd();
			}
			else if (MatchKeyword("event"))
			{
				GDCToken? name = ConsumeName("Expected an event name.");
				if (name is not null) instructions.Add(new GDCEventSyntax(name.lexeme, Location(token)));
				ConsumeLineEnd();
			}
			else if (MatchKeyword("switch"))
			{
				GDCToken? name = ConsumeName("Expected a dialogue identifier.");
				if (name is not null) instructions.Add(new GDCSwitchSyntax(name.lexeme, Location(token)));
				ConsumeLineEnd();
			}
			else if (MatchKeyword("choice"))
			{
				Consume(GDCTokenType.COLON, "Expected ':' after 'choice'.");
				ConsumeLineEnd();
				List<GDCChoiceOptionSyntax> options = ParseChoiceOptions();
				instructions.Add(new GDCChoiceSyntax(options, Location(token)));
			}
			else if (MatchKeyword("end"))
			{
				if (nested)
				{
					instructions.Add(new GDCEndSyntax(Location(token)));
				}
				else if (ended)
				{
					Report("PAR009", "A dialogue can only have one 'end' instruction.", token);
				}
				else
				{
					instructions.Add(new GDCEndSyntax(Location(token)));
					ended = true;
				}
				ConsumeLineEnd();
				if (!nested) break;
			}
			else if (Check(GDCTokenType.KEYWORD) && Current.lexeme == "speaker")
			{
				Advance();
			}
			else
			{
				Report("PAR010", $"Unexpected token '{Current.lexeme}' in instruction block.", Current);
				RecoverLine();
			}
		}

		if (Check(GDCTokenType.DEDENT)) Advance();
		return instructions;
	}

	private List<GDCChoiceOptionSyntax> ParseChoiceOptions()
	{
		List<GDCChoiceOptionSyntax> options = [];
		HashSet<string> labels = new(StringComparer.Ordinal);
		if (!Consume(GDCTokenType.INDENT, "Expected an indented list of choice options.")) return options;

		while (!Check(GDCTokenType.EOF) && !Check(GDCTokenType.DEDENT))
		{
			SkipNewlines();
			if (Check(GDCTokenType.DEDENT) || Check(GDCTokenType.EOF)) break;
			GDCToken optionToken = Current;
			GDCToken? label = ConsumeToken(GDCTokenType.STRING, "Expected a quoted choice option.");
			if (label is null) { RecoverLine(); continue; }
			Consume(GDCTokenType.COLON, "Expected ':' after a choice option.");
			ConsumeLineEnd();
			List<GDCInstructionSyntax> body = [];
			if (Consume(GDCTokenType.INDENT, "Expected an indented choice option body."))
			{
				bool nestedEnd = false;
				body = ParseInstructionBlock(true, ref nestedEnd);
			}
			if (!labels.Add((string)label.value!))
				Report("PAR011", $"Choice option '{label.value}' is duplicated.", label);
			options.Add(new GDCChoiceOptionSyntax((string)label.value!, body, Location(optionToken)));
		}

		if (Check(GDCTokenType.DEDENT)) Advance();
		return options;
	}

	private double? ParseNumber(GDCToken? token)
	{
		if (token is null) return null;
		if (double.TryParse(token.lexeme, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out double value) &&
			double.IsFinite(value) && value >= 0) return value;
		Report("PAR012", "Expected a finite, non-negative number.", token);
		return null;
	}

	private GDCToken? ConsumeName(string message)
	{
		if (Check(GDCTokenType.IDENTIFIER)) return Advance();
		Report("PAR013", message, Current);
		return null;
	}

	private bool Consume(GDCTokenType type, string message)
	{
		if (Match(type)) return true;
		Report("PAR014", message, Current);
		return false;
	}

	private GDCToken? ConsumeToken(GDCTokenType type, string message)
	{
		if (Check(type)) return Advance();
		Report("PAR014", message, Current);
		return null;
	}

	private void ConsumeLineEnd()
	{
		if (Check(GDCTokenType.NEWLINE)) Advance();
		else if (!Check(GDCTokenType.EOF) && !Check(GDCTokenType.DEDENT))
		{
			Report("PAR015", "Unexpected content after the instruction.", Current);
			RecoverLine();
		}
	}

	private void SkipNewlines() { while (Match(GDCTokenType.NEWLINE)) { } }
	private void RecoverLine() { while (!Check(GDCTokenType.NEWLINE) && !Check(GDCTokenType.EOF) && !Check(GDCTokenType.DEDENT)) Advance(); Match(GDCTokenType.NEWLINE); }
	private bool MatchKeyword(string keyword) => Check(GDCTokenType.KEYWORD) && Current.lexeme == keyword ? (Advance() is not null) : false;
	private bool Match(GDCTokenType type) { if (!Check(type)) return false; Advance(); return true; }
	private bool Check(GDCTokenType type) => Current.type == type;
	private GDCToken Advance() { if (!Check(GDCTokenType.EOF)) _position++; return Previous; }
	private GDCToken Current => _tokens[Math.Min(_position, _tokens.Count - 1)];
	private GDCToken Previous => _tokens[Math.Max(0, _position - 1)];
	private static GDCSourceLocation Location(GDCToken token) => new(token.line, token.column);
	private void Report(string code, string message, GDCToken token) => _diagnostics.Add(new GDCParserDiagnostic(code, message, token.line, token.column));
}
