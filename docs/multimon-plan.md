# Multi-monitor roadmap

Status: **deferred** (2026-12-05). Evaluated and postponed: simultaneous dual-screen use is not a strong need and the trial-and-error cost is high. Kept for future reference. V3.01 manages the primary display only.

## Goal

Each display gets its own color mode, per-mode tuning, and gamut clamp target:

- Extended mode: both screens on, managed independently.
- External only: laptop panel off, all controls apply to the external display.
- Mirror mode: both screens show the same image; only the primary's profile is applied (a single image cannot have two gamuts).

## Current limitations

| Area | Now | Needs |
|---|---|---|
| Device | first active display (`\\.\DISPLAY1`) | one device per display |
| LUT | one desktop DC | per-display DC (`CreateDC` / HMONITOR) |
| EDID | single panel | enumerate all active displays |
| ICC | single association instance | per-display instance (EDID matching already exists) |
| Config | one `mode` / `par_*` | keys per display (`mode@BOE0A69`) |
| UI | one set of tiles | display selector, state follows selection |
| Watchdog | primary only | per-display re-apply |

## Phases

### P1 — detection + selector (light)

- Enumerate displays, add a display picker to the panel.
- Per-display LUT application.
- External display defaults to following the primary mode; clamp stays primary-only for now.
- No change for single-display users.

### P2 — independent modes and clamp

- Per-display config (`mode@id`, `par_*@id`, `clamp_target@id`).
- FoxClamp generates and associates profiles per display (names include the display id).
- Hot-plug handling: new display gets defaults, removed display is cleaned up.
- Watchdog per display.

### P3 — edge cases

- Mirror mode policy.
- HDR detection (SDR LUT/clamp should not fight HDR).
- OLED/TV specifics (ABL, TV picture processing).
- Per-display DPI, external-only mode.

## Testing plan (LG G5 OLED via HDMI 2.1)

Setup: TV input labelled **PC**, picture mode **Game Optimizer**, TruMotion/energy saving off, HDMI Ultra HD Deep Color on; Windows extended mode, SDR first.

Cases:

1. Laptop = Gamer, TV = sRGB, independent.
2. TV switches to P3 / AdobeRGB; laptop unchanged.
3. TV native mode (identity LUT, clamp off).
4. Unplug/replug HDMI: state restored, no crash, no stale profiles.
5. TV-only mode (lid closed).
6. Mirror mode: no crash, no fighting.
7. Restart FoxColor / reboot: state persists.
8. (P3) HDR behaviour.

## Risks

- Secondary-display LUT support varies by GPU/output path.
- TV picture processing can mask or distort the clamp.
- OLED ABL shifts white point/luminance during comparison.
- ICC association on TVs may stack with the TV's own colour management.

