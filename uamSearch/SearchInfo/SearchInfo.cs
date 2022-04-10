using System;
using System.Collections.Generic;
using System.Linq;

namespace UAM.Tools
{
    public abstract class SearchInfo
    {
        public abstract bool IsValid { get; }
        public abstract string Name { get; }

        public SearchInfo Parent { get; set; }
        public int Level => Parent == null ? 0 : Parent.Level + 1;

        protected static bool IsFilterMatch(string name, string filter)
        {
            if (string.IsNullOrEmpty(filter))
                return true;

            if (filter == "*" || filter == "*.*")
                return true;

            if (filter.StartsWith("*"))
                return name.EndsWith(filter.Substring(1), StringComparison.OrdinalIgnoreCase);

            if (filter.EndsWith("*"))
                return name.StartsWith(filter.Substring(0, filter.Length - 1), StringComparison.OrdinalIgnoreCase);

            // TODO: support proper filters
            return string.Equals(name, filter, StringComparison.OrdinalIgnoreCase);
        }
    }
}
