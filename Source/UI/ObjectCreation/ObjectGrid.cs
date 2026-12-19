using System;
using System.Collections.Generic;
using UnityEngine;
using Verse;

namespace Lilly.RimWorldDebugTools.UI.ObjectCreation
{
    /// <summary>
    /// Responsive object preview grid. Only this content area scrolls vertically.
    /// </summary>
    public sealed class ObjectGrid
    {
        private const float TileSpacing = 5f;
        private Vector2 scrollPosition;

        public void ResetScroll()
        {
            scrollPosition = Vector2.zero;
        }

        public void Draw(
            Rect outRect,
            IList<ObjectEntry> entries,
            int previewSize,
            ThingDef selectedDef,
            Action<ThingDef> onSelected,
            Func<ThingDef, bool> isFavorite,
            Action<ThingDef> onToggleFavorite)
        {
            if (outRect.width <= 0f || outRect.height <= 0f)
            {
                return;
            }

            previewSize = Mathf.Clamp(previewSize, 48, 160);
            const float scrollbarAllowance = 20f;
            float gridWidth = Mathf.Max(previewSize, outRect.width - scrollbarAllowance);
            int columns = Mathf.Max(
                1,
                Mathf.FloorToInt((gridWidth + TileSpacing) / (previewSize + TileSpacing)));

            int rows = Mathf.CeilToInt(entries.Count / (float)columns);
            float stride = previewSize + TileSpacing;
            float contentHeight = Mathf.Max(outRect.height, rows * stride);
            float contentWidth = columns * stride - TileSpacing;
            Rect viewRect = new Rect(0f, 0f, contentWidth, contentHeight);

            Widgets.BeginScrollView(outRect, ref scrollPosition, viewRect, true);
            try
            {
                if (entries.Count == 0)
                {
                    Text.Font = GameFont.Small;
                    Widgets.Label(new Rect(8f, 8f, contentWidth - 16f, 30f), "표시할 객체가 없습니다.");
                    return;
                }

                int firstRow = Mathf.Max(0, Mathf.FloorToInt(scrollPosition.y / stride));
                int lastRow = Mathf.Min(
                    rows - 1,
                    Mathf.CeilToInt((scrollPosition.y + outRect.height) / stride));

                int firstIndex = firstRow * columns;
                int lastIndex = Mathf.Min(entries.Count - 1, ((lastRow + 1) * columns) - 1);

                for (int index = firstIndex; index <= lastIndex; index++)
                {
                    ObjectEntry entry = entries[index];
                    int column = index % columns;
                    int row = index / columns;

                    Rect tileRect = new Rect(
                        column * stride,
                        row * stride,
                        previewSize,
                        previewSize);

                    bool isSelected = entry.Definition == selectedDef;
                    Color oldColor = GUI.color;
                    Widgets.DrawBoxSolid(
                        tileRect,
                        isSelected
                            ? new Color(0.22f, 0.34f, 0.43f, 1f)
                            : new Color(0.17f, 0.17f, 0.17f, 1f));

                    if (isSelected)
                    {
                        Widgets.DrawBox(tileRect, 2);
                    }
                    else
                    {
                        Widgets.DrawHighlightIfMouseover(tileRect);
                    }

                    DrawEntryIcon(entry.Definition, tileRect);
                    DrawEntryLabel(entry.Label, tileRect);

                    TooltipHandler.TipRegion(tileRect, entry.DefName + "\n" + entry.Definition.description);

                    bool favorite = isFavorite != null && isFavorite(entry.Definition);
                    Rect favoriteRect = new Rect(tileRect.xMax - 19f, tileRect.y + 1f, 18f, 18f);
                    DrawFavoriteIndicator(favoriteRect, favorite);
                    TooltipHandler.TipRegion(favoriteRect, favorite ? "즐겨찾기 해제" : "즐겨찾기 추가");
                    if (Widgets.ButtonInvisible(favoriteRect, true))
                        onToggleFavorite?.Invoke(entry.Definition);
                    else if (Widgets.ButtonInvisible(tileRect, true))
                        onSelected?.Invoke(entry.Definition);

                    GUI.color = oldColor;
                }
            }
            finally
            {
                Widgets.EndScrollView();
            }
        }

        private static void DrawFavoriteIndicator(Rect rect, bool favorite)
        {
            Color oldColor = GUI.color;
            GameFont oldFont = Text.Font;
            TextAnchor oldAnchor = Text.Anchor;
            Widgets.DrawHighlightIfMouseover(rect);
            GUI.color = favorite ? new Color(1f, 0.82f, 0.28f, 1f) : new Color(0.72f, 0.72f, 0.72f, 0.9f);
            Text.Font = GameFont.Small;
            Text.Anchor = TextAnchor.MiddleCenter;
            Widgets.Label(rect, favorite ? "★" : "☆");
            GUI.color = oldColor;
            Text.Font = oldFont;
            Text.Anchor = oldAnchor;
        }

        private static void DrawEntryIcon(ThingDef def, Rect tileRect)
        {
            if (def.uiIcon == null || def.uiIcon == BaseContent.BadTex)
            {
                return;
            }

            Rect iconRect = new Rect(
                tileRect.x + 8f,
                tileRect.y + 3f,
                tileRect.width - 16f,
                tileRect.height - 24f);

            Widgets.DefIcon(
                iconRect,
                def,
                null,
                0.85f,
                null,
                false,
                null,
                null,
                null,
                1f);
        }

        private static void DrawEntryLabel(string label, Rect tileRect)
        {
            string displayLabel = label ?? string.Empty;
            const int maxCharacters = 12;
            if (displayLabel.Length > maxCharacters)
            {
                displayLabel = displayLabel.Substring(0, maxCharacters - 1) + "…";
            }

            GameFont oldFont = Text.Font;
            TextAnchor oldAnchor = Text.Anchor;

            Text.Font = GameFont.Tiny;
            Text.Anchor = TextAnchor.LowerCenter;
            Widgets.Label(
                new Rect(tileRect.x + 2f, tileRect.y + tileRect.height - 22f, tileRect.width - 4f, 20f),
                displayLabel);

            Text.Font = oldFont;
            Text.Anchor = oldAnchor;
        }
    }
}
