using UnityEngine;

namespace Lilly.RimWorldDebugTools.UI.TextureExtraction
{
    /// <summary>
    /// One discoverable texture asset. AssetBundle textures are loaded lazily when
    /// their tile becomes visible or the user exports them.
    /// </summary>
    public sealed class TextureEntry
    {
        private Texture2D loadedTexture;
        private readonly AssetBundle assetBundle;
        private readonly string bundleAssetName;
        private bool bundleLoadAttempted;

        public string Key { get; }
        public string SourceName { get; }
        public string PackageId { get; }
        public string AssetPath { get; }
        public string RelativePath { get; }
        public bool IsRuntimeTexture { get; }

        public Texture2D Texture
        {
            get
            {
                if (loadedTexture != null)
                {
                    return loadedTexture;
                }

                if (bundleLoadAttempted || assetBundle == null || bundleAssetName == null)
                {
                    return null;
                }

                bundleLoadAttempted = true;
                try
                {
                    loadedTexture = assetBundle.LoadAsset<Texture2D>(bundleAssetName);
                }
                catch
                {
                    loadedTexture = null;
                }

                return loadedTexture;
            }
        }

        public string DisplayName
        {
            get
            {
                // Do not trigger AssetBundle loading while filtering or sorting thousands
                // of entries. The path is enough until a visible tile loads its texture.
                if (loadedTexture != null && !string.IsNullOrWhiteSpace(loadedTexture.name))
                {
                    return loadedTexture.name;
                }

                string path = RelativePath ?? AssetPath ?? string.Empty;
                path = path.Replace('\\', '/');
                int slash = path.LastIndexOf('/');
                if (slash >= 0)
                {
                    path = path.Substring(slash + 1);
                }

                int extension = path.LastIndexOf('.');
                if (extension > 0)
                {
                    path = path.Substring(0, extension);
                }

                return string.IsNullOrWhiteSpace(path) ? "Unnamed Texture" : path;
            }
        }

        public TextureEntry(
            string key,
            string sourceName,
            string packageId,
            string assetPath,
            string relativePath,
            Texture2D texture,
            AssetBundle bundle = null,
            string bundleAssetName = null,
            bool isRuntimeTexture = false)
        {
            Key = key;
            SourceName = sourceName;
            PackageId = packageId;
            AssetPath = assetPath;
            RelativePath = relativePath;
            loadedTexture = texture;
            assetBundle = bundle;
            this.bundleAssetName = bundleAssetName;
            IsRuntimeTexture = isRuntimeTexture;
        }
    }
}
