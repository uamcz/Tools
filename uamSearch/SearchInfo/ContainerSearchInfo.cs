using System.Collections.Generic;
using System.Linq;

namespace UAM.Tools
{
    public abstract class ContainerSearchInfo : SearchInfo
    {
        public abstract IEnumerable<ContainerSearchInfo> EnumerateContainers(string filter);
        public abstract IEnumerable<ItemSearchInfo> EnumerateItems(string filter);
    }
}
