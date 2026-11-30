using RimWorld;
using Verse;

namespace Lilly.RimWorldDebugTools.Objects
{
    /// <summary>
    /// Captures the object and settings selected in the browser before entering map placement.
    /// </summary>
    public sealed class SpawnRequest
    {
        public ThingDef Definition { get; }
        public ThingDef Stuff { get; }
        public int Count { get; }
        public QualityCategory? Quality { get; }

        public SpawnRequest(
            ThingDef definition,
            ThingDef stuff,
            int count,
            QualityCategory? quality = null)
        {
            Definition = definition;
            Stuff = stuff;
            Count = count < 1 ? 1 : count > 100000000 ? 100000000 : count;
            Quality = quality;
        }
    }
}
