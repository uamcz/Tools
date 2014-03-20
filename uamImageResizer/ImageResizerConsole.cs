using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.IO;
using System.Globalization;
using System.Windows.Media;

namespace UAM.Tools
{
    class ImageResizerConsole : ImageResizer
    {
        [STAThread]
        private static void Main(string[] args)
        {
            Console.WriteLine("UAM FileTimer [Version 1.00] | Department of InformatiX");
            Console.WriteLine("(C) Copyright 1993-2011 United Association of Miloushs\n");

            CommandLine line;
            try { line = (args == null || args.Length < 1) ? InteractiveCommandLine() : CommandLineHelper.Parse<CommandLine>(args); }
            catch { line = new CommandLine { ShowHelp = true }; }

            if (line != null)
                if (line.ShowHelp)
                    line.WriteHelp(Console.Out);
                else
                    new ImageResizerConsole().Run(line);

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
                line.OutputPathMask = ConsoleHelper.InteractiveGetPath(line.OutputPathMask, false, "output path");
            else
            {
                Console.WriteLine("{0} - input file path, {1} - input file name without extension");
                Console.WriteLine("{2} - input file extension (including leading dot)");
                Console.WriteLine("{3} - input file directory (excluding trailing slash), {4} - file counter");

                line.OutputPathMask = ConsoleHelper.InteractiveGetPath(line.OutputPathMask, false, "output path mask");
            }

            while (line.Width == null && line.Height == null)
            {
                Console.WriteLine("Please specify either width or height or both to resize to.");

                line.Width = InteractiveDouble("Enter the desired width or leave empty to compute: ");
                line.Height = InteractiveDouble("Enter the desired height or leave empty to compute: ");
            }

            Console.WriteLine();
            line.ScalingMode = ConsoleHelper.InteractiveNumericEnum<BitmapScalingMode>("Enter the desired scaling mode:");
            line.Stretch = ConsoleHelper.InteractiveNumericEnum<Stretch>("Enter the desired stretch mode:");

            line.Background = ConsoleHelper.InteractiveConvertible<Brush>("Enter the background brush color or leave empty for none:", null);

            return line;
        }

        private static double? InteractiveDouble(string question)
        {
            while (true)
            {
                string line = ConsoleHelper.InteractiveDefaultLine(question, null, false);

                if (line == null)
                    return null;

                double value;
                if (double.TryParse(line, out value))
                    return value;
                else
                    ConsoleHelper.WriteLine(ConsoleColor.Red, "This value could not be parsed. Try again.");
            }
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
