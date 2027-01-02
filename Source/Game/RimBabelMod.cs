using System.Collections.Generic;
using System.Linq;
using LudeonTK;
using RimBabel.Core;
using RimWorld;
using UnityEngine;
using Verse;

namespace RimBabel.Game
{
    /// <summary>
    /// Entry point of the mod. Its settings are Mod options -> RimBabel; the optional MainButtons shortcut
    /// (hidden by default) opens the same dialog.
    /// </summary>
    public class RimBabelMod : Mod
    {
        public static RimBabelMod Instance { get; private set; }
        public static RimBabelSettings Settings { get; private set; }

        public RimBabelMod(ModContentPack content) : base(content)
        {
            Instance = this;
            Settings = GetSettings<RimBabelSettings>();
        }

        // The mod's name, a proper name that is the same in every language.
        public override string SettingsCategory() { return "RimBabel"; }

        public override void DoSettingsWindowContents(Rect inRect)
        {
            SettingsPage.Draw(inRect, Settings);
        }
    }

    /// <summary>Optional shortcut to the same native dialog Mod options opens. Hidden by default: a customization mod such as RIMMSQOL may reveal it.</summary>
    public class MainButtonWorker_Settings : MainButtonWorker
    {
        public override void Activate()
        {
            Find.WindowStack.Add(new Dialog_ModSettings(RimBabelMod.Instance));
        }
    }

    /// <summary>
    /// Developer-menu entry that runs the extractor without a window: pick a loaded mod, get its translation
    /// package for the target language. Developer tooling, not player-facing text.
    /// </summary>
    public static class DevActions
    {
        [DebugAction("RimBabel", "Write a translation package for a mod...", allowedGameStates = AllowedGameStates.Entry | AllowedGameStates.Playing)]
        private static void WritePackage()
        {
            string language = SettingsPage.TargetLanguage(RimBabelMod.Settings);
            var options = new List<DebugMenuOption>();
            foreach (ModContentPack mod in LoadedModManager.RunningModsListForReading.Where(m => !m.IsCoreMod && !m.IsOfficialMod))
            {
                ModContentPack captured = mod;
                options.Add(new DebugMenuOption(mod.Name, DebugMenuOptionMode.Action, () => WriteFor(captured, language)));
            }
            Find.WindowStack.Add(new Dialog_DebugOptionListLister(options));
        }

        [DebugAction("RimBabel", "Translate a mod with the chosen engine...", allowedGameStates = AllowedGameStates.Entry | AllowedGameStates.Playing)]
        private static void TranslateMod()
        {
            string language = SettingsPage.TargetLanguage(RimBabelMod.Settings);
            var options = new List<DebugMenuOption>();
            foreach (ModContentPack mod in LoadedModManager.RunningModsListForReading.Where(m => !m.IsCoreMod && !m.IsOfficialMod))
            {
                ModContentPack captured = mod;
                options.Add(new DebugMenuOption(mod.Name, DebugMenuOptionMode.Action, () => StartTranslation(captured, language)));
            }
            Find.WindowStack.Add(new Dialog_DebugOptionListLister(options));
        }

        [DebugAction("RimBabel", "Import an installed translation into a package...", allowedGameStates = AllowedGameStates.Entry | AllowedGameStates.Playing)]
        private static void ImportInstalledTranslation()
        {
            string language = SettingsPage.TargetLanguage(RimBabelMod.Settings);
            string author = AuthorName();
            var options = new List<DebugMenuOption>();
            foreach (ModContentPack mod in LoadedModManager.RunningModsListForReading.Where(m => !m.IsCoreMod && !m.IsOfficialMod))
            {
                ModContentPack captured = mod;
                if (PackageBuilder.InstalledPacks(captured, language).Count == 0) continue;
                options.Add(new DebugMenuOption(mod.Name, DebugMenuOptionMode.Action, () =>
                {
                    ImportReport r = PackageBuilder.ImportInstalled(captured, language, author);
                    Log.Message("[RimBabel] " + captured.Name + ": " + r.Imported + " texts imported from installed translations, " + r.Outdated + " written for another source (kept as drafts), "
                        + r.Kept + " already human work kept, " + r.Orphans.Count + " for texts the mod no longer has. The package cannot be published until the licence of each pack is checked.");
                }));
            }
            if (options.Count == 0) { Log.Message("[RimBabel] no mod has an installed " + language + " translation next to it."); return; }
            Find.WindowStack.Add(new Dialog_DebugOptionListLister(options));
        }

        [DebugAction("RimBabel", "Rebuild the one translation mod of the language", allowedGameStates = AllowedGameStates.Entry | AllowedGameStates.Playing)]
        private static void RebuildCombined()
        {
            string language = SettingsPage.TargetLanguage(RimBabelMod.Settings);
            PackageResult r = PackageBuilder.RebuildCombined(language, AuthorName());
            Log.Message("[RimBabel] " + language + " -> " + r.Root + ". " + (r.PublishBlockers.Count == 0
                ? "Nothing in the way of publication." : "Not publishable yet: " + string.Join(" ", r.PublishBlockers.ToArray())));
        }

        [DebugAction("RimBabel", "Take back the texts of one engine...", allowedGameStates = AllowedGameStates.Entry | AllowedGameStates.Playing)]
        private static void TakeBack()
        {
            string language = SettingsPage.TargetLanguage(RimBabelMod.Settings);
            string author = AuthorName();
            var options = new List<DebugMenuOption>();
            foreach (ModContentPack mod in LoadedModManager.RunningModsListForReading.Where(m => !m.IsCoreMod && !m.IsOfficialMod))
            {
                ModContentPack captured = mod;
                List<string> engines = PackageBuilder.EnginesIn(captured, language, author);
                if (engines.Count == 0) continue;
                options.Add(new DebugMenuOption(mod.Name, DebugMenuOptionMode.Action, () =>
                {
                    var inner = new List<DebugMenuOption>();
                    foreach (string engine in engines)
                    {
                        string name = engine;
                        inner.Add(new DebugMenuOption(name, DebugMenuOptionMode.Action, () =>
                            Log.Message("[RimBabel] " + captured.Name + ": " + PackageBuilder.Flush(captured, language, author, name) + " texts of " + name + " are untranslated again.")));
                    }
                    Find.WindowStack.Add(new Dialog_DebugOptionListLister(inner));
                }));
            }
            Find.WindowStack.Add(new Dialog_DebugOptionListLister(options));
        }

        private static volatile bool translating;

        /// <summary>The engine can take minutes: it runs off the main thread, one run at a time. The result reaches the screen through a small window opened here, on the main thread, which reads what the worker leaves; the log says the same. Public so a test can run it without the menu, like <see cref="WriteFor"/>.</summary>
        public static void StartTranslation(ModContentPack mod, string language)
        {
            if (translating)
            {
                Log.Warning("[RimBabel] a translation is already running.");
                Messages.Message("RimBabel.Translate.Busy".Translate(), MessageTypeDefOf.NeutralEvent, false);
                return;
            }
            RimBabelSettings settings = RimBabelMod.Settings;
            var problems = EngineFactory.Problems(settings.ToConfig());
            if (problems.Count > 0)
            {
                string joined = string.Join(", ", problems.ConvertAll(p => ("RimBabel.Settings.Problem." + p).Translate().Resolve()).ToArray());
                Log.Error("[RimBabel] the engine is not set up (" + string.Join(", ", problems.ConvertAll(p => p.ToString()).ToArray()) + "): see Mod options, RimBabel.");
                Messages.Message("RimBabel.Translate.NoEngine".Translate(joined), MessageTypeDefOf.NegativeEvent, false);
                return;
            }
            translating = true;
            string author = AuthorName();
            Log.Message("[RimBabel] translating " + mod.Name + " into " + language + "...");
            Dialog_TranslationStatus.Result = TranslationStatus.Start(mod.Name, language);
            // A window left open from the previous run shows the new one: both read the same Result.
            if (!Find.WindowStack.IsOpen<Dialog_TranslationStatus>()) Find.WindowStack.Add(new Dialog_TranslationStatus());
            PackageBuilder.TranslationJob job;
            try { job = PackageBuilder.Prepare(mod, language, author, settings, new WebHttp()); }
            catch (System.Exception ex)
            {
                translating = false;
                Log.Error("[RimBabel] the translation of " + mod.Name + " could not start: " + ex.Message);
                Dialog_TranslationStatus.Result = TranslationStatus.FromError(mod.Name, language, ex.Message);
                Messages.Message("RimBabel.Translate.CannotStart".Translate(mod.Name, ex.Message), MessageTypeDefOf.NegativeEvent, false);
                return;
            }
            System.Threading.ThreadPool.QueueUserWorkItem(_ =>
            {
                try
                {
                    PackageBuilder.TranslationOutcome o = job.Run();
                    Log.Message("[RimBabel] " + mod.Name + " -> " + o.Package.Root + ": " + o.Report.Translated + " translated by " + o.EngineName + ", "
                        + o.Report.Failed + " refused or failed, " + o.Report.Blacklisted + " blacklisted" + (o.Report.Aborted ? ", STOPPED: " + string.Join(" ", o.Report.Failures.ToArray()) : ".")
                        + (o.Package.PublishBlockers.Count == 0 ? " Nothing in the way of publication." : " Not publishable yet: " + string.Join(" ", o.Package.PublishBlockers.ToArray())));
                    Dialog_TranslationStatus.Result = TranslationStatus.FromOutcome(mod.Name, language, o);
                }
                catch (System.Exception ex)
                {
                    Log.Error("[RimBabel] the translation of " + mod.Name + " failed: " + ex.Message);
                    Dialog_TranslationStatus.Result = TranslationStatus.FromError(mod.Name, language, ex.Message);
                }
                finally { translating = false; }
            });
        }

        private static string AuthorName()
        {
            return RimBabelMod.Settings != null && !string.IsNullOrWhiteSpace(RimBabelMod.Settings.author) ? RimBabelMod.Settings.author : "RimBabel user";
        }

        /// <summary>What the menu entry does once a mod is picked. Public so a test can run it without the menu.</summary>
        public static PackageResult WriteFor(ModContentPack mod, string language)
        {
            string author = RimBabelMod.Settings != null && !string.IsNullOrWhiteSpace(RimBabelMod.Settings.author)
                ? RimBabelMod.Settings.author : "RimBabel user";
            var clock = System.Diagnostics.Stopwatch.StartNew();
            PackageResult r = PackageBuilder.Build(mod, language, author);
            clock.Stop();
            Log.Message("[RimBabel] " + mod.Name + " -> " + r.Root + " (version " + r.Version + "): "
                + r.Merge.New.Count + " new, " + r.Merge.Changed.Count + " changed, " + r.Merge.Removed.Count
                + " removed, " + r.Merge.Unchanged + " unchanged, in " + clock.ElapsedMilliseconds + " ms. " + (r.PublishBlockers.Count == 0
                    ? "Nothing in the way of publication."
                    : "Not publishable yet: " + string.Join(" ", r.PublishBlockers.ToArray())));
            return r;
        }
    }
}
