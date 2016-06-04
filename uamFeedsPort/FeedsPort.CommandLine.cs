using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.IO;
using System.Text.RegularExpressions;

namespace UAM.Tools
{
    partial class FeedsPort
    {
        public class CommandLine : CommandLineHelper
        {
            public string Path;
            public List<string> Folders = new List<string>();

            public bool Import;
            public bool Export;
            public bool MarkAsRead;
            public bool Clear;
            public bool ListErrors;
            public bool Force;

            public bool ShowHelp;

            protected override bool ParseArgument(string arg, Queue<string> parameters)
            {
                return ParseArgument(this, arg, parameters);
            }
            protected static bool ParseArgument(CommandLine line, string arg, Queue<string> parameters)
            {
                switch (arg)
                {
                    case "?":
                    case "h":
                    case "help":
                        line.ShowHelp = true;
                        return true;

                    case "i":
                        line.Import = true;
                        line.Path = parameters.Dequeue();
                        return true;

                    case "e":
                        line.Export = true;
                        line.Path = parameters.Dequeue();
                        return true;

                    case "r":
                        line.MarkAsRead = true;
                        line.Folders.AddRange(parameters);
                        return true;

                    case "c":
                        line.Clear = true;
                        line.Folders.AddRange(parameters);
                        return true;

                    case "x":
                        line.ListErrors = true;
                        return true;

                    case "f":
                        line.Force = true;
                        return true;

                    case "":
                    case null:
                        line.Path = parameters.Dequeue();
                        parameters.Clear();
                        return true;

                    default:
                        parameters.Clear();
                        return true;
                }
            }

            protected override char[] SwitchCharacters
            {
                get
                {
                    return SwitchSlash;
                }
            }

            public override bool IsValid
            {
                get
                {
                    return MarkAsRead || Clear || ListErrors || (!string.IsNullOrWhiteSpace(Path) && !(Import && Export));
                }
            }

            protected override void WriteHelp(TextWriter writer, string executableName)
            {
                string preface = "Usage: " + executableName + " ";
                string padding = new string(' ', preface.Length);
                writer.WriteLine(preface + "[/e path] | [/i path] | path |");
                writer.WriteLine(padding + "[/r [folder1 folder2 ...]] |");
                writer.WriteLine(padding + "[/c [folder1 folder2 ...]] | [/x]");
                                                                  
                writer.WriteLine(@"
   /e path    Exports list of feeds from Windows RSS Platform into a file.
   /i path    Imports list of feeds from a file into Windows RSS Platform.
              If only path is specified, /i is assumed if the file exists
              and /e if it does not.
   /f         Forces to use URL of feeds in the import file for feeds that
              already exists.

   /r folderN Marks all feeds in specified folders as read.
              If no folder is specified, all feeds are marked as read.

   /c folderN Removes all feeds and subfolders from specified folders. 
              If no folder is specified, all feeds and folders are removed.

   /x         List feeds that have download errors.
");
            }
        }
    }
}
