---
localization: complete
translation_en: complete
translation_fr: complete
mod:          RimBabel
packageId:    nelim.rimbabel
repo:         Rimworld-RimBabel
visibility:   public
detached:     no
workflow_stage: playTests[1.1.0]
licence:      original
licence_at:   original work
upstream_mod_remotes: N/A
licence_name: MIT
licence_file: LICENSE (identical copy in Mod/LICENSE)
dependencies: none (re-verified 2026-10-11 at 1.1.0, tree 4019ad7, no change: new code reads other mods only as data through `LoadedModManager.RunningModsListForReading`, adds no reference to a mod assembly; first verified 2026-10-07: no modDependencies, loadAfter or incompatibleWith in About.xml; Source references only the game through Krafs.Rimworld.Ref, no Harmony, no other mod; RIMMSQOL is an optional customization mod that may reveal the shortcut, nothing in the code names it; no LoadFolders.xml needed for a single 1.6 version)
showcase:     unchecked
settings_audit: partial
tested_1_7:   partial  # English, 2027-01-02: large mod 2 of 2 (d06b22d); 02, 04, 09 25 of 26 (ticket cb58), the failing radio click was the test itself, fixed in ff3f3e7, 128b 15 of 16 (02 and 09), the click again; the patch of the test is now laid before the first scenario, replay to file
tested_on:    2026-11-04 (ticket 20261103-073748-478-d5fe, filter 02-settings, tree 270c20c: 11 of 11 passed; evidence Tests/Pickle/Inbox/settings-270c20c, to minify into Evidence). Earlier 2026-10-11 (Pickle final runs of 1.1.0 on tree f3043d0, Source unchanged since the 1.1.0 code: English and French, default pass 28 scenarios 22 played 6 skipped, avec-rimmsqol pass 3 of 3, all green; evidence docs/runs/evidence-1.1.0/final-*)
workshop:      item 3814129753 (public; 1.0.1 sent by CI run 38072465989, tag v1.0.1, SHA 7a506da6c9dc970897b2e027992f85660d143126, manifest 4567641811929016102; 1.0.0 by run 38041633893)
echo_review_sha: 161e5fb24cd2d72e40d1517acb7b260c25f8735d
social_preview_sha256: 7c28a6e4c1bbd0f8585f47866ac60b98043a649e958a5b11773d938b0e1c823b
# echo decision, 2026-10-10: keep (redone 2026-10-09) - the echo was drawn at 16 % in the gold ink (near invisible); now the accent colour at full opacity, owner validated the render. Final render after the shared renderer fixes (icon flush with the corner, panel echo at z-index 1): observed, the echo is invisible at z-index -1 and visible at 1 with the text above it (mechanism not established)
remaining:
  - open (branch feat/timeout-and-visible-result, 2026-12-30, not merged): adjustable request timeout (30-3600 s, 300 s by default) and a window with the result of a translation, after the report of Drizzt; written by Mousse, reviewed by Sylve. Offline 480 checks and 54 game-assembly checks, 0 failed (2026-12-28). NOT played in a game: features 04 and 09 (EN, FR), then 06, 07, 08 as a restart sequence. `code_review_sha` stays on 270c20c until the merge
  - unverified: settings_audit 1.1.0 in a game, and: the scan of installed translation packs (`PackageBuilder.InstalledPacks`) against real mods, the source-language picker and the buttons of the new settings; only the shared dictionary and the one-mod option have Pickle scenarios
  - unverified: a large real mod (many defs, patches, inheritance) and the narrowed walk with many mods loaded; the suite loads Core and the DLC only
  - unverified: Mistral only with two sentences, no whole mod; DeepL, Anthropic, OpenAI-compatible, Google Cloud, LibreTranslate, Yandex and Mistral answered a real service once each (docs/runs/history.md); the page's test button is covered by two Pickle scenarios (fake server)
  - unverified: licence of generated translation packages (a package derives from its source mod; `PackageWriter.Blockers`)
  - open: the four thanks comments were posted without a session having read the comment threads
  - done (8.m, 8.c): settings page fix 270c20c, diff read, no finding; ticket d5fe green 11 of 11; Inbox run settings-270c20c still to minify into Evidence (`Prune-Evidence.ps1 -Mod RimBabel -Apply` would also delete final2-rimmsqol-en: judge first)
  - done 2026-11-10: Preview rendered again with the new config schema, committed 31d229d
  - done 2026-11-10 (8.f, on cc1f5e5): ticket 20261110-175115-145-5973 (@rimmsqol, map wsl-deps.avec-rimmsqol.map) green 3 of 3; ticket 20261110-175047-741-dbad (02-settings, French) green 11 of 11. Reports read by the TM (Tests/Pickle/Inbox/RELAY-dbad.md); the two Inbox run folders are no longer on ZenZen. Open (8.g): scenarios 01 and 04 to 08 last run on f3043d0
  - open (8.h, 8.i): source-language picker, installed-pack scan, Mistral button in a game (settings in French done by dbad)
  - open (8.l): Inbox run settings-270c20c read, to minify into Evidence; no docs/runs/history.md row for d5fe; Evidence 66.6 MB over the 2 MB target (Prune-Evidence.ps1)
  - open (owner): Mod/About/Preview.png changed 2026-11-10: upload the social preview again and record social_preview_sha256; TRANSLATION_REVIEW.md Review line (Virginie) is empty
  - open (NPT): Tests/Pickle/Source/RadioSteps.cs is a local Harmony step (real radio click); AGENTS.md wants NPT to own such a step: ask NPT, TM messages were held 2026-11-02
  - open (owner, uncommitted, not RimBabel code): Art/Preview.config.json, Art/echo.png deleted, Art/echo-concept.png, Tools/*.ps1 deleted, Docs/runs/evidence-1.1.0 new folders
  - open (Check-Steps): pattern `the dictionary holds {string}` used by no feature (05-gallery.feature @requires fixed 2026-11-10)
  - note: there is no translation window in v1, only the developer-menu action and the settings page (`BACKLOG.md`)
code_review_sha: 270c20c72fdba0ed2b74f5a529b3558d41014a28
publication_changelog_review_sha: 5bec5c69e09b38b48829930baf0f1a817dad921f
session:      local_9e2c4b7c-b3a8-410e-8935-ab26891a29ac
updated:      2026-12-30, playTests[1.1.0], stage unchanged: tickets 5973 and dbad recorded, branch feat/timeout-and-visible-result described
protocols_read_sha: adee907759387d40808fa758a3029ac1ece7bc5d
---

# RimBabel - status

Current state only. The history of earlier decisions is in `git log STATUS.md`; run history is in `docs/runs/history.md`.

## Where it stands

`workflow_stage: dormant. Version 1.0.1 was sent to Steam on 2026-10-10 (CI run 38072465989, SHA 7a506da6c9dc970897b2e027992f85660d143126, manifest 4567641811929016102, dispatched by the session, `steam-production` approved by the owner); the CI created tag `v1.0.1` and the release. 1.0.0 was sent earlier the same day (run 38041633893, tag `v1.0.0`). The item `3814129753` is public and the page was validated by the owner on 2026-10-10 (chat); the public change notes list 1.0.1. The rollback target is tag `v1.0.0`. v1 scope: the developer menu plus the settings page; a translation window, regular-expression search and hover original are out of v1 (`BACKLOG.md`).

- **Code:** `Source/Core/` is the package core (plain C#, no game type): `Entry`, `Manifest`, `Merge`, `PackageWriter`, `Pipeline`, `Protector`, the seven engines. `Source/Game/` is the in-game layer: `SourceScanner`, `PackageBuilder`, developer-menu actions, settings page, hidden MainButtons shortcut. 379 offline checks (`TESTING.md`); `Mod/Assemblies/RimBabel.dll` rebuilt from `Source/` is byte-identical (also on the CI runner).
- **Tests:** Pickle suite, 8 features, 26 scenarios, green in English and French on tree 2aa7f56 and again on the published Mod/ after the send (`docs/runs/history.md`, evidence `final-*` and `nonreg-*`). 382 offline checks and 47 game-assembly checks. Code review recorded in `code_review_sha`.
- **Texts:** English and French complete, both validated by the owner (1.0: French at `adab2c7`, English polish read in chat 2026-10-09; 1.1.0: the 11 new keys and the corrected texts read by the owner, `FRENCH_REVIEW.md` at revision `d931469`, corrections applied: infinitive instead of vouvoiement, `EngineLibre`, `OneModDesc`, `MistralPresetDesc`; validated in chat 2026-10-11). The mod's interface is the settings page and the hidden shortcut; the three developer-menu entries and the `[RimBabel]` log lines stay in English (owner, 2026-10-07). No gender agreement: no text refers to a pawn.
- **Settings audit (`partial` since 1.1.0, `passed` at 1.0.x):** 1.0.x: seven engines, key, model, address, texts per request, test button, author, target language, output folder, dictionary, blacklist, reset; access by Mod options -> RimBabel, or the shortcut `RimBabel_Settings` (hidden by default); global scope, keys in the game's settings file in plain text (the page says so). **1.1.0 inventory (2026-10-11):** a Mistral preset button (fills the address and `open-mistral-nemo`, keeps the key; use: a free key that works where others are blocked, asked by a player), `reuseInstalledPacks` (default on; use: reuse a translation already installed instead of paying an engine; applies at the start of each translation run), `sourceLanguage` (default English; use: mods written in another language; applies at the start of each run, the page warns when it equals the target), the shared dictionary button (opens `dictionary.<Language>.txt`, created on demand; page lines win), `oneModPerLanguage` (default off; use: one mod to publish per language; rebuilt after each run). All global, saved with the rest, restored by Reset (keys kept). Observed offline: defaults, round trip through the game's Scribe, empty source language corrected, reset (51 game-assembly checks), engine/preset/merge/combined checks (434 offline); in game (Pickle, 7 of 7 on 04-translation): the shared dictionary reaches the run and the one-mod option writes its package. Still to observe in a game: the source-language picker, the installed-pack scan, the Mistral button, the page drawing without a logged error with the new rows (`playTests`).
- **Dependencies:** none (no modDependencies, loadAfter or incompatibleWith; `Krafs.Rimworld.Ref` only; no Harmony). RIMMSQOL is an optional customization mod that may reveal the shortcut.
- **Gallery and page:** `Art/Gallery/` holds `0-preview.png`, `1-engines.png`, `2-dictionary-and-blacklist.png` (accepted, cropped 5 px each side). Icon source `Art/ModIcon-source.png` (DALL-E, cut out by the owner), preview background DALL-E (stated in the description). Social preview uploaded by the owner and checked byte for byte (`social_preview_sha256`). Adult-content questionnaire answered `No` on the page.
- **Comments:** the four thanks comments are posted (`WORKSHOP_COMMENTS.md`); two optional drafts stay unposted.
- **Reviews:** `publication_changelog_review_sha` recorded for the 1.0 line (owner, chat 2026-10-10). `code_review_sha` at 889972c (2026-10-14): review of f3043d0..889972c, one code change (`SettingsPage.ApplyMistralPreset`, a pure extraction, behaviour identical), no finding; the Pickle steps got a settings snapshot at first access (test code only).

## Cleanup of 2026-10-10 (AUDIT 14.c to 14.e, after 1.0.1)

Superseded Pickle evidence of 1.0.1 deleted (kept `final-*`, `nonreg-*`); the sent note moved to `docs/runs/posted-1.0.1.md`; `TESTING.md` and `PUBLICATION.md` brought to 1.0.1. Branches: only `main` (14.d). WSL (14.c): the Pickle sessions of this mod downloaded no Workshop item; the only thing installed there by this mod's sessions is Docker Engine (`docker.io`, for the LibreTranslate try, container `rimbabel-libretranslate` stopped), which belongs to the owner's machine and is left in place.
