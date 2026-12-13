using UnityEditor;
using UnityEngine;

namespace NightSwarm.EditorTools
{
    /// <summary>
    /// Pengaturan import otomatis untuk aset hasil AI:
    ///  - Sprite pixel art: filter Point, tanpa kompresi, 32 PPU, mesh FullRect.
    ///  - Tile tanah: wrap Repeat (untuk SpriteRenderer mode Tiled).
    ///  - Key art UI: bilinear (ilustrasi besar, bukan pixel art 1:1).
    ///  - Audio: SFX pendek Decompress On Load, musik/ambience/voice Vorbis streaming.
    /// </summary>
    public class NightSwarmImporter : AssetPostprocessor
    {
        void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith("Assets/Resources/Art/")) return;
            var ti = (TextureImporter)assetImporter;
            bool keyArt = assetPath.Contains("/UI/");
            ti.textureType = keyArt ? TextureImporterType.Default : TextureImporterType.Sprite;
            ti.spriteImportMode = SpriteImportMode.Single;
            ti.mipmapEnabled = false;
            ti.alphaIsTransparency = true;
            ti.filterMode = keyArt ? FilterMode.Bilinear : FilterMode.Point;
            ti.textureCompression = keyArt ? TextureImporterCompression.CompressedHQ : TextureImporterCompression.Uncompressed;
            ti.npotScale = TextureImporterNPOTScale.None;
            if (keyArt) return;

            ti.spritePixelsPerUnit = 32;
            var settings = new TextureImporterSettings();
            ti.ReadTextureSettings(settings);
            settings.spriteMeshType = SpriteMeshType.FullRect;
            settings.spriteAlignment = (int)SpriteAlignment.Center;
            settings.spriteExtrude = 0;
            settings.spriteGenerateFallbackPhysicsShape = false;
            settings.wrapMode = assetPath.Contains("/Tiles/") ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
            ti.SetTextureSettings(settings);
        }

        void OnPreprocessAudio()
        {
            if (!assetPath.StartsWith("Assets/Resources/Audio/")) return;
            var ai = (AudioImporter)assetImporter;
            var s = ai.defaultSampleSettings;
            bool sfx = assetPath.Contains("/SFX/");
            s.loadType = sfx ? AudioClipLoadType.DecompressOnLoad : AudioClipLoadType.CompressedInMemory;
            s.compressionFormat = AudioCompressionFormat.Vorbis;
            s.quality = sfx ? 0.7f : 0.6f;
            s.preloadAudioData = true;
            ai.defaultSampleSettings = s;
            ai.forceToMono = sfx;
            ai.loadInBackground = !sfx;
        }
    }
}
