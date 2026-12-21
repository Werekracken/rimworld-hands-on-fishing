# How the minigame works

This describes the exact rules, with the numbers the code uses. The rules live in `Source/HandsOnFishing/FishingMinigame.cs`. If you change a number there, update it here too.

## Units

Every height and position is a fraction of the **water bar**, the tall blue column on the left. 0% is the bottom, 100% is the top. Speeds are in "bar heights per second", so a speed of 100%/s crosses the whole bar in one second.

## The window

On the left are the water bar, then the **Catch** meter (green) and the **Tension** meter (orange). All the text is on the right, in three sections separated by lines:

1. **How to play.** Always shown.
2. **Status.** In large colored text: what's happening right now ("Something's biting!", the countdown, surge warnings, then the result). Under it, what's hooked and how it fights, for example "Hooked: Bass. It swims steadily."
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

The minigame doesn't show the fish strength. The fight style is shown under the status ("It swims steadily.", "It darts around!", "It keeps diving deep.").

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

**How it moves:** the fish always swims toward a target spot. It picks a new target when it gets within 6% of the current one, or when a timer runs out, whichever comes first.

Its speed toward the target is 2.5 × the distance left, capped by its top speed. For example, a target 20% away gives 50%/s. This means the fish slows down as it arrives, and it only reaches top speed when the target is far away. Short moves are slow no matter how strong the fish is.

**Top speed:**

> (70% + 140% × strength) per second
> × (1 − 0.4 × catch bar), as the fish tires
> × 1.8 during a surge

With the default difficulty, a fresh fish's top speed is 102–113%/s for common catches, 119–130%/s for uncommon, and 136–147%/s for rare. A fish on a nearly full catch bar is 40% slower.

**How fast it can change speed** (its acceleration), by fight style:

| Style | Acceleration | During a surge |
|---|---|---|
| Steady | 240%/s² | 432%/s² |
| Diver | 360%/s² | 648%/s² |
| Darter | 600%/s² | 1080%/s² |

This is what makes darters feel twitchy: they can turn around much faster.

**How each style picks targets:**

- **Steady:** keeps going the way it's already swimming, moving 15–40% of the bar each time. 30% of the time it reverses instead. If the target would be past 5% or 95%, it turns around. New target every 0.9–1.8 seconds.
- **Darter:** 35% of the time it shoots to a random spot anywhere from 5% to 95%. Otherwise it moves up to 15% up or down from where it is. New target every 0.6–1.2 seconds.
- **Diver:** mostly hangs low. Its usual targets are between 5% and 55%, weighted toward the bottom: half of them are below 30%. 25% of the time it climbs to somewhere between 50% and 95% instead. New target every 0.7–1.4 seconds.

Targets are always kept between 3% and 97%.

## Surges

A surge is a burst of strength.

- **Timing:** the time between surges is random, 3 to 6 seconds, multiplied by (1.2 − 0.5 × strength). With the default difficulty, that's about 3.1–6.5 seconds for common catches and 2.8–5.8 seconds for rare ones. Stronger fish surge more often. The first surge comes that long after the countdown.
- **Warning:** for the last 0.75 seconds before a surge, the water bar's outline pulses orange, and the status says "A surge is coming!". The fish looks normal.
- **The surge:** lasts 1.0 to 1.6 seconds. The water bar's outline turns solid orange, the fish turns orange with a "!", and the status says "Surge! Go easy on the line." The fish's top speed and acceleration are both multiplied by 1.8, and it immediately heads somewhere new:
  - steady fish: a move of 15–50% of the bar
  - darters: any spot from 5% to 95%
  - divers: a climb to between 50% and 95%

A surge doesn't directly change the catch bar. It's dangerous for two reasons: the fish is hard to follow, and following it with the reel held builds tension.

## The catch bar (green, beside the water)

- Starts at **35%**.
- While the fish is in the zone, it fills at **21% per second**. From the start, that's about 3.1 seconds of continuous cover to land the fish.
- While the fish is out of the zone, it drains at **10% + 12% × strength** per second: about 13%/s for common catches up to 16%/s for rare ones, with the default difficulty. From the start, the fish escapes after about 2.2 to 2.7 seconds out of the zone.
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

The Difficulty slider (50% to 150%, default 100%) changes two things.

**1. Fish strength** goes up or down by 0.3 for every 100% away from normal: 0.15 weaker at 50%, 0.15 stronger at 150%. It's a fixed amount rather than a multiplier, so it matters as much for a common fish as for a rare one. Strength affects the fish's top speed, how often it surges, and how fast the catch bar drains.

**2. Reel zone size** is multiplied by 1 + 0.25 × (1 − setting): 12.5% bigger at 50%, 12.5% smaller at 150%. This is the bigger of the two effects, since the zone is what the player has to manage.

| Difficulty | Zone (skill 0 – skill 20) | Strength, common – rare | Top speed, common – rare | Catch bar drain |
|---|---|---|---|---|
| 50% | 22.5% – 33.8% | 0.08–0.16 – 0.32–0.40 | 81–92 – 115–126%/s | 11.0–14.8%/s |
| 100% | 20% – 30% | 0.23–0.31 – 0.47–0.55 | 102–113 – 136–147%/s | 12.8–16.6%/s |
| 150% | 17.5% – 26.3% | 0.38–0.46 – 0.62–0.70 | 123–134 – 157–168%/s | 14.6–18.4%/s |

It does **not** change the reel zone's movement, how fast the catch bar fills, how fast tension builds, or the surge warning time.

## How hard is it?

These are results from the balance bot in `Tools/BalanceBot` (see the README), with 1,000 minigames for each number. It has two simulated players, and both play like people rather than machines:
- **Average player:** reacts about 0.22 seconds after something changes, misjudges the fish's position slightly, and ignores surge warnings in 30% of minigames.
- **Experienced player:** reacts in about 0.17 seconds, misjudges less, and ignores surge warnings in 10% of minigames.

Real players will differ, but the trends hold.

At the default Difficulty (average / experienced player):

| Animals skill | Common | Uncommon | Rare |
|---|---|---|---|
| 0 | 16% / 62% | 9% / 44% | 6% / 33% |
| 2 | 23% / 70% | 14% / 54% | 9% / 44% |
| 5 | 40% / 83% | 24% / 71% | 17% / 57% |
| 10 | 67% / 92% | 52% / 86% | 38% / 76% |
| 20 | 92% / 98% | 87% / 98% | 81% / 95% |

Most lost fish get away, but the line snaps in about 7–16% of minigames for the average player and 1–10% for the experienced one, more often at low Animals skill.

Common fish at each Difficulty (average / experienced player):

| Animals skill | 50% | 100% | 150% |
|---|---|---|---|
| 0 | 61% / 91% | 16% / 62% | 3% / 18% |
| 2 | 72% / 94% | 23% / 70% | 3% / 29% |
| 5 | 82% / 97% | 40% / 83% | 8% / 41% |
| 10 | 93% / 98% | 67% / 92% | 20% / 58% |

So 50% suits someone new to this kind of minigame, 100% is a fair challenge for someone who has played minigames like it, and 150% is hard even for them.

Earlier versions were tuned with bots that reacted in 0.06–0.12 seconds, faster than any person, which made the real minigame far too hard.
## What's on the hook

What's on the hook sets the fish strength (see "Fish strength"): rarer catches fight a little harder. Everything else is the same for every catch. The fight style is random every minigame, so a seal corpse can "dart around" too. For rare catches, which often aren't fish, the window names the item but doesn't describe how it swims.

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
- These are base amounts. Like all skill XP in RimWorld, they're multiplied by passion (none ×0.35, minor ×1, major ×1.5), learning-rate stats, and ×0.2 once the colonist has learned over 4000 XP that day. When this multiplier is below 1, the result shows it, and says if the daily limit is the reason. For example, a colonist with no passion who has hit the daily limit learns at ×0.07, so 300 base XP becomes 21.
- The colonist keeps the XP they earned while fishing before the minigame started: 0.025 base XP per tick spent waiting for a bite. The result shows "fishing + minigame bonus = total".

**Mood:** landing the fish gives "landed a fighter", +3 mood for 1 day.

**Cooldown:** after any minigame that wasn't cancelled, the colonist won't take fishing work for 6 in-game hours. Their inspect panel shows the time left.

## Timing

RimWorld is paused the whole time the window is open. The minigame runs on real time instead, so it plays at the same speed whatever RimWorld's speed was. If RimWorld stutters, the minigame skips at most 0.1 seconds of that time, so a long freeze can't make the fish escape while you can't see it.
