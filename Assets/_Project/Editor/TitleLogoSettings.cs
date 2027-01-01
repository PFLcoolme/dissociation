using UnityEditor;
using UnityEngine;

namespace Dissociation.Editor
{
    /// <summary>
    /// 标题字标导入设置：保持透明、关闭 Mipmap、不压缩，避免细线发虚。
    /// </summary>
    public sealed class TitleLogoSettings : AssetPostprocessor
    {
        private void OnPreprocessTexture()
        {
            if (!assetPath.EndsWith("/Resources/Art/title_logo.png"))
            {
                return;
            }

            TextureImporter importer = (TextureImporter)assetImporter;
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = false;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
        }
    }
}
