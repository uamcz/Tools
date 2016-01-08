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

            Console.WriteLine("UAM FileRenamer [Version 1.01] | Department of InformatiX");
            Console.WriteLine("(C) Copyright 1993-2016 United Association of Miloushs\n");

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
 ${i}    - file counter");

            line.Pattern = ConsoleHelper.InteractiveDefaultLine("Enter the replacement pattern, regex supported:", line.Pattern, true);

            while (true)
            {
                string input = ConsoleHelper.InteractiveDefaultLine("Enter a path to test the expression on or leave blank to start renaming:", null, true);
                if (string.IsNullOrWhiteSpace(input))
                    break;

                try { ConsoleHelper.WriteLine(ConsoleColor.Gray, FileRenamer.Preview(line, input.Trim('"'))); }
                catch (Exception e) { ConsoleHelper.WriteLine(ConsoleColor.DarkRed, e.Message); }
            }

            return line;
        }


        #region Status Reporting

        protected override void OnProgress(string message, params object[] args)
        {
            ConsoleHelper.WriteLine(ConsoleColor.Gray, message, args);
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
