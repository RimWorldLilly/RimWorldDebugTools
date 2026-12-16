using ModSpawnRequest = Lilly.RimWorldDebugTools.Objects.SpawnRequest;
using Lilly.RimWorldDebugTools;
using Lilly.RimWorldDebugTools.Placement;
using Lilly.RimWorldDebugTools.UI.PawnGeneration;
using Lilly.RimWorldDebugTools.UI.TextureExtraction;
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
        private readonly PawnGenerationPage pawnGenerationPage;
        private readonly TextureExtractionPage textureExtractionPage;
        private int selectedPage;
        private bool pawnPageActive;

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
            pawnGenerationPage = new PawnGenerationPage();
            textureExtractionPage = new TextureExtractionPage();
            selectedPage = 0;

            optionalTitle = null;
            doCloseButton = false;
            doCloseX = false;
            doWindowBackground = false;
            absorbInputAroundWindow = true;
            preventCameraMotion = true;
            closeOnCancel = true;
        }

        public override void PreOpen()
        {
            base.PreOpen();
            if (selectedPage == 1)
            {
                SetPawnPageActive(true);
            }
        }

        public override void PostClose()
        {
            SetPawnPageActive(false);
            pawnGenerationPage.OnWindowClosed();
            base.PostClose();
        }

        private void SelectPage(int pageIndex)
        {
            if (selectedPage == pageIndex)
            {
                return;
            }

            if (selectedPage == 1)
            {
                SetPawnPageActive(false);
            }

            selectedPage = pageIndex;

            if (selectedPage == 1)
            {
                SetPawnPageActive(true);
            }
        }

        private void SetPawnPageActive(bool active)
        {
            if (pawnPageActive == active)
            {
                return;
            }

            pawnPageActive = active;
            if (active)
            {
                pawnGenerationPage.OnPageOpened();
            }
            else
            {
                pawnGenerationPage.OnPageHidden();
            }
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
            const float tabWidth = 132f;
            const float tabGap = 4f;

            Rect tabBarRect = new Rect(inRect.x, inRect.y, inRect.width, tabBarHeight);
            Widgets.DrawBoxSolid(tabBarRect, new Color(0.16f, 0.16f, 0.16f, 1f));

            Rect objectTabRect = new Rect(tabBarRect.x + 6f, tabBarRect.y + 3f, tabWidth, 32f);
            Rect pawnTabRect = new Rect(
                objectTabRect.xMax + tabGap,
                tabBarRect.y + 3f,
                tabWidth,
                32f);
            Rect textureTabRect = new Rect(
                pawnTabRect.xMax + tabGap,
                tabBarRect.y + 3f,
                tabWidth,
                32f);

            DrawPageTab(objectTabRect, "객체 생성", 0);
            DrawPageTab(pawnTabRect, "폰 생성", 1);
            DrawPageTab(textureTabRect, "텍스처 추출", 2);

            Rect pageRect = new Rect(
                inRect.x + 8f,
                inRect.y + tabBarHeight + 6f,
                inRect.width - 16f,
                inRect.height - tabBarHeight - 14f);

            if (selectedPage == 0)
            {
                objectCreationPage.Draw(pageRect, BeginPlacement);
            }
            else if (selectedPage == 1)
            {
                pawnGenerationPage.Draw(pageRect);
            }
            else
            {
                textureExtractionPage.Draw(pageRect);
            }

            GUI.color = Color.white;
        }

        private void DrawPageTab(Rect rect, string label, int pageIndex)
        {
            bool isSelected = selectedPage == pageIndex;
            Widgets.DrawBoxSolid(
                rect,
                isSelected
                    ? new Color(0.28f, 0.28f, 0.28f, 1f)
                    : new Color(0.19f, 0.19f, 0.19f, 1f));

            if (isSelected)
            {
                Widgets.DrawBox(rect, 1);
            }
            else
            {
                Widgets.DrawHighlightIfMouseover(rect);
            }

            GameFont previousFont = Text.Font;
            TextAnchor previousAnchor = Text.Anchor;
            Color previousColor = GUI.color;

            Text.Font = GameFont.Small;
            Text.Anchor = TextAnchor.MiddleCenter;
            GUI.color = isSelected ? Color.white : new Color(0.78f, 0.78f, 0.78f, 1f);
            Widgets.Label(rect, label);

            Text.Font = previousFont;
            Text.Anchor = previousAnchor;
            GUI.color = previousColor;

            if (Widgets.ButtonInvisible(rect, true))
            {
                SelectPage(pageIndex);
            }
        }
    }
}
