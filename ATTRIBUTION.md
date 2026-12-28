# Where everything comes from

Bzik the cat, December 27, 2026. Star, Knot and Bzik Climber added December 28, 2026. Project owner: Oleksandr Latyntsev.

**All pictures of the characters were made with AI.** So were the code and the sounds.

Two names are easy to mix up here. *Bzik* is the cat. *Bzik (AI assistant)* is a member of the owner's AI team who drew him.

| Part | Made by | From what | How we know |
|---|---|---|---|
| `Bzik.cs`, `build.bat` | Claude, at the owner's request | written from scratch, see the note on Cat Cursor | checked |
| Idea of paw tapping | Bzik (AI assistant) | his own earlier version of the program | checked |
| 8 original pictures of the cat | Bzik (AI assistant) with Muse Image by Meta | views of a 3D model made by Claude, and the owner's choices | as told by Bzik (AI assistant) |
| `art/*.png`: running, waving, blinking, breathing | Claude, with a Python script | only those 8 pictures, nothing new was generated | checked |
| `art/meow.wav`, `art/purr.wav` | Claude | computed by `tools/sounds.js`, no recordings or sound libraries | checked: the code reproduces both files sample for sample |
| Name, colouring, character | Oleksandr Latyntsev | he chose from options prepared by Claude | checked |
| Pictures of Star, Knot and Bzik Climber (Звёздочка, Узелок, Бзик-альпинист), `friends/*/*.png` | Bzik (AI assistant) with Muse Image by Meta | the owner's descriptions: a chubby yellow star with rosy cheeks, a turquoise rope tied in a bow, and Bzik (AI assistant) himself as a little climber with a turquoise helmet, a headlamp, a blue jacket and an orange rope | as told by Bzik (AI assistant) |
| Animation of these three | Bzik (AI assistant), `tools/make_public_friends.py`; shadows, transparency and blinking corrected by Claude, `tools/polish_friends.py` | only the pictures above | the correction step checked; the first script needs the source sheets, which are not in this repository |
| `friends/*/*.wav`: knocking, snoring | Bzik (AI assistant) | computed by `tools/friend_sounds.py`, no recordings or sound libraries | checked: the code reproduces all nine files sample for sample |
| Names Star and Knot | Oleksandr Latyntsev | his choice | checked |
| `media/` | Claude | an animation, not a screen recording: the characters, sounds and background of this project, Inter typeface (SIL OFL) | checked |

## How the pictures were made

As described by Bzik (AI assistant):

1. The sitting cat was generated from a view of the 3D model and a description of his looks. The other poses were generated from that picture and views of the poses. The paw taps and running phases are edits of finished pictures.
2. No photographs, stock images or existing drawings were used as input.
3. The plain background was cut out with a script. The generator's metadata was lost in that step.

The European Muse terms (muse.ai/terms-eu-uk, read on December 27, 2026) neither allow nor forbid commercial use explicitly and do not say who owns generated pictures. They make the user responsible for the result.

## Cat Cursor

The idea of a cat that runs after the mouse comes from [Cat Cursor](https://github.com/brocketdesign/cat-cursor) by brocketdesign. None of its code, art or sounds are included.

Claude looked through that repository before starting and saw some lines of its code, but not the files with the drawing and the moves. A few declarations of Windows functions came out almost the same, and were rewritten from the Microsoft documentation.

## Other people's software

The program uses only what comes with Windows: the .NET Framework and system libraries. There are no third-party packages.

## Licenses

| Part | Terms |
|---|---|
| `Bzik.cs`, `build.bat`, `tools/`, `art/*.wav`, `friends/*/*.wav` | MIT, see `LICENSE` |
| `art/*.png`, `friends/*/*.png`, `media/`, the names Bzik, Star, Knot and Bzik Climber and the characters | no open license: you may view them and run the program, but not reuse them in other projects |
