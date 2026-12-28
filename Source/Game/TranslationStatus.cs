using RimBabel.Core;

using UnityEngine;

using Verse;

namespace RimBabel.Game
{
    /// <summary>
    /// What a translation leaves for the screen. Immutable; the worker thread only ever assigns the whole object to
    /// <see cref="Dialog_TranslationStatus.Result"/>, and the window reads it when it draws: no Translate, no Messages,
    /// no Find on the worker thread.
    /// </summary>
    public sealed class TranslationStatus
    {
        public readonly bool Running;
        public readonly TranslationVerdict Verdict;
        public readonly string Mod, Language, Root, Failure;
        public readonly int Translated, Failed, Blacklisted;

        private TranslationStatus(bool running, TranslationVerdict verdict, string mod, string language, string root, int translated, int failed, int blacklisted, string failure)
        {
            Running = running; Verdict = verdict; Mod = mod; Language = language; Root = root;
            Translated = translated; Failed = failed; Blacklisted = blacklisted; Failure = failure;
        }

        public static TranslationStatus Start(string mod, string language)
        {
            return new TranslationStatus(true, TranslationVerdict.Done, mod, language, null, 0, 0, 0, null);
        }

        public static TranslationStatus FromOutcome(string mod, string language, PackageBuilder.TranslationOutcome o)
        {
            return new TranslationStatus(false, TranslationVerdicts.Of(o.Report, null), mod, language, o.Package.Root,
                o.Report.Translated, o.Report.Failed, o.Report.Blacklisted,
                o.Report.Aborted && o.Report.Failures.Count > 0 ? string.Join(" ", o.Report.Failures.ToArray()) : null);
        }

        public static TranslationStatus FromError(string mod, string language, string failure)
        {
            return new TranslationStatus(false, TranslationVerdicts.Of(null, new System.Exception(failure)), mod, language, null, 0, 0, 0, failure);
        }
    }

    /// <summary>
    /// The small window opened on the main thread when a translation starts. It reads the status when it draws:
    /// running, then the result, which stays until the window is closed (the log keeps it either way).
    /// It does not pause the game and does not block the camera.
    /// </summary>
    public class Dialog_TranslationStatus : Window
    {
        /// <summary>Written once by the worker thread, read by the window on the main thread.</summary>
        public static volatile TranslationStatus Result;

        public Dialog_TranslationStatus()
        {
            doCloseX = true;
            closeOnClickedOutside = false;
            absorbInputAroundWindow = false;
            preventCameraMotion = false;
            forcePause = false;
            draggable = true;
        }

        public override Vector2 InitialSize { get { return new Vector2(480f, 170f); } }

        public override void DoWindowContents(Rect inRect)
        {
            TranslationStatus r = Result;
            var l = new Listing_Standard();
            l.Begin(inRect);
            Text.Font = GameFont.Medium;
            l.Label("RimBabel.Translate.WindowTitle".Translate());
            Text.Font = GameFont.Small;
            l.Gap(4f);
            if (r == null || r.Running)
            {
                string mod = r != null ? r.Mod : "";
                string language = r != null ? r.Language : "";
                l.Label("RimBabel.Translate.Start".Translate(mod, language));
                l.Label("RimBabel.Translate.WindowRunning".Translate());
            }
            else if (r.Verdict == TranslationVerdict.Stopped)
            {
                l.Label("RimBabel.Translate.Stopped".Translate(r.Mod, r.Language, r.Translated, r.Root, r.Failure ?? ""));
            }
            else if (r.Verdict == TranslationVerdict.Failed)
            {
                l.Label("RimBabel.Translate.Failed".Translate(r.Mod, r.Failure ?? ""));
            }
            else
            {
                l.Label("RimBabel.Translate.Done".Translate(r.Mod, r.Language, r.Translated, r.Root, r.Failed, r.Blacklisted));
            }
            l.End();
        }
    }
}
