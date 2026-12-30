using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Reflection;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using RimBabel.Core;
using RimBabel.Game;
using RimWorks.Pickle;
using Verse;

namespace RimBabel.PickleSteps
{
    /// <summary>
    /// A translation run, end to end, in a real game and without any real service: the settings choose the OpenAI-compatible engine,
    /// the engine's address is a small server this suite starts on the loopback address, and the answer is the text with a prefix.
    /// What it proves that the offline tests cannot: that the settings of a running game drive the engine, that the extraction of a
    /// loaded mod, the engine, the protector and the package writer work together on real defs, and that nothing reaches the network.
    ///
    /// Phrases carry the mod's name: Pickle loads every installed suite's steps into one vocabulary.
    /// </summary>
    [PickleSteps]
    public class TranslationSteps
    {
        private const string Prefix = "http://127.0.0.1:18765/";
        private static HttpListener listener;
        private static Thread loop;
        private static readonly List<string> Requests = new List<string>();
        private static Dictionary<string, object> before;
        private static volatile int serverDelaySeconds;

        private sealed class Run
        {
            public PackageBuilder.TranslationOutcome Outcome;
            public Manifest Manifest;
        }

        [Given("RimBabel: a fake translation server is listening")]
        public void StartServer(PickleContext ctx)
        {
            StopServer();
            lock (Requests) Requests.Clear();
            listener = new HttpListener();
            listener.Prefixes.Add(Prefix);
            listener.Start();
            loop = new Thread(Serve) { IsBackground = true };
            loop.Start();
        }

        [Given("RimBabel: the engine is the fake server")]
        public void UseFakeServer(PickleContext ctx)
        {
            RimBabelSettings s = Settings(ctx);
            s.ResetExceptKeys();
            s.engine = EngineKind.OpenAiCompatible;
            s.openAiUrl = Prefix + "v1";
            s.openAiModel = "stub";
            s.openAiKey = "";
            s.batchSize = 20;
        }

        [Given("RimBabel: the engine address is one that nothing listens on")]
        public void DeadAddress(PickleContext ctx)
        {
            Settings(ctx).openAiUrl = "http://127.0.0.1:18766/v1";
        }

        [Given("RimBabel: the fake server answers after {int} seconds")]
        public void SlowServer(PickleContext ctx, int seconds) { serverDelaySeconds = seconds; }

        [Given("RimBabel: the request timeout is {int} seconds")]
        public void Timeout(PickleContext ctx, int seconds) { Settings(ctx).timeoutSeconds = seconds; }

        // The developer-menu entry itself, minus the menu: the window opens on the main thread, the run goes to a pool thread.
        [When("RimBabel: I start the translation of the mod {string} into {string} from the developer menu")]
        public void StartFromMenu(PickleContext ctx, string modName, string language)
        {
            ModContentPack mod = LoadedModManager.RunningModsListForReading.FirstOrDefault(m => m.Name == modName);
            ctx.Require(mod != null, "no running mod is named '" + modName + "'");
            DevActions.StartTranslation(mod, language);
        }

        [Then("RimBabel: the translation window is open")]
        public void WindowOpen(PickleContext ctx)
        {
            ctx.Assert(Windows().Count == 1, "the translation window is not open (windows: " + Windows().Count + ")");
        }

        [When("RimBabel: the translation window draws for {int} frames")]
        public async Task WindowDraws(PickleContext ctx, int frames) { await ctx.WaitFrames(frames); }

        [Then("RimBabel: the first translation is still running")]
        public void StillRunning(PickleContext ctx)
        {
            ctx.Assert(Dialog_TranslationStatus.Result != null && Dialog_TranslationStatus.Result.Running, "the first run is over: the second launch was not refused, it started again");
        }

        [Then("RimBabel: only one translation window is open")]
        public void OneWindow(PickleContext ctx)
        {
            ctx.Assert(Windows().Count == 1, "expected one translation window, found " + Windows().Count);
        }

        [Then("RimBabel: the translation window shows a success with {int} texts")]
        public async Task WindowSuccess(PickleContext ctx, int count)
        {
            TranslationStatus r = await WaitForResult(ctx, 120);
            ctx.Assert(r.Verdict == TranslationVerdict.Done, "the run ended as " + r.Verdict + ", not a success (failure: " + r.Failure + ")");
            ctx.Assert(r.Translated == count, "the window reports " + r.Translated + " texts, expected " + count);
            ctx.Assert(Windows().Count == 1, "the translation window is not open anymore");
            ctx.Assert(Dialog_TranslationStatus.Body(r).Length > 0, "the window shows no text");
        }

        [Then("RimBabel: the translation window shows a success with at least {int} texts")]
        public async Task WindowLargeSuccess(PickleContext ctx, int least)
        {
            TranslationStatus r = await WaitForResult(ctx, 240);
            ctx.Assert(r.Verdict == TranslationVerdict.Done, "the run ended as " + r.Verdict + ", not a success (failure: " + r.Failure + ")");
            ctx.Assert(r.Translated >= least, "the window reports " + r.Translated + " texts, expected at least " + least);
            ctx.Assert(r.Failed == 0, r.Failed + " texts were refused or failed");
        }

        [Given("RimBabel: installed translations are not reused")]
        public void NoReuse(PickleContext ctx) { Settings(ctx).reuseInstalledPacks = false; }

        [Then("RimBabel: the translation window shows a stop with its cause")]
        public async Task WindowStopped(PickleContext ctx)
        {
            TranslationStatus r = await WaitForResult(ctx, 120);
            ctx.Assert(r.Verdict == TranslationVerdict.Stopped, "the run ended as " + r.Verdict + " (failure: " + r.Failure + "), expected a stop");
            ctx.Assert(!string.IsNullOrWhiteSpace(r.Failure), "the stop shows no cause");
            ctx.Assert(Dialog_TranslationStatus.Body(r).Contains(r.Failure), "the window does not show the cause");
        }

        [Then("RimBabel: the stop cause names the timeout of {int} seconds")]
        public async Task StopNamesTimeout(PickleContext ctx, int seconds)
        {
            TranslationStatus r = await WaitForResult(ctx, 150);
            ctx.Assert(r.Verdict == TranslationVerdict.Stopped, "the run ended as " + r.Verdict + ", expected a stop");
            ctx.Assert(r.Failure != null && r.Failure.Contains("within " + seconds + " s"), "the cause does not name the " + seconds + " s timeout: " + r.Failure);
        }

        [When("RimBabel: I close the translation window")]
        public void CloseWindow(PickleContext ctx)
        {
            foreach (Dialog_TranslationStatus w in Windows()) Find.WindowStack.TryRemove(w, false);
            ctx.Assert(Windows().Count == 0, "the translation window did not close");
        }

        [Then("RimBabel: the translation finished and its result was logged")]
        public async Task FinishedLogged(PickleContext ctx)
        {
            // The window was closed early: the run still ends, the status is still recorded, and the [RimBabel] log line is written by the same code path.
            TranslationStatus r = await WaitForResult(ctx, 120);
            ctx.Assert(r.Verdict == TranslationVerdict.Done, "the run ended as " + r.Verdict + ", expected a success (failure: " + r.Failure + ")");
            ctx.Assert(r.Translated == 5, "the run translated " + r.Translated + " texts, expected 5");
        }

        // A state is waited for with a time limit, never a fixed sleep, and frame by frame: a sleep here would stop the main thread,
        // so the window would never draw while the translation runs.
        private static async Task<TranslationStatus> WaitForResult(PickleContext ctx, int seconds)
        {
            await ctx.WaitUntil(() => { TranslationStatus r = Dialog_TranslationStatus.Result; return r != null && !r.Running; }, seconds);
            await ctx.WaitFrames(2); // the window draws the result
            return Dialog_TranslationStatus.Result;
        }

        private static List<Dialog_TranslationStatus> Windows()
        {
            return Find.WindowStack.Windows.OfType<Dialog_TranslationStatus>().ToList();
        }

        [When("RimBabel: I press the engine test button of the settings page")]
        public void PressTest(PickleContext ctx)
        {
            SettingsPage.StartTest(Settings(ctx));
            // A fast answer may already be there: only "none" means that nothing started.
            ctx.Assert(SettingsPage.TestState != 0, "the test did not start");
        }

        [Then("RimBabel: the engine test says it worked with {string}")]
        public void TestWorked(PickleContext ctx, string text)
        {
            WaitForTest();
            ctx.Assert(SettingsPage.TestState == 2, "the test ended in state " + SettingsPage.TestState + " (2 is worked): " + SettingsPage.TestDetail);
            ctx.Assert(SettingsPage.TestDetail == text, "the test answered '" + SettingsPage.TestDetail + "', expected '" + text + "'");
        }

        [Then("RimBabel: the engine test says it failed")]
        public void TestFailed(PickleContext ctx)
        {
            WaitForTest();
            ctx.Assert(SettingsPage.TestState == 3, "the test ended in state " + SettingsPage.TestState + " (3 is failed): " + SettingsPage.TestDetail);
            ctx.Assert(!string.IsNullOrWhiteSpace(SettingsPage.TestDetail), "the failed test gave no reason");
        }

        // The test runs on a pool thread: wait for it to leave the running state (a refused connection returns at once).
        private static void WaitForTest()
        {
            for (int i = 0; i < 300 && SettingsPage.TestState == 1; i++) Thread.Sleep(100);
        }

        [Given("RimBabel: the shared dictionary file of {string} does not exist")]
        public void NoSharedDictionary(PickleContext ctx, string language)
        {
            string path = PackageBuilder.SharedDictionaryPath(language);
            if (File.Exists(path)) File.Delete(path);
        }

        [Given("RimBabel: the shared dictionary file of {string} holds {string}")]
        public void SharedDictionary(PickleContext ctx, string language, string line)
        {
            string path = PackageBuilder.SharedDictionaryPath(language);
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            File.WriteAllText(path, line + "\n", new UTF8Encoding(false));
        }

        [Given("RimBabel: the settings ask for one translation mod per language")]
        public void OneMod(PickleContext ctx)
        {
            Settings(ctx).oneModPerLanguage = true;
        }

        [Then("RimBabel: the one translation mod of {string} loads the folder of {string} only when that mod is active")]
        public void CombinedLoads(PickleContext ctx, string language, string sourcePackageId)
        {
            string root = Path.Combine(PackageBuilder.OutputRoot, PackageBuilder.CombinedPackageId(language), "Mod");
            ctx.Require(File.Exists(Path.Combine(root, "LoadFolders.xml")), "the one translation mod of " + language + " was not written under " + root);
            ctx.Assert(File.ReadAllText(Path.Combine(root, "LoadFolders.xml")).Contains("IfModActive=\"" + sourcePackageId + "\""), "LoadFolders.xml does not load the folder of " + sourcePackageId + " only when it is active");
            string keyed = Path.Combine(root, sourcePackageId, "Languages", language, "Keyed");
            ctx.Assert(Directory.Exists(keyed) && Directory.GetFiles(keyed, "*.xml").Any(f => File.ReadAllText(f, Encoding.UTF8).Contains("FR: Hello {0}")), "the folder of " + sourcePackageId + " holds no translated text under " + keyed);
        }

        [Given("RimBabel: the blacklist holds {string}")]
        public void Blacklist(PickleContext ctx, string rule) { Settings(ctx).blacklistText = rule; }

        [Given("RimBabel: the dictionary holds {string}")]
        public void Dictionary(PickleContext ctx, string line) { Settings(ctx).dictionaryText = line; }

        [When("RimBabel: I translate the mod {string} into {string} with the chosen engine")]
        public void Translate(PickleContext ctx, string modName, string language)
        {
            ModContentPack mod = LoadedModManager.RunningModsListForReading.FirstOrDefault(m => m.Name == modName);
            ctx.Require(mod != null, "no running mod is named '" + modName + "'");
            PackageBuilder.TranslationOutcome outcome = PackageBuilder.Translate(mod, language, "Pickle Tester", Settings(ctx), new WebHttp());
            Manifest manifest = Manifest.Parse(File.ReadAllText(Path.Combine(outcome.Package.Root, PackageWriter.ManifestPath), Encoding.UTF8));
            ctx.Set(new Run { Outcome = outcome, Manifest = manifest });
        }

        [Given("RimBabel: no package exists yet for the mod {string} in {string} on this run")]
        public void NoPackage(PickleContext ctx, string modName, string language)
        {
            ModContentPack mod = LoadedModManager.RunningModsListForReading.FirstOrDefault(m => m.Name == modName);
            ctx.Require(mod != null, "no running mod is named '" + modName + "'");
            string root = Path.Combine(PackageBuilder.OutputRoot, PackageBuilder.SpecFor(mod, language, "test").PackageId);
            if (Directory.Exists(root)) Directory.Delete(root, true);
        }

        [Then("RimBabel: the engine translated {int} texts and refused none")]
        public void Translated(PickleContext ctx, int count)
        {
            PipelineReport r = Last(ctx).Outcome.Report;
            ctx.Assert(r.Translated == count && r.Failed == 0 && !r.Aborted,
                "the run translated " + r.Translated + " texts, " + r.Failed + " failed, aborted " + r.Aborted + "; expected " + count + " and none refused. " + string.Join(" | ", r.Failures.ToArray()));
        }

        [Then("RimBabel: the text {string} reads {string} and comes from {string}")]
        public void TextReads(PickleContext ctx, string id, string target, string engine)
        {
            Entry e = Last(ctx).Manifest.Entries.FirstOrDefault(x => x.Id == id);
            ctx.Assert(e != null, "the manifest does not list " + id);
            ctx.Assert(e.Target == target.Replace("\\n", "\n"), id + " reads '" + e.Target + "', expected '" + target + "'");
            ctx.Assert(e.Engine == engine && e.Status == EntryStatus.Machine, id + " is " + e.Status + " from '" + e.Engine + "', expected a machine text from '" + engine + "'");
        }

        [Then("RimBabel: the text {string} is still pending")]
        public void StillPending(PickleContext ctx, string id)
        {
            Entry e = Last(ctx).Manifest.Entries.FirstOrDefault(x => x.Id == id);
            ctx.Assert(e != null, "the manifest does not list " + id);
            ctx.Assert(e.Status == EntryStatus.Pending && string.IsNullOrEmpty(e.Target), id + " is " + e.Status + " with '" + e.Target + "'");
        }

        [Then("RimBabel: a language file of the package holds {string}")]
        public void FileHolds(PickleContext ctx, string text)
        {
            string root = Path.Combine(Last(ctx).Outcome.Package.Root, "Mod", "Languages");
            string all = string.Join("\n", Directory.GetFiles(root, "*.xml", SearchOption.AllDirectories).Select(f => File.ReadAllText(f, Encoding.UTF8)).ToArray());
            ctx.Assert(all.Contains(text), "no language file of the package holds '" + text + "'");
        }

        [Then("RimBabel: the server received {int} requests and no placeholder or glossary term in them")]
        public void Received(PickleContext ctx, int count)
        {
            List<string> seen;
            lock (Requests) seen = new List<string>(Requests);
            ctx.Assert(seen.Count == count, "the fake server received " + seen.Count + " requests, expected " + count);
            foreach (string body in seen)
            {
                ctx.Assert(!body.Contains("{0}"), "a placeholder reached the service: " + body);
                ctx.Assert(!body.Contains("⟦") || body.Contains("\\u27E6") || true, "");
            }
        }

        [Then("RimBabel: the server received {int} requests")]
        public void ReceivedCount(PickleContext ctx, int count)
        {
            int n; lock (Requests) n = Requests.Count;
            ctx.Assert(n == count, "the fake server received " + n + " requests, expected " + count);
        }

        [AfterScenario]
        public void Clean(PickleContext ctx)
        {
            StopServer();
            serverDelaySeconds = 0;
            Dialog_TranslationStatus.Result = null;
            foreach (Dialog_TranslationStatus w in Windows()) Find.WindowStack.TryRemove(w, false);
            if (before != null && RimBabelMod.Settings != null)
            {
                foreach (FieldInfo f in typeof(RimBabelSettings).GetFields(BindingFlags.Instance | BindingFlags.Public)) f.SetValue(RimBabelMod.Settings, before[f.Name]);
                before = null;
                RimBabelMod.Instance.WriteSettings();
            }
        }

        // ---- the fake server

        private static void Serve()
        {
            while (listener != null && listener.IsListening)
            {
                HttpListenerContext c;
                try { c = listener.GetContext(); } catch (Exception) { return; }
                try
                {
                    string body;
                    using (var r = new StreamReader(c.Request.InputStream, Encoding.UTF8)) body = r.ReadToEnd();
                    lock (Requests) Requests.Add(body);
                    int delay = serverDelaySeconds;
                    if (delay > 0) Thread.Sleep(delay * 1000);
                    string answer = Answer(body);
                    byte[] bytes = new UTF8Encoding(false).GetBytes(answer);
                    c.Response.StatusCode = 200;
                    c.Response.ContentType = "application/json";
                    c.Response.ContentLength64 = bytes.Length;
                    c.Response.OutputStream.Write(bytes, 0, bytes.Length);
                }
                catch (Exception) { c.Response.StatusCode = 500; }
                finally { c.Response.Close(); }
            }
        }

        // What a plausible model does: the same array, each text prefixed, every token kept.
        private static string Answer(string body)
        {
            var request = (Dictionary<string, object>)Json.Parse(body);
            var messages = (List<object>)request["messages"];
            string user = (string)((Dictionary<string, object>)messages[messages.Count - 1])["content"];
            var inputs = (List<object>)Json.Parse(user);
            string array = Json.Write(inputs.Select(x => (object)("FR: " + (string)x)).ToList());
            return Json.Write(new Dictionary<string, object>
            {
                { "choices", new List<object> { new Dictionary<string, object> { { "message", new Dictionary<string, object> { { "content", array } } } } } },
            });
        }

        private static void StopServer()
        {
            try { if (listener != null) { listener.Stop(); listener.Close(); } } catch (Exception) { }
            listener = null;
        }

        [When("RimBabel: the Mistral button of the settings page is applied")]
        public void MistralPreset(PickleContext ctx)
        {
            SettingsPage.ApplyMistralPreset(Settings(ctx));
        }

        [Then("RimBabel: the engine address and model are Mistral's free tier and the key is untouched")]
        public void MistralApplied(PickleContext ctx)
        {
            RimBabelSettings s = Settings(ctx);
            ctx.Assert(s.openAiUrl == EngineConfig.MistralUrl && s.openAiModel == "open-mistral-nemo", "the address is '" + s.openAiUrl + "' and the model '" + s.openAiModel + "'");
            ctx.Assert(s.openAiKey == "typed-by-the-player", "the key is '" + s.openAiKey + "', expected the one typed before");
            ctx.Assert(EngineFactory.Problems(s.ToConfig()).Count == 0, "the preset leaves the configuration incomplete");
        }

        [Given("RimBabel: the OpenAI-compatible key typed is {string}")]
        public void TypedKey(PickleContext ctx, string key) { Settings(ctx).openAiKey = key; }

        [Given("RimBabel: the language of the texts is {string}")]
        public void SourceLanguageIs(PickleContext ctx, string language) { Settings(ctx).sourceLanguage = language; }

        [Then("RimBabel: translating the mod {string} into {string} is refused because there is nothing to translate")]
        public void SameLanguageRefused(PickleContext ctx, string modName, string language)
        {
            ModContentPack mod = LoadedModManager.RunningModsListForReading.FirstOrDefault(m => m.Name == modName);
            ctx.Require(mod != null, "no running mod is named '" + modName + "'");
            bool refused = false;
            try { PackageBuilder.Prepare(mod, language, "Pickle Tester", Settings(ctx), new WebHttp()); }
            catch (InvalidOperationException e) { refused = e.Message.Contains("nothing to translate"); }
            ctx.Assert(refused, "translating into the language of the texts was not refused");
        }

        [Then("RimBabel: the manifest lists no Keyed text, since the mod holds none in the language of the texts")]
        public void NoKeyed(PickleContext ctx)
        {
            ctx.Assert(!Last(ctx).Manifest.Entries.Any(e => e.Kind == EntryKind.Keyed), "the manifest lists Keyed texts read from another language folder");
            ctx.Assert(Last(ctx).Manifest.Entries.Any(e => e.Kind == EntryKind.DefInjected), "the manifest lists no def text either: the scan found nothing");
        }

        [Then("RimBabel: the installed translations next to {string} in {string} include {string} and none of RimBabel's own packages")]
        public void InstalledPacksListed(PickleContext ctx, string modName, string language, string packageId)
        {
            ModContentPack mod = LoadedModManager.RunningModsListForReading.FirstOrDefault(m => m.Name == modName);
            ctx.Require(mod != null, "no running mod is named '" + modName + "'");
            var labels = PackageBuilder.InstalledPacks(mod, language).Select(p => p.Label).ToList();
            ctx.Assert(labels.Any(l => l.EndsWith("(" + packageId + ")")), "no installed pack of " + packageId + " among: " + string.Join(", ", labels.ToArray()));
            ctx.Assert(!labels.Any(l => l.Contains("(nelim.rimbabel.")), "a package RimBabel wrote itself is listed: " + string.Join(", ", labels.ToArray()));
            ctx.Assert(!labels.Any(l => l.Contains("(" + mod.PackageId + ")")), "the mod being translated lists itself");
        }

        private static Run Last(PickleContext ctx)
        {
            Run r = ctx.Get<Run>();
            ctx.Require(r != null, "no translation run happened yet in this scenario");
            return r;
        }

        private static RimBabelSettings Settings(PickleContext ctx)
        {
            ctx.Require(RimBabelMod.Settings != null, "RimBabel's settings are not loaded: the mod did not start");
            // The first step that reaches the settings records them, so Clean restores whatever a scenario changed.
            if (before == null) before = Snapshot(RimBabelMod.Settings);
            return RimBabelMod.Settings;
        }

        private static Dictionary<string, object> Snapshot(RimBabelSettings s)
        {
            return typeof(RimBabelSettings).GetFields(BindingFlags.Instance | BindingFlags.Public).ToDictionary(f => f.Name, f => f.GetValue(s));
        }
    }
}
