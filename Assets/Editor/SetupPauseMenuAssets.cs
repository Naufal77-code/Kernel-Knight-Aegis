#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEngine;

namespace KernelKnight.Editor
{
    [InitializeOnLoad]
    public static class SetupPauseMenuAssets
    {
        private static readonly string[] PauseUiSpritePaths =
        {
            "Assets/Resources/UI/PauseButtonFrame.png",
            "Assets/Resources/UI/PausePanelFrame.png",
            "Assets/Resources/UI/OptionsPanelFrame.png",
            "Assets/Resources/UI/ControlsPanelFrame.png",
            "Assets/Resources/UI/PauseResumeButton.png",
            "Assets/Resources/UI/PauseOptionsButton.png",
            "Assets/Resources/UI/PauseControlsButton.png",
            "Assets/Resources/UI/PauseMainMenuButton.png",
            "Assets/Resources/UI/PauseBackButton.png"
        };

        static SetupPauseMenuAssets()
        {
            EditorApplication.delayCall += EnsurePauseSpriteImports;
        }

        private static void EnsurePauseSpriteImports()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || EditorApplication.isUpdating)
                return;

            foreach (string assetPath in PauseUiSpritePaths)
            {
                if (!File.Exists(assetPath))
                    continue;

                TextureImporter importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
                if (importer == null)
                    continue;

                bool needsReimport =
                    importer.textureType != TextureImporterType.Sprite ||
                    importer.spriteImportMode != SpriteImportMode.Single ||
                    !importer.alphaIsTransparency ||
                    importer.mipmapEnabled;

                if (!needsReimport)
                    continue;

                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.alphaIsTransparency = true;
                importer.mipmapEnabled = false;
                importer.filterMode = FilterMode.Bilinear;
                importer.maxTextureSize = 2048;
                importer.SaveAndReimport();
            }
        }
    }
}
#endif
