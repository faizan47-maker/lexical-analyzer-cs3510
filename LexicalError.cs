using System;

namespace LexicalAnalyzer
{
    /// <summary>
    /// Describes a lexical error: a meaningful message plus the
    /// source position (1-based line/column) where it was detected.
    /// </summary>
    public class LexicalError
    {
        public string Message { get; set; }
        public int Line { get; set; }
        public int Column { get; set; }

        public LexicalError(string message, int line, int column)
        {
            Message = message;
            Line = line;
            Column = column;
        }

        public override string ToString()
        {
            return string.Format("[Line {0}, Col {1}] {2}", Line, Column, Message);
        }
    }
}
