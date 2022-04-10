using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;

namespace UAM.Tools
{
    public class ZipFolderSearchInfo : ContainerSearchInfo
    {
        private ZipEntryTreeNode _root;
        private string _basePath;

        private ZipFolderSearchInfo(ZipEntryTreeNode root, string name)
        {
            _root = root;
            _basePath = name;
        }
        public ZipFolderSearchInfo(ItemSearchInfo item)
        {
            ZipArchive zip = new ZipArchive(item.GetContent());

            _root = new ZipEntryTreeNode(zip, item.Name);
            _basePath = item.Name;
        }

        public override bool IsValid => _root != null;
        public override string Name => Path.Combine(_basePath, _root.Name);

        public override IEnumerable<ItemSearchInfo> EnumerateItems(string filter)
        {
            foreach (ZipArchiveEntry entry in _root.Files.Values)
                if (IsFilterMatch(entry.Name, filter))
                    yield return new ZipFileSearchInfo(this, entry);
        }

        public override IEnumerable<ContainerSearchInfo> EnumerateContainers(string filter)
        {
            foreach (ZipEntryTreeNode node in _root.Directories.Values)
                if (IsFilterMatch(node.Name, filter))
                    yield return new ZipFolderSearchInfo(node, Name);
        }
    }
}
