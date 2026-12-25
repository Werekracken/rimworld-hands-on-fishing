# Playtesting Hands-On Fishing locally

This guide assumes no RimWorld modding experience. Steps 1–3 happen only once. After that, each round of testing is just the "Iterating" loop at the end.

Paths assume the default Steam install: `C:\Program Files (x86)\Steam\steamapps\common\RimWorld`.

## 1. Build the mod

From the repository folder, in PowerShell:

```powershell
dotnet build Source\HandsOnFishing -c Release
```

This compiles the C# code to `1.7\Assemblies\HandsOnFishing.dll`. RimWorld loads every DLL in that folder. You need the .NET SDK 10 or newer.

**RimWorld must be closed when you build.** While RimWorld is running, it locks the DLL and the build fails with a "file is being used" error.

## 2. Link the mod into RimWorld's Mods folder (once)

RimWorld finds local mods in its `Mods` folder. Rather than copying files after every build, link them: links make the files appear inside `Mods`, so builds and edits show up in RimWorld straight away. It doesn't need administrator rights.

Run this from the repository folder:

```powershell
powershell -ExecutionPolicy Bypass -File ./Tools/LinkMod.ps1
```

It makes `Publish\HandsOnFishing` in the repository, a folder of links to only the files that get published (`About`, `1.7`, `Defs`, `Languages`, `Patches`, and `LICENSE`), and points `Mods\HandsOnFishing` at it. Linking only those matters when you upload to the Steam Workshop: RimWorld's uploader uploads everything in the mod's folder, so linking the whole repository would publish `.git`, the tests, the tools, and `Source\HandsOnFishing\obj`, which holds your local file paths.

Run it again if you add a new top-level folder to the mod (and add the folder to the script's list). If RimWorld is installed elsewhere, pass `-RimWorldDir "D:\Games\RimWorld"`.

To remove it later, delete only the link. This leaves the repository alone:

```powershell
(Get-Item "C:\Program Files (x86)\Steam\steamapps\common\RimWorld\Mods\HandsOnFishing").Delete()
```

Don't use `Remove-Item` for this. `Mods\HandsOnFishing` is a junction, and Windows PowerShell 5.1 can follow it and delete the files it points to. If a prompt says the item "has children", answer **No**.

## 3. Turn on Development Mode and the mod (once)

1. Start RimWorld.
2. **Options → General → Development mode**: tick it. Leave it on while testing. It adds a debug toolbar at the top of the screen and opens the log window automatically whenever an error happens.
3. **Mods** on the main menu: find **Hands-On Fishing** in the inactive list (it shows Odyssey's marlin picture as its icon) and click it to activate it.
   - It must load **after Odyssey**. Click **Auto-sort** if the list complains.
4. Close the Mods window. RimWorld restarts to load the mod.

To confirm it loaded, open the log: click the leftmost debug toolbar button or press the **`** key (above Tab). With Development mode on, look for:

```
[Hands-On Fishing] Added the fishing minigame to N humanlike race(s).
```

## 4. Set up a test colony

Fishing comes from Odyssey and needs water, research, and a zone.

1. Start a **new colony**. Pick a tile that has a river, a lake, or coast. A temperate biome is easiest.
2. **Research:** open the debug toolbar's **Debug actions** menu (the icon with gears) and search for "research". Run **Finish all research**, or finish just **Fishing**. (Alternatively, the **God mode** toggle on the debug toolbar shows the fishing zone tool without the research.)
3. **Fishing zone:** **Architect → Zone/Area → Fishing zone**, and drag it over water.
4. **Work:** open the **Work** tab and give one colonist **Fishing** at priority 1. Turn off their other jobs if you want them to go straight there.
5. Unpause. The colonist walks to the shore and starts fishing (a progress bar appears over them).

## 5. Play it

1. **Select only that colonist** while they are fishing. A **Play fishing minigame** button appears in the bottom bar with the other buttons.
2. Click it. RimWorld pauses and the minigame window opens, with everything still. Read it, then press **Start**. A 3-2-1 countdown runs in the status, then the minigame begins. The green zone and the fish both start in the middle. All the text is on the right, in three sections:
   - **How to play**, always shown.
   - The **status** in large colored text ("Something's biting!", the countdown, surge warnings, then the result), with what's hooked under it.
   - The **Result**, once the minigame ends.
3. **Hold the left mouse button or Space** (the default reel controls) to raise the green reel zone. Let go and it sinks.
4. Keep the fish inside the zone to fill the **Catch** bar (the green bar next to the water). It drains while the fish is outside the zone.
5. When the water bar's outline pulses orange, the fish is about to **surge**. During the surge, the outline is solid orange and the fish turns orange with a **!**: *let go*. Reeling while a surging fish is in your zone or climbing fills the **Tension** bar (the orange bar beside Catch), and full tension snaps the line.
6. Afterwards, click **Done**. The time speed goes back to what it was.

For the exact rules and numbers, see [MECHANICS.md](MECHANICS.md).

## 6. What to check

Note anything that feels off, plus any red errors in the log.

**The button**
- [ ] Appears only while a colonist is fishing, and only when that colonist is the only thing selected.
- [ ] Is greyed out ("still heading to the fishing spot") while they walk there.
- [ ] Closing the window before **Start** (Cancel or Esc), or during the 3-2-1 countdown, cancels with no effect: the colonist keeps fishing, and you can click the button again.
- [ ] Doesn't appear on guests, prisoners, or quest lodgers. (Debug actions → spawn a pawn of another faction, if you want to try this.)

**The minigame**
- [ ] The Catch and Tension bars are easy to look at, evenly spaced, and easy to tell apart.
- [ ] RimWorld stays paused the whole time, and Space doesn't unpause it.
- [ ] Each outcome is reachable: land it, let it escape, snap the line, and **Give up** or **Esc**.
- [ ] Difficulty feels fair across skill levels. A low-skill colonist gets a smaller zone. (Debug actions → "Set skill" changes Animals quickly.)
- [ ] Rarer catches feel a little harder, not a lot. Use **DEV: Next catch** to compare Common, Uncommon, and Rare.
- [ ] The **Difficulty** setting clearly changes how hard it is: try 50%, 150%, and 200%. The slider goes up to 200%, and the XP line under it shows ×2 there.
- [ ] Before Start and during the countdown, the status shows what's hooked but not how it fights. The fight style appears when play begins, without moving the text below it. With dev mode on, it shows from the start.
- [ ] In a long fight, the fish visibly tires: after about half a minute it moves slower and surges less often.
- [ ] The three fight styles feel different: "sweeps slowly", "darts, then holds still", and "hugs the bottom". Steady fish glide from end to end, Darters dash and stop, and Divers stay low, then bolt up and plunge back.
- [ ] Nothing in the window overlaps or gets cut off: the three text sections, the dividers between them, and the bar labels. The text under the status doesn't jump when a surge message appears.
- [ ] The fish moves smoothly: it speeds up and slows down, with no stutter or shaking. Darters stop and start much more sharply than Steady fish.

**Rewards**
- [ ] The result shows "Fishing N + minigame bonus N." "Fishing" grows the longer the colonist had been fishing before you started the minigame. After closing, the message in the top left shows the same skill line as the result: "Animals N: +N XP, N% of the level gained", or the level-up line.
- [ ] Landing the fish earns 500 base XP. A long fight that's lost still earns a fair bonus (up to 300 base XP), always less than a win. Both are scaled by learning modifiers. When the learning rate is below ×1, the result says so, and mentions the daily limit if that's the cause.
- [ ] The Animals XP bar rises: open the colonist's **Bio** tab and hover over Animals.
- [ ] After landing a fish, the colonist immediately lands a real catch (fish appear next to them), and their fishing trip ends.
- [ ] **The catch matches the picture and the "Hooked:" line** in the minigame window. To test the unusual cases, see "Forcing uncommon and rare catches" below.
- [ ] After losing a fish (escaped, snapped, or gave up), the fishing trip ends with no catch.
- [ ] After landing a fish, **Needs** tab → mood shows "landed a fighter" (+3).
- [ ] The result shows an Animals skill bar, in a dark channel with two tones (earlier progress gray, the bonus a brighter gray) and "+N XP, N% of the level gained" above it. The line about closing the window (it lands the catch and ends the trip) is always at the bottom of the text, with a divider and no heading. A bonus that crosses a level says "Level up!", and after closing, the skills tab shows the new level. No bar for a colonist who can't learn Animals.

**Cooldown** (default 6 in-game hours)
- [ ] After a minigame, the colonist goes off to other work instead of fishing. Selecting them shows "Fishing cooldown: …" in the info panel at the bottom left.
- [ ] Once the cooldown ends, they take fishing work again.
- [ ] If you right-click the fishing zone to order them to fish during the cooldown, they fish normally, but the minigame button is greyed out.
- [ ] Other colonists can still fish and play while one is on cooldown.

**Settings**
- [ ] **Options → Mod settings → Hands-On Fishing**: the settings are in five groups (Controls, Difficulty, Experience, After playing, and Notifications), each indented under its heading. A scrollbar appears only if the window is too short for them (try a larger interface scale in Options → General). **Reset to defaults** is always reachable at the bottom, by scrolling if needed. The sliders and checkboxes change the behavior, and they persist after a restart.
- [ ] Each slider has a small mark at its default, and hovering a slider shows "Default: X." Hovering Difficulty also shows a short guide to the settings (50%, 100%, 150%, 200%) and what changes above 100%.
- [ ] **Reel control 1** and **Reel control 2**: click one, then press a key or mouse button, and it changes. Binding a control to the other one's key swaps them. How to play shows the new controls, and both reel in the minigame. **Reset to defaults** brings back left mouse and Space.

**Notification** (off by default)
- [ ] With **Notify me when a colonist starts fishing** off, no message appears when a colonist starts fishing.
- [ ] With it on, "… has started fishing." appears in the top left when a colonist reaches the spot and starts waiting for a bite, not while they walk there. It appears once per trip, and not again after saving and loading mid-trip.
- [ ] Clicking the message moves the camera to that colonist and selects them, so the **Play fishing minigame** button shows.
- [ ] Guests and quest lodgers don't trigger it.

**Save/load**
- [ ] Saving and loading mid-fish works, with no errors.
- [ ] Adding the mod to an existing save works.

## Forcing uncommon and rare catches

Uncommon fish are 5% of catches and rare catches 1%, so you'd rarely see them by chance. With Development mode on, a fishing colonist gets an extra button, **DEV: Next catch**. Pick a kind of catch, then click **Play fishing minigame**. The mod tries random seeds until Odyssey's own catch roll gives that kind, so winning lands a real catch of that kind. The choice applies to one minigame, then resets to normal odds. Normal players never see this button.

Each kind only works if the conditions for it exist. Otherwise you get a "Couldn't roll…" message and the minigame uses normal odds.

| Kind | What it needs |
|---|---|
| Common | Any water with fish. |
| Uncommon | Water with an uncommon species. Select the fishing zone and open its **Fishing** tab: uncommon fish are listed there. Bigger water is more likely to have one. |
| Rare | A biome with rare catches, and none in the last 5 in-game days. Turn on **Always rare catches** in the debug toolbar's **Debug settings** menu to lift the 5-day limit. (That setting alone doesn't force rare catches; it only removes the limit.) |
| Toxfish | Biotech, and polluted water. Use **Debug actions → Pollute (rect)** over the water. |
| BadOutcome (a bite or escape instead of a catch) | Water with piranha, dogfish, catfish, guppy, tuna, marlin, or frostfish, and no bad outcome in the last 5 in-game days. Turn on **Always negative catches** in **Debug settings** to lift that limit. |

Turn the debug settings off again afterwards.

## Performance testing

The mod's only regular background work is a small check on each person on the map, which drives the "started fishing" notification. After changing that code, measure it with [Dubs Performance Analyzer](https://steamcommunity.com/sharedfiles/filedetails/?id=2038874626). Make two recordings, one with the notification off and one with it on while colonists walk to a fishing spot, which is when the check has the most to do.

Use the same save, game speed, and camera position for both.

1. With both mods active, load a save with a fishing zone and several colonists who can fish.
2. Open Dubs Performance Analyzer. In the **Tick** section, click **Thing Comps** and wait for it to finish loading.
3. Unpause RimWorld. The method only appears once it has run.
4. Find `HandsOnFishing.CompFishingMinigame:CompTickInterval` and click its name. Searching for `CompFishingMinigame` is quickest, because the list is sorted by time and this is usually near the bottom.
5. Open the **Save and Compare** tab at the bottom, and leave **Entries to record** at 2000.
6. **Record with the notification off.** In Mod settings, turn off **Notify me when a colonist starts fishing**. Type `notify off` as the **Label** and click **Record**. When the counter reaches 100%, click the save icon.
7. **Record with the notification on.** Turn the setting on. Type `notify on walking` as the label, send the colonists to fish, and click **Record** while they're walking. Save it the same way.
8. In the list of recordings, click **L** beside `notify off` and **R** beside `notify on walking`. The button for a selected recording is dimmed.

Keep the **Save and Compare** tab open with the method selected while recording. It only records while the tab is showing, and selecting another method discards a recording you haven't saved.

**Reading the results**

- Compare **Avg Time/Call**. The totals depend on how many calls were recorded, which varies between recordings. The table rounds to 0.001 ms, so it often shows 0.000. Divide **Total Time** by **Total Calls** for a more exact figure.
- Expect about 0.0002 ms (0.2 microseconds) per call in both recordings. Small differences are noise.
- If `notify on walking` is several times slower, something slow is running while colonists walk.
- For scale, RimWorld has about 16.7 ms for each tick at normal speed. The Workshop page's FAQ says the mod adds less than 0.2 ms per tick with 50 colonists walking to fish, so update it if that stops being true.

Recordings are saved in `%USERPROFILE%\AppData\LocalLow\Ludeon Studios\RimWorld by Ludeon Studios\Analyzer`.

## Iterating

1. Close RimWorld. Code and XML are only read at startup.
2. Rebuild: `dotnet build Source\HandsOnFishing -c Release`.
3. Start RimWorld again. The links mean it picks up the new build automatically.

Tip: make a save next to the fishing spot and load it from the main menu. If you name the save `autostart`, RimWorld loads it straight away at launch when Development mode is on.

## Reporting problems

The most useful things to send back:
- what you did and what happened
- the full log. Copy it from the in-game log window, or use this file, which is rewritten every launch: `%USERPROFILE%\AppData\LocalLow\Ludeon Studios\RimWorld by Ludeon Studios\Logs\Player.log`
