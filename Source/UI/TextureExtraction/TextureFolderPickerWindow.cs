using System;
using System.IO;
using UnityEngine;
using Verse;

namespace Lilly.RimWorldDebugTools.UI.TextureExtraction
{
    /// <summary>
    /// In-game folder browser. This avoids adding a Windows-only Forms dependency
    /// to a RimWorld mod and works on every platform supported by the game.
    /// </summary>
    public sealed class TextureFolderPickerWindow : Window
    {
        private readonly Action<string> onSelected;
        private string currentPath;
        private string pathInput;
        private string errorText;
        private string[] directories = Array.Empty<string>();
        private Vector2 scrollPosition;

        public override Vector2 InitialSize => new Vector2(760f, 590f);

        public TextureFolderPickerWindow(Action<string> onSelected)
        {
            this.onSelected = onSelected;
            currentPath = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
            if (string.IsNullOrWhiteSpace(currentPath) || !Directory.Exists(currentPath))
            {
                currentPath = Environment.CurrentDirectory;
            }

            pathInput = currentPath;
            optionalTitle = "PNG 추출 폴더 선택";
            doCloseX = true;
            doCloseButton = false;
            closeOnCancel = true;
            closeOnClickedOutside = false;
            absorbInputAroundWindow = true;
            preventCameraMotion = true;
            forcePause = false;
            RefreshDirectories();
        }

        public override void DoWindowContents(Rect inRect)
        {
            const float rowHeight = 30f;
            const float footerHeight = 42f;

            Text.Font = GameFont.Small;
            Widgets.Label(new Rect(0f, 0f, inRect.width, 24f), "저장할 폴더를 선택하세요.");

            Rect pathRect = new Rect(0f, 28f, inRect.width - 180f, 30f);
            pathInput = Widgets.TextField(pathRect, pathInput);

            Rect goRect = new Rect(pathRect.xMax + 6f, 28f, 68f, 30f);
            Rect upRect = new Rect(goRect.xMax + 6f, 28f, 100f, 30f);

            if (Widgets.ButtonText(goRect, "이동"))
            {
                Navigate(pathInput);
            }

            if (Widgets.ButtonText(upRect, "상위 폴더"))
            {
                NavigateToParent();
            }

            Rect currentRect = new Rect(0f, 64f, inRect.width, 24f);
            GUI.color = new Color(0.78f, 0.78f, 0.78f, 1f);
            Widgets.Label(currentRect, currentPath);
            GUI.color = Color.white;

            Rect listRect = new Rect(
                0f,
                92f,
                inRect.width,
                inRect.height - 92f - footerHeight);

            float listHeight = Math.Max(listRect.height, directories.Length * rowHeight);
            Rect viewRect = new Rect(0f, 0f, listRect.width - 20f, listHeight);

            Widgets.BeginScrollView(listRect, ref scrollPosition, viewRect, true);
            try
            {
                if (directories.Length == 0)
                {
                    Widgets.Label(new Rect(8f, 8f, viewRect.width - 16f, 26f), "하위 폴더가 없습니다.");
                }
                else
                {
                    for (int index = 0; index < directories.Length; index++)
                    {
                        string directory = directories[index];
                        string trimmed = directory.TrimEnd(
                            Path.DirectorySeparatorChar,
                            Path.AltDirectorySeparatorChar);
                        string label = Path.GetFileName(trimmed);
                        if (string.IsNullOrEmpty(label))
                        {
                            label = directory;
                        }

                        Rect rowRect = new Rect(2f, index * rowHeight, viewRect.width - 4f, rowHeight - 2f);
                        if (Widgets.ButtonText(rowRect, ">  " + label))
                        {
                            Navigate(directory);
                        }
                    }
                }
            }
            finally
            {
                Widgets.EndScrollView();
            }

            Rect footerRect = new Rect(
                0f,
                inRect.height - footerHeight,
                inRect.width,
                footerHeight);

            if (!string.IsNullOrEmpty(errorText))
            {
                GUI.color = new Color(1f, 0.55f, 0.45f, 1f);
                Widgets.Label(
                    new Rect(0f, footerRect.y + 2f, footerRect.width - 330f, 30f),
                    errorText);
                GUI.color = Color.white;
            }

            Rect refreshRect = new Rect(0f, footerRect.y + 5f, 100f, 32f);
            Rect cancelRect = new Rect(footerRect.xMax - 220f, footerRect.y + 5f, 100f, 32f);
            Rect selectRect = new Rect(footerRect.xMax - 112f, footerRect.y + 5f, 112f, 32f);

            if (Widgets.ButtonText(refreshRect, "새로고침"))
            {
                RefreshDirectories();
            }

            if (Widgets.ButtonText(cancelRect, "취소"))
            {
                Close(true);
            }

            if (Widgets.ButtonText(selectRect, "이 폴더 선택"))
            {
                SelectCurrentFolder();
            }
        }

        private void NavigateToParent()
        {
            try
            {
                DirectoryInfo parent = Directory.GetParent(currentPath);
                if (parent != null)
                {
                    Navigate(parent.FullName);
                }
                else
                {
                    string[] roots = Directory.GetLogicalDrives();
                    directories = roots ?? Array.Empty<string>();
                    scrollPosition = Vector2.zero;
                    errorText = null;
                }
            }
            catch (Exception ex)
            {
                errorText = ex.Message;
            }
        }

        private void Navigate(string path)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(path))
                {
                    errorText = "폴더 경로를 입력하세요.";
                    return;
                }

                string fullPath = Path.GetFullPath(path);
                if (!Directory.Exists(fullPath))
                {
                    errorText = "폴더가 존재하지 않습니다.";
                    return;
                }

                currentPath = fullPath;
                pathInput = fullPath;
                errorText = null;
                scrollPosition = Vector2.zero;
                RefreshDirectories();
            }
            catch (Exception ex)
            {
                errorText = ex.Message;
            }
        }

        private void RefreshDirectories()
        {
            try
            {
                directories = Directory.GetDirectories(currentPath);
                Array.Sort(directories, StringComparer.CurrentCultureIgnoreCase);
                errorText = null;
            }
            catch (Exception ex)
            {
                directories = Array.Empty<string>();
                errorText = ex.Message;
            }
        }

        private void SelectCurrentFolder()
        {
            if (!Directory.Exists(currentPath))
            {
                errorText = "선택한 폴더에 접근할 수 없습니다.";
                return;
            }

            Action<string> callback = onSelected;
            Close(true);
            callback?.Invoke(currentPath);
        }
    }
}
