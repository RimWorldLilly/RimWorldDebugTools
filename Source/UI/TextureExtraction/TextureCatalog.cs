using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using Verse;

namespace Lilly.RimWorldDebugTools.UI.TextureExtraction
{
    /// <summary>
    /// Discovers texture assets from active RimWorld content holders, loaded mod
    /// AssetBundles, and other textures currently resident in Unity Resources.
    /// </summary>
    public static class TextureCatalog
    {
        public static List<TextureEntry> Scan()
        {
            List<TextureEntry> entries = new List<TextureEntry>();
            HashSet<string> keys = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            HashSet<int> knownTextureIds = new HashSet<int>();

            List<ModContentPack> runningMods = LoadedModManager.RunningModsListForReading;
            if (runningMods != null)
            {
                foreach (ModContentPack pack in runningMods)
                {
                    if (pack == null)
                    {
                        continue;
                    }

                    try
                    {
                        AddContentHolderTextures(pack, entries, keys, knownTextureIds);
                        AddAssetBundleTextures(pack, entries, keys);
                    }
                    catch (Exception ex)
                    {
                        Log.Warning(
                            "[RimWorldDebugTools] Texture scan skipped part of " +
                            pack.Name + ": " + ex.Message);
                    }
                }
            }

            AddRuntimeTextures(entries, keys, knownTextureIds);

            return entries
                .OrderBy(entry => entry.SourceName, StringComparer.CurrentCultureIgnoreCase)
                .ThenBy(entry => entry.RelativePath, StringComparer.OrdinalIgnoreCase)
                .ToList();
        }

        private static void AddContentHolderTextures(
            ModContentPack pack,
            List<TextureEntry> entries,
            HashSet<string> keys,
            HashSet<int> knownTextureIds)
        {
            ModContentHolder<Texture2D> holder = pack.GetContentHolder<Texture2D>();
            if (holder == null || holder.contentList == null)
            {
                return;
            }

            foreach (KeyValuePair<string, Texture2D> item in holder.contentList)
            {
                Texture2D texture = item.Value;
                if (texture == null)
                {
                    continue;
                }

                string assetPath = NormalizeAssetPath(item.Key);
                string relativePath = GetTextureRelativePath(assetPath);
                string key = pack.PackageId + "|content|" + assetPath;

                AddEntry(
                    entries,
                    keys,
                    knownTextureIds,
                    new TextureEntry(
                        key,
                        pack.Name,
                        pack.PackageId,
                        assetPath,
                        relativePath,
                        texture));
            }
        }

        private static void AddAssetBundleTextures(
            ModContentPack pack,
            List<TextureEntry> entries,
            HashSet<string> keys)
        {
            if (pack.assetBundles == null || pack.assetBundles.loadedAssetBundles == null)
            {
                return;
            }

            for (int bundleIndex = 0; bundleIndex < pack.assetBundles.loadedAssetBundles.Count; bundleIndex++)
            {
                AssetBundle bundle = pack.assetBundles.loadedAssetBundles[bundleIndex];
                if (bundle == null)
                {
                    continue;
                }

                List<string> assetNames;
                try
                {
                    assetNames = pack.AllAssetNamesInBundle(bundleIndex);
                }
                catch (Exception ex)
                {
                    Log.Warning(
                        "[RimWorldDebugTools] Could not enumerate an AssetBundle in " +
                        pack.Name + ": " + ex.Message);
                    continue;
                }

                foreach (string assetName in assetNames)
                {
                    if (!LooksLikeTextureAsset(assetName))
                    {
                        continue;
                    }

                    string assetPath = NormalizeAssetPath(assetName);
                    string relativePath = GetTextureRelativePath(assetPath);
                    string key = pack.PackageId + "|bundle|" + bundleIndex + "|" + assetPath;

                    if (keys.Add(key))
                    {
                        // Do not load every bundle texture just to build the catalog.
                        // TextureEntry loads it only when the user can see or export it.
                        entries.Add(new TextureEntry(
                            key,
                            pack.Name,
                            pack.PackageId,
                            assetPath,
                            relativePath,
                            null,
                            bundle,
                            assetName));
                    }
                }
            }
        }

        private static void AddRuntimeTextures(
            List<TextureEntry> entries,
            HashSet<string> keys,
            HashSet<int> knownTextureIds)
        {
            Texture2D[] textures;
            try
            {
                textures = Resources.FindObjectsOfTypeAll<Texture2D>();
            }
            catch (Exception ex)
            {
                Log.Warning("[RimWorldDebugTools] Could not enumerate runtime textures: " + ex.Message);
                return;
            }

            foreach (Texture2D texture in textures)
            {
                if (texture == null)
                {
                    continue;
                }

                int instanceId = texture.GetInstanceID();
                if (knownTextureIds.Contains(instanceId))
                {
                    continue;
                }

                string textureName = string.IsNullOrWhiteSpace(texture.name)
                    ? "Texture"
                    : texture.name;

                string relativePath = "Runtime/" + textureName + "_" + instanceId + ".png";
                string key = "runtime|" + instanceId;

                AddEntry(
                    entries,
                    keys,
                    knownTextureIds,
                    new TextureEntry(
                        key,
                        "런타임",
                        "runtime",
                        relativePath,
                        relativePath,
                        texture,
                        null,
                        null,
                        true));
            }
        }

        private static void AddEntry(
            List<TextureEntry> entries,
            HashSet<string> keys,
            HashSet<int> knownTextureIds,
            TextureEntry entry)
        {
            if (!keys.Add(entry.Key))
            {
                return;
            }

            entries.Add(entry);
            Texture2D texture = entry.Texture;
            if (texture != null)
            {
                knownTextureIds.Add(texture.GetInstanceID());
            }
        }

        private static string NormalizeAssetPath(string path)
        {
            return (path ?? string.Empty).Replace('\\', '/').TrimStart('/');
        }

        private static string GetTextureRelativePath(string assetPath)
        {
            string normalized = NormalizeAssetPath(assetPath);
            int marker = normalized.IndexOf("/Textures/", StringComparison.OrdinalIgnoreCase);
            if (marker >= 0)
            {
                return normalized.Substring(marker + "/Textures/".Length);
            }

            if (normalized.StartsWith("Textures/", StringComparison.OrdinalIgnoreCase))
            {
                return normalized.Substring("Textures/".Length);
            }

            return normalized;
        }

        private static bool LooksLikeTextureAsset(string assetName)
        {
            if (string.IsNullOrWhiteSpace(assetName))
            {
                return false;
            }

            string normalized = assetName.Replace('\\', '/');
            if (normalized.IndexOf("/Textures/", StringComparison.OrdinalIgnoreCase) < 0 &&
                !normalized.StartsWith("Textures/", StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }

            string extension = Path.GetExtension(normalized);
            return ModAssetBundlesHandler.TextureExtensions.Any(
                item => string.Equals(item, extension, StringComparison.OrdinalIgnoreCase));
        }
    }
}
