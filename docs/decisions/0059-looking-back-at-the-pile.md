# 0059. Looking back at the pile, in public, and cues for computer plays

- **Status:** Accepted (amends [0014](0014-limited-play-review.md): how players reach the reviewable plays, and that everyone sees who is looking; the limit itself is unchanged)
- **Date:** 2026-12-23

## Context

In a playtest on a phone, a round started on a Jack and it seemed the suit had been chosen in advance. Core was correct (a starting Jack allows any suit, and the table said so); most likely a computer player played quickly and the play went unnoticed. The author asked for a way to tap the pile, confirm, and see the last plays (no more than the review limit in [RULES.md](../../RULES.md), ADR 0014), and for computer plays and the starting card to be easier to notice.

Whether looking back is private or seen by the table was the author's call. The author decided it is public: "translucent eye above the viewer while viewing".

## Decision

- **Public viewing.** While a player looks back, everyone sees it:
  - a translucent eye above that player's seat (`ViewerEye.cs`, drawn in code). It fades in and out with card animation on and appears at once with it off; high-contrast cards show it solid with an outline;
  - an event-log line, "<name> is looking back at the pile." ("You're looking back at the pile." for yourself), which screen readers announce like other log lines (ADR 0048);
  - the eye's screen-reader name, "<name> is looking at the pile".
- **Opening and closing.** Tapping or clicking the pile highlights it and offers Check or Cancel beside it (58 px tall targets); a second tap cancels. Enter or controller A on the focused pile does the same. Check opens the view (`PileReview.cs`): the last plays, newest first, with who played and what showed (a stack shows its top card; Inspect works as before). Done, Esc, controller B or a tap outside the panel closes it. Only a player still active in the round can look back.
- **The limit stays `ReviewablePlays`** ([ADR 0014](0014-limited-play-review.md)): the view never holds more, and refreshes live while the game goes on. No rule changes.
- **The game doesn't pause by default.** Like a glance at a real table, computer players keep their pace while you look. A single switch, `TableScreen.LookingBackPausesTable` (static, default `false`), makes viewing hold the table instead, if the author wants that later.
- **Computer players never look back.** No agent sends the action.
- **Core models it as actions and events**, so online play can broadcast it like any other public state:
  - actions `ReviewPlays(player)` and `StopReviewing(player)`, allowed at any time, even out of turn (`Round.Review.cs`);
  - events `ReviewingPlays` and `ReviewingStopped`;
  - queries `Round.IsReviewing(player)` (false once a player is no longer active) and `SeatView.IsReviewing`.
  - Looking back changes nothing else in the round. Like inspecting, it doesn't close an open sneak challenge window ([ADR 0018](0018-challenge-windows-early-and-late-catches.md)).
- **Cues for computer plays and the starting card** (`TableScreen`, `TableFx.Note`):
  - each computer play shows a short note over the pile, "<name> played 5♦", for 1.2 s; it's plain text that appears and disappears when card animation is off;
  - when the starting card changes how the round opens (a Jack or Joker: any suit; a 9: play reverses), a banner names the card, its effect and who goes first, and computer players wait until it has been up for 1.5 s. Screen readers hear the banner;
  - on phones, a tip at the top of the More drawer: "Tip: tap the pile to look back."
  - These sit on top of the pause between plays and don't change it.
- **Practice round:** looking back is always allowed and never counts as a step ([ADR 0046](0046-practice-round-and-tips.md)).
- **Check:** `--smoke --pile-check` (`PileCheck.cs`, debug builds only, ADR 0044) runs headless. It covers the tap, Check and Cancel, the public viewing state and the eye, the `ReviewablePlays` limit while the game goes on, Done, the computer-play notes, and the starting-card hold (`--smoke-seed=15` starts on a Jack with a computer player first; 11 on a 9). It prints "Pile check passed (<layout> layout)". It also runs with `--menu-check`. It calls methods rather than simulating input, because headless Godot routes no input to the UI.

## Consequences

- Players can check what they missed without asking, and everyone knows when someone does, as at a real table.
- The eye, the cues and the timings (1.2 s, 1.5 s) are only checked headless at a faster time scale: how they look and feel, real taps and controller input, phone portrait and what screen readers say need the author's look on a real screen and device.
- Online play gets the viewing state through the same events as everything else; no new hidden information is involved, because the view shows only what `TableView` already shows.
- A later change to make viewing pause the game is one switch, not a rewrite.
