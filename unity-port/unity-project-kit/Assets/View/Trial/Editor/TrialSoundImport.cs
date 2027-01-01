// How the recorded sounds are imported: the music streams from disk, the short sounds stand ready in memory.
using UnityEditor;
using UnityEngine;

namespace Trial.Tools
{
    internal sealed class TrialSoundImport : AssetPostprocessor
    {
        private void OnPreprocessAudio()
        {
            if (!assetPath.StartsWith("Assets/Resources/Trial/Sound/", System.StringComparison.Ordinal)) return;
            var importer = (AudioImporter)assetImporter;
            bool music = System.IO.Path.GetFileName(assetPath).StartsWith("bgm_", System.StringComparison.Ordinal);
            AudioImporterSampleSettings s = importer.defaultSampleSettings;
            s.loadType = music ? AudioClipLoadType.Streaming : AudioClipLoadType.DecompressOnLoad;
            s.compressionFormat = AudioCompressionFormat.Vorbis;
            s.quality = 0.8f;
            s.preloadAudioData = !music;
            importer.defaultSampleSettings = s;
        }
    }
}
