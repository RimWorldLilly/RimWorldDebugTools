using RimWorld;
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
                    && base.Visible;
            }
        }

        public override void Activate()
        {
            if (Find.CurrentMap == null)
            {
                return;
            }

            Find.MainTabsRoot.ToggleTab(this.def, true);
        }
    }
}
