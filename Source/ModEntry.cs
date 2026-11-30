using Verse;

namespace Lilly.RimWorldDebugTools
{
    /// <summary>
    /// Mod entry point. The initial UI is registered through XML Defs;
    /// this class is kept as the single place for future settings and services.
    /// </summary>
    public sealed class ModEntry : Mod
    {
        public ModEntry(ModContentPack content) : base(content)
        {
        }
    }
}
