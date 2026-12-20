using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Xml.Linq;

namespace UAM.Tools
{
    public partial class Search
    {
        public int ProcessedFiles { get; protected set; }
        public int MatchedFiles { get; protected set; }
        public int Hits { get; protected set; }
        public int FailedFiles { get; protected set; }
        protected string EffectiveSearchFilter { get; set; }

        public CommandLine Settings { get; }

        public Search(CommandLine settings)
        {
            if (settings == null)
                throw new ArgumentNullException(nameof(settings));

            Settings = settings;
        }

        public void Run()
        {
            if (string.IsNullOrWhiteSpace(Settings.SearchFilter))
                throw new ArgumentNullException("args", "Valid search filter is required.");

            foreach (string path in Settings.Paths)
            {
                if (File.Exists(path))
                    Run(new FileSearchInfo(new FileInfo(path)));

                else if (Directory.Exists(path))
                    Run(new DirectorySearchInfo(new DirectoryInfo(path)));

                else
                    OnWarning(new FileNotFoundException(string.Format("Path '{0}' was not found, skipping.", path), path), path);
            }

            if (Settings.ContentLineDumpMode)
                OnProgress(" {0} files searched, {1} files matched (total of {2} hits), {3} files failed.", ProcessedFiles, MatchedFiles, Hits, FailedFiles);
            else
                OnProgress(" {0} files searched, {1} files matched, {2} files failed.", ProcessedFiles, MatchedFiles, FailedFiles);
        }

        private void Run(IEnumerable<SearchInfo> infos, int level = 0)
        {
            foreach (SearchInfo info in infos)
            {
                if (info is ContainerSearchInfo container)
                    Run(container, level);

                if (info is ItemSearchInfo item)
                {
                    foreach (var filter in Settings.ExcludeFiles)
                        if (item.Name.IndexOf(filter, StringComparison.OrdinalIgnoreCase) >= 0)
                            goto nextItem;

                    Run(item);

                nextItem:;
                }
            }
        }
        private void Run(ContainerSearchInfo container, int level = 0)
        {
            if (Settings.ExcludePaths.Any(pe => container.Name.EndsWith(pe, StringComparison.OrdinalIgnoreCase)))
            {
                OnWarning("Skipping " + container.Name);
                return;
            }

            if (level < Settings.ReportDirectoryLevel)
                OnDirectorySearched(container.Name);

            try
            {
                if (Settings.SearchRecursively)
                {
                    if (Settings.MatchFiles)
                        Run(container.EnumerateItems(Settings.SearchFilter), level);

                    Run(container.EnumerateContainers("*"), level + 1);
                }

                else if (Settings.MatchFiles)
                    Run(container.EnumerateItems(Settings.SearchFilter), level);
            }
            catch (Exception e)
            {
                OnError(e, container.Name);
            }

            if (Settings.MatchDirectoryNames && IsDirectoryMatch(container.Name))
                OnFileMatch(container.Name, -1);

            if (Settings.SearchInsideZipFiles)
                foreach (string extension in Settings.ZipExtensions)
                    foreach (ItemSearchInfo itemInfo in container.EnumerateItems("*." + extension))
                        try { Run(new ZipFolderSearchInfo(itemInfo)); }
                        catch (Exception e) { OnError(e, itemInfo.Name); }
        }
        private void Run(ItemSearchInfo item)
        {
            if (Settings.MatchFiles)
            {
                try
                {
                    if (Settings.ReportIndividualFiles)
                        OnFileSearched(item.Name);

                    Examine(item);
                    ++ProcessedFiles;
                }
                catch (Exception e)
                {
                    ++FailedFiles;
                    OnError(e, item.Name);
                }
            }

            if (".library-ms".Equals(Path.GetExtension(item.Name), StringComparison.OrdinalIgnoreCase))
            {
                XElement library = null;
                try { library = XDocument.Load(item.GetContent()).Root; }
                catch (Exception e) { OnWarning(e, item.Name); }

                if (library != null)
                    Run(new LibrarySearchInfo(library, item));
            }
        }

        private static char[] CrLf = { '\r', '\n' };
        private void Examine(ItemSearchInfo item)
        {
            int matchIndex = -1;

            if (Settings.DateModified is DateTime date)
                if (item.GetLastWriteTime() != date.Date)
                {
                    if (Settings.ReportDirectoryLevel < 1)
                        OnFileMiss(item.Name);
                    return;
                }

            if (Settings.Content != null || Settings.ContentExcludes != null)
            {
                string text;
                if (Settings.ContentEncoding == null)
                    using (StreamReader reader = new StreamReader(item.GetContent()))
                        text = reader.ReadToEnd();
                else
                    using (StreamReader reader = new StreamReader(item.GetContent(), Settings.ContentEncoding))
                        text = reader.ReadToEnd();

                if (Settings.ContentExcludes != null)
                    matchIndex = text.IndexOf(Settings.ContentExcludes, Settings.ContentComparison);

                if (matchIndex >= 0)
                {
                    if (Settings.ReportDirectoryLevel < 1)
                        OnFileMiss(item.Name);
                    return;
                }

                matchIndex = text.IndexOf(Settings.Content, Settings.ContentComparison);
                if (matchIndex == -1)
                {
                    if (Settings.ReportDirectoryLevel < 1)
                        OnFileMiss(item.Name);
                    return;
                }

                if (Settings.ContentLineDumpMode)
                {
                    while (matchIndex >= 0)
                    {
                        Hits++;

                        int lineEnd = text.IndexOfAny(CrLf, matchIndex);
                        if (lineEnd < 0)
                            lineEnd = text.Length;

                        int lineStart = text.LastIndexOfAny(CrLf, matchIndex, matchIndex);
                        if (lineStart < 0)
                            lineStart = 0;

                        bool startTrimmed = false;
                        bool endTrimmed = false;

                        int matchLength = Settings.Content.Length;
                        if (Settings.ContentLineMaxLength > 0)
                        {
                            if (lineEnd - lineStart > Settings.ContentLineMaxLength)
                            {
                                int fullLineStart = lineStart;
                                int fullLineEnd = lineEnd;

                                int remainingLength = Settings.ContentLineMaxLength - matchLength;
                                if (remainingLength < 0)
                                {
                                    lineStart = matchIndex;
                                    lineEnd = matchIndex + matchLength;
                                }
                                else
                                {
                                    int idealLineEnd = matchIndex + matchLength + remainingLength / 2;
                                    int idealLineStart = matchIndex - remainingLength / 2;

                                    // only one of these conditions can be true, otherwise the line would have fit
                                    if (idealLineEnd > fullLineEnd)
                                    {
                                        lineEnd = fullLineEnd;
                                        lineStart = idealLineStart - (idealLineEnd - fullLineEnd);
                                    }
                                    else if (idealLineStart < fullLineStart)
                                    {
                                        lineStart = fullLineStart;
                                        lineEnd = idealLineEnd + (fullLineStart - idealLineStart);
                                    }
                                    else
                                    {
                                        lineStart = idealLineStart;
                                        lineEnd = idealLineEnd;
                                    }
                                }

                                startTrimmed = lineStart > fullLineStart;
                                endTrimmed = lineEnd < fullLineEnd;
                            }
                        }

                        OnContentLineDump(text.Substring(lineStart, lineEnd - lineStart), matchIndex - lineStart, matchLength, startTrimmed, endTrimmed);

                        matchIndex = text.IndexOf(Settings.Content, lineEnd, Settings.ContentComparison);
                    }
                }
            }

            ++MatchedFiles;
            OnFileMatch(item.Name, matchIndex);
        }

        private static char[] DirectorySeparatorChars = { Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar };
        private bool IsDirectoryMatch(string path)
        {
            if (Settings.Content != null || Settings.ContentExcludes != null)
                return false;

            int index = path.LastIndexOfAny(DirectorySeparatorChars);
            if (index < 0)
                return false;

            if (Settings.DateModified is DateTime date)
                if (new DirectoryInfo(path).LastWriteTime.Date != date.Date)
                    return false;
                else if (string.IsNullOrEmpty(Settings.SearchFilter))
                    return true;

            // TODO: support wildcards properly
            return path.IndexOf(Settings.SearchFilter.Trim('*'), index, StringComparison.OrdinalIgnoreCase) >= 0;
        }

        #region Status Events

        protected virtual void OnContentLineDump(string line)
        {

        }
        protected virtual void OnContentLineDump(string line, int matchIndex, int matchLength, bool startTrimmed, bool endTrimmed)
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
