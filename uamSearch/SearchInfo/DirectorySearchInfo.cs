using System.Collections.Generic;
using System.IO;

namespace UAM.Tools
{
    public class DirectorySearchInfo : ContainerSearchInfo
    {
        private DirectoryInfo _info;

        public DirectorySearchInfo(DirectoryInfo info)
        {
            _info = info;
        }

        public override string Name => _info?.FullName;
        public override bool IsValid => _info?.Exists == true;

        public override IEnumerable<ItemSearchInfo> EnumerateItems(string filter)
        {
            if (_info is DirectoryInfo directory)
                foreach (FileInfo info in directory.EnumerateFiles(filter, SearchOption.TopDirectoryOnly))
                    yield return new FileSearchInfo(info);
        }
        public override IEnumerable<ContainerSearchInfo> EnumerateContainers(string filter)
        {
            if (_info is DirectoryInfo directory)
                foreach (DirectoryInfo info in directory.EnumerateDirectories(filter, SearchOption.TopDirectoryOnly))
                    yield return new DirectorySearchInfo(info);
        }
    }
}
