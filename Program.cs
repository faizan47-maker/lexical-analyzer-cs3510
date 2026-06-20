using System;
using System.Windows.Forms;

namespace LexicalAnalyzer
{
    /// <summary>Application entry point.</summary>
    internal static class Program
    {
        [STAThread]
        private static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new MainForm());
        }
    }
}
