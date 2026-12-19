using System;
using System.Collections.Generic;
using System.Linq;
using Verse;

namespace Lilly.RimWorldDebugTools
{
    /// <summary>Global settings shared by every save and world.</summary>
    public sealed class DebugToolsSettings : ModSettings
    {
        private List<string> favoriteDefNames = new List<string>();
        private HashSet<string> favoriteDefNameLookup;

        private int pawnPreviewSize = 96;
        private int texturePreviewSize = 96;
        private int objectPreviewSize = 60;

        public int PawnPreviewSize
        {
            get => Math.Max(48, Math.Min(160, pawnPreviewSize));
            set => pawnPreviewSize = Math.Max(48, Math.Min(160, value));
        }

        public int TexturePreviewSize
        {
            get => Math.Max(48, Math.Min(160, texturePreviewSize));
            set => texturePreviewSize = Math.Max(48, Math.Min(160, value));
        }

        public int ObjectPreviewSize
        {
            get => Math.Max(48, Math.Min(160, objectPreviewSize));
            set => objectPreviewSize = Math.Max(48, Math.Min(160, value));
        }

        public bool IsFavorite(ThingDef definition)
        {
            if (definition == null || definition.defName.NullOrEmpty()) return false;
            EnsureFavoriteLookup();
            return favoriteDefNameLookup.Contains(definition.defName);
        }

        public void ToggleFavorite(ThingDef definition)
        {
            if (definition == null || definition.defName.NullOrEmpty()) return;
            EnsureFavoriteLookup();
            if (favoriteDefNameLookup.Add(definition.defName))
                favoriteDefNames.Add(definition.defName);
            else
            {
                favoriteDefNameLookup.Remove(definition.defName);
                favoriteDefNames.RemoveAll(name => string.Equals(name, definition.defName, StringComparison.Ordinal));
            }
        }

        public override void ExposeData()
        {
            Scribe_Collections.Look(ref favoriteDefNames, "favoriteDefNames", LookMode.Value);
            Scribe_Values.Look(ref pawnPreviewSize, "pawnPreviewSize", 96);
            Scribe_Values.Look(ref texturePreviewSize, "texturePreviewSize", 96);
            Scribe_Values.Look(ref objectPreviewSize, "objectPreviewSize", 60);
            if (Scribe.mode == LoadSaveMode.PostLoadInit)
            {
                favoriteDefNames = (favoriteDefNames ?? new List<string>())
                    .Where(name => !string.IsNullOrWhiteSpace(name))
                    .Distinct(StringComparer.Ordinal)
                    .ToList();
                favoriteDefNameLookup = null;
                PawnPreviewSize = pawnPreviewSize;
                TexturePreviewSize = texturePreviewSize;
                ObjectPreviewSize = objectPreviewSize;
            }
            base.ExposeData();
        }

        private void EnsureFavoriteLookup()
        {
            if (favoriteDefNames == null) favoriteDefNames = new List<string>();
            if (favoriteDefNameLookup == null)
                favoriteDefNameLookup = new HashSet<string>(favoriteDefNames, StringComparer.Ordinal);
        }
    }
}