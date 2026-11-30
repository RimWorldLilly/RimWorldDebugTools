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
        private readonly ObjectCreation.ObjectCreationPage objectCreationPage =
            new ObjectCreation.ObjectCreationPage();

        protected override float Margin => 0f;

        public override Vector2 RequestedTabSize
        {
            get
            {
                return new Vector2(UI.screenWidth, UI.screenHeight - 35f);
            }
        }

        public MainTabWindow_DebugTools()
        {
            optionalTitle = null;
            doCloseButton = false;
            doCloseX = false;
            doWindowBackground = false;
            absorbInputAroundWindow = true;
            preventCameraMotion = true;
            closeOnCancel = true;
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

            objectCreationPage.Draw(pageRect);
            GUI.color = Color.white;
        }
    }
}
