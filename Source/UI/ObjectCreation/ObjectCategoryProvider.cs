using System;
using System.Collections.Generic;
using System.Linq;
using Verse;

namespace Lilly.RimWorldDebugTools.UI.ObjectCreation
{
    public enum ObjectCategory
    {
        Buildings,
        Items,
        Plants
    }

    /// <summary>
    /// Builds a stable, label-sorted snapshot of the ThingDefs exposed by the first UI pass.
    /// Defs added by other loaded mods are included automatically.
    /// </summary>
    public static class ObjectCategoryProvider
    {
        private static Dictionary<ObjectCategory, List<ObjectEntry>> cachedEntries;

        public static IReadOnlyList<ObjectCategory> Categories { get; } =
            new[] { ObjectCategory.Buildings, ObjectCategory.Items, ObjectCategory.Plants };

        public static string LabelFor(ObjectCategory category)
        {
            switch (category)
            {
                case ObjectCategory.Buildings:
                    return "구조물";
                case ObjectCategory.Items:
                    return "아이템";
                case ObjectCategory.Plants:
                    return "식물";
                default:
                    return category.ToString();
            }
        }

        public static List<ObjectEntry> GetEntries(ObjectCategory category)
        {
            EnsureCache();
            return cachedEntries[category];
        }

        private static void EnsureCache()
        {
            if (cachedEntries != null)
            {
                return;
            }

            cachedEntries = new Dictionary<ObjectCategory, List<ObjectEntry>>();
            foreach (ObjectCategory category in Categories)
            {
                cachedEntries[category] = new List<ObjectEntry>();
            }

            foreach (ThingDef def in DefDatabase<ThingDef>.AllDefsListForReading)
            {
                if (def == null || def.thingClass == null || def.thingClass.IsAbstract)
                {
                    continue;
                }

                // The first implementation exposes ordinary map Things only.
                // PawnKindDef, terrain and special transient objects need dedicated handlers.
                if (def.category == ThingCategory.Building)
                {
                    cachedEntries[ObjectCategory.Buildings].Add(new ObjectEntry(def));
                }
                else if (def.category == ThingCategory.Item)
                {
                    cachedEntries[ObjectCategory.Items].Add(new ObjectEntry(def));
                }
                else if (def.category == ThingCategory.Plant)
                {
                    cachedEntries[ObjectCategory.Plants].Add(new ObjectEntry(def));
                }
            }

            foreach (List<ObjectEntry> entries in cachedEntries.Values)
            {
                entries.Sort((left, right) =>
                {
                    int labelCompare = string.Compare(
                        left.Label,
                        right.Label,
                        StringComparison.CurrentCultureIgnoreCase);

                    return labelCompare != 0
                        ? labelCompare
                        : string.Compare(left.DefName, right.DefName, StringComparison.OrdinalIgnoreCase);
                });
            }
        }
    }
}
