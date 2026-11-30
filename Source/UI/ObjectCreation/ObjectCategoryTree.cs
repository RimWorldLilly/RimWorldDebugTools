using System;
using System.Collections.Generic;
using UnityEngine;
using Verse;

namespace Lilly.RimWorldDebugTools.UI.ObjectCreation
{
    /// <summary>
    /// Draws a collapsible, indented category tree with per-node object counts.
    /// </summary>
    public static class ObjectCategoryTree
    {
        private const float RowHeight = 25f;
        private const float IndentWidth = 13f;
        private const float CountWidth = 42f;

        private sealed class VisibleRow
        {
            public ObjectCategoryNode Node;
            public int Depth;

            public VisibleRow(ObjectCategoryNode node, int depth)
            {
                Node = node;
                Depth = depth;
            }
        }

        public static void ExpandAll(
            IReadOnlyList<ObjectCategoryNode> roots,
            HashSet<string> expandedKeys)
        {
            if (roots == null || expandedKeys == null)
            {
                return;
            }

            foreach (ObjectCategoryNode root in roots)
            {
                AddAllExpandableNodes(root, expandedKeys);
            }
        }

        public static void CollapseAll(HashSet<string> expandedKeys)
        {
            expandedKeys?.Clear();
        }

        private static void AddAllExpandableNodes(
            ObjectCategoryNode node,
            HashSet<string> expandedKeys)
        {
            if (node == null)
            {
                return;
            }

            if (node.HasChildren)
            {
                expandedKeys.Add(node.Key);
            }

            foreach (ObjectCategoryNode child in node.Children)
            {
                AddAllExpandableNodes(child, expandedKeys);
            }
        }

        public static ObjectCategoryNode Draw(
            Rect outRect,
            IReadOnlyList<ObjectCategoryNode> roots,
            ObjectCategoryNode selectedNode,
            HashSet<string> expandedKeys,
            string searchText,
            ref Vector2 scrollPosition)
        {
            if (outRect.width <= 0f || outRect.height <= 0f || roots == null)
            {
                return selectedNode;
            }

            List<VisibleRow> rows = new List<VisibleRow>();
            string query = searchText?.Trim() ?? string.Empty;
            bool filtering = !string.IsNullOrEmpty(query);
            foreach (ObjectCategoryNode root in roots)
            {
                if (filtering)
                {
                    AddMatchingRows(root, 0, query, rows);
                }
                else
                {
                    AddVisibleRows(root, 0, expandedKeys, rows);
                }
            }

            float contentWidth = Mathf.Max(1f, outRect.width - 18f);
            float contentHeight = Mathf.Max(outRect.height, rows.Count * RowHeight);
            Rect viewRect = new Rect(0f, 0f, contentWidth, contentHeight);

            Widgets.BeginScrollView(outRect, ref scrollPosition, viewRect, true);
            try
            {
                if (rows.Count == 0)
                {
                    Widgets.Label(new Rect(6f, 4f, contentWidth - 12f, RowHeight), "표시할 카테고리가 없습니다.");
                    return selectedNode;
                }

                int firstRow = Mathf.Max(0, Mathf.FloorToInt(scrollPosition.y / RowHeight));
                int lastRow = Mathf.Min(
                    rows.Count - 1,
                    Mathf.CeilToInt((scrollPosition.y + outRect.height) / RowHeight));

                for (int index = firstRow; index <= lastRow; index++)
                {
                    VisibleRow visibleRow = rows[index];
                    ObjectCategoryNode node = visibleRow.Node;

                    Rect rowRect = new Rect(0f, index * RowHeight, contentWidth, RowHeight);
                    if (node == selectedNode)
                    {
                        Widgets.DrawHighlightSelected(rowRect);
                    }
                    else
                    {
                        Widgets.DrawHighlightIfMouseover(rowRect);
                    }

                    float indent = 5f + visibleRow.Depth * IndentWidth;
                    float labelStart = indent;

                    GameFont oldFont = Text.Font;
                    TextAnchor oldAnchor = Text.Anchor;

                    if (node.HasChildren)
                    {
                        Rect arrowRect = new Rect(indent, rowRect.y + 1f, 16f, RowHeight - 2f);
                        bool expanded = expandedKeys.Contains(node.Key);
                        Text.Font = GameFont.Tiny;
                        Text.Anchor = TextAnchor.MiddleCenter;
                        Widgets.Label(arrowRect, expanded ? "▼" : "▶");
                        Text.Font = oldFont;
                        Text.Anchor = oldAnchor;

                        if (Widgets.ButtonInvisible(arrowRect, true))
                        {
                            if (expanded)
                            {
                                expandedKeys.Remove(node.Key);
                            }
                            else
                            {
                                expandedKeys.Add(node.Key);
                            }

                            break;
                        }

                        labelStart = arrowRect.xMax + 1f;
                    }
                    else
                    {
                        labelStart += 16f;
                    }

                    Rect countRect = new Rect(
                        Mathf.Max(labelStart, contentWidth - CountWidth - 2f),
                        rowRect.y,
                        CountWidth,
                        RowHeight);

                    Rect labelRect = new Rect(
                        labelStart,
                        rowRect.y,
                        Mathf.Max(0f, countRect.x - labelStart),
                        RowHeight);

                    if (Widgets.ButtonInvisible(labelRect, true))
                    {
                        selectedNode = node;
                    }

                    oldFont = Text.Font;
                    oldAnchor = Text.Anchor;
                    Text.Font = visibleRow.Depth == 0 ? GameFont.Small : GameFont.Tiny;
                    Text.Anchor = TextAnchor.MiddleLeft;
                    Widgets.Label(
                        new Rect(
                            labelRect.x + 2f,
                            labelRect.y,
                            Mathf.Max(0f, labelRect.width - 4f),
                            labelRect.height),
                        node.Label);
                    Text.Anchor = TextAnchor.MiddleRight;
                    Widgets.Label(countRect, node.Count.ToString("N0"));
                    Text.Font = oldFont;
                    Text.Anchor = oldAnchor;
                }
            }
            finally
            {
                Widgets.EndScrollView();
            }

            return selectedNode;
        }

        private static bool AddMatchingRows(
            ObjectCategoryNode node,
            int depth,
            string query,
            List<VisibleRow> rows)
        {
            if (node == null)
            {
                return false;
            }

            bool selfMatches = node.Label?.IndexOf(query, StringComparison.CurrentCultureIgnoreCase) >= 0;
            List<VisibleRow> matchingDescendants = new List<VisibleRow>();
            foreach (ObjectCategoryNode child in node.Children)
            {
                AddMatchingRows(child, depth + 1, query, matchingDescendants);
            }

            bool hasMatchingDescendant = matchingDescendants.Count > 0;
            if (!selfMatches && !hasMatchingDescendant)
            {
                return false;
            }

            rows.Add(new VisibleRow(node, depth));
            rows.AddRange(matchingDescendants);
            return true;
        }

        private static void AddVisibleRows(
            ObjectCategoryNode node,
            int depth,
            HashSet<string> expandedKeys,
            List<VisibleRow> rows)
        {
            if (node == null)
            {
                return;
            }

            rows.Add(new VisibleRow(node, depth));
            if (!node.HasChildren || !expandedKeys.Contains(node.Key))
            {
                return;
            }

            foreach (ObjectCategoryNode child in node.Children)
            {
                AddVisibleRows(child, depth + 1, expandedKeys, rows);
            }
        }
    }
}
