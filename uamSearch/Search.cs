using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Xml.Linq;

namespace UAM.Tools
{
    public partial class Search
    {
        public void Run(CommandLine args)
        {
            if (string.IsNullOrWhiteSpace(args.SearchFilter))
                throw new ArgumentNullException("args", "Valid search filter is required.");

            long processedFiles = 0, failedFiles = 0, matchedFiles = 0, hits = 0;
            Run(args, args.Paths, ref processedFiles, ref matchedFiles, ref hits, ref failedFiles, 0);

            if (args.ContentLineDumpMode)
                OnProgress(" {0} files searched, {1} files matched (total of {2} hits), {3} files failed.", processedFiles, matchedFiles, hits, failedFiles);
            else
                OnProgress(" {0} files searched, {1} files matched, {2} files failed.", processedFiles, matchedFiles, failedFiles);
        }

        private void Run(CommandLine args, IEnumerable<string> paths, ref long processedFiles, ref long matchedFiles, ref long hits, ref long failedFiles, int level, string rootPath = null)
        {
            string filter = args.SearchFilter;
            if (!args.IsFilterExact && filter.IndexOf('.') == -1)
                filter = "*" + filter + "*.*";

            foreach (string path in ExpandLibraries(paths, args))
            {
                if (args.ExcludePaths.Any(pe => path.EndsWith(pe, StringComparison.OrdinalIgnoreCase)))
                {
                    OnWarning("Skipping " + path);
                    continue;
                }

                if (Directory.Exists(path))
                {
                    if (level < args.ReportDirectoryLevel)
                        OnDirectorySearched(path);

                    try
                    {
                        if (args.SearchRecursively)
                        {
                            if (args.MatchFiles)
                                Run(args, Directory.EnumerateFiles(path, filter), ref processedFiles, ref matchedFiles, ref hits, ref failedFiles, level, Path.GetFullPath(path));

                            Run(args, Directory.EnumerateDirectories(path), ref processedFiles, ref matchedFiles, ref hits, ref failedFiles, level + 1, Path.GetFullPath(path));
                        }

                        else if (args.MatchFiles)
                            Run(args, Directory.EnumerateFiles(path, filter), ref processedFiles, ref matchedFiles, ref hits, ref failedFiles, level, Path.GetFullPath(path));
                    }
                    catch (Exception e)
                    {
                        OnError(e, path);
                    }

                    if (args.MatchDirectoryNames && IsDirectoryMatch(path, args))
                        OnFileMatch(path, -1);
                }

                if (args.MatchFiles && File.Exists(path))
                {
                    try
                    {
                        if (args.ReportIndividualFiles)
                            OnFileSearched(path);

                        Run(args, path, ref matchedFiles, ref hits, rootPath);
                        ++processedFiles;
                    }
                    catch (Exception e)
                    {
                        ++failedFiles;
                        OnError(e, path);
                    }
                }

                else if (!Directory.Exists(path))
                    OnWarning(new FileNotFoundException(string.Format("Path '{0}' was not found, skipping.", path), path), path);
            }
        }

        private static char[] CrLf = { '\r', '\n' };
        private void Run(CommandLine args, string path, ref long matchedFiles, ref long hits, string rootPath = null)
        {
            int matchIndex = -1;

            if (args.DateModified is DateTime date)
                if (new FileInfo(path).LastWriteTime.Date != date.Date)
                {
                    if (args.ReportDirectoryLevel < 1)
                        OnFileMiss(path);
                    return;
                }

            if (args.Content != null || args.ContentExcludes != null)
            {
                string text;
                if (args.ContentEncoding == null)
                    text = File.ReadAllText(path);
                else
                    text = File.ReadAllText(path, args.ContentEncoding);

                if (args.ContentExcludes != null)
                    matchIndex = text.IndexOf(args.ContentExcludes, args.ContentComparison);

                if (matchIndex >= 0)
                {
                    if (args.ReportDirectoryLevel < 1)
                        OnFileMiss(path);
                    return;
                }

                matchIndex = text.IndexOf(args.Content, args.ContentComparison);
                if (matchIndex == -1)
                {
                    if (args.ReportDirectoryLevel < 1)
                        OnFileMiss(path);
                    return;
                }

                if (args.ContentLineDumpMode)
                {
                    while (matchIndex >= 0)
                    {
                        hits++;

                        int lineEnd = text.IndexOfAny(CrLf, matchIndex);
                        if (lineEnd < 0)
                            lineEnd = text.Length;

                        int lineStart = text.LastIndexOfAny(CrLf, matchIndex, matchIndex);
                        if (lineStart < 0)
                            lineStart = 0;

                        OnContentLineDump(text.Substring(lineStart, lineEnd - lineStart), matchIndex - lineStart, args.Content.Length);

                        matchIndex = text.IndexOf(args.Content, lineEnd, args.ContentComparison);
                    }
                }
            }

            ++matchedFiles;
            OnFileMatch(path, matchIndex);
        }

        private static char[] DirectorySeparatorChars = { Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar };
        private static bool IsDirectoryMatch(string path, CommandLine args)
        {
            if (args.Content != null || args.ContentExcludes != null)
                return false;

            int index = path.LastIndexOfAny(DirectorySeparatorChars);
            if (index < 0)
                return false;

            if (args.DateModified is DateTime date)
                if (new DirectoryInfo(path).LastWriteTime.Date != date.Date)
                    return false;
                else if (string.IsNullOrEmpty(args.SearchFilter))
                    return true;

            // TODO: support wildcards properly
            return path.IndexOf(args.SearchFilter.Trim('*'), index, StringComparison.OrdinalIgnoreCase) >= 0;
        }

        private static readonly XNamespace library = "http://schemas.microsoft.com/windows/2009/library";
        private IEnumerable<string> ExpandLibraries(IEnumerable<string> paths, CommandLine args)
        {
            foreach (string path in paths)
            {
                yield return path;

                if (".library-ms".Equals(Path.GetExtension(path), StringComparison.OrdinalIgnoreCase) && File.Exists(path))
                {
                    XElement libraryDescription = null;

                    try { libraryDescription = XDocument.Load(path).Root; }
                    catch (Exception) { OnError("Cannot parse {0} library. Skipping.", path); }

                    if (libraryDescription != null)
                        foreach (string libPath in ExpandLibrary(libraryDescription))
                        {
                            OnDirectoryAdded(libPath);
                            yield return libPath;
                        }
                }
            }
        }
        private static IEnumerable<string> ExpandLibrary(XElement libraryDescription)
        {
            return from url in libraryDescription.Descendants(library + "url")
                   select url.Value;
        }

        #region Status Events

        protected virtual void OnContentLineDump(string line)
        {

        }
        protected virtual void OnContentLineDump(string line, int matchIndex, int matchLength)
        {

        }

        protected virtual void OnProgress(string message, params object[] args)
        {

        }
        protected virtual void OnWarning(string message, params object[] args)
        {

        }
        protected virtual void OnWarning(Exception warning, string path)
        {
            OnWarning("{0}: {1}", path, warning.Message);
        }
        protected virtual void OnError(string message, params object[] args)
        {

        }
        protected virtual void OnError(Exception error, string path)
        {
            throw error;
        }

        protected virtual void OnDirectorySearched(string path)
        {

        }
        protected virtual void OnFileSearched(string path)
        {

        }
        protected virtual void OnFileMiss(string path)
        {

        }
        protected virtual void OnFileMatch(string path, int matchIndex)
        {

        }

        protected virtual void OnDirectoryAdded(string expandedPath)
        {

        }
        #endregion
    }
}
