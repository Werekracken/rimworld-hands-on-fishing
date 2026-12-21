# How the minigame works

This describes the exact rules, with the numbers the code uses. The rules live in `Source/HandsOnFishing/FishingMinigame.cs`. If you change a number there, update it here too.

## Units

Every height and position is a fraction of the **water bar**, the tall blue column on the left. 0% is the bottom, 100% is the top. Speeds are in "bar heights per second", so a speed of 100%/s crosses the whole bar in one second.

## The window

On the left are the water bar, then the **Catch** meter (green) and the **Tension** meter (orange). All the text is on the right, in three sections separated by lines:

1. **How to play.** Always shown.
2. **Status.** In large colored text: what's happening right now ("Something's biting!", the countdown, surge warnings, then the result). Under it, what's hooked and how it fights, for example "Hooked: Bass. It sweeps slowly from end to end."
3. **Result.** Appears when the minigame ends: the experience earned and what happens next.

## What decides each minigame

Four things are set when the minigame starts and don't change during it:

| What | How it's chosen | What it affects |
|---|---|---|
| **Reel zone size** | The colonist's Animals skill, scaled by the Difficulty setting | How easy it is to keep the fish covered |
| **Fight style** | Random: steady, darter, or diver, each 1 in 3 | How the fish moves |
| **Fish strength** | How rare the catch is, plus a little randomness, then shifted by the Difficulty setting | Fish speed, surge frequency, catch bar drain |
| **The catch** | Odyssey's own catch roll | What you get for winning, and the fish strength (see "What's on the hook") |

## Fish strength

| Catch | Strength (Difficulty 100%) |
|---|---|
| Common fish, toxfish | 0.23–0.31 |
| Uncommon fish, and bad outcomes (a bite or escape) | 0.35–0.43 |
| Rare catch | 0.47–0.55 |

Each catch is a base value (0.27, 0.39, or 0.51) plus or minus a random 0.04. Bad outcomes count as uncommon because they come from uncommon species such as piranhas and marlins. The Difficulty setting then adds to or takes away from the strength (see "The Difficulty setting"), and the result is kept between 0 and 1.

The minigame doesn't show the fish strength. The fight style is shown under the status ("It sweeps slowly from end to end.", "It darts, then holds still!", "It hugs the bottom, then bolts up.") once the countdown ends, so the player discovers it by playing. In dev mode, it shows from the start, for testing.

## Starting

The window opens with everything still. The fish and the reel zone both start in the middle, and nothing happens until you press **Start**, so you can read the window first. Start runs a 3-second countdown in the status, then the minigame begins.

Closing the window before Start (with **Cancel** or Esc), or during the countdown, cancels the minigame with no effect: no XP, no cooldown, and the colonist keeps fishing.

## The reel zone (the green box)

There is one zone: the green box you move. The fish counts as "in the zone" when the **center** of the fish picture is between the zone's top and bottom edges. The picture is bigger than a point, so it can look like it's touching the zone while its center is outside.

**Size**, from the colonist's Animals skill when the minigame starts:

| Animals skill | 0 | 5 | 10 | 15 | 20 |
|---|---|---|---|---|---|
| Zone height | 20% | 22.5% | 25% | 27.5% | 30% |

It grows by 0.5% of the bar per skill level. The Difficulty setting then scales it (see "The Difficulty setting"). Skill affects nothing else in the minigame. Passion only affects the XP.

Zone size has a steep effect at the small end. In testing, a zone below about 18% became nearly impossible to hold on a fish, because the zone's own bobbing up and down is then bigger than the zone.

**Movement:**
- Holding either reel control (by default the left mouse button and Space; both can be changed in the mod settings) pushes the zone up with an acceleration of 260%/s². Letting go lets it fall at 200%/s².
- Its speed is capped at 120%/s either way.
- It has momentum. Letting go while it's rising, it keeps rising briefly before falling. Starting from rest, it takes about half a second to reach top speed.
- At the bottom, if it hits faster than 20%/s, it bounces back up at 35% of that speed. Otherwise it stops.
- At the top, it stops.

## The fish

**Where it can go:** between 2% and 98% of the bar.

**How it moves:** the fish always swims toward a target spot. It picks a new target when it gets within 6% of the current one, or when a timer runs out, whichever comes first. A Darter holding still, and a Diver wobbling near the bottom, wait for the timer instead.

Its speed toward the target is 3 × the distance left, capped by its top speed. For example, a target 20% away gives 60%/s. This means the fish slows down as it arrives, and it only reaches top speed when the target is far away. Short moves are slow no matter how strong the fish is.

**Top speed:**

> (70% + 140% × strength) per second
> × the fight style's speed: Steady ×0.35, Diver ×1, Darter ×1.6
> × (1 − 0.5 × tiredness), as the fish tires
> × 1.8 during a surge

With the default difficulty, and before the style's speed, a fresh fish's top speed is 102–113%/s for common catches, 119–130%/s for uncommon, and 136–147%/s for rare.

**Tiring:** the fish tires as the fight goes on, whatever the catch bar does. Its tiredness rises steadily from 0 when play begins to 1 after 40 seconds of play. At 100% difficulty and below, a fully tired fish moves at half speed everywhere, not just at top speed, because tiredness also slows how fast it heads for each target. It also surges less often (see "Surges"). So a long fight slowly swings the player's way. Above 100%, the fish tires less (see "The Difficulty setting"): at 200%, a fully tired fish is only 20% slower.

**The fight styles.** Each has its own pattern, so a player can learn to read it. Steady is slow with a wide range, and Darter is fast with a short range.

| Style | Speed | Acceleration (×1.8 in a surge) | Pattern | A surge |
|---|---|---|---|---|
| Steady | ×0.35 | 240%/s² | Slow sweeps from one end to the other: each target is in the other half of the bar (8–38% or 62–92%). It never stops. | Turns it around mid-sweep. |
| Darter | ×1.6 | 700%/s² | A quick dash of 15–35% up or down, then it holds still for 0.2–0.5 seconds. A dash past 6% or 94% goes the other way. | A long run of 40–65%. |
| Diver | ×1 | 400%/s² | Wobbles between 15% and 40%, with a new spot every 0.6–1.2 seconds. Each time, 15% of the time it bolts up to 60–90% instead, then plunges straight back. | A bolt up to 60–90%. |

The balance bot shows how different they look: Darters are still about a third of the time, Divers spend about 45% of their time in the bottom third of the bar (the others about 20%), and Steady fish turn around least often.

Targets are always kept between 3% and 97%.


## Surges

A surge is a burst of strength.

- **Timing:** the time between surges is random, 3 to 6 seconds, multiplied by (1.2 − 0.5 × strength). With the default difficulty, that's about 3.1–6.5 seconds for common catches and 2.8–5.8 seconds for rare ones. The gap is also multiplied by 1 + tiredness (less above 100% difficulty, where the fish tires less), so a fully tired fish surges half as often. Stronger fish surge more often. The first surge comes that long after the countdown.
- **Warning:** for the last 0.75 seconds before a surge, the water bar's outline pulses orange, and the status says "A surge is coming!". The fish looks normal.
- **The surge:** lasts 1.0 to 1.6 seconds. The water bar's outline turns solid orange, the fish turns orange with a "!", and the status says "Surge! Go easy on the line." The fish's top speed and acceleration are both multiplied by 1.8, and it immediately heads somewhere new, as each fight style's table row says.

A surge doesn't directly change the catch bar. It's dangerous for two reasons: the fish is hard to follow, and following it with the reel held builds tension.

## The catch bar (green, beside the water)

- Starts at **35%**.
- While the fish is in the zone, it fills at **20% per second** at 100% difficulty and below, and more slowly above it (18% at 150%, 16% at 200%). At 20%, from the start, that's about 3.25 seconds of continuous cover to land the fish.
- While the fish is out of the zone, it drains at **11.5% + 12% × strength** per second: about 15%/s for common catches up to 18%/s for rare ones, with the default difficulty. From the start, the fish escapes after about 1.9 to 2.4 seconds out of the zone.
- **100%:** you land it. **0%:** it gets away.

Filling is faster than draining, so a slip costs less than the same time spent on the fish gains.

## The tension bar (orange, beside the catch bar)

- Tension rises only when **all three** are true: the fish is surging, you're holding the reel, and the fish is either in your zone or climbing. It rises at **130% per second**, so about 0.8 seconds of that snaps the line from empty.
- Otherwise it falls: 30% per second during a surge, 25% per second the rest of the time.
- It doesn't reset between surges. Back-to-back surges can snap a line that was already strained.
- At 100%, the line snaps and you lose the fish. If the line snaps and the catch bar fills at the same moment, the snap wins.
- The reel zone turns from green to red as tension rises.

So during a surge you have a choice: keep reeling to stay on the fish and risk the line, or let go, let the zone fall, and risk the fish leaving it. Chasing a climbing fish strains the line too, even before it's back in your zone. A diving fish is safe to chase, because chasing it down means letting go.

## The Difficulty setting

The Difficulty slider goes from 50% to 200%, in steps of 5%. Its intent:
- **100%** (the default) is a fair challenge for most players, and where the rest of this document's numbers apply.
- **50%** is for players new to this kind of minigame, or anyone who wants it gentler. The XP only drops to ×0.75, so choosing it is never a punishment.
- **150%** is for players who find 100% easy: noticeably harder, but not unreasonable.
- **200%** is brutal, for players who have mastered the minigame. Landing a fish there should feel like an achievement.

Below 100%, the setting weakens the fish and grows the zone. Above it, it does the opposite, and two more effects kick in (see 4 below), so the top of the range stays hard for the best players. Hovering the slider in the mod settings shows this guide in short.

The setting changes four things.

**1. Fish strength** goes up or down by 0.3 for every 100% away from normal: 0.15 weaker at 50%, 0.15 stronger at 150%, and 0.3 stronger at 200%. It's a fixed amount rather than a multiplier, so it matters as much for a common fish as for a rare one. Strength affects the fish's top speed, how often it surges, and how fast the catch bar drains.

**2. Reel zone size** is multiplied by 1 + 0.25 × (1 − setting): 12.5% bigger at 50%, 12.5% smaller at 150%, and 25% smaller at 200%. This has the biggest effect on play, since the zone is what the player has to manage.

| Difficulty | Zone (skill 0 – skill 20) | Strength, common – rare | Top speed before style, common – rare | Catch bar drain |
|---|---|---|---|---|
| 50% | 22.5% – 33.8% | 0.08–0.16 – 0.32–0.40 | 81–92 – 115–126%/s | 12.5–16.3%/s |
| 100% | 20% – 30% | 0.23–0.31 – 0.47–0.55 | 102–113 – 136–147%/s | 14.3–18.1%/s |
| 150% | 17.5% – 26.3% | 0.38–0.46 – 0.62–0.70 | 123–134 – 157–168%/s | 16.1–19.9%/s |
| 200% | 15% – 22.5% | 0.53–0.61 – 0.77–0.85 | 144–155 – 178–189%/s | 17.9–21.7%/s |

**3. The minigame's XP** is multiplied by the setting above 100% (×1.5 at 150%, ×2 at 200%), and by 1 − 0.5 × (1 − setting) below it (×0.75 at 50%). Harder settings pay more per fish, but they only pay off for players who still land most fish: with the balance bot's landing rates and about 90 XP for a lost fish, an average player at Animals 10 expects about 340 XP per minigame at 100% but about 170 at 150%, while an experienced one earns about 480 at 100% and about 485 at 150%. At 200%, even the experienced bot drops to about 235. Players better than the bot, who still land most fish at the top settings, earn the most. Below 100% the multiplier falls only half as fast, so players who need the easier setting lose little, and easy is never the best way to earn XP. The settings show the multiplier under the slider, and the result shows it when it isn't ×1.

**4. Above 100% only, the catch bar fills more slowly and the fish tires less,** so the top of the range stays hard for players who have mastered the rest. For every 100% above normal, the fill rate drops by 20% of itself (16%/s at 200%) and the fish's tiring drops by 60% of itself (a fully tired fish is 20% slower at 200%, instead of 50%). At 100% and below, neither changes.

It does **not** change the reel zone's movement, how fast tension builds, or the surge warning time.

## How hard is it?

These are results from the balance bot in `Tools/BalanceBot` (see the README), with 1,000 minigames for each number. It has two simulated players, and both play like people rather than machines:
- **Average player:** reacts about 0.22 seconds after something changes, misjudges the fish's position slightly, and ignores surge warnings in 30% of minigames.
- **Experienced player:** reacts in about 0.17 seconds, misjudges less, and ignores surge warnings in 10% of minigames.

Real players will differ, but the trends hold.

At the default Difficulty (average / experienced player):

| Animals skill | Common | Uncommon | Rare |
|---|---|---|---|
| 0 | 10% / 80% | 5% / 65% | 4% / 41% |
| 2 | 18% / 85% | 10% / 69% | 5% / 54% |
| 5 | 33% / 91% | 19% / 80% | 12% / 65% |
| 10 | 61% / 96% | 46% / 90% | 33% / 81% |
| 20 | 92% / 99% | 86% / 99% | 77% / 95% |

Most lost fish get away, but the line snaps in about 6–15% of minigames for the average player and 1–8% for the experienced one, more often at low Animals skill.

Common fish at each Difficulty (average / experienced player):

| Animals skill | 50% | 100% | 150% | 200% |
|---|---|---|---|---|
| 0 | 53% / 96% | 10% / 80% | 1% / 18% | 0% / 1% |
| 2 | 67% / 98% | 18% / 85% | 0% / 26% | 0% / 1% |
| 5 | 79% / 98% | 33% / 91% | 2% / 39% | 0% / 2% |
| 10 | 91% / 99% | 61% / 96% | 5% / 58% | 0% / 7% |
| 20 | 97% / 100% | 92% / 99% | 37% / 85% | 2% / 28% |

So 50% suits someone new to this kind of minigame, 100% is a fair challenge for someone who has played minigames like it, 150% is hard even for them, and 200% is for players who have mastered it. The bots lose almost every fish at 200%, but they're tuned to play like ordinary people. A player who has mastered the minigame does much better.

Earlier versions were tuned with bots that reacted in 0.06–0.12 seconds, faster than any person, which made the real minigame far too hard.
## What's on the hook

What's on the hook sets the fish strength (see "Fish strength"): rarer catches fight a little harder. Everything else is the same for every catch. The fight style is random every minigame, so a seal corpse can "dart" too. For rare catches, which often aren't fish, the window names the item but doesn't describe how it swims.

The catch itself is decided by Odyssey's own catch roll when the minigame starts. The window shows it: its picture is the fish in the water bar, and the "Hooked:" line names it. The chances are Odyssey's own, roughly:
1. **Rare catch:** about 1%, at most once every 5 in-game days, in biomes that have them.
2. **Toxfish:** only in polluted water with Biotech. The chance grows with the pollution.
3. **Uncommon fish:** 5%, if the water has an uncommon species.
4. **Common fish:** everything else.

Separately, Odyssey can roll a bad outcome instead of a catch, about 2% of the time, such as a piranha bite or a fish that escapes. Bad outcomes are limited to once every 5 in-game days and need the right species in the water. The "Hooked:" line names the fish responsible, and winning triggers that outcome.

## Ending the minigame

| How it ends | Result |
|---|---|
| Catch bar reaches 100% | **Landed.** The colonist immediately lands the catch the window showed, and the fishing trip ends. |
| Catch bar reaches 0% | **Escaped.** The trip ends with no catch. |
| Tension reaches 100% | **Line snapped.** The trip ends with no catch. |
| Give up or Esc after the countdown | Counts as losing the fish. |
| Closed before Start, or during the countdown | Cancelled. Nothing happens. |

## Rewards and cooldown

All amounts below are the defaults, and all can be changed in the mod settings. Each setting's slider has a small mark at its default.

**Animals experience:**
- **Landing the fish:** 500 XP.
- **If it gets away:** 15 XP for every second the fish spent in your zone, up to 300. A long, hard fight is still rewarded, but always with less than landing the fish. (If the settings put this cap above the landing amount, landing pays whichever is higher.)
- These are base amounts at 100% difficulty. The Difficulty setting multiplies them (see "The Difficulty setting"). Then, like all skill XP in RimWorld, they're multiplied by passion (none ×0.35, minor ×1, major ×1.5), learning-rate stats, and ×0.2 once the colonist has learned over 4000 XP that day. When this multiplier is below 1, the result shows it, and says if the daily limit is the reason. For example, a colonist with no passion who has hit the daily limit learns at ×0.07, so 300 base XP becomes 21.
- The colonist keeps the XP they earned while fishing before the minigame started: 0.025 base XP per tick spent waiting for a bite. The result shows "Fishing N + minigame bonus N.", plus any multipliers other than ×1 (difficulty and learning rate). Hovering that line explains the learning rate. The message after closing repeats the skill line: the bonus and how much of a level it gained.
- Under the result, an Animals skill bar shows the colonist's progress toward their next level, in two tones: the progress they already had in gray, then this minigame's bonus in a brighter gray, with how much of the level it gained. At the bottom, just above Done, a line says what closing the window does. If the bonus levels them up, it says so. Each level costs more XP than the last (1,000 from level 0, 10,000 from level 9, 30,000 from level 19), so the same bonus is a much bigger step for a low-skill colonist.

**Mood:** landing the fish gives "landed a fighter", +3 mood for 1 day.

**Cooldown:** after any minigame that wasn't cancelled, the colonist won't take fishing work for 6 in-game hours. Their inspect panel shows the time left.

## Timing

RimWorld is paused the whole time the window is open. The minigame runs on real time instead, so it plays at the same speed whatever RimWorld's speed was. If RimWorld stutters, the minigame skips at most 0.1 seconds of that time, so a long freeze can't make the fish escape while you can't see it.
