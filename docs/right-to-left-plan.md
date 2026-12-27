# Plan: right-to-left support

**Status: future enhancement, not started.** Written on 27 December 2026.
Only the fonts have been added so far (see [Fonts](#fonts)).

The goal is Hebrew and Arabic in `Blade.MG.UI`, with Game Studio as the first app to try it on.

## Where things stand

- There's no right-to-left code at all.
- **Text:** all normal text is drawn by one method, `UIRenderer.DrawString`, which helps. Characters are drawn
  in typing order, so Hebrew comes out backwards, and Arabic letters don't join.
- **Text boxes:** the cursor, selection and mouse clicks all assume text runs left to right
  (`TextEntryVisuals.cs`, `TextEntryControl.cs`).
- **Layout:** `StackPanel`, `Grid`, `DockPanel`, `ScrollPanel` and others each place their children from the left.
- **FontStashSharp 1.6.2**, which is already used, has a place to plug in a text shaper (`ITextShaper`), but
  doesn't come with one.

## Steps

| # | Step | Size | Result |
|---|---|---|---|
| 1 | **Trial:** draw mixed Hebrew, Arabic and English with a shaper and fallback fonts | Small | Proves the riskiest part first |
| 2 | **Text display:** correct order and joined letters, with measuring to match | Medium | Labels, buttons and menus read correctly |
| 3 | **`FlowDirection` setting:** left-to-right, right-to-left or inherited, for a window or a single control | Small | The switch everything else uses |
| 4 | **Mirrored layout:** panels, scrollbars, tabs, trees, menus, sliders and margins | Large | The whole screen flips |
| 5 | **Text editing:** cursor, selection, clicking, arrow keys and accents in mixed text | Large | Text boxes work properly |
| 6 | **Extras:** Hebrew and Arabic pages for the on-screen keyboard, an example page, and Left/Right keys in trees, tabs and sliders | Medium | |

Steps 1 and 2 are useful on their own, so it's possible to stop there. Start with step 1, and update this plan
with what it shows.

## Main choices

- **Left and Right mean "start" and "end"** in a right-to-left window, as in WPF. Existing screens then flip
  without being rewritten.
- **Some things never flip:** Game Studio's tile map, animation frames and design surface, and images.
- **The default stays left-to-right**, so existing apps shouldn't change. Confirm that with the current tests and
  by comparing screenshots before and after.

## Risks

- **Consoles:** HarfBuzz, the usual shaper for Arabic, is native code and may not be available there. Hebrew only
  needs reordering, which can be plain C#.
- **Mixed text editing** is the hardest part. One selection can appear as two separate blocks on screen.
- **Layout caching:** a change of direction must also refresh the saved layouts (`UIComponent.ArrangeSelf`) and
  render caches, or parts of the screen will stay unflipped.

## Fonts

Noto Sans Hebrew and Noto Sans Arabic (regular) are built into the library, from `Source/Blade.MG.UI/Fonts`.
They're under the SIL Open Font License, which is next to them and has to be distributed with them. The "Default"
font uses them for letters it doesn't have. An app's own font can too, with
`FontService.RegisterFallbackFonts("MyFont")`.

Until step 2 is done, the letters show, but Hebrew is in the wrong order and Arabic isn't joined. Arabic also
comes out smaller and fainter than the text around it, and can be cut off at the bottom. FontStashSharp probably
scales each font by its full line height, which is larger for Noto Sans Arabic. Look at this during the trial.

## Still to decide

1. **Which languages?** Hebrew alone is much simpler. Suggestion: plan for both, but deliver Hebrew first.
2. **Will apps using this run on consoles?** If so, look for a shaper without native code during the trial.
3. **Should Game Studio itself be right-to-left?** Its text is English and written directly in the code, so it
   would need translating first. Suggestion: leave it as it is, and only make sure Hebrew and Arabic names
   display and can be typed.
