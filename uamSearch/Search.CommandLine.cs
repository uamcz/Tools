using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace UAM.Tools
{
    partial class Search
    {
        public class CommandLine : CommandLineHelper
        {
            public List<string> Paths = new List<string>();
            public List<string> ExcludePaths = new List<string>();
            public List<string> ExcludeFiles = new List<string>();
            public HashSet<string> ZipExtensions = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            public bool SearchInsideZipFiles => ZipExtensions?.Count > 0;
            public bool SearchRecursively = true;
            public int ReportDirectoryLevel = 3;
            public bool ReportIndividualFiles = false;
            public bool ReportMissedFiles = true;
            public string SearchFilter = "*.*";
            public bool IsFilterExact = false;
            public bool MatchDirectoryNames = true;
            public bool MatchFiles = true;

            public string ContentExcludes = null;
            public string Content = null;
            public Encoding ContentEncoding = null;
            public StringComparison ContentComparison = StringComparison.Ordinal;
            public bool ContentLineDumpMode = false;
            public int ContentLineMaxLength = -1;

            public DateTime? DateModified = null;

            public bool ShowHelp;

            protected override bool ParseArgument(string arg, Queue<string> parameters)
            {
                bool success = ParseArgument(this, arg, parameters);

                if (!IsFilterExact && SearchFilter.IndexOf('.') == -1)
                    SearchFilter = "*" + SearchFilter + "*.*";

                return success;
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

                    case "nr":
                        line.SearchRecursively = false;
                        return true;

                    case "f":
                    case "":
                    case null:
                        line.SearchFilter = parameters.Dequeue();
                        return true;

                    case "nd":
                        line.MatchDirectoryNames = false;
                        return true;

                    case "nf":
                        line.MatchFiles = false;
                        return true;

                    case "nm":
                        line.ReportMissedFiles = false;
                        return true;

                    case "yz":
                        if (parameters.Count == 0)
                            line.ZipExtensions.Add("zip");
                        else
                            foreach (string parameter in parameters)
                                line.ZipExtensions.Add(parameter);

                        return true;

                    case "e":
                        line.IsFilterExact = true;
                        return true;

                    case "c":
                        line.Content = parameters.Dequeue();
                        return true;

                    case "c-":
                        line.ContentExcludes = parameters.Dequeue();
                        return true;

                    case "ce":
                        string encoding = parameters.Dequeue();
                        if (encoding == "auto")
                            line.ContentEncoding = null;
                        else
                            line.ContentEncoding = Encoding.GetEncoding(encoding, EncoderFallback.ReplacementFallback, DecoderFallback.ReplacementFallback);
                        return true;

                    case "cc":
                        string comparison = parameters.Dequeue();
                        switch (comparison)
                        {
                            case "cc": line.ContentComparison = StringComparison.CurrentCulture; break;
                            case "ccic": line.ContentComparison = StringComparison.CurrentCultureIgnoreCase; break;
                            case "ic": line.ContentComparison = StringComparison.InvariantCulture; break;
                            case "icic": line.ContentComparison = StringComparison.InvariantCultureIgnoreCase; break;
                            case "o": line.ContentComparison = StringComparison.Ordinal; break;
                            case "oic": line.ContentComparison = StringComparison.OrdinalIgnoreCase; break;
                            default:
                                line.ContentComparison = (StringComparison)Enum.Parse(typeof(StringComparison), comparison, true);
                                break;
                        }
                        return true;

                    case "cld":
                        line.ContentLineDumpMode = true;
                        return true;

                    case "cldmax":
                        if (parameters.Count == 0)
                            line.ContentLineMaxLength = 0;
                        else
                            return int.TryParse(parameters.Dequeue(), out line.ContentLineMaxLength) && line.ContentLineMaxLength >= 0;
                        return true;

                    case "l":
                        line.ReportDirectoryLevel = int.Parse(parameters.Dequeue());
                        return true;

                    case "lf":
                        line.ReportIndividualFiles = true;
                        return true;

                    case "p":
                        line.Paths.AddRange(parameters);
                        parameters.Clear();
                        return true;

                    case "pe":
                        line.ExcludePaths.AddRange(parameters);
                        parameters.Clear();
                        return true;

                    case "fe":
                        line.ExcludeFiles.AddRange(parameters);
                        parameters.Clear();
                        return true;

                    case "dm":
                        line.DateModified = DateTime.Parse(parameters.Dequeue());
                        return true;

                    default:
                        parameters.Clear();
                        return true;
                }
            }

            protected override char[] SwitchCharacters
            {
                get { return SwitchSlash; }
            }

            public override bool IsValid
            {
                get { return !string.IsNullOrWhiteSpace(SearchFilter); }
            }

            protected override void WriteHelp(TextWriter writer, string executableName)
            {
                string preface = "Usage: " + executableName + " ";
                string padding = new string(' ', preface.Length);

                writer.WriteLine(preface + "[filter] [/e] [/nr] [/nd] [/nf] [/l level] [/lf]");
                writer.WriteLine(padding + "[/c content [/ce encoding] [/cc comparison] [/cld]]");
                writer.WriteLine(padding + "[/p path1 path2 ...] [/pe path1 path2 ...]");

                writer.WriteLine(@"
       filter     Search pattern, *.* is the default one.
   /e             Exact pattern. If not set and the search pattern does
                  not contain a dot, it will be surrounded by wildcards. 
   /l  level      Depth level to which report the directories searched.
                  Default is 3. Use 0 to disable reporting.
   /lf            Report individual file names.

   /nr            Do not search paths recursively.
   /nd            Do not match directory names.
   /nf            Do not match files (returns directories only).
   /nm            Do not print misses (dots).

   /yz  filter    Search inside zip files. Default filter is *.zip.
                  
   Content options below are applicable for files only.

   /c  content    The text to look for in file contents.
                  Use // to escape content beginning with /.
   /c- content    The text that files must not contain.
   /ce encoding   Decode files in specified decoding. Default is auto.
   /cc comparison String comparison. Supported values are:
                   Ordinal (default), OrdinalIgnoreCase,
                   InvariantCulture, InvariantCultureIgnoreCase,
                   CurrentCulture, CurrentCultureIgnoreCase
                   Shortcuts available: o oic ic icic cc ccic
   /cld           Dump lines containing content and counts all hits.
   /cldmax length Maximum length of line to output. Default is console width.
                   Use 0 for full line (might be the whole binary file)

   /dm date       Last modified date (exact day match)

   /p  pathN      Path(s) to a file or folder that should be searched.
   /pe pathN      Path(s) to a file or folder that should be excluded.
   /fe substr     Files with names containing substr to be excluded.
");
            }
        }
    }
}
