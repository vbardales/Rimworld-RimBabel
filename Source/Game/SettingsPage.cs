using System;
using System.Collections.Generic;
using System.Linq;
using RimBabel.Core;
using UnityEngine;
using Verse;

namespace RimBabel.Game
{
    /// <summary>
    /// The contents of Mod options -> RimBabel, drawn by <see cref="RimBabelMod"/>, and the same page the hidden
    /// MainButtons shortcut opens (it opens the native settings dialog of the mod, not a second window).
    /// </summary>
    public static class SettingsPage
    {
        private static Vector2 scroll;
        private static float viewHeight = 1400f;
        private static Vector2 dictionaryScroll, blacklistScroll;
        private static bool showKeys;

        // The engine test runs off the main thread: a service can take many seconds and the page must not freeze.
        private static volatile int testState;   // 0 none, 1 running, 2 worked, 3 failed
        private static volatile string testDetail = "";

        public static void Draw(Rect inRect, RimBabelSettings s)
        {
            var view = new Rect(0f, 0f, inRect.width - 20f, viewHeight);
            Widgets.BeginScrollView(inRect, ref scroll, view);
            var l = new Listing_Standard();
            // One column however tall the content: the listing starts a new column when a row passes the height it was given,
            // and that height is last pass's content height. A longer section (another engine) made the content outgrow it once,
            // the new column shrank the measured height, and every later pass drew everything off to the right.
            l.maxOneColumn = true;
            l.Begin(view);

            l.Label("RimBabel.Settings.Intro".Translate());
            l.Gap(4f);

            Guard("engine", () => DrawEngine(l, s));
            l.GapLine(10f);
            Guard("packages", () => DrawPackages(l, s));
            l.GapLine(10f);
            Guard("dictionary", () => DrawDictionary(l, s));
            l.GapLine(10f);
            Guard("blacklist", () => DrawBlacklist(l, s));
            l.GapLine(10f);

            Rect reset = l.GetRect(30f);
            if (Widgets.ButtonText(reset.LeftPart(0.35f), "RimBabel.Settings.Reset".Translate()))
                s.ResetExceptKeys();
            TooltipHandler.TipRegion(reset.LeftPart(0.35f), "RimBabel.Settings.ResetDesc".Translate());
            l.Label("RimBabel.Settings.Applies".Translate());

            if (Event.current.type == EventType.Layout) viewHeight = l.CurHeight + 12f;
            l.End();
            Widgets.EndScrollView();
        }

        /// <summary>One failing section must not blank the whole page: an exception left the scroll view open, and the game drew nothing after the first line. The cause is logged once.</summary>
        private static void Guard(string section, Action draw)
        {
            try { draw(); }
            catch (Exception ex)
            {
                GUI.color = Color.white;
                Text.Font = GameFont.Small;
                Log.ErrorOnce("[RimBabel] The settings page failed in its " + section + " section: " + ex, 0x5E77 + section.GetHashCode());
            }
        }

        // ---- engine ----

        private static void DrawEngine(Listing_Standard l, RimBabelSettings s)
        {
            Text.Font = GameFont.Medium;
            l.Label("RimBabel.Settings.EngineHeader".Translate());
            Text.Font = GameFont.Small;
            l.Label("RimBabel.Settings.EngineDesc".Translate());


            if (l.RadioButton("RimBabel.Settings.EngineDeepL".Translate(), s.engine == EngineKind.DeepL)) s.engine = EngineKind.DeepL;
            if (l.RadioButton("RimBabel.Settings.EngineAnthropic".Translate(), s.engine == EngineKind.Anthropic)) s.engine = EngineKind.Anthropic;
            if (l.RadioButton("RimBabel.Settings.EngineOpenAi".Translate(), s.engine == EngineKind.OpenAiCompatible)) s.engine = EngineKind.OpenAiCompatible;
            if (l.RadioButton("RimBabel.Settings.EngineGoogle".Translate(), s.engine == EngineKind.GoogleCloud)) s.engine = EngineKind.GoogleCloud;
            if (l.RadioButton("RimBabel.Settings.EngineLibre".Translate(), s.engine == EngineKind.LibreTranslate)) s.engine = EngineKind.LibreTranslate;
            if (l.RadioButton("RimBabel.Settings.EngineMyMemory".Translate(), s.engine == EngineKind.MyMemory)) s.engine = EngineKind.MyMemory;
            if (l.RadioButton("RimBabel.Settings.EngineYandex".Translate(), s.engine == EngineKind.Yandex)) s.engine = EngineKind.Yandex;
            l.Gap(4f);

            switch (s.engine)
            {
                case EngineKind.DeepL:
                    s.deeplKey = KeyRow(l, s.deeplKey);
                    break;
                case EngineKind.Anthropic:
                    s.anthropicKey = KeyRow(l, s.anthropicKey);
                    s.anthropicModel = TextRow(l, "RimBabel.Settings.Model", "RimBabel.Settings.ModelDesc", s.anthropicModel);
                    break;
                case EngineKind.GoogleCloud:
                    s.googleKey = KeyRow(l, s.googleKey);
                    break;
                case EngineKind.LibreTranslate:
                    s.libreUrl = TextRow(l, "RimBabel.Settings.Url", "RimBabel.Settings.LibreUrlDesc", s.libreUrl);
                    s.libreKey = KeyRow(l, s.libreKey);
                    break;
                case EngineKind.MyMemory:
                    s.myMemoryEmail = TextRow(l, "RimBabel.Settings.Email", "RimBabel.Settings.EmailDesc", s.myMemoryEmail);
                    break;
                case EngineKind.Yandex:
                    s.yandexKey = KeyRow(l, s.yandexKey);
                    s.yandexFolder = TextRow(l, "RimBabel.Settings.Folder", "RimBabel.Settings.FolderDesc", s.yandexFolder);
                    break;
                default:
                    s.openAiUrl = TextRow(l, "RimBabel.Settings.Url", "RimBabel.Settings.UrlDesc", s.openAiUrl);
                    s.openAiModel = TextRow(l, "RimBabel.Settings.Model", "RimBabel.Settings.ModelDesc", s.openAiModel);
                    s.openAiKey = KeyRow(l, s.openAiKey);
                    Rect presetRow = l.GetRect(30f);
                    if (Widgets.ButtonText(presetRow.LeftPart(0.5f), "RimBabel.Settings.OllamaPreset".Translate()))
                    {
                        s.openAiUrl = EngineConfig.DefaultOpenAiUrl;
                        s.openAiModel = EngineConfig.DefaultOllamaModel;
                        s.openAiKey = "";
                    }
                    TooltipHandler.TipRegion(presetRow.LeftPart(0.5f), "RimBabel.Settings.OllamaPresetDesc".Translate());
                    Rect mistralButton = presetRow.RightPart(0.5f);
                    if (Widgets.ButtonText(mistralButton, "RimBabel.Settings.MistralPreset".Translate()))
                    {
                        ApplyMistralPreset(s);
                    }
                    TooltipHandler.TipRegion(mistralButton, "RimBabel.Settings.MistralPresetDesc".Translate());
                    break;
            }

            Rect batchRow = l.GetRect(28f);
            Widgets.Label(batchRow.LeftPart(0.5f), "RimBabel.Settings.Batch".Translate(s.batchSize));
            s.batchSize = Mathf.RoundToInt(Widgets.HorizontalSlider(batchRow.RightPart(0.5f), s.batchSize, 1f, 50f, middleAlignment: true));
            TooltipHandler.TipRegion(batchRow, "RimBabel.Settings.BatchDesc".Translate());

            s.timeoutSeconds = EngineConfig.ClampTimeout(s.timeoutSeconds);
            Rect timeoutRow = l.GetRect(28f);
            Widgets.Label(timeoutRow.LeftPart(0.5f), "RimBabel.Settings.Timeout".Translate(s.timeoutSeconds));
            // Rounded only when the slider moved: drawing the page must not change a value written by hand in the settings file.
            float timeout = Widgets.HorizontalSlider(timeoutRow.RightPart(0.5f), s.timeoutSeconds, EngineConfig.MinTimeoutSeconds, EngineConfig.MaxTimeoutSeconds, middleAlignment: true);
            if (Mathf.Abs(timeout - s.timeoutSeconds) > 0.5f) s.timeoutSeconds = EngineConfig.ClampTimeout(Mathf.RoundToInt(timeout / 30f) * 30);
            TooltipHandler.TipRegion(timeoutRow, "RimBabel.Settings.TimeoutDesc".Translate());

            foreach (EngineProblem p in EngineFactory.Problems(s.ToConfig()))
            {
                GUI.color = new Color(1f, 0.6f, 0.4f);
                l.Label(("RimBabel.Settings.Problem." + p).Translate());
                GUI.color = Color.white;
            }

            Rect testRow = l.GetRect(30f);
            bool running = testState == 1;
            if (Widgets.ButtonText(testRow.LeftPart(0.35f), "RimBabel.Settings.Test".Translate()) && !running)
                StartTest(s);
            TooltipHandler.TipRegion(testRow.LeftPart(0.35f), "RimBabel.Settings.TestDesc".Translate());
            string status = testState == 1 ? "RimBabel.Settings.TestRunning".Translate().Resolve()
                : testState == 2 ? "RimBabel.Settings.TestOk".Translate(testDetail).Resolve()
                : testState == 3 ? "RimBabel.Settings.TestFailed".Translate(testDetail).Resolve() : "";
            if (status.Length > 0) Widgets.Label(new Rect(testRow.x + testRow.width * 0.37f, testRow.y + 4f, testRow.width * 0.63f, 60f), status);
            l.Gap(testState >= 2 ? 34f : 0f);
        }

        private static string KeyRow(Listing_Standard l, string key)
        {
            Rect row = l.GetRect(30f);
            Widgets.Label(row.LeftPart(0.25f), "RimBabel.Settings.Key".Translate());
            Rect field = new Rect(row.x + row.width * 0.27f, row.y, row.width * 0.5f, row.height);
            TooltipHandler.TipRegion(row, "RimBabel.Settings.KeyDesc".Translate());

            // Shown in clear while empty, so a first key can be pasted; otherwise hidden unless asked for.
            if (showKeys || string.IsNullOrEmpty(key))
                key = Widgets.TextField(field, key ?? "");
            else
                Widgets.Label(new Rect(field.x + 4f, field.y + 3f, field.width, field.height), Mask(key));

            if (Widgets.ButtonText(new Rect(row.x + row.width * 0.79f, row.y, row.width * 0.21f, row.height),
                    (showKeys ? "RimBabel.Settings.KeyHide" : "RimBabel.Settings.KeyShow").Translate()))
                showKeys = !showKeys;
            return key;
        }

        /// <summary>The first and last characters only, never the whole key.</summary>
        public static string Mask(string key)
        {
            if (string.IsNullOrEmpty(key)) return "";
            if (key.Length <= 8) return new string('*', key.Length);
            return key.Substring(0, 3) + new string('*', Math.Min(key.Length - 6, 20)) + key.Substring(key.Length - 3);
        }

        private static string TextRow(Listing_Standard l, string labelKey, string tipKey, string value)
        {
            Rect row = l.GetRect(30f);
            Widgets.Label(row.LeftPart(0.25f), labelKey.Translate());
            string result = Widgets.TextField(new Rect(row.x + row.width * 0.27f, row.y, row.width * 0.73f, row.height), value ?? "");
            TooltipHandler.TipRegion(row, tipKey.Translate());
            return result;
        }

        /// <summary>The Mistral button: the address and the free-tier model. The key stays as the player typed it: Mistral needs one, and it is theirs.</summary>
        public static void ApplyMistralPreset(RimBabelSettings s)
        {
            s.openAiUrl = EngineConfig.MistralUrl;
            s.openAiModel = EngineConfig.MistralFreeModel;
        }

        /// <summary>What the page's test button does. Public so a Pickle scenario, which has no pointer to press the button with, can start the same test.</summary>
        public static void StartTest(RimBabelSettings s) { RunTest(s.ToConfig(), TargetLanguage(s)); }

        /// <summary>0 none, 1 running, 2 worked, 3 failed: the state the page shows next to the button.</summary>
        public static int TestState { get { return testState; } }

        /// <summary>The translated sample when the test worked, the reason when it failed.</summary>
        public static string TestDetail { get { return testDetail; } }

        private static void RunTest(EngineConfig config, string language)
        {
            testState = 1;
            testDetail = "";
            System.Threading.ThreadPool.QueueUserWorkItem(_ =>
            {
                try
                {
                    ITranslationEngine engine = EngineFactory.Create(config, new WebHttp());
                    const string sample = "Hello {0}, welcome to the colony.";
                    Protected p = Protector.Protect(sample, new KeyValuePair<string, string>[0]);
                    string[] answer = engine.Translate(new[] { p.Text }, PackageBuilder.SourceLanguage, language, new KeyValuePair<string, string>[0]);
                    Restored r = Protector.Restore(answer[0], p, sample);
                    testDetail = r.Ok ? r.Text : r.Reason;
                    testState = r.Ok ? 2 : 3;
                }
                catch (Exception ex)
                {
                    // The engines never put a key in a message.
                    testDetail = ex.Message;
                    testState = 3;
                }
            });
        }

        // ---- packages ----

        private static void DrawPackages(Listing_Standard l, RimBabelSettings s)
        {
            Text.Font = GameFont.Medium;
            l.Label("RimBabel.Settings.PackagesHeader".Translate());
            Text.Font = GameFont.Small;

            s.author = TextRow(l, "RimBabel.Settings.Author", "RimBabel.Settings.AuthorDesc", s.author);
            l.CheckboxLabeled("RimBabel.Settings.ReusePacks".Translate(), ref s.reuseInstalledPacks, "RimBabel.Settings.ReusePacksDesc".Translate());
            l.CheckboxLabeled("RimBabel.Settings.OneMod".Translate(), ref s.oneModPerLanguage, "RimBabel.Settings.OneModDesc".Translate());

            Rect sourceRow = l.GetRect(30f);
            Widgets.Label(sourceRow.LeftPart(0.25f), "RimBabel.Settings.SourceLanguage".Translate());
            Rect sourceButton = new Rect(sourceRow.x + sourceRow.width * 0.27f, sourceRow.y, sourceRow.width * 0.73f, sourceRow.height);
            if (Widgets.ButtonText(sourceButton, s.sourceLanguage))
            {
                var sourceOptions = new List<FloatMenuOption>();
                foreach (LoadedLanguage lang in LanguageDatabase.AllLoadedLanguages)
                {
                    string folder = lang.folderName;
                    sourceOptions.Add(new FloatMenuOption(lang.DisplayName + " (" + folder + ")", () => s.sourceLanguage = folder));
                }
                Find.WindowStack.Add(new FloatMenu(sourceOptions));
            }
            TooltipHandler.TipRegion(sourceRow, "RimBabel.Settings.SourceLanguageDesc".Translate());
            if (string.Equals(s.sourceLanguage, TargetLanguage(s), StringComparison.OrdinalIgnoreCase))
            {
                GUI.color = new Color(1f, 0.6f, 0.4f);
                l.Label("RimBabel.Settings.SameLanguage".Translate());
                GUI.color = Color.white;
            }

            Rect langRow = l.GetRect(30f);
            Widgets.Label(langRow.LeftPart(0.25f), "RimBabel.Settings.Language".Translate());
            string shown = string.IsNullOrEmpty(s.targetLanguage)
                ? "RimBabel.Settings.LanguageGame".Translate(LanguageDatabase.activeLanguage.folderName).Resolve()
                : s.targetLanguage;
            Rect langButton = new Rect(langRow.x + langRow.width * 0.27f, langRow.y, langRow.width * 0.73f, langRow.height);
            if (Widgets.ButtonText(langButton, shown))
            {
                var options = new List<FloatMenuOption>
                {
                    new FloatMenuOption("RimBabel.Settings.LanguageGame".Translate(LanguageDatabase.activeLanguage.folderName).Resolve(), () => s.targetLanguage = ""),
                };
                foreach (LoadedLanguage lang in LanguageDatabase.AllLoadedLanguages.Where(x => x.folderName != PackageBuilder.SourceLanguage))
                {
                    string folder = lang.folderName;
                    options.Add(new FloatMenuOption(lang.DisplayName + " (" + folder + ")", () => s.targetLanguage = folder));
                }
                Find.WindowStack.Add(new FloatMenu(options));
            }
            TooltipHandler.TipRegion(langRow, "RimBabel.Settings.LanguageDesc".Translate());

            s.outputFolder = TextRow(l, "RimBabel.Settings.Output", "RimBabel.Settings.OutputDesc", s.outputFolder);
            Rect openRow = l.GetRect(44f);
            Widgets.Label(new Rect(openRow.x, openRow.y, openRow.width * 0.7f, openRow.height),
                string.IsNullOrWhiteSpace(s.outputFolder) ? "RimBabel.Settings.OutputDefault".Translate(PackageBuilder.OutputRoot).Resolve() : PackageBuilder.OutputRoot);
            if (Widgets.ButtonText(new Rect(openRow.xMax - openRow.width * 0.28f, openRow.y, openRow.width * 0.28f, 30f), "RimBabel.Settings.OutputOpen".Translate()))
                OpenFolder(PackageBuilder.OutputRoot);
        }

        private static void OpenFolder(string path)
        {
            try
            {
                System.IO.Directory.CreateDirectory(path);
                Application.OpenURL("file:///" + path.Replace('\\', '/'));
            }
            catch (Exception ex)
            {
                // A folder that cannot be opened is not a reason to break the page.
                Log.Warning("[RimBabel] Could not open " + path + ": " + ex.Message);
            }
        }

        /// <summary>The language a package is translated into: the player's choice, else the language the game runs in.</summary>
        public static string TargetLanguage(RimBabelSettings s)
        {
            return string.IsNullOrWhiteSpace(s.targetLanguage) ? LanguageDatabase.activeLanguage.folderName : s.targetLanguage;
        }

        // ---- dictionary and blacklist ----

        private static void DrawDictionary(Listing_Standard l, RimBabelSettings s)
        {
            Text.Font = GameFont.Medium;
            l.Label("RimBabel.Settings.DictionaryHeader".Translate());
            Text.Font = GameFont.Small;
            l.Label("RimBabel.Settings.DictionaryDesc".Translate());
            s.dictionaryText = ScrollableTextArea(l.GetRect(140f), s.dictionaryText ?? "", ref dictionaryScroll);
            int ignored;
            LineLists.ParseDictionary(s.dictionaryText, out ignored);
            if (ignored > 0) Warn(l, Counted("RimBabel.Settings.DictionaryBad", ignored));
            Rect sharedRow = l.GetRect(30f);
            if (Widgets.ButtonText(sharedRow.LeftPart(0.5f), "RimBabel.Settings.SharedDictionary".Translate()))
                OpenFolder(System.IO.Path.GetDirectoryName(PackageBuilder.EnsureSharedDictionary(TargetLanguage(s))));
            TooltipHandler.TipRegion(sharedRow.LeftPart(0.5f), "RimBabel.Settings.SharedDictionaryDesc".Translate(PackageBuilder.SharedDictionaryPath(TargetLanguage(s))));
        }

        private static void DrawBlacklist(Listing_Standard l, RimBabelSettings s)
        {
            Text.Font = GameFont.Medium;
            l.Label("RimBabel.Settings.BlacklistHeader".Translate());
            Text.Font = GameFont.Small;
            l.Label("RimBabel.Settings.BlacklistDesc".Translate());
            s.blacklistText = ScrollableTextArea(l.GetRect(140f), s.blacklistText ?? "", ref blacklistScroll);
            int bad = Blacklist.Invalid(LineLists.ParseRules(s.blacklistText)).Count;
            if (bad > 0) Warn(l, Counted("RimBabel.Settings.BlacklistBad", bad));
        }

        private static void Warn(Listing_Standard l, string text)
        {
            GUI.color = new Color(1f, 0.6f, 0.4f);
            l.Label(text);
            GUI.color = Color.white;
        }

        /// <summary>
        /// A text area that scrolls: the game has none, so the text is laid out in a view as tall as the text needs, inside a scroll view.
        /// Typing at the end keeps the caret in view because the view grows with the text.
        /// </summary>
        private static string ScrollableTextArea(Rect outRect, string text, ref Vector2 scrollPos)
        {
            float width = outRect.width - 20f;
            float height = Mathf.Max(outRect.height, Text.CalcHeight(text + "\n", width) + 8f);
            var view = new Rect(0f, 0f, width, height);
            Widgets.BeginScrollView(outRect, ref scrollPos, view);
            string result = Widgets.TextArea(view, text);
            Widgets.EndScrollView();
            return result;
        }

        /// <summary>A counted phrase from one complete key per form, as TRANSLATIONS.md asks: never a suffix added to a word.</summary>
        public static string Counted(string key, int count)
        {
            return (count == 1 ? key + ".One" : key + ".Many").Translate(count).Resolve();
        }
    }
}
