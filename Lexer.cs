using System;
using System.Collections.Generic;

namespace LexicalAnalyzer
{
    /// <summary>
    /// The lexical analyzer (scanner). It reads source code character by
    /// character and groups characters into tokens, while reporting any
    /// lexical errors it encounters. Whitespace and comments are skipped.
    ///
    /// This is a hand-written scanner that mimics a DFA: at each step it
    /// looks at the current character to decide which kind of lexeme begins
    /// there, then consumes characters until that lexeme ends.
    /// </summary>
    public class Lexer
    {
        // ---- Language definition ------------------------------------------------

        private static readonly HashSet<string> Keywords = new HashSet<string>
        {
            "int", "float", "double", "char", "void", "bool", "string",
            "if", "else", "while", "for", "do", "switch", "case", "default",
            "break", "continue", "return", "main", "const", "true", "false",
            "printf", "scanf", "include", "struct"
        };

        // Operators ordered so that longer operators are matched before
        // their shorter prefixes (e.g. "==" before "=").
        private static readonly string[] Operators =
        {
            "==", "!=", "<=", ">=", "&&", "||", "++", "--",
            "+=", "-=", "*=", "/=", "%=",
            "+", "-", "*", "/", "%", "=", "<", ">", "!", "&", "|"
        };

        private const string Punctuation = "(){}[];,";

        // ---- Scanner state ------------------------------------------------------

        private string _src;
        private int _pos;
        private int _line;
        private int _col;

        private List<Token> _tokens;
        private List<LexicalError> _errors;

        /// <summary>Tokens produced by the most recent call to Analyze().</summary>
        public List<Token> Tokens { get { return _tokens; } }

        /// <summary>Errors produced by the most recent call to Analyze().</summary>
        public List<LexicalError> Errors { get { return _errors; } }

        /// <summary>
        /// Scan the given source code. Results are available afterwards via
        /// the Tokens and Errors properties.
        /// </summary>
        public void Analyze(string source)
        {
            _src = source ?? string.Empty;
            _pos = 0;
            _line = 1;
            _col = 1;
            _tokens = new List<Token>();
            _errors = new List<LexicalError>();

            while (!AtEnd())
            {
                char c = Current();
                int startLine = _line;
                int startCol = _col;

                // 1) Whitespace
                if (c == ' ' || c == '\t' || c == '\r' || c == '\n')
                {
                    Advance();
                    continue;
                }

                // 2) Comments
                if (c == '/' && Peek(1) == '/')
                {
                    ScanLineComment();
                    continue;
                }
                if (c == '/' && Peek(1) == '*')
                {
                    ScanBlockComment(startLine, startCol);
                    continue;
                }

                // 3) Identifiers and keywords
                if (IsLetter(c))
                {
                    ScanIdentifier(startLine, startCol);
                    continue;
                }

                // 4) Numbers (integer / float / malformed)
                if (IsDigit(c))
                {
                    ScanNumber(startLine, startCol);
                    continue;
                }

                // 5) String literal
                if (c == '"')
                {
                    ScanString(startLine, startCol);
                    continue;
                }

                // 6) Character literal
                if (c == '\'')
                {
                    ScanChar(startLine, startCol);
                    continue;
                }

                // 7) Operators (longest match)
                string op = MatchOperator();
                if (op != null)
                {
                    for (int k = 0; k < op.Length; k++) Advance();
                    _tokens.Add(new Token(op, TokenType.Operator, startLine, startCol));
                    continue;
                }

                // 8) Punctuation
                if (Punctuation.IndexOf(c) >= 0)
                {
                    Advance();
                    _tokens.Add(new Token(c.ToString(), TokenType.Punctuation, startLine, startCol));
                    continue;
                }

                // 9) Anything else is an invalid character
                Advance();
                _errors.Add(new LexicalError(
                    string.Format("Invalid character '{0}'", c), startLine, startCol));
            }
        }

        // ---- Sub-scanners -------------------------------------------------------

        private void ScanLineComment()
        {
            while (!AtEnd() && Current() != '\n')
                Advance();
        }

        private void ScanBlockComment(int startLine, int startCol)
        {
            Advance(); // '/'
            Advance(); // '*'
            bool closed = false;
            while (!AtEnd())
            {
                if (Current() == '*' && Peek(1) == '/')
                {
                    Advance();
                    Advance();
                    closed = true;
                    break;
                }
                Advance();
            }
            if (!closed)
                _errors.Add(new LexicalError("Unterminated block comment", startLine, startCol));
        }

        private void ScanIdentifier(int startLine, int startCol)
        {
            int start = _pos;
            while (!AtEnd() && (IsLetter(Current()) || IsDigit(Current())))
                Advance();

            string lexeme = _src.Substring(start, _pos - start);
            TokenType type = Keywords.Contains(lexeme) ? TokenType.Keyword : TokenType.Identifier;
            _tokens.Add(new Token(lexeme, type, startLine, startCol));
        }

        private void ScanNumber(int startLine, int startCol)
        {
            int start = _pos;
            int dotCount = 0;

            while (!AtEnd() && (IsDigit(Current()) || Current() == '.'))
            {
                if (Current() == '.') dotCount++;
                Advance();
            }

            // A letter or '_' immediately following the number means the
            // number runs into an identifier, e.g. "12abc" -> malformed.
            bool malformedSuffix = !AtEnd() && IsLetter(Current());
            if (malformedSuffix)
            {
                while (!AtEnd() && (IsLetter(Current()) || IsDigit(Current()) || Current() == '.'))
                    Advance();
            }

            string lexeme = _src.Substring(start, _pos - start);

            if (malformedSuffix || dotCount > 1)
            {
                _errors.Add(new LexicalError(
                    string.Format("Malformed number literal '{0}'", lexeme), startLine, startCol));
                _tokens.Add(new Token(lexeme, TokenType.Invalid, startLine, startCol));
            }
            else if (dotCount == 1)
            {
                _tokens.Add(new Token(lexeme, TokenType.FloatLiteral, startLine, startCol));
            }
            else
            {
                _tokens.Add(new Token(lexeme, TokenType.IntLiteral, startLine, startCol));
            }
        }

        private void ScanString(int startLine, int startCol)
        {
            Advance(); // opening quote
            int start = _pos;
            bool closed = false;

            while (!AtEnd() && Current() != '\n')
            {
                if (Current() == '\\' && _pos + 1 < _src.Length)
                {
                    Advance(); // backslash
                    Advance(); // escaped char
                    continue;
                }
                if (Current() == '"')
                {
                    closed = true;
                    break;
                }
                Advance();
            }

            string content = _src.Substring(start, _pos - start);
            if (closed)
            {
                Advance(); // closing quote
                _tokens.Add(new Token("\"" + content + "\"", TokenType.StringLiteral, startLine, startCol));
            }
            else
            {
                _errors.Add(new LexicalError("Unterminated string literal", startLine, startCol));
            }
        }

        private void ScanChar(int startLine, int startCol)
        {
            Advance(); // opening quote
            int start = _pos;
            bool closed = false;

            while (!AtEnd() && Current() != '\n')
            {
                if (Current() == '\\' && _pos + 1 < _src.Length)
                {
                    Advance();
                    Advance();
                    continue;
                }
                if (Current() == '\'')
                {
                    closed = true;
                    break;
                }
                Advance();
            }

            string content = _src.Substring(start, _pos - start);
            if (closed)
            {
                Advance(); // closing quote
                _tokens.Add(new Token("'" + content + "'", TokenType.CharLiteral, startLine, startCol));
            }
            else
            {
                _errors.Add(new LexicalError("Unterminated character literal", startLine, startCol));
            }
        }

        private string MatchOperator()
        {
            for (int i = 0; i < Operators.Length; i++)
            {
                string op = Operators[i];
                if (_pos + op.Length <= _src.Length &&
                    _src.Substring(_pos, op.Length) == op)
                {
                    return op;
                }
            }
            return null;
        }

        // ---- Low-level helpers --------------------------------------------------

        private bool AtEnd()
        {
            return _pos >= _src.Length;
        }

        private char Current()
        {
            return _src[_pos];
        }

        private char Peek(int offset)
        {
            int idx = _pos + offset;
            if (idx < 0 || idx >= _src.Length) return '\0';
            return _src[idx];
        }

        private void Advance()
        {
            char ch = _src[_pos];
            _pos++;
            if (ch == '\n')
            {
                _line++;
                _col = 1;
            }
            else
            {
                _col++;
            }
        }

        private static bool IsLetter(char c)
        {
            return (c >= 'a' && c <= 'z') || (c >= 'A' && c <= 'Z') || c == '_';
        }

        private static bool IsDigit(char c)
        {
            return c >= '0' && c <= '9';
        }
    }
}
