# Laying out a game screen

A game screen is a frame the size of the window, not a page that grows with its content. `.mp-screen`, the `main` each
page draws in, does not scroll: what does not fit is cut off.

## The frame

- The play area takes most of the screen. Lay the screen out as a few regions with grid or flex, such as a thin HUD,
  the play area and a control bar, and give the play area the rest with `minmax(0, 1fr)` or `flex: 1`. Controls the
  player needs only now and then float over the play area instead of taking a row.
- Help texts and instructions do not go on the screen, where they take space from the play area for the whole game.
  Put them in a dialog the player opens.
- A grid or flex item does not shrink below its content, so one full region pushes the others off the screen. Give
  regions `min-width: 0` and `min-height: 0`, or grid tracks `minmax(0, 1fr)`.
- On a small window, hide the surroundings (logo, tagline, side feeds) with `@media (max-height: ...)` and
  `(max-width: ...)` before shrinking the play area. Never fall back to scrolling.
- Size the play area's contents from the play area: `container-type: size` on it, and `cqw`/`cqh` inside it. Size
  containment ignores the content, so the play area must take its size from its parent, as a `minmax(0, 1fr)` track
  or a `flex: 1` item.
- Keep text and controls clear of a phone's notch and home indicator by adding `env(safe-area-inset-*)` to a region's
  padding. Backgrounds run to the edges.

## Nothing moves when something appears

An element that appears, disappears or changes size moves everything after it, and the player taps the wrong thing.

- Anything that comes and goes has a slot that is always rendered at a fixed size, with the `@if` inside it. Or switch
  `visibility` or `opacity` instead of removing the element. A loading placeholder has the size of its content.
- Toasts, prompts, tooltips and dialogs sit over the screen (`position: absolute` or `fixed`, `popover`, and
  `GameDialog` for a dialog, see [`web-client.md`](web-client.md#dialogs)), never in the flow.
- Numbers use `font-variant-numeric: tabular-nums`, and names end in `text-overflow: ellipsis`. A control that becomes
  unavailable stays in place, disabled.
- Motion uses `transform`, never `width`, `height`, `margin` or `top`. Firefox draws an element moved by layout
  properties, or by a `transform` that code changes every frame, at whole pixels, so slow movement steps. Move things
  with a CSS animation or transition, and give an element that code moves every frame `will-change: transform`.

## Scrolling and zoom

Give an area that must scroll, such as a long list, `overflow-y: auto`. The regions around it stay in place.

The player cannot zoom. To let them, remove `maximum-scale=1.0, user-scalable=no` from the viewport tag and the
`gesturestart` handler in `WebClient/wwwroot/index.html`.

## Checking the fit

Call `ExpectScreenFitsAsync` (`WebClient.Tests/GamePageTest.cs`) from each screen's test. It checks that the screen
fits each of `SupportedWindowSizes` there. That list starts with one desktop browser window: set it to the windows of
the devices the game targets.
