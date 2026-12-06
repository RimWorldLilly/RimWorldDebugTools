using Verse;
namespace Lilly.RimWorldDebugTools
{
    public sealed class ModEntry : Mod
    {
        public static ModEntry Instance { get; private set; }
        public DebugToolsSettings Settings { get; }
        public ModEntry(ModContentPack content) : base(content)
        {
            Settings = GetSettings<DebugToolsSettings>();
            Instance = this;
        }
    }
}