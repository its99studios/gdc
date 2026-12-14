namespace GDC.Mono.Language;

public sealed class GDCLexer
{
	private static readonly HashSet<string> KEYWORDS =
	[
		"character",
		"dialogue",
		"say",
		"speaker",
		"autoadvance",
		"wait",
		"choice",
		"event",
		"end",
		"switch",
		"extends"
	];

	private readonly List<GDCToken> _tokens = [];
	private readonly List<GDCLexerDiagnostic> _diagnostics = [];
	private readonly List<int> _indentationStack = [0];

	private string[] _lines = [];
	private string _currentLine = "";
	private int _line;
	private int _position;
	private int _column;

	public GDCLexerResult Tokenize(string source)
	{
		ArgumentNullException.ThrowIfNull(source);

		_tokens.Clear();
		_diagnostics.Clear();
		_indentationStack.Clear();
		_indentationStack.Add(0);

		_lines = source.Split('\n');
		_line = 1;

		foreach (string line in _lines)
		{
			_currentLine = line.EndsWith('\r') ? line[..^1] : line;
			_position = 0;
			_column = 1;
			ProcessLine();
			_line++;
		}

		FinishIndentation();
		AddToken(GDCTokenType.EOF, "", null, _line, 1);

		return new GDCLexerResult(_tokens, _diagnostics);
	}

	private void ProcessLine()
	{
		int indentation = 0;

		while (!IsAtEnd() && Peek() == '\t')
		{
			Advance();
			indentation++;
		}

		if (!IsAtEnd() && Peek() == ' ')
		{
			int startColumn = _column;

			while (!IsAtEnd() && Peek() == ' ')
				Advance();

			AddDiagnostic(
				"LEX001",
				"Spaces cannot be used for indentation; use tabs instead.",
				startColumn);
		}

		if (IsAtEnd() || Peek() == '#')
		{
			AddToken(GDCTokenType.NEWLINE, "", null, _line, _column);
			return;
		}

		ProcessIndentation(indentation);

		while (!IsAtEnd())
			ScanToken();

		AddToken(GDCTokenType.NEWLINE, "", null, _line, _column);
	}

	private void ProcessIndentation(int indentation)
	{
		int previous = _indentationStack[^1];

		if (indentation > previous)
		{
			_indentationStack.Add(indentation);
			AddToken(GDCTokenType.INDENT, "", null, _line, 1);
			return;
		}

		if (indentation >= previous)
			return;

		while (_indentationStack.Count > 1 && indentation < _indentationStack[^1])
		{
			_indentationStack.RemoveAt(_indentationStack.Count - 1);
			AddToken(GDCTokenType.DEDENT, "", null, _line, 1);
		}

		if (indentation != _indentationStack[^1])
		{
			AddDiagnostic(
				"LEX002",
				"Inconsistent indentation; indentation must match a previous indentation level.",
				1);
		}
	}

	private void ScanToken()
	{
		int startColumn = _column;
		char current = Advance();

		switch (current)
		{
			case ' ':
			case '\t':
				return;

			case '#':
				_position = _currentLine.Length;
				_column = _currentLine.Length + 1;
				return;

			case ':':
				AddToken(GDCTokenType.COLON, ":", ":", _line, startColumn);
				return;

			case ',':
				AddToken(GDCTokenType.COMMA, ",", ",", _line, startColumn);
				return;

			case '"':
			case '\'':
				ScanString(current, startColumn);
				return;

			default:
				if (char.IsAsciiDigit(current))
					ScanNumber(current, startColumn);
				else if (IsIdentifierStart(current))
					ScanIdentifier(current, startColumn);
				else
				{
					AddDiagnostic(
						"LEX003",
						$"Unexpected character '{current}'.",
						startColumn);
					AddToken(GDCTokenType.UNKNOWN, current.ToString(), current, _line, startColumn);
				}
				return;
		}
	}

	private void ScanIdentifier(char firstCharacter, int startColumn)
	{
		int start = _position - 1;

		while (!IsAtEnd() && IsIdentifierPart(Peek()))
			Advance();

		string identifier = _currentLine[start.._position];
		GDCTokenType type = KEYWORDS.Contains(identifier)
			? GDCTokenType.KEYWORD
			: GDCTokenType.IDENTIFIER;

		AddToken(type, identifier, identifier, _line, startColumn);
	}

	private void ScanNumber(char firstCharacter, int startColumn)
	{
		int start = _position - 1;

		while (!IsAtEnd() && char.IsAsciiDigit(Peek()))
			Advance();

		if (!IsAtEnd() &&
			Peek() == '.' &&
			_position + 1 < _currentLine.Length &&
			char.IsAsciiDigit(_currentLine[_position + 1]))
		{
			Advance();

			while (!IsAtEnd() && char.IsAsciiDigit(Peek()))
				Advance();
		}

		string number = _currentLine[start.._position];
		AddToken(GDCTokenType.NUMBER, number, number, _line, startColumn);
	}

	private void ScanString(char quote, int startColumn)
	{
		int start = _position - 1;
		System.Text.StringBuilder value = new();

		while (!IsAtEnd())
		{
			char current = Advance();

			if (current == quote)
			{
				string lexeme = _currentLine[start.._position];
				AddToken(GDCTokenType.STRING, lexeme, value.ToString(), _line, startColumn);
				return;
			}

			if (current != '\\')
			{
				value.Append(current);
				continue;
			}

			if (IsAtEnd())
				break;

			char escaped = Advance();

			switch (escaped)
			{
				case 'n':
					value.Append('\n');
					break;
				case 't':
					value.Append('\t');
					break;
				case '\\':
					value.Append('\\');
					break;
				case '"':
					value.Append('"');
					break;
				case '\'':
					value.Append('\'');
					break;
				default:
					AddDiagnostic(
						"LEX004",
						$"Unknown escape sequence '\\{escaped}'.",
						_column - 2);
					value.Append(escaped);
					break;
			}
		}

		AddDiagnostic("LEX005", "Unterminated string literal.", startColumn);
	}

	private void FinishIndentation()
	{
		while (_indentationStack.Count > 1)
		{
			_indentationStack.RemoveAt(_indentationStack.Count - 1);
			AddToken(GDCTokenType.DEDENT, "", null, _line, 1);
		}
	}

	private char Advance()
	{
		char character = _currentLine[_position++];
		_column++;
		return character;
	}

	private char Peek()
	{
		return IsAtEnd() ? '\0' : _currentLine[_position];
	}

	private bool IsAtEnd() => _position >= _currentLine.Length;

	private static bool IsIdentifierStart(char character) =>
		char.IsAsciiLetter(character) || character == '_';

	private static bool IsIdentifierPart(char character) =>
		IsIdentifierStart(character) || char.IsAsciiDigit(character);

	private void AddToken(
		GDCTokenType type,
		string lexeme,
		object? value,
		int line,
		int column)
	{
		_tokens.Add(new GDCToken(type, lexeme, value, line, column));
	}

	private void AddDiagnostic(string code, string message, int column)
	{
		_diagnostics.Add(new GDCLexerDiagnostic(code, message, _line, Math.Max(1, column)));
	}
}
