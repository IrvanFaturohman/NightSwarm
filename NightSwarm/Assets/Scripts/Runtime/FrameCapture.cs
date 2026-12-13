using System.Collections;
using System.Diagnostics;
using System.IO;
using Unity.Collections;
using UnityEngine;

namespace NightSwarm
{
    /// <summary>
    /// Perekam footage untuk video tutorial (hanya aktif dengan argumen command line):
    ///   NightSwarm.app/Contents/MacOS/Night\ Swarm -capture out/gameplay -captureSeconds 420 -autopilot
    ///       -ffmpeg /opt/homebrew/bin/ffmpeg -screen-width 1280 -screen-height 720
    /// Time.captureFramerate membuat game berjalan tepat 30 fps "waktu game" walau render lambat,
    /// frame dikirim mentah ke ffmpeg (stdin) dan audio direkam offline lewat AudioRenderer -> WAV.
    /// Hasil: out/gameplay.mp4 (video) + out/gameplay.wav (audio), digabung belakangan.
    /// </summary>
    public class FrameCapture : MonoBehaviour
    {
        string outBase, ffmpegPath = "ffmpeg";
        float seconds = 60f;
        int fps = 30;
        Process ff;
        Stream ffIn;
        BinaryWriter wav;
        long wavSamples;
        int frames;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            var args = System.Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length; i++)
                if (args[i] == "-capture")
                {
                    var go = new GameObject("FrameCapture");
                    DontDestroyOnLoad(go);
                    go.AddComponent<FrameCapture>();
                }
        }

        void Awake()
        {
            var args = System.Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length - 1; i++)
            {
                if (args[i] == "-capture") outBase = args[i + 1];
                if (args[i] == "-captureSeconds") seconds = float.Parse(args[i + 1], System.Globalization.CultureInfo.InvariantCulture);
                if (args[i] == "-ffmpeg") ffmpegPath = args[i + 1];
                if (args[i] == "-fps") fps = int.Parse(args[i + 1]);
            }
            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(outBase)));
            Time.captureFramerate = fps;
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = -1;
            StartCoroutine(Run());
        }

        IEnumerator Run()
        {
            yield return new WaitForEndOfFrame();
            int w = Screen.width, h = Screen.height;
            var psi = new ProcessStartInfo(ffmpegPath,
                $"-y -v error -f rawvideo -pix_fmt rgba -s {w}x{h} -r {fps} -i - -vf vflip -c:v libx264 -preset veryfast -crf 17 -pix_fmt yuv420p \"{outBase}.mp4\"")
            { UseShellExecute = false, RedirectStandardInput = true, CreateNoWindow = true };
            ff = Process.Start(psi);
            ffIn = ff.StandardInput.BaseStream;

            int channels = AudioSettings.speakerMode == AudioSpeakerMode.Mono ? 1 : 2;
            int rate = AudioSettings.outputSampleRate;
            wav = new BinaryWriter(File.Create(outBase + ".wav"));
            WriteWavHeader(wav, rate, channels, 0);
            AudioRenderer.Start();
            UnityEngine.Debug.Log($"[Capture] {w}x{h}@{fps} audio {rate}Hz x{channels} -> {outBase}");

            int total = Mathf.RoundToInt(seconds * fps);
            while (frames < total)
            {
                yield return new WaitForEndOfFrame();
                var tex = ScreenCapture.CaptureScreenshotAsTexture();
                var raw = tex.GetRawTextureData<byte>();
                var bytes = raw.ToArray();
                ffIn.Write(bytes, 0, bytes.Length);
                Destroy(tex);

                int n = AudioRenderer.GetSampleCountForCaptureFrame();
                if (n > 0)
                {
                    using (var buf = new NativeArray<float>(n * channels, Allocator.Temp))
                    {
                        AudioRenderer.Render(buf);
                        for (int i = 0; i < buf.Length; i++)
                            wav.Write((short)Mathf.Clamp(buf[i] * 32767f, -32768f, 32767f));
                        wavSamples += buf.Length;
                    }
                }
                frames++;
                if (frames % (fps * 10) == 0) UnityEngine.Debug.Log($"[Capture] {frames / fps}s");
            }

            AudioRenderer.Stop();
            wav.Seek(0, SeekOrigin.Begin);
            WriteWavHeader(wav, rate, channels, wavSamples);
            wav.Close();
            ffIn.Close();
            ff.WaitForExit();
            UnityEngine.Debug.Log("[Capture] selesai: " + frames + " frame");
            Application.Quit();
        }

        static void WriteWavHeader(BinaryWriter w, int rate, int ch, long samples)
        {
            long dataBytes = samples * 2;
            w.Write(System.Text.Encoding.ASCII.GetBytes("RIFF"));
            w.Write((int)(36 + dataBytes));
            w.Write(System.Text.Encoding.ASCII.GetBytes("WAVEfmt "));
            w.Write(16); w.Write((short)1); w.Write((short)ch); w.Write(rate);
            w.Write(rate * ch * 2); w.Write((short)(ch * 2)); w.Write((short)16);
            w.Write(System.Text.Encoding.ASCII.GetBytes("data"));
            w.Write((int)dataBytes);
        }
    }
}
