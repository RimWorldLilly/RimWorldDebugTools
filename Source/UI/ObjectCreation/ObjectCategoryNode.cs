using System.Collections.Generic;

namespace Lilly.RimWorldDebugTools.UI.ObjectCreation
{
    /// <summary>
    /// One selectable node in the left object-category tree.
    /// Entries contains all objects in this node and its descendants.
    /// </summary>
    public sealed class ObjectCategoryNode
    {
        public string Key { get; }
        public string Label { get; }
        public List<ObjectEntry> Entries { get; }
        public List<ObjectCategoryNode> Children { get; }

        public int Count => Entries.Count;

        public bool HasChildren => Children.Count > 0;

        public ObjectCategoryNode(
            string key,
            string label,
            List<ObjectEntry> entries,
            List<ObjectCategoryNode> children = null)
        {
            Key = key;
            Label = label;
            Entries = entries ?? new List<ObjectEntry>();
            Children = children ?? new List<ObjectCategoryNode>();
        }
    }
}
