using System;
using System.IO;

namespace UAM.Tools
{
    public class FileSearchInfo : ItemSearchInfo
    {
        private FileInfo _info;

        public override string Name => _info?.FullName;
        public override bool IsValid => _info?.Exists == true;

        public FileSearchInfo(FileInfo info)
        {
            _info = info;
        }

        public override DateTimeOffset GetLastWriteTime() => (_info?.LastWriteTime).GetValueOrDefault();
        public override Stream GetContent() => _info?.OpenRead();
    }
}
