using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.IO;

namespace UAM.Tools
{
    class FileRenamerConsole : FileRenamer
    {
        [STAThread]
        private static void Main(string[] args)
        {
            Console.InputEncoding = Encoding.UTF8;
            Console.OutputEncoding = Encoding.UTF8;

            Console.WriteLine("UAM FileRenamer [Version 1.3.0.0] | Department of InformatiX");
            Console.WriteLine("(C) Copyright 1993-2020 United Association of Miloushs\n");

            CommandLine line;
            try { line = (args == null || args.Length < 1) ? InteractiveCommandLine() : CommandLineHelper.Parse<CommandLine>(args); }
            catch { line = new CommandLine { ShowHelp = true }; }

            if (line != null)
                if (line.ShowHelp || line.IsValid == false)
                    line.WriteHelp(Console.Out);
                else
                    new FileRenamerConsole().Run(line);

            Console.WriteLine("\n    As Cool As Simple\n by United Association of Miloushs.");
            Console.WriteLine("\nPress any key to continue...");
            Console.ReadKey();
        }

        private static CommandLine InteractiveCommandLine()
        {
            ConsoleHelper.WriteLine(ConsoleColor.White, "You can use the /? switch to see the command line syntax.");
            Console.WriteLine();

            CommandLine line = new CommandLine();

            string path = ConsoleHelper.InteractiveGetPath(Environment.CurrentDirectory);
            line.Paths.Add(path);

            bool singleFile = line.Paths.Count == 1;
            if (Directory.Exists(path))
            {
                singleFile = false;

                Console.WriteLine("This is a directory path.");
                line.SearchRecursively = ConsoleHelper.InteractiveBoolean(" - Search it recursively? ");
                line.SearchFilter = ConsoleHelper.InteractiveDefaultLine(" - Enter a search filter or leave blank for *.*: ", "*.*");
                Console.WriteLine();
            }

            if (singleFile)
                ConsoleHelper.WriteLine(ConsoleColor.Magenta, "Come on! A single file?");

            line.CaptureInput = ConsoleHelper.InteractiveNumericEnum<CaptureInput>("Select an input for the capture pattern:");
            
            
            int mode = ConsoleHelper.InteractiveNumericChoice("How would you like to rename?", "using regex", "using date offset");
         pattern:
            switch (mode)
            {
                case 0: // regex
                    line.Capture = ConsoleHelper.InteractiveDefaultLine("Enter the capture pattern or leave blank to match whole input, regex supported:", "^.*$", true);
            
                    Console.WriteLine(@"
The following groups are predefined:
 ${path} - input file path (as entered)
 ${name} - input file name without extension
 ${ext}  - input file extension (including leading dot)
 ${dir}  - input file directory (excluding traling slash)
 ${abs}  - input file path absolute
 ${rel}  - input file path relative to the recursion path
 ${root} - input file path root
 ${i}    - file counter
 $0 etc. - captured groups, $0 is the whole input");

                    line.Pattern = ConsoleHelper.InteractiveDefaultLine("Enter the replacement pattern, regex supported:", line.Pattern, true);
                    break;

                case 1: // date offset
                    Console.WriteLine("Use quotation marks to escape literal in date formats (unless no reserved characters are used).");
                    Console.WriteLine();

                    line.DateInputFormat = ConsoleHelper.InteractiveDefaultLine("Enter the input format string, or leave empty for current culture best guess:", null, true);
                    Console.WriteLine();
                    
                    line.DateOutputFormat = ConsoleHelper.InteractiveDefaultLine("Enter the output format string, or leave empty for the same as input one.", null, true);
                    Console.WriteLine();

                    bool knowsTimespan = ConsoleHelper.InteractiveBoolean("Do you know the timespan offset?", "Yes", "eNter two dates", ConsoleKey.Y, ConsoleKey.N);
                    Console.WriteLine();

                    if (knowsTimespan)
                        line.DateOffset = ConsoleHelper.InteractiveConvertible<TimeSpan>("Enter the timespan offset, or leave empty for no change:", default);
                    else
                    {
                        DateTime from = ConsoleHelper.InteractiveConvertible<DateTime>("Enter the starting date, or leave empty for today:", DateTime.Today);
                        Console.WriteLine();
                        
                        DateTime to = ConsoleHelper.InteractiveConvertible<DateTime>("Enter the target date, or leave empty for today:", DateTime.Today);
                        Console.WriteLine();

                        line.DateOffset = ConsoleHelper.InteractiveConvertible<TimeSpan>($"That makes the offset {to - from}. Enter a new one, or leave blank to confirm:", to - from);
                    }
                    Console.WriteLine();
                    break;

                default: // unreachable
                    return null;
            }

            while (true)
            {
                string input = ConsoleHelper.InteractiveDefaultLine("Enter a path to test the expression on, or NEW to change the pattern, or leave blank to start renaming:", null, true);
                if (string.IsNullOrWhiteSpace(input))
                    break;

                if (input == "NEW")
                    goto pattern;

                try { ConsoleHelper.WriteLine(ConsoleColor.Gray, FileRenamer.Preview(line, input.Trim('"'))); }
                catch (Exception e) { ConsoleHelper.WriteLine(ConsoleColor.DarkRed, e.Message); }
            }

            return line;
        }


        #region Status Reporting

        protected override void OnProgress(string message, params object[] args)
        {
            ConsoleColor color = ConsoleColor.Gray;

            if (args != null && args.Length == 2 && string.Equals(args[0], args[1]))
                color = ConsoleColor.DarkGray;

            ConsoleHelper.WriteLine(color, message, args);
        }
        protected override void OnWarning(string message, params object[] args)
        {
            ConsoleHelper.WriteLine(ConsoleColor.Yellow, message);
        }
        protected override void OnError(string message, params object[] args)
        {
            ConsoleHelper.WriteLine(ConsoleColor.Red, message, args);
        }

        protected override void OnError(Exception error)
        {
            OnError(error.Message);
        }
        #endregion
    }
}
