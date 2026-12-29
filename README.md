<img src="media/bzik-logo-friends.jpg" alt="Bzik & Friends" width="144" align="right">

# Bzik & Friends

Choose one desktop companion for Windows. Bzik the cat, Star, Knot and Bzik Climber chase your cursor, tap along as you type and remind you to take a break after an hour. Switch characters from the tray menu.

![Bzik, Bzik Climber, Knot and Star run, tap, nap and call a break](media/bzik.gif)

[Watch the video with sound](media/bzik-demo.mp4) (an animation, not a screen recording: the program shows one character at a time, the one you pick) · [По-русски](README.ru.md)

## Install

[Download the Windows source ZIP](https://github.com/autoalexai-sketch/bzik-desktop-cat/archive/refs/heads/main.zip) · [Latest release](https://github.com/autoalexai-sketch/bzik-desktop-cat/releases/latest) · Free to run. The ZIP contains source files, not a prebuilt EXE.

Windows 10 or 11. Nothing else to download: the C# compiler comes with Windows.

1. Use the ZIP link above and choose **Extract all** in Windows.
2. Open the extracted folder and double-click **START.bat** (shown as **START** if Windows hides extensions). The first run builds Bzik locally. Later runs open the existing app.

Already running? Use the cat icon by the clock. For an update, exit Bzik and extract the new ZIP into a fresh folder. After source edits, run `build.bat` to rebuild.

Windows may warn you because the program is not signed. Do not run it as administrator: Bzik does not need it.

To uninstall, choose **Exit** in his menu and delete the folder.

## What he does

- **Runs** after the mouse and sits beside it, never on top of what you click.
- **Taps** his paws when you type or click. He keeps his own rhythm, so fast typing gets fewer taps than keys.
- **Naps** when the mouse and keyboard are quiet, with Z-Z-Z floating above his head.
- **Calls you for a break** after 60 minutes of work. Five minutes away from the computer count as a break. Keep working and he comes back in 10 minutes. During presentations and full-screen video he waits.

## Friends

Choose **Character** in the menu to put Star, Knot or Bzik Climber on the desktop instead of the cat. Star is a chubby yellow star, Knot is a turquoise rope tied in a bow, and Bzik Climber wears a blue jacket and a turquoise helmet with a headlamp, and carries an orange rope. He is the AI assistant who drew them all and shares the cat's name. They do the same work, but knock on the screen instead of meowing and snore for a few seconds when they fall asleep. Bzik remembers your choice.

To add your own character, see [FRIENDS.md](FRIENDS.md). No code changes are needed.

## Menu

Right-click his icon near the clock (sometimes under the `^` arrow) to hide him, turn off sound, tapping or reminders, or test the call.

## Privacy

Bzik never goes online, does not touch the registry and does not hook the keyboard. The only thing he saves is the chosen character, in `character.txt` next to the program. He uses the cursor position to follow the mouse and the time of the last input to animate his paws. Neither tells him which key you pressed.

## Settings

Size, speed, times, phrases and language are at the top of `Bzik.cs`. Change them and run `build.bat` again. The language follows Windows: Russian on Russian Windows, English everywhere else.

## Known limits

- Holding a key may cause a second tap when you let go. The mouse wheel counts too.
- Reading or watching something in a window for five minutes without touching the mouse looks like a break to him.
- Tested on one Windows computer and under Wine. Setups with several monitors of different scale are untested.

## Credits and license

Made by Oleksandr Latyntsev with AI: the code, the cat's sounds and his animation were written by Claude, and the characters were drawn with Muse Image. Bzik, an AI assistant from the same team, drew them and made the friends' sounds. Inspired by [Cat Cursor](https://github.com/brocketdesign/cat-cursor); no code, art or sounds were taken from it. Details are in [ATTRIBUTION.md](ATTRIBUTION.md).

The code and sounds are under the [MIT license](LICENSE). The pictures, the video, the names Bzik, Star, Knot and Bzik Climber and the characters are **not** open-licensed: you may run the program, but please do not reuse them in your own projects.


## Follow Bzik

[AutoAlex AI · Instagram](https://www.instagram.com/autoalexai/) · [Oleksandr Latyntsev · LinkedIn](https://www.linkedin.com/in/oleksandr-latyntsev-462422409/)
