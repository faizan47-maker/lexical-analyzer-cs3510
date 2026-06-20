using System;

namespace LexicalAnalyzer
{
    /// <summary>
    /// The category a lexeme is classified into by the lexer.
    /// </summary>
    public enum TokenType
    {
        Keyword,
        Identifier,
        IntLiteral,
        FloatLiteral,
        StringLiteral,
        CharLiteral,
        Operator,
        Punctuation,
        Invalid
    }

    /// <summary>
    /// A single token produced by the lexer: the matched text (lexeme),
    /// its category, and its position in the source (1-based line/column).
    /// </summary>
    public class Token
    {
        public string Lexeme { get; set; }
        public TokenType Type { get; set; }
        public int Line { get; set; }
        public int Column { get; set; }

        public Token(string lexeme, TokenType type, int line, int column)
        {
            Lexeme = lexeme;
            Type = type;
            Line = line;
            Column = column;
        }

        /// <summary>Human-readable name for the token category.</summary>
        public string TypeName
        {
            get
            {
                switch (Type)
                {
                    case TokenType.Keyword: return "Keyword";
                    case TokenType.Identifier: return "Identifier";
                    case TokenType.IntLiteral: return "Integer Literal";
                    case TokenType.FloatLiteral: return "Float Literal";
                    case TokenType.StringLiteral: return "String Literal";
                    case TokenType.CharLiteral: return "Char Literal";
                    case TokenType.Operator: return "Operator";
                    case TokenType.Punctuation: return "Punctuation";
                    case TokenType.Invalid: return "Invalid";
                    default: return "Unknown";
                }
            }
        }

        public override string ToString()
        {
            return string.Format("[{0}:{1}] {2} '{3}'", Line, Column, TypeName, Lexeme);
        }
    }
}
