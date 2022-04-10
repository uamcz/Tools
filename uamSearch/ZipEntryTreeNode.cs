using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;

namespace UAM.Tools
{
    public class ZipEntryTreeNode
    {
        public string Name { get; }
        public ZipEntryTreeNode Parent { get; }
        public Dictionary<string, ZipEntryTreeNode> Directories { get; } = new Dictionary<string, ZipEntryTreeNode>();
        public Dictionary<string, ZipArchiveEntry> Files { get; } = new Dictionary<string, ZipArchiveEntry>();

        public string GetFullName() => Parent == null ? Name : Path.Combine(Parent.GetFullName(), Name);
        public DateTimeOffset GetLastWriteTime() => Files.Values.Select(x => x.LastWriteTime).Concat(Directories.Values.Select(x => x.GetLastWriteTime())).Max();

        private ZipEntryTreeNode(ZipEntryTreeNode parent, string name)
        {
            Parent = parent;
            Name = name;
        }
        public ZipEntryTreeNode(ZipArchive archive, string rootName)
        {
            Name = rootName;

            foreach (ZipArchiveEntry entry in archive.Entries)
            {
                string[] parts = entry.FullName.Split('/');
                ZipEntryTreeNode parent = this;
                for (int i = 0; i < parts.Length - 1; i++)
                {
                    string dirname = parts[i];
                    if (parent.Directories.TryGetValue(dirname, out ZipEntryTreeNode directory))
                        parent = directory;
                    else
                        parent = parent.Directories[dirname] = new ZipEntryTreeNode(parent, dirname);
                }

                string filename = parts[parts.Length - 1];
                parent.Files[filename] = entry;
            }
        }
    }
}
