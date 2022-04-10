using System;
using System.IO;
using System.IO.Compression;

namespace UAM.Tools
{
    public class ZipFileSearchInfo : ItemSearchInfo
    {
        private ZipFolderSearchInfo _parent;
        private ZipArchiveEntry _entry;

        public ZipFileSearchInfo(ZipFolderSearchInfo parent, ZipArchiveEntry entry)
        {
            _parent = parent;
            _entry = entry;
        }

        public override bool IsValid => _entry != null;
        public override string Name => Path.Combine(_parent.Name, _entry.FullName);

        public override DateTimeOffset GetLastWriteTime() => _entry.LastWriteTime;
        public override Stream GetContent() => _entry.Open();
    }
}
