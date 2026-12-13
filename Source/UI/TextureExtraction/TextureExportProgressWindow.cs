using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using Verse;

namespace Lilly.RimWorldDebugTools.UI.TextureExtraction
{
    /// <summary>
    /// Exports one image per GUI frame so large selections do not run in one long
    /// input event. Non-readable source textures are copied through a temporary
    /// RenderTexture before PNG encoding.
    /// </summary>
    public sealed class TextureExportProgressWindow : Window
    {
        private readonly List<TextureEntry> entries;
        private readonly string outputFolder;
        private readonly List<string> errors = new List<string>();

        private int finishedCount;
        private int successCount;
        private int failureCount;
        private string currentTextureName = string.Empty;
        private bool completed;

        public override Vector2 InitialSize => new Vector2(540f, 300f);

        public TextureExportProgressWindow(IReadOnlyList<TextureEntry> entries, string outputFolder)
        {
            this.entries = entries == null
                ? new List<TextureEntry>()
                : entries.Where(entry => entry != null).ToList();

            this.outputFolder = outputFolder;
            optionalTitle = "PNG 텍스처 추출";
            doCloseX = false;
            doCloseButton = false;
            closeOnCancel = false;
            closeOnClickedOutside = false;
            absorbInputAroundWindow = true;
            preventCameraMotion = true;
            forcePause = false;
        }

        public override void DoWindowContents(Rect inRect)
        {
            if (!completed)
            {
                ExportNextTexture();
            }

            Text.Font = GameFont.Small;
            Widgets.Label(
                new Rect(0f, 0f, inRect.width, 28f),
                completed ? "추출 작업이 끝났습니다." : "선택한 텍스처를 PNG 파일로 저장하고 있습니다.");

            float progress = entries.Count == 0
                ? 1f
                : Mathf.Clamp01(finishedCount / (float)entries.Count);

            Rect progressRect = new Rect(0f, 38f, inRect.width, 24f);
            Widgets.DrawBoxSolid(progressRect, new Color(0.08f, 0.08f, 0.08f, 1f));
            Widgets.DrawBoxSolid(
                new Rect(progressRect.x, progressRect.y, progressRect.width * progress, progressRect.height),
                new Color(0.58f, 0.46f, 0.26f, 1f));
            Widgets.DrawBox(progressRect, 1);

            Widgets.Label(
                new Rect(0f, 70f, inRect.width, 26f),
                string.Format("{0} / {1}", finishedCount, entries.Count));

            if (!string.IsNullOrEmpty(currentTextureName))
            {
                GUI.color = new Color(0.78f, 0.78f, 0.78f, 1f);
                Widgets.Label(
                    new Rect(0f, 98f, inRect.width, 42f),
                    currentTextureName);
                GUI.color = Color.white;
            }

            if (completed)
            {
                Widgets.Label(
                    new Rect(0f, 142f, inRect.width, 26f),
                    string.Format("성공 {0}개   실패 {1}개", successCount, failureCount));

                if (errors.Count > 0)
                {
                    Text.Font = GameFont.Tiny;
                    int visibleErrors = Math.Min(3, errors.Count);
                    for (int index = 0; index < visibleErrors; index++)
                    {
                        Widgets.Label(
                            new Rect(0f, 170f + index * 18f, inRect.width, 18f),
                            errors[index]);
                    }
                }

                Rect closeRect = new Rect(inRect.width - 112f, inRect.height - 36f, 112f, 32f);
                if (Widgets.ButtonText(closeRect, "닫기"))
                {
                    Close(true);
                }
            }
            else
            {
                Text.Font = GameFont.Tiny;
                Widgets.Label(
                    new Rect(0f, 150f, inRect.width, 24f),
                    "저장 위치: " + outputFolder);
            }
        }

        private void ExportNextTexture()
        {
            if (finishedCount >= entries.Count)
            {
                completed = true;
                return;
            }

            TextureEntry entry = entries[finishedCount];
            currentTextureName = entry.DisplayName;

            try
            {
                ExportTexture(entry, outputFolder);
                successCount++;
            }
            catch (Exception ex)
            {
                failureCount++;
                string message = entry.DisplayName + ": " + ex.Message;
                if (errors.Count < 20)
                {
                    errors.Add(message);
                }

                Log.Warning("[RimWorldDebugTools] PNG export failed: " + message);
            }

            finishedCount++;
            if (finishedCount >= entries.Count)
            {
                completed = true;
            }
        }

        private static void ExportTexture(TextureEntry entry, string rootFolder)
        {
            Texture2D source = entry.Texture;
            if (source == null)
            {
                throw new InvalidOperationException("텍스처를 로드할 수 없습니다.");
            }

            byte[] pngData = EncodeTextureToPng(source);
            if (pngData == null || pngData.Length == 0)
            {
                throw new InvalidOperationException("PNG 인코딩 결과가 비어 있습니다.");
            }

            string sourceFolder = SanitizeSegment(
                string.IsNullOrWhiteSpace(entry.PackageId) ? entry.SourceName : entry.PackageId);

            string relativePath = SanitizeRelativePath(entry.RelativePath);
            if (string.IsNullOrWhiteSpace(relativePath))
            {
                relativePath = SanitizeSegment(entry.DisplayName) + ".png";
            }
            else
            {
                relativePath = Path.ChangeExtension(relativePath, ".png");
            }

            string destination = Path.Combine(rootFolder, sourceFolder, relativePath);
            string destinationDirectory = Path.GetDirectoryName(destination);
            if (!string.IsNullOrEmpty(destinationDirectory))
            {
                Directory.CreateDirectory(destinationDirectory);
            }

            File.WriteAllBytes(destination, pngData);
        }

        private static byte[] EncodeTextureToPng(Texture2D source)
        {
            if (source.width <= 0 || source.height <= 0)
            {
                throw new InvalidOperationException("텍스처 크기가 유효하지 않습니다.");
            }

            RenderTexture temporary = null;
            Texture2D readableTexture = null;
            RenderTexture previousActive = RenderTexture.active;

            try
            {
                temporary = RenderTexture.GetTemporary(
                    source.width,
                    source.height,
                    0,
                    RenderTextureFormat.ARGB32);

                Graphics.Blit(source, temporary);
                RenderTexture.active = temporary;

                readableTexture = new Texture2D(
                    source.width,
                    source.height,
                    TextureFormat.RGBA32,
                    false);

                readableTexture.ReadPixels(
                    new Rect(0f, 0f, source.width, source.height),
                    0,
                    0,
                    false);

                readableTexture.Apply(false, false);
                return readableTexture.EncodeToPNG();
            }
            finally
            {
                RenderTexture.active = previousActive;

                if (temporary != null)
                {
                    RenderTexture.ReleaseTemporary(temporary);
                }

                if (readableTexture != null)
                {
                    UnityEngine.Object.Destroy(readableTexture);
                }
            }
        }

        private static string SanitizeRelativePath(string path)
        {
            if (string.IsNullOrWhiteSpace(path))
            {
                return string.Empty;
            }

            string[] rawSegments = path.Replace('\\', '/').Split('/');
            List<string> safeSegments = new List<string>();

            foreach (string segment in rawSegments)
            {
                if (string.IsNullOrWhiteSpace(segment) || segment == "." || segment == "..")
                {
                    continue;
                }

                safeSegments.Add(SanitizeSegment(segment));
            }

            return safeSegments.Count == 0
                ? string.Empty
                : Path.Combine(safeSegments.ToArray());
        }

        private static string SanitizeSegment(string value)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                return "Texture";
            }

            char[] invalid = Path.GetInvalidFileNameChars();
            char[] characters = value.ToCharArray();

            for (int index = 0; index < characters.Length; index++)
            {
                char character = characters[index];
                if (Array.IndexOf(invalid, character) >= 0 ||
                    character == '<' || character == '>' || character == ':' ||
                    character == '"' || character == '/' || character == '\\' ||
                    character == '|' || character == '?' || character == '*')
                {
                    characters[index] = '_';
                }
            }

            string result = new string(characters).Trim().TrimEnd('.');
            return string.IsNullOrWhiteSpace(result) ? "Texture" : result;
        }
    }
}
