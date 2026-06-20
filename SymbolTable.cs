using System;
using System.Collections.Generic;

namespace LexicalAnalyzer
{
    /// <summary>
    /// One row in the symbol table, representing a unique identifier
    /// discovered in the source code.
    /// </summary>
    public class SymbolTableEntry
    {
        public int Index { get; set; }
        public string Name { get; set; }
        /// <summary>Data type inferred from a preceding declaration keyword, or "-" if unknown.</summary>
        public string DataType { get; set; }
        public int FirstLine { get; set; }
        public int Occurrences { get; set; }

        public SymbolTableEntry(string name, string dataType, int firstLine)
        {
            Name = name;
            DataType = dataType;
            FirstLine = firstLine;
            Occurrences = 1;
        }
    }

    /// <summary>
    /// Builds and stores the symbol table from a token stream.
    /// Each unique identifier is recorded once, with its first line,
    /// an inferred data type, and a running occurrence count.
    /// </summary>
    public class SymbolTable
    {
        private readonly Dictionary<string, SymbolTableEntry> _entries =
            new Dictionary<string, SymbolTableEntry>();
        private readonly List<SymbolTableEntry> _ordered = new List<SymbolTableEntry>();

        // Keywords that can introduce a typed declaration.
        private static readonly HashSet<string> TypeKeywords = new HashSet<string>
        {
            "int", "float", "double", "char", "void", "bool", "string", "const"
        };

        /// <summary>
        /// Populate the table from the given token list. An identifier's
        /// data type is inferred when the token immediately before it is a
        /// type keyword (e.g. the "int" in "int count").
        /// </summary>
        public void Build(List<Token> tokens)
        {
            _entries.Clear();
            _ordered.Clear();

            for (int i = 0; i < tokens.Count; i++)
            {
                Token t = tokens[i];
                if (t.Type != TokenType.Identifier)
                    continue;

                if (_entries.ContainsKey(t.Lexeme))
                {
                    _entries[t.Lexeme].Occurrences++;
                }
                else
                {
                    string inferred = "-";
                    if (i > 0)
                    {
                        Token prev = tokens[i - 1];
                        if (prev.Type == TokenType.Keyword && TypeKeywords.Contains(prev.Lexeme))
                            inferred = prev.Lexeme;
                    }

                    SymbolTableEntry entry = new SymbolTableEntry(t.Lexeme, inferred, t.Line);
                    entry.Index = _ordered.Count + 1;
                    _entries[t.Lexeme] = entry;
                    _ordered.Add(entry);
                }
            }
        }

        public List<SymbolTableEntry> Entries
        {
            get { return _ordered; }
        }
    }
}
