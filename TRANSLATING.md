# Translating Hands-On Fishing

All of the mod's player-facing text can be translated. Only dev-mode tools and log messages stay in English, as they do in RimWorld itself. English is the source language: any text a translation leaves out is shown in English, so a partial translation still works.

## Two ways to share a translation

- **Send it to the author** (a pull request, or the files themselves), so it ships with the mod. This is the preferred way: it stays in step with new versions.
- **Publish it as your own small mod.** Make a mod with just a `Languages/` folder laid out as below, set it to load after Hands-On Fishing, and list Hands-On Fishing as a dependency. RimWorld merges it in.

## What to translate

Copy the English files into a folder for your language, then translate the text between the tags. Don't change the tag names.

```
Languages/
  English/Keyed/HandsOnFishing.xml          the source text
  French/                                   your language (see "Folder names" below)
    Keyed/HandsOnFishing.xml                all the minigame's text
    DefInjected/ThoughtDef/Thoughts_HandsOnFishing.xml   the mood thought
```

The mood thought's text lives in its def, not in `Keyed`, so it needs a `DefInjected` file of its own:

```xml
<?xml version="1.0" encoding="utf-8"?>
<LanguageData>
  <HOF_LandedByHand.stages.0.label>landed a fighter</HOF_LandedByHand.stages.0.label>
  <HOF_LandedByHand.stages.0.description>That fish put up a real fight, and I won. What a rush!</HOF_LandedByHand.stages.0.description>
</LanguageData>
```

## Folder names

Use the name of RimWorld's own language folder, such as `French (Français)`, or just the part before the bracket, such as `French`. RimWorld ignores a folder it doesn't recognize.

## Arguments in braces

Text in braces is filled in by RimWorld. Keep them, but move them wherever your grammar needs them.

- **Numbers** such as `{0}`, `{FISHING}`, `{BONUS}`, `{GAIN}`, and `{PERCENT}`: keep every one.
- **Names and phrases** such as `{CATCH}`, `{STYLE}`, `{SKILL}`, `{KEY1}`, and `{PROGRESS}`: keep these too. They're filled in with text that's already translated.
- **The colonist**, `{PAWN_nameDef}`: you can use any of RimWorld's forms of it, such as `{PAWN_pronoun}`, `{PAWN_possessive}`, or `{PAWN_gender ? ... : ...}` for words that change with gender.
- Don't add arguments the English text doesn't have. RimWorld can't fill them in.

`\n` starts a new line, and `<b>...</b>` makes text bold. Keep both.

## Checking your translation

In RimWorld, turn on Development mode, switch to your language, and play the minigame. Long words may need shorter phrasing to fit the window's buttons.

If you have the .NET SDK, `powershell -ExecutionPolicy Bypass -File ./Tools/Check.ps1` (or just `dotnet test Tests/HandsOnFishing.Tests`) checks every translation for keys that don't exist in English, arguments RimWorld can't fill in, missing number arguments, translated defs the mod doesn't have, and folder names RimWorld won't recognize.
