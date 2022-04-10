using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Xml.Linq;

namespace UAM.Tools
{
    public abstract class ItemSearchInfo : SearchInfo
    {
        public abstract DateTimeOffset GetLastWriteTime();
        public abstract Stream GetContent();
    }
}
