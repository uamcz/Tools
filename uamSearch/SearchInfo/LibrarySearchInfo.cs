using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Xml.Linq;

namespace UAM.Tools
{
    public class LibrarySearchInfo : ContainerSearchInfo
    {
        private static readonly XNamespace library = "http://schemas.microsoft.com/windows/2009/library";

        private XElement _libraryDescription;
        private string _name;

        public LibrarySearchInfo(XElement libraryDescription, ItemSearchInfo parent)
        {
            _libraryDescription = libraryDescription;
            _name = parent.Name;
        }

        public override IEnumerable<ItemSearchInfo> EnumerateItems(string filter) => Enumerable.Empty<ItemSearchInfo>();
        public override IEnumerable<ContainerSearchInfo> EnumerateContainers(string filter)
        {
            foreach (XElement url in _libraryDescription.Descendants(library + "url"))
                if (IsFilterMatch(url.Value, filter))
                    yield return new DirectorySearchInfo(new DirectoryInfo(url.Value));
        }

        public override bool IsValid => _libraryDescription != null;
        public override string Name => _name;
    }
}
