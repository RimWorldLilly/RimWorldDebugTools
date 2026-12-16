using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using RimWorld;
using UnityEngine;
using Verse;

namespace Lilly.RimWorldDebugTools.UI.PawnGeneration
{
    /// <summary>
    /// Persistent PNG thumbnails. The page requests only visible tiles and processes
    /// at most one load or render operation per GUI repaint.
    /// </summary>
    internal sealed class PawnTileImageCache
    {
        internal const int ThumbnailSize = 96;
        private static readonly string[] Extensions = { ".png", ".jpg", ".jpeg", ".tga" };
        private static readonly string[] Suffixes = { string.Empty, "_north", "_east", "_south", "_west" };

        private readonly string directory = Path.Combine(
            GenFilePaths.ConfigFolderPath, "RimWorldDebugTools", "PawnTileCache");
        private readonly Dictionary<string, MemoryEntry> memory =
            new Dictionary<string, MemoryEntry>(StringComparer.Ordinal);

        internal void ClearMemory()
        {
            foreach (MemoryEntry entry in memory.Values)
            {
                if (entry.Texture != null)
                    UnityEngine.Object.Destroy(entry.Texture);
            }

            memory.Clear();
        }

        internal Texture2D GetMemoryTexture(string key)
        {
            MemoryEntry item;
            if (!memory.TryGetValue(key, out item) || item.Texture == null)
                return null;

            lru.Remove(item.Node);
            lru.AddFirst(item.Node);
            return item.Texture;
        }

        internal bool TryLoad(string key, string appearanceSignature, out Texture2D texture)
        {
            texture = null;
            MemoryEntry memoryEntry;
            if (memory.TryGetValue(key, out memoryEntry))
            {
                string currentMemorySignature =
                    CompositeSignature(appearanceSignature, memoryEntry.GraphicPaths);
                if (string.Equals(
                    currentMemorySignature,
                    memoryEntry.Signature,
                    StringComparison.Ordinal))
                {
                    texture = memoryEntry.Texture;
                    return texture != null;
                }

                RemoveMemory(key);
            }

            string pngPath = CachePath(key, ".png");
            string metaPath = CachePath(key, ".meta");
            if (!File.Exists(pngPath) || !File.Exists(metaPath))
                return false;

            string[] lines = File.ReadAllLines(metaPath);
            if (lines.Length < 2 || lines[0] != "PWT1")
                return false;

            List<string> paths = new List<string>();
            for (int i = 2; i < lines.Length; i++)
            {
                if (string.IsNullOrWhiteSpace(lines[i]))
                    continue;
                try
                {
                    paths.Add(Encoding.UTF8.GetString(Convert.FromBase64String(lines[i])));
                }
                catch
                {
                    return false;
                }
            }

            if (!string.Equals(lines[1], CompositeSignature(appearanceSignature, paths), StringComparison.Ordinal))
                return false;

            Texture2D loaded = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            if (!loaded.LoadImage(File.ReadAllBytes(pngPath), false))
            {
                UnityEngine.Object.Destroy(loaded);
                return false;
            }

            AddMemory(key, loaded, lines[1], paths);
            texture = loaded;
            return true;
        }

        internal void Save(string key, string appearanceSignature, IEnumerable<string> graphicPaths, RenderTexture source)
        {
            if (source == null)
                throw new ArgumentNullException(nameof(source));

            List<string> paths = (graphicPaths ?? Enumerable.Empty<string>())
                .Where(path => !string.IsNullOrWhiteSpace(path))
                .Select(NormalizePath)
                .Where(path => !string.IsNullOrWhiteSpace(path))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .OrderBy(path => path, StringComparer.OrdinalIgnoreCase)
                .ToList();

            byte[] png = EncodePng(source);
            if (png == null || png.Length == 0)
                throw new InvalidOperationException("폰 썸네일 PNG 인코딩 결과가 비어 있습니다.");

            Directory.CreateDirectory(directory);
            StringBuilder meta = new StringBuilder();
            meta.AppendLine("PWT1");
            meta.AppendLine(CompositeSignature(appearanceSignature, paths));
            foreach (string path in paths)
                meta.AppendLine(Convert.ToBase64String(Encoding.UTF8.GetBytes(path)));

            string compositeSignature = CompositeSignature(appearanceSignature, paths);
            meta.Clear();
            meta.AppendLine("PWT1");
            meta.AppendLine(compositeSignature);
            foreach (string path in paths)
                meta.AppendLine(Convert.ToBase64String(Encoding.UTF8.GetBytes(path)));

            File.WriteAllBytes(CachePath(key, ".png"), png);
            File.WriteAllText(CachePath(key, ".meta"), meta.ToString(), new UTF8Encoding(false));

            Texture2D loaded = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            if (!loaded.LoadImage(png, false))
            {
                UnityEngine.Object.Destroy(loaded);
                throw new InvalidOperationException("저장한 폰 썸네일 PNG를 읽지 못했습니다.");
            }
            AddMemory(key, loaded, compositeSignature, paths);
        }

        internal static string BuildPawnAppearanceSignature(Pawn pawn)
        {
            if (pawn == null)
                return "pawn:null";

            StringBuilder b = new StringBuilder(1024);
            b.Append(pawn.ThingID).Append('|').Append(pawn.gender).Append('|')
                .Append(pawn.DevelopmentalStage).Append('|').Append(pawn.Dead).Append('|');
            AddColor(b, pawn.DrawColor);
            AddColor(b, pawn.DrawColorTwo);

            AddDef(b, pawn.def);
            AddDef(b, pawn.kindDef);

            if (pawn.story != null)
            {
                AddDef(b, pawn.story.bodyType);
                AddDef(b, pawn.story.headType);
                AddDef(b, pawn.story.hairDef);
                AddColor(b, pawn.story.HairColor);
                if (pawn.story.skinColorOverride.HasValue)
                    AddColor(b, pawn.story.skinColorOverride.Value);
            }

            if (pawn.style != null)
            {
                AddDef(b, pawn.style.beardDef);
                AddDef(b, pawn.style.FaceTattoo);
                AddDef(b, pawn.style.BodyTattoo);
            }

            if (pawn.apparel != null)
            {
                foreach (Apparel apparel in pawn.apparel.WornApparel)
                {
                    if (apparel == null) continue;
                    AddDef(b, apparel.def);
                    AddDef(b, apparel.Stuff);
                    AddColor(b, apparel.DrawColor);
                    AddColor(b, apparel.DrawColorTwo);
                }
            }

            if (pawn.genes != null)
            {
                foreach (Gene gene in pawn.genes.GenesListForReading)
                {
                    if (gene == null) continue;
                    AddDef(b, gene.def);
                    b.Append(gene.Active).Append('|');
                }
            }

            if (pawn.health != null && pawn.health.hediffSet != null)
            {
                foreach (Hediff hediff in pawn.health.hediffSet.hediffs)
                {
                    if (hediff == null) continue;
                    AddDef(b, hediff.def);
                    if (hediff.Part != null) AddDef(b, hediff.Part.def);
                    b.Append(hediff.Severity.ToString("R", CultureInfo.InvariantCulture)).Append('|');
                }
            }

            try { b.Append(pawn.Drawer.renderer.CurRotDrawMode).Append('|'); }
            catch { b.Append("unknown-rot-mode|"); }

            return b.ToString();
        }

        internal static string BuildFixedPawnSignature(Def fixedDef, PawnKindDef kind, ThingDef race)
        {
            StringBuilder b = new StringBuilder(512);
            b.Append("fixed|");
            AddDef(b, fixedDef);
            AddDef(b, kind);
            AddDef(b, race);
            return b.ToString();
        }

        internal static List<string> CollectPawnGraphicPaths(Pawn pawn)
        {
            HashSet<string> paths = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            try
            {
                PawnRenderer renderer = pawn == null || pawn.Drawer == null ? null : pawn.Drawer.renderer;
                if (renderer != null)
                {
                    renderer.EnsureGraphicsInitialized();
                    if (renderer.renderTree != null && renderer.renderTree.rootNode != null)
                        CollectNodePaths(renderer.renderTree.rootNode, paths, new HashSet<PawnRenderNode>());
                }
            }
            catch (Exception ex)
            {
                Log.Warning("[RimWorld Debug Tools] Pawn graphic path scan failed: " + ex.Message);
            }
            return paths.OrderBy(path => path, StringComparer.OrdinalIgnoreCase).ToList();
        }

        private static void CollectNodePaths(PawnRenderNode node, HashSet<string> paths, HashSet<PawnRenderNode> visited)
        {
            if (node == null || !visited.Add(node))
                return;

            IReadOnlyList<Graphic> graphics = node.Graphics;
            if (graphics != null)
            {
                foreach (Graphic graphic in graphics)
                {
                    if (graphic == null) continue;
                    if (!string.IsNullOrWhiteSpace(graphic.path)) paths.Add(graphic.path);
                    if (!string.IsNullOrWhiteSpace(graphic.maskPath)) paths.Add(graphic.maskPath);
                }
            }

            if (node.children == null) return;
            foreach (PawnRenderNode child in node.children)
                CollectNodePaths(child, paths, visited);
        }

        private static void AddDef(StringBuilder b, Def def)
        {
            if (def == null)
            {
                b.Append("def:null|");
                return;
            }

            b.Append(def.GetType().FullName).Append(':')
                .Append(def.modContentPack == null ? string.Empty : def.modContentPack.PackageId)
                .Append(':').Append(def.defName).Append('|');

            const BindingFlags flags = BindingFlags.Instance | BindingFlags.Public |
                BindingFlags.NonPublic | BindingFlags.DeclaredOnly;

            for (Type type = def.GetType(); type != null && type != typeof(Def) && type != typeof(object); type = type.BaseType)
            {
                FieldInfo[] fields = type.GetFields(flags);
                Array.Sort(fields, (x, y) => StringComparer.Ordinal.Compare(x.Name, y.Name));
                foreach (FieldInfo field in fields)
                {
                    if (field.IsStatic || !IsVisualField(field.Name)) continue;
                    object value;
                    try { value = field.GetValue(def); }
                    catch { continue; }
                    AddFieldValue(b, field.Name, value, 2);
                }
            }
        }

        private static bool IsVisualField(string field)
        {
            string n = field.ToLowerInvariant();
            return n.Contains("path") || n.Contains("tex") || n.Contains("graphic") ||
                n.Contains("mask") || n.Contains("icon") || n.Contains("shader") ||
                n.Contains("color") || n.Contains("colour") || n.Contains("body") ||
                n.Contains("head") || n.Contains("hair") || n.Contains("skin") ||
                n.Contains("gender") || n.Contains("race") || n.Contains("kind") ||
                n.Contains("life") || n.Contains("style") || n.Contains("apparel") ||
                n.Contains("stuff") || n.Contains("drawsize") || n.Contains("rotation");
        }

        private static void AddFieldValue(StringBuilder b, string name, object value, int nestedDepth)
        {
            b.Append(name).Append('=');
            if (value == null)
            {
                b.Append("null|");
                return;
            }

            Def def = value as Def;
            if (def != null)
            {
                b.Append(def.GetType().FullName).Append(':')
                    .Append(def.modContentPack == null ? string.Empty : def.modContentPack.PackageId)
                    .Append(':').Append(def.defName).Append('|');
                return;
            }

            string text = value as string;
            if (text != null)
            {
                b.Append(text).Append('|');
                return;
            }

            IEnumerable values = value as IEnumerable;
            if (values != null)
            {
                int count = 0;
                foreach (object item in values)
                {
                    if (count++ >= 128) { b.Append("..."); break; }
                    Def itemDef = item as Def;
                    if (itemDef != null)
                        b.Append(itemDef.GetType().FullName).Append(':')
                            .Append(itemDef.modContentPack == null ? string.Empty : itemDef.modContentPack.PackageId)
                            .Append(':').Append(itemDef.defName).Append(',');
                    else if (item is string || (item != null && (item.GetType().IsPrimitive || item.GetType().IsEnum)))
                        b.Append(Convert.ToString(item, CultureInfo.InvariantCulture)).Append(',');
                    else if (nestedDepth > 0 && item != null)
                        AppendNestedObject(b, item, nestedDepth - 1);
                }
                b.Append('|');
                return;
            }

            Type t = value.GetType();
            if (t.IsPrimitive || t.IsEnum || value is decimal || value is Color ||
                value is Color32 || value is Vector2 || value is Vector3)
            {
                b.Append(Convert.ToString(value, CultureInfo.InvariantCulture)).Append('|');
                return;
            }

            if (nestedDepth > 0)
                AppendNestedObject(b, value, nestedDepth - 1);
            else
                b.Append(t.FullName).Append('|');
        }

        private static void AppendNestedObject(StringBuilder b, object value, int nestedDepth)
        {
            if (value == null || nestedDepth < 0)
                return;

            Type type = value.GetType();
            string namespaceName = type.Namespace ?? string.Empty;
            if (namespaceName.StartsWith("System", StringComparison.Ordinal) ||
                namespaceName.StartsWith("UnityEngine", StringComparison.Ordinal))
            {
                b.Append(type.FullName).Append('|');
                return;
            }

            const BindingFlags flags = BindingFlags.Instance | BindingFlags.Public |
                BindingFlags.NonPublic | BindingFlags.DeclaredOnly;
            FieldInfo[] fields = type.GetFields(flags);
            Array.Sort(fields, (x, y) => StringComparer.Ordinal.Compare(x.Name, y.Name));

            foreach (FieldInfo field in fields)
            {
                if (field.IsStatic || !IsVisualField(field.Name))
                    continue;

                object nested;
                try { nested = field.GetValue(value); }
                catch { continue; }

                b.Append(type.FullName).Append('.').Append(field.Name).Append('=');
                AddFieldValue(b, field.Name, nested, nestedDepth);
            }
        }

        private static void AddColor(StringBuilder b, Color c)
        {
            b.Append(c.r.ToString("R", CultureInfo.InvariantCulture)).Append(',')
                .Append(c.g.ToString("R", CultureInfo.InvariantCulture)).Append(',')
                .Append(c.b.ToString("R", CultureInfo.InvariantCulture)).Append(',')
                .Append(c.a.ToString("R", CultureInfo.InvariantCulture)).Append('|');
        }

        private static byte[] EncodePng(RenderTexture source)
        {
            RenderTexture temporary = null;
            Texture2D readable = null;
            RenderTexture previous = RenderTexture.active;
            try
            {
                temporary = RenderTexture.GetTemporary(source.width, source.height, 0, RenderTextureFormat.ARGB32);
                Graphics.Blit(source, temporary);
                RenderTexture.active = temporary;
                readable = new Texture2D(temporary.width, temporary.height, TextureFormat.RGBA32, false);
                readable.ReadPixels(new Rect(0f, 0f, temporary.width, temporary.height), 0, 0, false);
                readable.Apply(false, false);
                return readable.EncodeToPNG();
            }
            finally
            {
                RenderTexture.active = previous;
                if (temporary != null) RenderTexture.ReleaseTemporary(temporary);
                if (readable != null) UnityEngine.Object.Destroy(readable);
            }
        }

        private static string CompositeSignature(string appearance, IList<string> paths)
        {
            StringBuilder b = new StringBuilder(appearance ?? string.Empty);
            b.Append("\n--source-pngs--\n").Append(SourceStamp(paths));
            return Hash(b.ToString());
        }

        private static string SourceStamp(IList<string> paths)
        {
            if (paths == null || paths.Count == 0)
                return "no-graphic-paths";

            List<ModContentPack> mods = LoadedModManager.RunningModsListForReading;
            StringBuilder b = new StringBuilder();
            foreach (string rawPath in paths)
            {
                string path = NormalizePath(rawPath);
                bool found = false;
                foreach (string candidate in ExpandPaths(path))
                {
                    for (int i = mods.Count - 1; i >= 0; i--)
                    {
                        ModContentPack mod = mods[i];
                        if (mod == null) continue;
                        ModContentHolder<Texture2D> holder = mod.GetContentHolder<Texture2D>();
                        if (holder == null || holder.contentList == null || !holder.contentList.ContainsKey(candidate))
                            continue;

                        string file = FindSourceFile(mod, candidate);
                        if (file == null)
                        {
                            b.Append(mod.PackageId).Append('|').Append(candidate).Append("|bundle-or-virtual\n");
                        }
                        else
                        {
                            FileInfo info = new FileInfo(file);
                            b.Append(mod.PackageId).Append('|').Append(candidate).Append('|')
                                .Append(info.Length.ToString(CultureInfo.InvariantCulture)).Append('|')
                                .Append(info.LastWriteTimeUtc.Ticks.ToString(CultureInfo.InvariantCulture)).Append('\n');
                        }

                        found = true;
                        break;
                    }
                }

                if (!found) b.Append("unresolved|").Append(path).Append('\n');
            }
            return b.ToString();
        }

        private static IEnumerable<string> ExpandPaths(string path)
        {
            string extension = Path.GetExtension(path);
            if (!string.IsNullOrEmpty(extension))
                path = path.Substring(0, path.Length - extension.Length);
            foreach (string suffix in Suffixes)
                yield return path + suffix;
        }

        private static string FindSourceFile(ModContentPack mod, string assetPath)
        {
            List<string> folders = mod.foldersToLoadDescendingOrder;
            if (folders == null || folders.Count == 0)
                folders = new List<string> { mod.RootDir };

            foreach (string folder in folders)
            {
                string root = Path.Combine(folder, "Textures");
                foreach (string extension in Extensions)
                {
                    string file = Path.Combine(root, assetPath.Replace('/', Path.DirectorySeparatorChar) + extension);
                    if (File.Exists(file)) return file;
                }
            }
            return null;
        }

        private static string NormalizePath(string path)
        {
            if (string.IsNullOrWhiteSpace(path)) return string.Empty;
            path = path.Replace('\\', '/').Trim('/');
            string extension = Path.GetExtension(path);
            return string.IsNullOrEmpty(extension) ? path : path.Substring(0, path.Length - extension.Length);
        }

        private string CachePath(string key, string extension)
        {
            return Path.Combine(directory, Hash(key) + extension);
        }

        private static string Hash(string value)
        {
            using (SHA256 sha = SHA256.Create())
            {
                byte[] bytes = sha.ComputeHash(Encoding.UTF8.GetBytes(value ?? string.Empty));
                StringBuilder b = new StringBuilder(bytes.Length * 2);
                foreach (byte item in bytes) b.Append(item.ToString("x2", CultureInfo.InvariantCulture));
                return b.ToString();
            }
        }

        private void AddMemory(
            string key,
            Texture2D texture,
            string signature,
            IList<string> graphicPaths)
        {
            RemoveMemory(key);
            memory[key] = new MemoryEntry(
                texture,
                signature,
                graphicPaths == null ? new List<string>() : new List<string>(graphicPaths));
        }

        private void RemoveMemory(string key)
        {
            MemoryEntry previous;
            if (!memory.TryGetValue(key, out previous))
                return;

            memory.Remove(key);
            if (previous.Texture != null)
                UnityEngine.Object.Destroy(previous.Texture);
        }

        private sealed class MemoryEntry
        {
            internal MemoryEntry(Texture2D texture, string signature, IList<string> graphicPaths)
            {
                Texture = texture;
                Signature = signature;
                GraphicPaths = graphicPaths;
            }

            internal Texture2D Texture { get; private set; }
            internal string Signature { get; private set; }
            internal IList<string> GraphicPaths { get; private set; }
        }
    }

    /// <summary>
    /// Holds pawn tile PNG textures while the pawn browser is in use, then releases
    /// all Unity textures after an idle grace period.
    /// </summary>
    internal static class PawnTileImageCacheSession
    {
        private const float ReleaseDelaySeconds = 60f;
        private static readonly PawnTileImageCache SharedCache = new PawnTileImageCache();
        private static bool pageOpen;
        private static float releaseAt = -1f;

        internal static PawnTileImageCache Cache
        {
            get { return SharedCache; }
        }

        internal static void Open()
        {
            pageOpen = true;
            releaseAt = -1f;
        }

        internal static void Close()
        {
            if (!pageOpen)
                return;

            pageOpen = false;
            releaseAt = Time.realtimeSinceStartup + ReleaseDelaySeconds;
        }

        internal static void Update()
        {
            if (pageOpen || releaseAt < 0f || Time.realtimeSinceStartup < releaseAt)
                return;

            SharedCache.ClearMemory();
            releaseAt = -1f;
        }
    }

    /// <summary>
    /// Runs the cache idle-release timer even while the debug window is closed.
    /// Game automatically discovers GameComponent subclasses in RimWorld 1.7.
    /// </summary>
    public sealed class PawnTileImageCacheCleanupComponent : GameComponent
    {
        public PawnTileImageCacheCleanupComponent(Game game)
        {
        }

        public override void GameComponentUpdate()
        {
            PawnTileImageCacheSession.Update();
        }
    }
}