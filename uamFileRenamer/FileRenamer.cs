using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.IO;
using System.Text.RegularExpressions;
using System.Globalization;

namespace UAM.Tools
{
    public partial class FileRenamer
    {
        private Regex _regex;

        public void Run(CommandLine args)
        {
            if (string.IsNullOrWhiteSpace(args.SearchFilter))
                throw new ArgumentNullException("args", "Valid search filter is required.");

            if (args.Pattern == null)
                throw new ArgumentNullException("args", "Replacement pattern is required.");

            _regex = new Regex(args.Capture, args.Options);

            long processedFiles = 0, failedFiles = 0;
            Run(args, args.Paths, ref processedFiles, ref failedFiles);

            OnProgress(" {0} files renamed, {1} files failed.", processedFiles, failedFiles);
        }

        private void Run(CommandLine args, IEnumerable<string> paths, ref long processedFiles, ref long failedFiles, string rootPath = null)
        {
            int counter = 0;
            foreach (string path in paths)
            {
                if (Directory.Exists(path))
                    try
                    {
                        Run(args, Directory.EnumerateFiles(path, args.SearchFilter, args.SearchRecursively ? SearchOption.AllDirectories : SearchOption.TopDirectoryOnly), ref processedFiles, ref failedFiles, Path.GetFullPath(path));
                    }
                    catch (Exception e)
                    {
                        OnError(e);
                    }

                if (File.Exists(path))
                    try
                    {
                        Run(args, path, ++counter, rootPath);
                        ++processedFiles;
                    }
                    catch (Exception e)
                    {
                        ++failedFiles;
                        OnProgress(Path.GetFileName(path) + ":");
                        OnError(e);
                    }

                else if (!Directory.Exists(path))
                    OnWarning(new FileNotFoundException(string.Format("Path '{0}' was not found, skipping.", path), path));
            }
        }

        private void Run(CommandLine args, string path, int counter, string rootPath = null)
        {
            string destination = Preview(args, path, counter, rootPath);
            Run(args, path, destination);
        }

        private void Run(CommandLine args, string source, string destination)
        {
            OnProgress("{0} -> {1}", source, destination);

            if (args.PreviewOnly || (source == destination))
                return;

            EnsureDirectory(destination);
            File.Move(source, destination);
        }

        private static string ResolvePredefined(string pattern, int counter, string path, string rootPath)
        {
            pattern = pattern.Replace("${path}", path);
            pattern = pattern.Replace("${name}", Path.GetFileNameWithoutExtension(path));
            pattern = pattern.Replace("${ext}", Path.GetExtension(path));
            pattern = pattern.Replace("${dir}", Path.GetDirectoryName(path));
            if (pattern.Contains("${abs}"))
                pattern = pattern.Replace("${abs}", Path.GetFullPath(path));
            if (pattern.Contains("${rel}"))
                pattern = pattern.Replace("${rel}", Path.GetFullPath(path).Substring((rootPath ?? Path.GetFullPath(path)).Length));
            pattern = pattern.Replace("${root}", Path.GetPathRoot(path));
            pattern = pattern.Replace("${i}", counter.ToString());           //TODO formatting

            return pattern;
        }

        public static string Preview(CommandLine args, string path, int counter = 123, string rootPath = null)
        {
            string input;
            switch (args.CaptureInput)
            {
                case CaptureInput.FileName:
                    input = Path.GetFileNameWithoutExtension(path);
                    break;

                case CaptureInput.FileNameWithExtension:
                    input = Path.GetFileName(path);
                    break;

                case CaptureInput.AbsolutePath:
                    input = Path.GetFullPath(path);
                    break;

                case CaptureInput.RelativePath:
                    input = Path.GetFullPath(path).Substring((rootPath ?? Path.GetFullPath(path)).Length);
                    break;

                default:
                    throw new NotSupportedException("Capture input not supported.");
            }

            string replacedPart;
            if (args.DateOffset != null || args.DateOutputFormat != null)
            {
                DateTime date;

                if (args.DateInputFormat == null)
                    date = DateTime.Parse(input, CultureInfo.CurrentCulture, args.DateInputStyle);
                else
                    date = DateTime.ParseExact(input, args.DateInputFormat, CultureInfo.CurrentCulture, args.DateInputStyle);

                replacedPart = (date + args.DateOffset.GetValueOrDefault()).ToString(args.DateOutputFormat ?? args.DateInputFormat);
            }
            else
            {
                replacedPart = Regex.Replace(input, args.Capture, ResolvePredefined(args.Pattern, counter, path, rootPath), args.Options);
            }

            switch (args.CaptureInput)
            {
                case CaptureInput.FileName:
                    return Path.Combine(Path.GetDirectoryName(path) ?? "", replacedPart + Path.GetExtension(path));

                case CaptureInput.FileNameWithExtension:
                    return Path.Combine(Path.GetDirectoryName(path) ?? "", replacedPart);
                
                case CaptureInput.AbsolutePath:
                    return replacedPart;

                case CaptureInput.RelativePath:
                    return Path.Combine(rootPath, replacedPart);

                default:
                    throw new NotSupportedException("Capture input not supported.");
            }
        }

        private static void EnsureDirectory(string path)
        {
            string directory = Path.GetDirectoryName(path);
            if (!Directory.Exists(directory))
                Directory.CreateDirectory(directory);
        }

        #region Status Events

        protected virtual void OnWarning(string message, params object[] args)
        {

        }
        protected virtual void OnWarning(Exception warning)
        {
            OnWarning(warning.Message);
        }
        protected virtual void OnError(string message, params object[] args)
        {

        }
        protected virtual void OnError(Exception error)
        {
            throw error;
        }
        protected virtual void OnProgress(string message, params object[] args)
        {

        }

        #endregion
    }
}
