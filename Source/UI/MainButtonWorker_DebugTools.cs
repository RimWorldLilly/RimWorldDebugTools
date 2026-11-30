using RimWorld;
using RimWorld.Planet;
using Verse;

namespace Lilly.RimWorldDebugTools.UI
{
    /// <summary>
    /// Restricts the main button to an active map in a running game.
    /// The base visibility checks (including ideology rules) are preserved.
    /// </summary>
    public sealed class MainButtonWorker_DebugTools : MainButtonWorker
    {
        public override bool Visible
        {
            get
            {
                return Current.ProgramState == ProgramState.Playing
                    && Find.CurrentMap != null
                    && !WorldRendererUtility.WorldSelected
                    && base.Visible;
            }
        }

        public override void Activate()
        {
            if (Find.CurrentMap == null || WorldRendererUtility.WorldSelected)
            {
                return;
            }

            Find.MainTabsRoot.ToggleTab(this.def, true);
        }
    }
}
