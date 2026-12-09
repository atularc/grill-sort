using System.Collections;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEngine;

namespace GrillSort.EditorTools
{
    /// <summary>
    /// Raw gameplay videos for iKame's creative team (Aaron, Slack 2026-12-09: "a few raw gameplay videos"). In Play mode
    /// at the Game view's resolution: loads a level, plays it with solver moves at a human pace (pick up, short pause,
    /// drop, wait for the board to settle), lets the win screen play, and writes every frame at a fixed 30 fps
    /// (Time.captureFramerate) as JPGs to Build/Creative/Frames/L&lt;n&gt;/. Tools/ArtPipeline-free: ffmpeg turns them into
    /// mp4s afterwards (the frames come out sRGB-encoded twice in this linear project; the ffmpeg step decodes it).
    /// The placeholder ad banner and the tutorial hand are hidden.
    /// </summary>
    public static class CreativeCapture
    {
        const BindingFlags F = BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance;
        public static bool Running;
        public static string Log = "";

        public static void Record(int level, int fps = 30)
        {
            var gc = Object.FindFirstObjectByType<GameController>();
            Running = true;
            gc.ui.StartCoroutine(Run(gc, level, fps));   // on the UI object: LoadLevel's StopAllCoroutines can't end it
        }

        static T Get<T>(object o, string name) => (T)o.GetType().GetField(name, F).GetValue(o);
        static bool Prop(object o, string name) => (bool)o.GetType().GetProperty(name, F).GetValue(o);

        static IEnumerator Run(GameController gc, int level, int fps)
        {
            var t = typeof(GameController);
            t.GetMethod("LoadLevel", F).Invoke(gc, new object[] { level });
            t.GetMethod("SetAdsOff", F)?.Invoke(gc, new object[] { true });
            if (gc.ui.handLayer != null) gc.ui.handLayer.gameObject.SetActive(false);
            string dir = $"Build/Creative/Frames/L{level}";
            if (Directory.Exists(dir)) Directory.Delete(dir, true);
            Directory.CreateDirectory(dir);
            Time.captureFramerate = fps;
            int frame = 0;
            bool recording = true;
            gc.ui.StartCoroutine(Grab(dir, () => recording, () => frame++));

            var tap = t.GetMethod("OnGrillTap", F);
            var next = t.GetMethod("SmartNext", F);
            float Wait(float s) => s;
            yield return new WaitForSeconds(1.6f);   // the level's intro
            int moves = 0;
            while (!Get<bool>(gc, "_won") && moves < 300)
            {
                while (Prop(gc, "Settling") || (bool)t.GetMethod("AnyPopupOpen", F).Invoke(gc, null))
                {
                    if (Get<bool>(gc, "_won")) break;
                    yield return null;
                }
                if (Get<bool>(gc, "_won")) break;
                if (gc.ui.handLayer != null) gc.ui.handLayer.gameObject.SetActive(false);
                var args = new object[] { Get<Board>(gc, "_board"), gc.moveRule, false };
                var mv = (Move?)next.Invoke(gc, args);
                if (!mv.HasValue) { Log += $"L{level}: no move found\n"; break; }
                var m = mv.Value;
                tap.Invoke(gc, new object[] { m.From, m.Index });
                yield return new WaitForSeconds(Wait(.45f));
                tap.Invoke(gc, new object[] { m.To, 0 });
                moves++;
                yield return new WaitForSeconds(Wait(.55f));
            }
            yield return new WaitForSeconds(5.5f);   // the serve of the last order + the Well Done screen
            recording = false;
            yield return null;
            Time.captureFramerate = 0;
            Log += $"L{level}: {moves} moves, {frame} frames ({frame / (float)fps:F1} s)\n";
            Running = false;
        }

        static IEnumerator Grab(string dir, System.Func<bool> on, System.Func<int> nextIndex)
        {
            var eof = new WaitForEndOfFrame();
            while (on())
            {
                yield return eof;
                var tex = ScreenCapture.CaptureScreenshotAsTexture();
                File.WriteAllBytes($"{dir}/f{nextIndex():D5}.jpg", tex.EncodeToJPG(95));
                Object.Destroy(tex);
            }
        }
    }
}
