using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace UAM.Tools
{
    class SearchConsole : Search
    {
        private static void Main(string[] args)
        {
            Console.InputEncoding = Encoding.UTF8;
            Console.OutputEncoding = Encoding.UTF8;

            Console.WriteLine("UAM Search [Version {0}] | Department of InformatiX", ConsoleHelper.GetFileVersion(typeof(Search).Assembly));
            Console.WriteLine("(C) Copyright 1993-{0} United Association of Miloushs\n", DateTime.Now.Year);

            CommandLine line;

            try { line = (args == null || args.Length < 1) ? InteractiveCommandLine() : CommandLineHelper.Parse<CommandLine>(args); }
            catch { line = new CommandLine { ShowHelp = true }; }

            if (line != null)
                if (line.ShowHelp || line.IsValid == false)
                    line.WriteHelp(Console.Out);
                else
                {
                    if (line.Paths.Count < 1)
                        line.Paths.Add(Directory.GetCurrentDirectory());

                    new SearchConsole(line).Run();
                }

            Console.WriteLine("\n    As Cool As Simple\n by United Association of Miloushs.");
            Console.WriteLine("\nPress any key to continue...");
            Console.ReadKey();
        }

        public SearchConsole(CommandLine line) : base(line)
        {

        }

        private static CommandLine InteractiveCommandLine()
        {            
            // return new CommandLine { ShowHelp = true };

            Console.Write("Command line: ");
            return CommandLineHelper.Parse<CommandLine>(Console.ReadLine().Split());
        }

        #region Status Reporting

        protected override void OnContentLineDump(string line)
        {
            EnsureNewLine();
            ConsoleHelper.WriteLine(ConsoleColor.Magenta, line);
        }
        protected override void OnContentLineDump(string line, int matchIndex, int matchLength)
        {
            EnsureNewLine();
            if (matchIndex < 0)
                ConsoleHelper.WriteLine(ConsoleColor.Magenta, line);

            else
            {
                if (matchIndex > 0)
                    ConsoleHelper.Write(ConsoleColor.Magenta, line.Substring(0, matchIndex));

                ConsoleHelper.Write(ConsoleColor.Black, ConsoleColor.Magenta, line.Substring(matchIndex, matchLength));
                ConsoleHelper.WriteLine(ConsoleColor.Magenta, line.Substring(matchIndex + matchLength));
            }
        }
        protected override void OnProgress(string message, params object[] args)
        {
            EnsureNewLine();
            ConsoleHelper.WriteLine(ConsoleColor.Gray, message, args);
        }
        protected override void OnWarning(string message, params object[] args)
        {
            EnsureNewLine();
            ConsoleHelper.WriteLine(ConsoleColor.Yellow, message, args);
        }
        protected override void OnError(string message, params object[] args)
        {
            EnsureNewLine();
            ConsoleHelper.WriteLine(ConsoleColor.Red, message, args);
        }
        protected override void OnError(Exception error, string path)
        {
            OnError("{0}: {1}", path, error.Message);
        }

        protected override void OnDirectorySearched(string path)
        {
            EnsureNewLine();
            OnProgress("{0} ", path);
        }
        protected override void OnFileSearched(string path)
        {
            EnsureNewLine();
            OnProgress(path);
        }
        protected override void OnFileMiss(string path)
        {
            if (Settings.ReportMissedFiles)
                ConsoleHelper.Write(ConsoleColor.Gray, ".");
        }
        protected override void OnFileMatch(string path, int matchIndex)
        {
            EnsureNewLine();
            ConsoleHelper.WriteLine(ConsoleColor.Green, "{0}", path);
        }
        protected override void OnDirectoryAdded(string expandedPath)
        {
            EnsureNewLine();
            ConsoleHelper.WriteLine(ConsoleColor.Gray, "Added directory: " + expandedPath);
        }

        private static void EnsureNewLine()
        {
            if (Console.CursorLeft != 0)
                Console.WriteLine();
        }

        #endregion

    }
}
