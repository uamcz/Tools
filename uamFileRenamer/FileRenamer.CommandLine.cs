using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.IO;
using System.Text.RegularExpressions;

namespace UAM.Tools
{
    partial class FileRenamer
    {
        public enum CaptureInput
        {
            FileName,
            FileNameWithExtension,
            AbsolutePath,
            RelativePath,
        }

        public class CommandLine : CommandLineHelper
        {
            public List<string> Paths = new List<string>();
            public bool SearchRecursively;
            public string SearchFilter = "*.*";

            public string Pattern = "${path}";
            public string Capture = "^.*$";
            public RegexOptions Options = RegexOptions.Compiled;
            public CaptureInput CaptureInput = CaptureInput.FileName;

            public bool PreviewOnly;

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

                    case "r":
                        line.SearchRecursively = true;
                        return true;

                    case "f":
                        line.SearchFilter = parameters.Dequeue();
                        return true;

                    case "c":
                        line.Capture = parameters.Dequeue();
                        return true;

                    case "ci":
                        return Enum.TryParse(parameters.Dequeue(), true, out line.CaptureInput);

                    case "p":
                        line.Pattern = parameters.Dequeue();
                        return true;

                    case "preview":
                        line.PreviewOnly = true;
                        return true;

                    case "o":
                        return Enum.TryParse(parameters.Dequeue(), true, out line.Options);

                    case "":
                    case null:
                        line.Paths.AddRange(parameters);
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
                    return Capture != null && Pattern != null && !string.IsNullOrWhiteSpace(SearchFilter);
                }
            }

            protected override void WriteHelp(TextWriter writer, string executableName)
            {
                string preface = "Usage: " + executableName + " ";
                string padding = new string(' ', preface.Length);
                writer.WriteLine(preface + "[/c capture] [/ci input]");
                writer.WriteLine(padding + "[/p pattern] [/o options]");
                writer.WriteLine(padding + "[/r] [/f filter] path1 [path2 ...]");
                                                                  
                writer.WriteLine(@"
   /c  capture The capture pattern. Regex syntax is supported.
   /ci input   Input for the capture pattern. Supported values are:
                FileName, FileNameWithExtension, RelativePath, AbsolutePath
   /p  pattern The replacement pattern. Regex syntax is supported.
               The following groups are predefined:
                ${path} - input file path (as entered)
                ${name} - input file name without extension
                ${ext}  - input file extension (including leading dot)
                ${dir}  - input file directory (excluding traling slash)
                ${abs}  - input file path absolute
                ${rel}  - input file path relative to the recursion path
                ${root} - ipnut file path root
                ${i}    - file counter 
                $0 etc. - captured groups, $0 is the whole input
   /o  options Regex options, Compiled is the default one.
   /r          Search all paths recursively.
   /f  filter  Search pattern, *.* is the default one.
   /preview    Outputs rename results without renaming the actual files.
   pathN       Path(s) to a file or folder where to rename the files.
");
            }
        }
    }
}
