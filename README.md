# Hands-On Fishing

A hands-on fishing minigame for RimWorld 1.7. While a colonist is fishing, select them and click **Play fishing minigame** to fight the fish yourself. Landing the fish earns bonus Animals experience, and a hard fight earns some even if the fish gets away.

It belongs to the genre of "keep the fish in the bar" minigames, with its own twists (surges, line tension, a tiring fish).

**[Get it on the Steam Workshop](https://steamcommunity.com/sharedfiles/filedetails/?id=3860700739)**

## Requirements

- RimWorld 1.7
- Odyssey DLC (it provides fishing)

## Compatibility

- **Vanilla Fishing Expanded:** works together. Its extra fish, treasures, and catch-chance settings all go through Odyssey's own catch roll, which is what the minigame previews and lands, so what the window shows is what you get. Its rare-catch effects and the fisherman trait's mood boost apply when you land a catch.
- **Vanilla Skills Expanded:** works together. Its passions (such as apathy or critical) change the Animals learning rate, and the minigame result screen shows the rate that will actually apply.
- **Mods that change fishing work** (work type, priority, or speed): fine. Load Hands-On Fishing after any mod that replaces the fishing work giver itself; if one does, the mod logs a warning, and only the cooldown is affected.
- **Traits, backstories, and genes:** anything that changes the Animals skill or learning rate is respected. A colonist who can't learn Animals can still play, and the result explains that they earn no experience.
- **Skills above 20** (from other mods): play like skill 20.

## Translations

All player-facing text can be translated, and translations are welcome. The [TRANSLATING.md](TRANSLATING.md) guide explains how.

## How it works

- **Opt-in.** Fishing works exactly as normal. A button appears on a selected player colonist (not guests, prisoners, or quest lodgers) while they wait for a bite.
- **Optional notification.** Turn on **Notify me when a colonist starts fishing** in Mod settings to get a message when a colonist starts waiting for a bite. Click it to move the camera to them and select them. It's off by default.
- **Ends the trip.** Win or lose, the minigame ends that fishing trip. Closing the window before pressing Start, or during the countdown, cancels the minigame with no effect.
- **Cooldown.** Afterwards the colonist won't take fishing work for 6 in-game hours (adjustable; 0 turns it off). This is for balance: the minigame can pay more XP than a normal trip, and since it ends the trip early, the colonist would otherwise be free for other work while they'd normally still be fishing.
- **Controls.** Hold the left mouse button or Space to raise the reel zone, and keep the fish inside it until the Catch bar fills. You can change both controls in Mod settings, to any key or mouse button.
- **Twists.**
  - The fish telegraphs **surges**. Reeling against a surge builds **line tension**, and the line snaps when tension is full.
  - The fish **tires** as the fight goes on: it slows down and surges less often.
  - Each fish has a **fight style**: it sweeps slowly from end to end, darts and holds still, or hugs the bottom and bolts up. The style shows once the countdown ends.
- **Skill matters.** The colonist's Animals skill sets the size of the reel zone.
- **Rarer catches fight harder,** a little: uncommon fish are a bit tougher than common ones, and rare catches a bit tougher again.
- **Difficulty setting** (50% to 200%). 100%, the default, is a fair challenge for most players. 50% is for players new to this kind of minigame, or anyone who wants it gentler: the experience only drops to ×0.75, so it's never a punishment. 150% is for players who find 100% easy, and 200% is brutal, for players who have mastered the minigame. It changes the fish's strength and the reel zone's size. Above 100%, the catch bar also fills more slowly and the fish tires less. Hover the slider in Mod settings for the same guide.
- **See what's on the hook.** The window shows what's really on the line: the common fish, an uncommon one, toxfish, or a rare catch.
- **Rewards** (all adjustable in Mod settings, and multiplied for the Difficulty setting: ×0.75 at 50%, ×1.5 at 150%, ×2 at 200%):
  - 500 base Animals XP for landing the fish.
  - If it gets away, 15 base XP per second the fish spent in your reel zone, up to 300. A long fight is still rewarded, just less than a win.
  - Landing the fish lands the catch RimWorld rolled, immediately.
  - A small mood boost ("landed a fighter", +3 for a day).

  Like all skill XP, it's scaled by passion, learning-rate stats, and the daily learning limit. Odyssey's fishing teaches Animals XP a little at a time while the colonist waits for a bite, so they've already earned some by the time you start the minigame. The result screen shows both ("Fishing 6 + minigame bonus 142"), with any multipliers, and an Animals skill bar showing how much of a level the bonus gained. For comparison, a full normal fishing trip teaches about 190 base Animals XP.

  **When to press the button.** Timing doesn't change the minigame's reward. Pressing late in the wait gives more total XP for that trip, but only the normal fishing XP from the longer wait. Pressing early gets the bonus sooner and frees the colonist for other work. Either way, the cooldown starts when you play. If you wait too long, a fish bites, the trip ends normally, and the button is gone until the next trip.

[MECHANICS.md](MECHANICS.md) describes the exact rules and numbers: the reel zone, how the fish moves, surges, the catch and tension bars, and what the Difficulty setting and Animals skill change.

## AI disclosure

Sometimes AI assistance is used for code and documentation, but not for art or audio.

## Layout

```
About/About.xml                  Mod metadata
About/Preview.png                The Workshop preview: an animated GIF under the name RimWorld uploads
CHANGELOG.md                     What changed in each release
MECHANICS.md                     The minigame's exact rules and numbers
TRANSLATING.md                   How to translate the mod
Workshop/Description.bbcode      The Steam Workshop page text (Steam's BBCode)
Workshop/Settings.png            A screenshot of the mod settings, for the Workshop page
LICENSE                          MIT
Tools/LinkMod.ps1                Links the mod into RimWorld's Mods folder, publishable files only
1.7/Assemblies/                  Build output (not committed)
Defs/ThoughtDefs/                The mood thought
Patches/                         Swaps in the cooldown-aware fishing work giver
Languages/English/Keyed/         All player-facing text
Source/HandsOnFishing/           C# project
  FishingMinigame.cs             Pure simulation (no RimWorld code)
  XpRules.cs                     Reward rules (no RimWorld code)
  Dialog_FishingMinigame.cs      Window: drawing, input, pausing
  CompFishingMinigame.cs         Button on pawns, rewards, ending the trip, cooldown, notification
  FishingCatch.cs                Previews the real catch and lands it with the same seed
  FishingJob.cs                  Everything the mod assumes about Odyssey's fishing job
  WorkGiver_FishWithCooldown.cs  Fishing work that skips colonists on cooldown
  Startup.cs                     Adds the comp to humanlike races, defs, textures
  HandsOnFishingMod.cs           Mod settings and the reel controls
Tests/HandsOnFishing.Tests/      Unit and integration tests (not part of the mod)
Tools/BalanceBot/                Simulated players for tuning difficulty (not part of the mod)
Tools/Check.ps1                  Runs every check: formatting, analyzers, build, tests
.github/workflows/ci.yml         The same checks on pull requests, minus the mod build
.github/workflows/actions.lock    Pins each GitHub Action to a commit (update with gh actions-lock)
.github/workflows/actions-lock.yml  Checks that actions.lock is up to date
```

## Building and testing

See [PLAYTESTING.md](PLAYTESTING.md) for building the mod and testing it in RimWorld.

Before committing, run every check from the repo folder:

```powershell
powershell -ExecutionPolicy Bypass -File ./Tools/Check.ps1
```

It checks formatting and code style (`.editorconfig`), runs .NET's analyzers with warnings treated as errors, builds the mod and the balance bot, and runs the unit tests. `powershell -ExecutionPolicy Bypass -File ./Tools/Check.ps1 -Fix` applies formatting fixes. The tests cover:

- **The minigame rules:** values stay in range, rarer catches and higher difficulty are harder, and a careful player can win.
- **The reward rules.**
- **The mod's XML and text:** every file is valid, every text key the code uses exists in English, and translations use only keys and arguments that English has.
- **RimWorld itself** (integration tests): what the mod relies on that the compiler can't check, such as the names of the fishing job's steps, the order RimWorld rolls a catch in, the work giver the mod patches, and the pictures it borrows. Run the checks after every RimWorld update. These read the installed RimWorld, so they're skipped where RimWorld isn't installed. Set `RIMWORLD_DIR` if it isn't in the default Steam folder.

Everything except the integration tests needs only the .NET SDK: those are the unit tests.

GitHub CI runs the same checks on every pull request, except building the mod itself and the integration tests, which need RimWorld installed. Run the script before each release to cover those.

## Tuning difficulty with the balance bot

`Tools/BalanceBot` plays the minigame thousands of times with two simulated players, an average one and an experienced one, and prints how often each lands common, uncommon, and rare catches at each Animals skill, and how often the line snaps. It compiles the mod's own `FishingMinigame.cs`, so it always tests the current rules. It needs only the .NET 10 SDK, not RimWorld. From the repo folder:

```powershell
dotnet run --project Tools/BalanceBot -c Release -- --difficulty 0.5,1,1.5,2 --skills 0,5,10
```

To try other values for the constants in `FishingMinigame.cs` without editing it, pass one or more sets to `Tune.ps1`. It runs the bot on a changed copy for each set:

```powershell
powershell -ExecutionPolicy Bypass -Command "./Tools/BalanceBot/Tune.ps1 -Sets 'StrengthCommon=0.3;StrengthPerRarity=0.12', 'ZoneHeightMaster=0.28' -Difficulty 1"
```

The bots are a guide, not the last word. They play by fixed rules, so check any change by playing it too. [MECHANICS.md](MECHANICS.md) lists their current results.

## Publishing

The published mod is `About/`, `1.7/`, `Defs/`, `Languages/`, `Patches/`, and `LICENSE`. RimWorld's Workshop uploader uploads everything in the mod's folder, so upload from the folder that `Tools/LinkMod.ps1` sets up (see [PLAYTESTING.md](PLAYTESTING.md)), which holds only those. Never upload the whole repository: when you build, `Source/HandsOnFishing/obj/` holds build metadata with local file paths.

The first upload writes `About/PublishedFileId.txt`. Commit it: it ties future uploads to the same Workshop page.

RimWorld uploads `About/Preview.png` as the Workshop preview, but not the page text or extra images. The preview is really a GIF: Steam keeps GIFs animated but shows PNGs as still JPEGs. RimWorld 1.7 can't read GIFs, so its own mod list can't show the preview, the same trade-off other mods with animated covers make. On the Workshop page, paste `Workshop/Description.bbcode` into the description, and add `Workshop/Settings.png` under **Add/edit images & videos**. Update the description whenever the README changes, so they stay in step.

For each release, bump `<modVersion>` in `About/About.xml` and add the release's notes to [CHANGELOG.md](CHANGELOG.md). RimWorld's uploader only sends an automatic change note ("Initial upload." or "Update on" a date), so after uploading, replace it with the release's notes on the Workshop page's **Change Notes** tab.

## License

[MIT](LICENSE).

Portions of the materials used to create this content/mod are trademarks and/or copyrighted works of Ludeon Studios Inc. All rights reserved by Ludeon. This content/mod is not official and is not endorsed by Ludeon.
