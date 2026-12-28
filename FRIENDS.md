# Adding a character

Every folder in `friends/` is one character. Add a folder with the nine files below, run `build.bat`, and it appears in the **Character** menu.

| File | What it is |
|---|---|
| `name.txt` | name in English and Russian, for example `Star`, a vertical bar, `Звёздочка` |
| `idle.png` | sitting and blinking |
| `move.png` | running to the right; the program mirrors it for the left |
| `sleep.png` | sleeping |
| `call.png` | calling you for a break |
| `tap.png` | tapping; the first half is one hand, the second half the other |
| `call.wav`, `done.wav`, `snore.wav` | call, end of the break, snoring |

Each picture is one horizontal strip of 304×268 frames on a transparent background, with the feet at y = 232. The three friends here use 24 frames for `idle` and `sleep`, 12 for `move` and `call`, and 8 for `tap`.

To turn the snoring off, set `SnoreSeconds = 0` at the top of `Bzik.cs`.
