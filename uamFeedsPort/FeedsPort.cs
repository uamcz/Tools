using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.IO;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using Microsoft.Feeds.Interop;
using System.Runtime.InteropServices;

namespace UAM.Tools
{
    public partial class FeedsPort
    {
        private FeedsManager _feeds = new FeedsManager();

        public void Run(CommandLine args)
        {
            if ((args.Import || args.Export) && string.IsNullOrWhiteSpace(args.Path))
                throw new ArgumentNullException("args", "Valid path is required for export and import operations.");

            if (args.Export)
                Export(args.Path);

            else if (args.Import)
                Import(args.Path, args.Force);

            else if (args.MarkAsRead)
                MarkAsRead(args.Folders.ToArray());

            else if (args.Clear)
                Clear(args.Folders.ToArray());

            else if (args.ListErrors)
                ListErrors(args.Folders.ToArray());

            else if (!string.IsNullOrEmpty(args.Path))
            {
                if (File.Exists(args.Path))
                    Import(args.Path, args.Force);
                else
                    Export(args.Path);
            }
        }

        public void Export(string path)
        {
            XElement xRootFolder = new XElement("RootFolder",
                new XAttribute("ExportTime", DateTimeOffset.Now),
                new XAttribute("ComputerName", Environment.MachineName));
            Export(_feeds.RootFolder, xRootFolder);
            xRootFolder.Save(path);
        }
        public void Import(string path, bool force)
        {
            Import(_feeds.RootFolder, XElement.Load(path), force);
        }

        public void MarkAsRead(params string[] folderPaths)
        {
            if (folderPaths == null || folderPaths.Length < 1)
            {
                MarkAsRead(_feeds.RootFolder);
                return;
            }

            foreach (string folderPath in folderPaths)
            {
                dynamic folder = _feeds.GetFolder(folderPath);
                if (folder == null)
                    OnError("Folder '{0}' does not exist.", folderPath);

                MarkAsRead(folder);
            }
        }
        public void Clear(params string[] folderPaths)
        {
            if (folderPaths == null || folderPaths.Length < 1)
            {
                Clear(_feeds.RootFolder);
                return;
            }

            foreach (string folderPath in folderPaths)
            {
                dynamic folder = _feeds.GetFolder(folderPath);
                if (folder == null)
                    OnError("Folder '{0}' does not exist.", folderPath);

                Clear(folder);
            }
        }
        private void ListErrors(params string[] folderPaths)
        {
            if (folderPaths == null || folderPaths.Length < 1)
            {
                ListErrors(_feeds.RootFolder);
                return;
            }

            foreach (string folderPath in folderPaths)
            {
                dynamic folder = _feeds.GetFolder(folderPath);
                if (folder == null)
                    OnError("Folder '{0}' does not exist.", folderPath);

                ListErrors(folder);
            }
        }

        private void Import(dynamic folder, XElement xFolder, bool force)
        {
            OnProgress(folder.Path);

            foreach (XElement xSubfolder in xFolder.Elements("Folder"))
                try
                {
                    string name = xSubfolder.Attribute("Name").Value;
                    dynamic subfolder = folder.ExistsSubfolder(name) ? folder.GetSubfolder(name) : folder.CreateSubfolder(name);

                    Import(subfolder, xSubfolder, force);
                }
                catch (Exception e) { OnError(e); }

            foreach (XElement xFeed in xFolder.Elements("Feed"))
                try
                {
                    string name = xFeed.Attribute("Name").Value;
                    OnProgress("\t" + name);

                    string url = xFeed.Attribute("Url").Value;
                    dynamic feed = folder.ExistsFeed(name) ? folder.GetFeed(name) : folder.CreateFeed(name, url);
                    if (force && feed.Url != url)
                        feed.Url = url;

                    int? maxItemCount = (int?)xFeed.Attribute("MaxItemCount");
                    int? interval = (int?)xFeed.Attribute("Interval");
                    int? syncSetting = (int?)xFeed.Attribute("SyncSetting");
                                                                     
                    if (maxItemCount.HasValue)
                        feed.MaxItemCount = (int)maxItemCount;
                    if (interval.GetValueOrDefault() != 0)
                        feed.Interval = interval.Value;
                    if (syncSetting.GetValueOrDefault() != 0)
                        feed.SyncSetting = syncSetting;

                    string username = (string)xFeed.Attribute("Username");
                    string password = (string)xFeed.Attribute("Password");

                    if (!string.IsNullOrEmpty(username) && !string.IsNullOrEmpty(password))
                        feed.SetCredentials(username, password);
                }
                catch (Exception e) { OnError(e); }
        }
        private void Export(dynamic folder, XElement xFolder)
        {
            OnProgress(folder.Path);

            foreach (dynamic subfolder in folder.Subfolders)
            {
                XElement xSubfolder = new XElement("Folder", new XAttribute("Name", subfolder.Name));
                xFolder.Add(xSubfolder);

                Export(subfolder, xSubfolder);
            }

            foreach (dynamic feed in folder.Feeds)
                try
                {
                    string name = feed.Name;
                    OnProgress("\t" + name);

                    XElement xFeed = new XElement("Feed",
                        new XAttribute("Name", name),
                        new XAttribute("Url", feed.Url),
                        new XAttribute("MaxItemCount", feed.MaxItemCount));

                    if (feed.Interval != 0)
                        xFeed.Add(new XAttribute("Interval", feed.Interval));
                    if (feed.SyncSetting != 0)
                        xFeed.Add(new XAttribute("SyncSetting", feed.SyncSetting));

                    try
                    {
                        string username = feed.Username;
                        string password = feed.Password;

                        if (!string.IsNullOrEmpty(username))
                            xFeed.Add(new XAttribute("Username", username));

                        if (!string.IsNullOrEmpty(password))
                            xFeed.Add(new XAttribute("Password", password));
                    }
                    catch (COMException) { }

                    xFolder.Add(xFeed);
                }
                catch (Exception e) { OnError(e); }
        }

        private void Delete(dynamic folder)
        {
            OnProgress(folder.Path);

            foreach (dynamic subfolder in folder.Subfolders)
                subfolder.Delete();

            foreach (dynamic feed in folder.Feeds)
            {
                OnProgress("\t" + feed.Name);
                feed.Delete();
            }
        }
        private void MarkAsRead(dynamic folder)
        {
            OnProgress(folder.Path);

            foreach (dynamic subfolder in folder.Subfolders)
                MarkAsRead(subfolder);

            foreach (dynamic feed in folder.Feeds)
            {
                OnProgress("\t" + feed.Name);
                feed.MarkAllItemsRead();
            }
        }
        private void ListErrors(dynamic folder)
        {
            foreach (dynamic subfolder in folder.Subfolders)
                ListErrors(subfolder);

            foreach (dynamic feed in folder.Feeds)
                try
                {
                    FEEDS_DOWNLOAD_ERROR error = (FEEDS_DOWNLOAD_ERROR)feed.LastDownloadError;
                    if (error != FEEDS_DOWNLOAD_ERROR.FDE_NONE)
                    {
                        OnWarning(feed.Path);
                        OnWarning("\tURL:\t{0}", feed.Url);
                        OnWarning("\tLast:\t{0}", feed.LastDownloadTime);
                        OnWarning("\tError:\t{0}", error);
                        OnWarning("");
                    }
                }
                catch (Exception e)
                {
                    OnError(feed.Path);
                    OnError("\t" + e.Message);
                    OnError("");
                }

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
