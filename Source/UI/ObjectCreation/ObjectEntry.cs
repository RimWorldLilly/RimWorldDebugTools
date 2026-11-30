using Verse;

namespace Lilly.RimWorldDebugTools.UI.ObjectCreation
{
    public sealed class ObjectEntry
    {
        public ThingDef Definition { get; }

        public string Label => Definition.LabelCap.ToString();

        public string DefName => Definition.defName;

        public ObjectEntry(ThingDef definition)
        {
            Definition = definition;
        }
    }
}
