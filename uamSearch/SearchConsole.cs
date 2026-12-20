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

                    if (line.ContentLineMaxLength < 0)
                        line.ContentLineMaxLength = Console.BufferWidth - 6;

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
            CommandLine line = new CommandLine();

            string path = ConsoleHelper.InteractiveGetPath(Environment.CurrentDirectory);
            line.Paths.Add(path);

            line.SearchFilter = ConsoleHelper.InteractiveDefaultLine("Filename filter (leave blank for {0}): ", line.SearchFilter);

            while (true)
            {
                Console.Clear();
                Console.ForegroundColor = ConsoleColor.Cyan;
                Console.Write("Search filter: ");
                Console.ForegroundColor = ConsoleColor.DarkCyan;
                Console.WriteLine(line.SearchFilter);
                if (line.DateModified.HasValue)
                    Console.WriteLine("               (only files modified on {0:d})", line.DateModified);
                Console.WriteLine();

                if (line.Paths.Count > 0)
                {
                    ConsoleHelper.WriteLine(ConsoleColor.Cyan, "Paths to include:");
                    foreach (string pi in line.Paths)
                        Console.WriteLine(" - {0}", pi);
                    Console.WriteLine();
                }
                if (line.ExcludePaths.Count > 0)
                {
                    ConsoleHelper.WriteLine(ConsoleColor.Cyan, "Paths to exclude:");
                    foreach (string pe in line.ExcludePaths)
                        Console.WriteLine(" - {0}", pe);
                    Console.WriteLine();
                }
                if (!string.IsNullOrEmpty(line.Content))
                {
                    ConsoleHelper.WriteLine(ConsoleColor.Cyan, "Content match:");
                    Console.WriteLine(" - Include: " + line.Content);
                    Console.WriteLine(" - Exclude: " + line.ContentExcludes);
                    Console.WriteLine(" - Encoding: " + line.ContentEncoding?.ToString() ?? "auto");
                    Console.WriteLine(" - Comparison: " + line.ContentComparison);
                    Console.WriteLine(" - Dump lines: " + line.ContentLineDumpMode);
                    Console.WriteLine();
                }
                {
                    ConsoleHelper.WriteLine(ConsoleColor.Cyan, "Reporting options: ");
                    Console.WriteLine(" - {0} directory levels", line.ReportDirectoryLevel);
                    Console.WriteLine(" - {0}individual file names",  line.ReportIndividualFiles ? "" : "do not print ");
                    Console.WriteLine(" - {0} dots for unmatched files",    line.ReportMissedFiles ? "print" : "suppress");
                    Console.WriteLine();
                }
                {
                    ConsoleHelper.WriteLine(ConsoleColor.Cyan, "Flags:");
                    Console.WriteLine(" [{0}] search recursively", line.SearchRecursively ? "x" : " ");
                    Console.WriteLine(" [{0}] match directory names", line.MatchDirectoryNames ? "x" : " ");
                    Console.WriteLine(" [{0}] match file names", line.MatchFiles ? "x" : " ");
                    Console.WriteLine(" [{0}] file name filter is exact", line.IsFilterExact ? "x" : " ");
                    Console.WriteLine(" [{0}] search inside {1} files", line.SearchInsideZipFiles ? "x" : " ", line.ZipExtensions.Count < 1 ? "zip" : string.Join(" ", line.ZipExtensions));
                    Console.WriteLine();
                }
                
                Console.ForegroundColor = ConsoleColor.White;
                int action = ConsoleHelper.InteractiveNumericChoice("Pick action:",
                    "Search!",
                    "Set content filter",
                    "Set last modified date filter",
                    "Add path to search",
                    "Add path to exclude",
                    "Add filename to exclude",
                    "Change reporting options",
                    "Change flags",
                    "Change search filter",  
                    "Parse from command line parameters");

                Console.ForegroundColor = ConsoleColor.Gray;
                switch (action)
                {
                    case 0: // search
                        return line;

                    case 1: // content filter
                        {
                            line.Content = ConsoleHelper.InteractiveDefaultLine("Include files containing only: ", line.Content, false);
                            line.ContentExcludes = ConsoleHelper.InteractiveDefaultLine("Exclude files containing: ", line.ContentExcludes, false);
                            line.ContentEncoding = ConsoleHelper.InteractiveParseLine("Content encoding (leave blank for auto): ", null, s => Encoding.GetEncoding(s));
                            line.ContentComparison = ConsoleHelper.InteractiveNumericEnum<StringComparison>("Content comparison:");
                            line.ContentLineDumpMode = ConsoleHelper.InteractiveBoolean("Dump lines containing the content?");
                        }
                        break;
                        
                    case 2: // last modified
                        line.DateModified = ConsoleHelper.InteractiveConvertible<DateTime?>("Enter last modified date to include (leave blank to remove filter): ", null);
                        break;

                    case 3: // include paths
                        if (ConsoleHelper.InteractiveGetPath(null, true, "path to include in search") is string pi)
                            line.Paths.Add(pi);
                        break;
                    
                    case 4: // exclude paths
                        if (ConsoleHelper.InteractiveGetPath(null, false, "path to exclude from search") is string pe)
                            line.Paths.Add(pe);
                        break;

                    case 5: // exclude filenames
                        if (ConsoleHelper.InteractiveDefaultLine("Exclude files with names containing: ", null) is string fe)
                            line.ExcludeFiles.Add(fe);
                        break;

                    case 6: // reporting options
                        line.ReportDirectoryLevel = ConsoleHelper.InteractiveConvertible($"Directory levels to report (default {line.ReportDirectoryLevel}):", line.ReportDirectoryLevel);
                        line.ReportIndividualFiles = ConsoleHelper.InteractiveBoolean($"Report individual files?");
                        line.ReportMissedFiles = ConsoleHelper.InteractiveBoolean($"Report dots for unmatched files?");
                        break;

                    case 7: // flags
                        int flagIndex = ConsoleHelper.InteractiveNumericChoice("Change:",
                            "None",
                            $"Search recursively (current: {line.SearchRecursively})",
                            $"Match directory names (current: {line.MatchDirectoryNames})",
                            $"Match file names (current: {line.MatchFiles})",
                            $"File name filter is exact (current: {line.IsFilterExact})",
                            $"Search inside zip files (current: {(line.ZipExtensions.Count < 1 ? false.ToString() : string.Join(" ", line.ZipExtensions))})");

                        switch (flagIndex)
                        {
                            case 0: break;
                            case 1: line.SearchRecursively ^= true; break;
                            case 2: line.MatchDirectoryNames ^= true; break;
                            case 3: line.MatchFiles ^= true; break;
                            case 4: line.IsFilterExact ^= true; break;
                            case 5:
                                string extensions = ConsoleHelper.InteractiveDefaultLine("What files should be considered for searching inside zip? (e.g. zip docx) Leave blank to disable.", null, true);
                                if (string.IsNullOrWhiteSpace(extensions))
                                    line.ZipExtensions.Clear();
                                else
                                    foreach (string extension in extensions.Split())
                                        line.ZipExtensions.Add(extension);
                                break;
                        }
                        break;

                    case 8: // filter
                        line.SearchFilter = ConsoleHelper.InteractiveDefaultLine("Enter search filter (current is {0})", line.SearchFilter);
                        break;

                    case 9: // parse
                        string args = ConsoleHelper.InteractiveDefaultLine("Command line parameters:", string.Empty, true);
                        line = CommandLineHelper.Parse<CommandLine>(args.Split());
                        break;
                }
            }
        }

        #region Status Reporting

        protected override void OnContentLineDump(string line)
        {
            EnsureNewLine();
            ConsoleHelper.WriteLine(ConsoleColor.Magenta, line);
        }
        protected override void OnContentLineDump(string line, int matchIndex, int matchLength, bool startTrimmed, bool endTrimmed)
        {
            EnsureNewLine();
            if (matchIndex < 0)
                ConsoleHelper.WriteLine(ConsoleColor.Magenta, line);

            else
            {
                if (startTrimmed)
                    ConsoleHelper.Write(ConsoleColor.DarkMagenta, "...");

                if (matchIndex > 0)
                    ConsoleHelper.Write(ConsoleColor.Magenta, line.Substring(0, matchIndex));

                ConsoleHelper.Write(ConsoleColor.Black, ConsoleColor.Magenta, line.Substring(matchIndex, matchLength));
                ConsoleHelper.Write(ConsoleColor.Magenta, line.Substring(matchIndex + matchLength));

                if (endTrimmed)
                    ConsoleHelper.Write(ConsoleColor.DarkMagenta, "...");

                Console.WriteLine();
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
