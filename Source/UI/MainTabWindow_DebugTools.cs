using ModSpawnRequest = Lilly.RimWorldDebugTools.Objects.SpawnRequest;
using Lilly.RimWorldDebugTools;
using Lilly.RimWorldDebugTools.Placement;
using RimWorld.Planet;
using UnityEngine;
using Verse;
using RimWorld;

namespace Lilly.RimWorldDebugTools.UI
{
    /// <summary>
    /// Full map-work-area window. The vanilla bottom main-button bar remains visible.
    /// </summary>
    public sealed class MainTabWindow_DebugTools : MainTabWindow
    {
        private readonly ObjectCreation.ObjectCreationPage objectCreationPage;

        protected override float Margin => 0f;

        public override Vector2 RequestedTabSize
        {
            get
            {
                return new Vector2(Verse.UI.screenWidth, Verse.UI.screenHeight - 35f);
            }
        }

        public MainTabWindow_DebugTools()
        {
            objectCreationPage = new ObjectCreation.ObjectCreationPage(ModEntry.Instance?.Settings);
            optionalTitle = null;
            doCloseButton = false;
            doCloseX = false;
            doWindowBackground = false;
            absorbInputAroundWindow = true;
            preventCameraMotion = true;
            closeOnCancel = true;
        }

        private void BeginPlacement(ThingDef definition, ThingDef stuff, int count, QualityCategory? quality)
        {
            if (definition == null || Find.CurrentMap == null || WorldRendererUtility.WorldSelected)
            {
                return;
            }

            ModSpawnRequest request = new ModSpawnRequest(definition, stuff, count, quality);
            Find.MainTabsRoot.ToggleTab(null, false);
            Find.DesignatorManager.Select(new Designator_DebugPlace(request));
        }

        public override void DoWindowContents(Rect inRect)
        {
            GUI.color = Color.white;
            Widgets.DrawBoxSolid(inRect, new Color(0.105f, 0.105f, 0.105f, 0.98f));

            const float tabBarHeight = 38f;
            Rect tabBarRect = new Rect(inRect.x, inRect.y, inRect.width, tabBarHeight);
            Widgets.DrawBoxSolid(tabBarRect, new Color(0.16f, 0.16f, 0.16f, 1f));

            Rect objectTabRect = new Rect(tabBarRect.x + 6f, tabBarRect.y + 3f, 132f, 32f);
            Widgets.DrawBoxSolid(objectTabRect, new Color(0.28f, 0.28f, 0.28f, 1f));
            Text.Font = GameFont.Small;
            Text.Anchor = TextAnchor.MiddleCenter;
            Widgets.Label(objectTabRect, "객체 생성");
            Text.Anchor = TextAnchor.UpperLeft;

            Rect pageRect = new Rect(
                inRect.x + 8f,
                inRect.y + tabBarHeight + 6f,
                inRect.width - 16f,
                inRect.height - tabBarHeight - 14f);

            objectCreationPage.Draw(pageRect, BeginPlacement);
            GUI.color = Color.white;
        }
    }
}
