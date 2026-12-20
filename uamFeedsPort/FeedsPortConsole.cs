using System;
using System.IO;
using System.Text;

namespace UAM.Tools
{
    class FeedsPortConsole : FeedsPort
    {
        [STAThread]
        private static void Main(string[] args)
        {
            Console.InputEncoding = Encoding.UTF8;
            Console.OutputEncoding = Encoding.UTF8;

            CommandLine line;
            try { line = (args == null || args.Length < 1) ? InteractiveCommandLine() : CommandLineHelper.Parse<CommandLine>(args); }
            catch { line = new CommandLine { ShowHelp = true }; }

            if (line.Path?.StartsWith("chrome-extension://") == true)
            {
                new FeedsPortHost().Run();
                return;
            }

            Console.WriteLine("UAM FeedsPort [Version 3.00] | Department of InformatiX");
            Console.WriteLine("(C) Copyright 1993-2025 United Association of Miloushs\n");

            if (line != null)
                if (line.ShowHelp || line.IsValid == false)
                    line.WriteHelp(Console.Out);
                else
                    new FeedsPortConsole().Run(line);

            Console.WriteLine("\n    As Cool As Simple\n by United Association of Miloushs.");
            Console.WriteLine("\nPress any key to continue...");
            Console.ReadKey();
        }

        private static CommandLine InteractiveCommandLine()
        {
            ConsoleHelper.WriteLine(ConsoleColor.White, "You can use the /? switch to see the command line syntax.");
            Console.WriteLine();

            CommandLine line = new CommandLine();

            int choice = ConsoleHelper.InteractiveNumericChoice("Choose desired operation:", 
                "Import or export feed list", 
                "Mark all feeds as read", 
                "Remove all feeds",
                "List feeds with error"
            );

            switch (choice)
            {
                case 0:
                    line.Path = ConsoleHelper.InteractiveDefaultLine("Enter file path: ", null);

                    if (File.Exists(line.Path))
                    {
                        ConsoleHelper.WriteLine(ConsoleColor.Yellow, "Press any key to start importing feeds.");
                        Console.ReadKey();
                    }
                    break;

                case 1:
                    line.MarkAsRead = true;
                    break;

                case 2:
                    line.Clear = true;
                    break;

                case 3:
                    line.ListErrors = true;
                    break;

                default:
                    break;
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
            ConsoleHelper.WriteLine(ConsoleColor.Yellow, message, args);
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
