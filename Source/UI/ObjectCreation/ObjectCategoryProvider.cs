using System;
using System.Collections.Generic;
using System.Linq;
using Verse;

namespace Lilly.RimWorldDebugTools.UI.ObjectCreation
{
    /// <summary>
    /// Builds a hierarchical snapshot of map-placeable ThingDefs.
    /// Building groups follow Architect designation categories. Item and plant
    /// groups follow the game's ThingCategoryDef parent/child tree.
    /// </summary>
    public static class ObjectCategoryProvider
    {
        private static List<ObjectCategoryNode> rootNodes;

        public static IReadOnlyList<ObjectCategoryNode> RootNodes
        {
            get
            {
                EnsureCache();
                return rootNodes;
            }
        }

        private static void EnsureCache()
        {
            if (rootNodes != null)
            {
                return;
            }

            List<ThingDef> allThingDefs = DefDatabase<ThingDef>.AllDefsListForReading
                .Where(def =>
                    def != null &&
                    def.thingClass != null &&
                    !def.thingClass.IsAbstract)
                .ToList();

            List<ThingDef> buildings = allThingDefs
                .Where(def => def.category == ThingCategory.Building)
                .ToList();

            List<ThingDef> items = allThingDefs
                .Where(def => def.category == ThingCategory.Item)
                .ToList();

            List<ThingDef> plants = allThingDefs
                .Where(def => def.category == ThingCategory.Plant)
                .ToList();

            rootNodes = new List<ObjectCategoryNode>
            {
                BuildBuildingRoot(buildings),
                BuildThingCategoryRoot("items", "아이템", items, ThingCategory.Item),
                BuildThingCategoryRoot("plants", "식물", plants, ThingCategory.Plant)
            };
        }

        private static ObjectCategoryNode BuildBuildingRoot(List<ThingDef> definitions)
        {
            List<ObjectCategoryNode> children = new List<ObjectCategoryNode>();
            List<DesignationCategoryDef> designationCategories =
                DefDatabase<DesignationCategoryDef>.AllDefsListForReading
                    .OrderBy(def => def.order)
                    .ThenBy(def => def.LabelCap.ToString(), StringComparer.CurrentCultureIgnoreCase)
                    .ToList();

            HashSet<ThingDef> categorized = new HashSet<ThingDef>();

            foreach (DesignationCategoryDef category in designationCategories)
            {
                List<ThingDef> categoryDefs = definitions
                    .Where(def => def.designationCategory == category)
                    .ToList();

                if (categoryDefs.Count == 0)
                {
                    continue;
                }

                categorized.UnionWith(categoryDefs);
                children.Add(new ObjectCategoryNode(
                    "buildings/designation/" + category.defName,
                    category.LabelCap.ToString(),
                    CreateEntries(categoryDefs)));
            }

            List<ThingDef> uncategorized = definitions
                .Where(def => !categorized.Contains(def))
                .ToList();

            if (uncategorized.Count > 0)
            {
                children.Add(new ObjectCategoryNode(
                    "buildings/uncategorized",
                    "분류되지 않음",
                    CreateEntries(uncategorized)));
            }

            return new ObjectCategoryNode(
                "buildings",
                "구조물",
                CreateEntries(definitions),
                children);
        }

        private static ObjectCategoryNode BuildThingCategoryRoot(
            string key,
            string label,
            List<ThingDef> definitions,
            ThingCategory thingCategory)
        {
            HashSet<ThingDef> eligible = new HashSet<ThingDef>(definitions);
            HashSet<ThingDef> categorized = new HashSet<ThingDef>();
            List<ObjectCategoryNode> children = new List<ObjectCategoryNode>();

            List<ThingCategoryDef> rootCategories =
                DefDatabase<ThingCategoryDef>.AllDefsListForReading
                    .Where(category => category.parent == null)
                    .OrderBy(category => category.LabelCap.ToString(), StringComparer.CurrentCultureIgnoreCase)
                    .ToList();

            foreach (ThingCategoryDef category in rootCategories)
            {
                HashSet<ThingDef> categoryDefs;
                ObjectCategoryNode child = BuildThingCategoryNode(
                    category,
                    key,
                    eligible,
                    new HashSet<ThingCategoryDef>(),
                    out categoryDefs);

                if (child == null)
                {
                    continue;
                }

                categorized.UnionWith(categoryDefs);
                children.Add(child);
            }

            List<ThingDef> uncategorized = definitions
                .Where(def => !categorized.Contains(def))
                .ToList();

            if (uncategorized.Count > 0)
            {
                children.Add(new ObjectCategoryNode(
                    key + "/uncategorized",
                    "분류되지 않음",
                    CreateEntries(uncategorized)));
            }

            return new ObjectCategoryNode(
                key,
                label,
                CreateEntries(definitions),
                children);
        }

        private static ObjectCategoryNode BuildThingCategoryNode(
            ThingCategoryDef category,
            string rootKey,
            HashSet<ThingDef> eligible,
            HashSet<ThingCategoryDef> recursionPath,
            out HashSet<ThingDef> matchingDefs)
        {
            matchingDefs = new HashSet<ThingDef>();

            if (category == null || !recursionPath.Add(category))
            {
                return null;
            }

            if (category.childThingDefs != null)
            {
                foreach (ThingDef definition in category.childThingDefs)
                {
                    if (eligible.Contains(definition))
                    {
                        matchingDefs.Add(definition);
                    }
                }
            }

            List<ObjectCategoryNode> children = new List<ObjectCategoryNode>();
            if (category.childCategories != null)
            {
                List<ThingCategoryDef> childCategories = category.childCategories
                    .OrderBy(child => child.LabelCap.ToString(), StringComparer.CurrentCultureIgnoreCase)
                    .ToList();

                foreach (ThingCategoryDef childCategory in childCategories)
                {
                    HashSet<ThingDef> childDefs;
                    ObjectCategoryNode child = BuildThingCategoryNode(
                        childCategory,
                        rootKey,
                        eligible,
                        recursionPath,
                        out childDefs);

                    if (child == null)
                    {
                        continue;
                    }

                    matchingDefs.UnionWith(childDefs);
                    children.Add(child);
                }
            }

            recursionPath.Remove(category);

            if (matchingDefs.Count == 0)
            {
                return null;
            }

            return new ObjectCategoryNode(
                rootKey + "/thing-category/" + category.defName,
                category.LabelCap.ToString(),
                CreateEntries(matchingDefs),
                children);
        }

        private static List<ObjectEntry> CreateEntries(IEnumerable<ThingDef> definitions)
        {
            return definitions
                .Where(def => def != null)
                .Distinct()
                .Select(def => new ObjectEntry(def))
                .OrderBy(entry => entry.Label, StringComparer.CurrentCultureIgnoreCase)
                .ThenBy(entry => entry.DefName, StringComparer.OrdinalIgnoreCase)
                .ToList();
        }
    }
}
