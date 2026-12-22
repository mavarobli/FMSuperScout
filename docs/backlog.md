# Backlog

What is still open (November 2026, after 1.7.0). Done work is in [CHANGELOG.md](../CHANGELOG.md);
the old, longer backlog is in the git history.

## Features (from GitHub issues)

- **Best XI** (#20), with code in the closed PR #24 by iamPurity. Most requested. Plan: smaller
  PRs on current main, or port it with credit.
- **League / club overview** (#22), also part of PR #24.
- **Custom attribute weighting** (#21), with a note that only the default weighting is backed by
  testing data.
- **Per-position meta and position proficiency** (#18, #19, #28). The dump already has natural
  and accomplished positions (`posNat`, `posArr`); waiting for solid data on the weighting.
- **UID column** (#30): the UID is in the dump (`id`), just not shown.

## Mac

- Intel Macs: built, never run.
- Only the Steam version of FM27; Epic not supported yet (other start route, no `SteamAppId`).
- Check that the game version is read on the Mac since 1.7.0 (diagnostics: "game_plugin 27.0").
- No F9 (would need keyboard-monitoring permission for FM).

## After FM patches

- **FM 27.1** (20 November 2026) and **FM 27.2** (27.2.1, checked 22 December 2026): layout
  unchanged, checked on Windows. Still to check on the Mac ("= gemeten ✓" in diagnostics,
  `docs/macos.md`).
- Layout self-check (`core/SelfCheck.cs`): thresholds measured on Windows (27.2.1) and a
  FM 26.3 save. Check the `ZELFCHECK` section of a Mac scan once, especially criterion B
  (on the Mac the classes are recognised by name, not by offset).

## Known limitations

- In-game date comes from the next fixture of your team; during breaks it can run up to two
  weeks ahead.
- Market value estimate (for the minority without a value in memory) underrates strong players
  at small clubs. See `docs/value-model.md`.
- Installer and Mac app are not code-signed (deliberately: signing would publish a real name).

## Distribution

- FM-Arena thread: update once the site is back (it was down on 2 November because of an outage at
  its host).
- FM-Base: account blocked, appeal sent.
- FMScout download page: waiting for the site admin.
