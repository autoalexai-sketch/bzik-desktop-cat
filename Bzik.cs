// Bzik: a desktop cat for Windows. Copyright (c) 2026 Oleksandr Latyntsev, MIT license.
// Runs after the mouse, taps his paws while you type, naps, and calls you for a break.
//
// Never goes online and does not hook the keyboard. He only asks Windows how long ago
// the mouse or keyboard was last used: that cannot reveal which key was pressed.
// Writes one thing to disk: the chosen character, in character.txt next to the program.
// Pictures from the art and friends folders are built into Bzik.exe.
// The syntax is C# 5, because that is what the compiler shipped with Windows understands.

using System;
using System.Diagnostics;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.Globalization;
using System.Media;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;

// ---------------------------------------------------------------- SETTINGS
static class Config
{
    public const float Size = 0.6f;              // size of the cat: 0.4 is small, 1 is big
    public const float MaxSpeed = 700f;          // top speed, pixels per second (less is calmer)
    public const float SleepAfter = 20f;         // seconds without mouse movement before he falls asleep

    public const double WorkMinutes = 60;        // minutes of work before the reminder
    public const double BreakMinutes = 5;        // minutes away from the computer that count as a break
    public const double RepeatMinutes = 10;      // no break taken: call again after this many minutes
    public const double CallSeconds = 40;        // how many seconds he waves

    public const double SnoreSeconds = 12;       // friends snore this long after falling asleep, 0: never
    public const double TapSeconds = 0.17;       // length of one paw tap

    public const string Language = "auto";       // "auto": as in Windows, or "en", "ru"

    public static readonly string CallText = Words.Pick("Break. Five minutes. I'm watching.", "Перерыв. Пять минут. Я слежу.");
    public static readonly string AgainText = Words.Pick("Still waiting. Get up.", "Я всё ещё жду. Вставай.");
    public static readonly string DoneText = Words.Pick("Break counted. Back to work.", "Перерыв засчитан. Работай.");
}

static class Words
{
    public static string Pick(string en, string ru)
    {
        string l = Config.Language;
        if (l == "auto") l = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName;
        return l == "ru" ? ru : en;
    }
}

// ---------------------------------------------------------------- BREAKS
// Counts working time. Knows nothing about the cat or windows, so it is easy to test alone.
class BreakTimer
{
    public enum Signal { None, Call, Again, Done }

    public bool Enabled = true;
    public double Worked;            // seconds of work since the last break
    double nextCall = Config.WorkMinutes * 60;
    bool called, resting;

    // dt: seconds since the last call, idle: seconds without mouse and keyboard,
    // busy: a presentation, full-screen video or game is running.
    public Signal Step(double dt, double idle, bool busy)
    {
        if (idle >= Config.BreakMinutes * 60)
        {
            resting = true; Worked = 0; nextCall = Config.WorkMinutes * 60;
            return Signal.None;
        }
        if (resting)                 // back from a break
        {
            if (idle > 2) return Signal.None;
            bool praise = called && Enabled; resting = false; called = false;
            return praise ? Signal.Done : Signal.None;
        }
        Worked += dt;
        if (!Enabled || busy || Worked < nextCall) return Signal.None;
        Signal s = called ? Signal.Again : Signal.Call;
        called = true; nextCall = Worked + Config.RepeatMinutes * 60;
        return s;
    }

    public void Reset() { Worked = 0; nextCall = Config.WorkMinutes * 60; called = resting = false; }
}

// ---------------------------------------------------------------- BEHAVIOUR
enum Mood { Run, Sit, Sleep, Call }

class Cat
{
    public PointF Pos;               // point on the ground between the paws, in screen pixels
    public Mood Mood = Mood.Sit;
    public bool FacesLeft, Calling;
    public float Phase;              // position in the current animation loop, 0..1

    public float[] Seconds = { 1f, 6f, 4.4f, 4.4f };     // length of a loop, same order as Mood

    readonly float unit;             // screen pixels per pixel of a frame
    float speed, rest;
    int side = 1;                    // which side of the mouse he sits on: -1 left, 1 right

    public void Stir() { rest = 0; if (Mood == Mood.Sleep) Mood = Mood.Sit; }     // someone is typing

    public Cat(PointF start, float unit) { Pos = start; this.unit = unit; }

    public void Step(float dt, PointF mouse, RectangleF screen)
    {
        // Sits beside the mouse, so he never covers what you click, and stays on the screen.
        float gap = 98 * unit, half = 90 * unit;
        if (Mood != Mood.Run) side = Pos.X < mouse.X ? -1 : 1;
        if (mouse.X + gap + half > screen.Right) side = -1;
        if (mouse.X - gap - half < screen.Left) side = 1;
        float tx = mouse.X + side * gap;
        float ty = Math.Max(screen.Top + 236 * unit, Math.Min(screen.Bottom - 16 * unit, mouse.Y + 40 * unit));
        float dx = tx - Pos.X, dy = ty - Pos.Y, dist = (float)Math.Sqrt(dx * dx + dy * dy);

        // Starts farther away than he stops, otherwise he would jitter on the edge.
        float start = 60 * unit, stop = 5 * unit;
        if (Mood != Mood.Run && dist > start) Mood = Mood.Run;
        if (Mood == Mood.Run && dist <= stop) { Mood = Mood.Sit; speed = 0; rest = 0; FacesLeft = side > 0; }

        if (Mood == Mood.Run)
        {
            float want = Math.Min(Config.MaxSpeed * unit / 0.6f, 150 * unit + (dist - stop) * 2.4f);
            speed += (want - speed) * Math.Min(1f, dt * 4f);           // smooth start and stop
            float step = Math.Min(speed * dt, dist - stop + 0.5f);     // do not overshoot
            Pos = new PointF(Pos.X + dx / dist * step, Pos.Y + dy / dist * step);
            if (Math.Abs(dx) > 16 * unit) FacesLeft = dx < 0;
            Phase += Math.Min(2.1f, 0.9f + speed / (900f * unit)) * dt;   // strides per second
        }
        else
        {
            rest += dt;
            if (Calling) { Mood = Mood.Call; rest = 0; }
            else if (rest > Config.SleepAfter) Mood = Mood.Sleep;
            else Mood = Mood.Sit;
            Phase += dt / Seconds[(int)Mood];
        }
        Phase %= 1f;
    }
}

// ---------------------------------------------------------------- FRAMES AND SOUNDS
static class Art
{
    public const int W = 304, H = 268;           // size of a frame in the art files
    public const float Ground = 230.3f;          // height of the ground in a frame

    public static System.IO.Stream Open(string name)
    {
        System.IO.Stream s = Assembly.GetExecutingAssembly().GetManifestResourceStream(name);
        if (s == null) throw new InvalidOperationException("The program has no file " + name + ". Build it again with build.bat.");
        return s;
    }

    // Cuts a sheet into frames, scaled to screen size once: after that they only need to be shown.
    // size shrinks the figure around its point on the ground, which is at the height ground in the file.
    public static Bitmap[] Cut(string file, int columns, int count, float unit, float size, float ground, bool mirror)
    {
        using (System.IO.Stream s = Open(file))
        using (Bitmap sheet = new Bitmap(s))
        {
            if (count == 0) count = columns = sheet.Width / W;           // a strip: as many frames as fit
            Bitmap[] row = new Bitmap[count];
            RectangleF to = new RectangleF(W * (1 - size) / 2 * unit, (Ground - ground * size) * unit, W * size * unit, H * size * unit);
            for (int i = 0; i < count; i++)
            {
                row[i] = new Bitmap((int)Math.Ceiling(W * unit), (int)Math.Ceiling(H * unit), PixelFormat.Format32bppPArgb);
                using (Graphics g = Graphics.FromImage(row[i]))
                {
                    g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                    g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                    g.DrawImage(sheet, to, new RectangleF(i % columns * W, i / columns * H, W, H), GraphicsUnit.Pixel);
                }
                if (mirror) row[i].RotateFlip(RotateFlipType.RotateNoneFlipX);
            }
            return row;
        }
    }
}

// ---------------------------------------------------------------- CHARACTERS
// Bzik lives in the art folder. Every folder in friends is one more character, no code needed:
//   name.txt, idle.png, move.png, sleep.png, call.png, tap.png, call.wav, done.wav, snore.wav
// Pictures are strips of 304 x 268 frames, ground at 232. tap.png: right hand first, then left.
class Character : IDisposable
{
    public const string Main = "bzik";
    const float FriendSize = 0.8f;               // friends are drawn bigger than Bzik

    public readonly string Id;
    public readonly float[] Seconds;
    public readonly SoundPlayer Call, Done, Snore;   // Snore is null for a quiet sleeper
    readonly Bitmap[][] frames = new Bitmap[8][];    // Mood * 2 + facing left
    readonly Bitmap[] taps;
    readonly int ringLeft, ringRight;                // where the paws land, from the middle of a frame
    Point head;                                      // top of the sleeping head, in pixels of a frame

    public Character(string id, float unit)
    {
        Id = id;
        if (id == Main)
        {
            Seconds = new float[] { 1f, 6f, 4.4f, 4.4f };
            frames[0] = Art.Cut("run_r.png", 6, 18, unit, 1, Art.Ground, false);
            frames[1] = Art.Cut("run_l.png", 6, 18, unit, 1, Art.Ground, false);
            frames[2] = frames[3] = Art.Cut("sit_r.png", 6, 48, unit, 1, Art.Ground, false);
            frames[4] = frames[5] = Art.Cut("sleep_r.png", 6, 24, unit, 1, Art.Ground, false);
            frames[6] = frames[7] = Art.Cut("call_r.png", 6, 48, unit, 1, Art.Ground, false);
            Bitmap[] t = Art.Cut("tap.png", 6, 2, unit, 1, Art.Ground, false), sit = frames[2];
            taps = new Bitmap[] { t[0], sit[0], t[1], sit[0] };
            ringLeft = -14; ringRight = 22;
            Call = new SoundPlayer(Art.Open("meow.wav")); Done = new SoundPlayer(Art.Open("purr.wav"));
            head = Top(frames[4][0]);
            return;
        }
        Seconds = new float[] { 1f, 3f, 3f, 1.2f };
        string d = id + "/";
        frames[0] = Art.Cut(d + "move.png", 0, 0, unit, FriendSize, 232, false);
        frames[1] = Art.Cut(d + "move.png", 0, 0, unit, FriendSize, 232, true);
        frames[2] = frames[3] = Art.Cut(d + "idle.png", 0, 0, unit, FriendSize, 232, false);
        frames[4] = frames[5] = Art.Cut(d + "sleep.png", 0, 0, unit, FriendSize, 232, false);
        frames[6] = frames[7] = Art.Cut(d + "call.png", 0, 0, unit, FriendSize, 232, false);
        Bitmap[] strip = Art.Cut(d + "tap.png", 0, 0, unit, FriendSize, 232, false);
        int half = strip.Length / 2;
        taps = new Bitmap[strip.Length];             // the paw on the viewer's left goes first, as with Bzik
        for (int i = 0; i < strip.Length; i++) taps[i] = strip[(i + half) % strip.Length];
        ringLeft = -32; ringRight = 32;
        Call = new SoundPlayer(Art.Open(d + "call.wav")); Done = new SoundPlayer(Art.Open(d + "done.wav"));
        Snore = new SoundPlayer(Art.Open(d + "snore.wav"));
        head = Top(frames[4][0]);
    }

    public Point Head { get { return head; } }

    static Point Top(Bitmap f)
    {
        for (int y = 0; y < f.Height; y++)
            for (int x = f.Width - 1; x >= 0; x--)
                if (f.GetPixel(x, y).A > 128) return new Point(x, y);
        return new Point(f.Width / 2, f.Height / 2);
    }

    public Bitmap Frame(Mood mood, bool left, float phase)
    {
        Bitmap[] row = frames[(int)mood * 2 + (left ? 1 : 0)];
        return row[Math.Min(row.Length - 1, (int)(phase * row.Length))];
    }

    // k runs from 0 to 1 during one tap; right is the character's own right paw.
    public Bitmap Tap(bool right, double k)
    {
        int half = taps.Length / 2;
        return taps[(right ? 0 : half) + Math.Min(half - 1, (int)(k * half))];
    }

    public int Ring(bool right) { return right ? ringLeft : ringRight; }

    public static string Name(string id)
    {
        if (id == Main) return Words.Pick("Bzik", "Бзик");
        using (System.IO.StreamReader t = new System.IO.StreamReader(Art.Open(id + "/name.txt")))
        {
            string[] n = t.ReadToEnd().Trim().Split('|');       // "English|Russian", or one name for both
            return Words.Pick(n[0], n[n.Length - 1]);
        }
    }

    public static List<string> All()
    {
        List<string> ids = new List<string>(); ids.Add(Main);
        foreach (string n in Assembly.GetExecutingAssembly().GetManifestResourceNames())
            if (n.EndsWith("/name.txt")) ids.Add(n.Substring(0, n.IndexOf('/')));
        return ids;
    }

    // The choice survives a restart. No right to write there: he simply starts as Bzik next time.
    static string Memo { get { return System.IO.Path.Combine(Application.StartupPath, "character.txt"); } }

    public static string Load()
    {
        try { string id = System.IO.File.ReadAllText(Memo).Trim(); if (All().Contains(id)) return id; } catch (Exception) { }
        return Main;
    }

    public static void Save(string id) { try { System.IO.File.WriteAllText(Memo, id); } catch (Exception) { } }

    public void Dispose()
    {
        Call.Dispose(); Done.Dispose(); if (Snore != null) Snore.Dispose();
        foreach (Bitmap[] row in frames) foreach (Bitmap b in row) b.Dispose();
        foreach (Bitmap b in taps) b.Dispose();
    }
}

// ---------------------------------------------------------------- WINDOW
// A transparent window on top of the others. Clicks go through it.
class CatWindow : Form
{
    readonly System.Windows.Forms.Timer timer = new System.Windows.Forms.Timer();
    readonly Stopwatch watch = Stopwatch.StartNew();
    readonly NotifyIcon tray = new NotifyIcon();
    readonly BreakTimer breaks = new BreakTimer();
    readonly float dpi, unit;
    readonly int w, h, bubbleSpace;
    readonly Cat cat;
    readonly Font font;
    ToolStripMenuItem sound, status, tapping;
    IntPtr dc, dib, oldBitmap, iconHandle;
    Bitmap canvas; Graphics g;
    Character who;
    double snoreUntil = -1;          // -1: not asleep, 0: has snored enough
    double dozedAt = -1;             // when he fell asleep, -1: awake
    double last, raised, checkedAt, bubbleUntil, tapAt = -1;
    uint lastInput; Point lastMouse; bool tapRight, tapLater;
    string bubble;
    bool shown = true;               // is the cat shown, as chosen in the menu

    public CatWindow()
    {
        using (Graphics screen = Graphics.FromHwnd(IntPtr.Zero)) dpi = screen.DpiX / 96f;
        unit = Config.Size * dpi;
        who = new Character(Character.Load(), unit);
        font = new Font("Segoe UI", 15 * dpi, FontStyle.Bold, GraphicsUnit.Pixel);
        bubbleSpace = (int)(64 * dpi);
        w = (int)Math.Max(Art.W * unit, 560 * dpi); h = (int)Math.Ceiling(Art.H * unit) + bubbleSpace;
        FormBorderStyle = FormBorderStyle.None; ShowInTaskbar = false; AutoScaleMode = AutoScaleMode.None;
        StartPosition = FormStartPosition.Manual; Text = "Bzik";
        cat = new Cat(new PointF(Cursor.Position.X + 260 * unit, Cursor.Position.Y + 60 * unit), unit);
        cat.Seconds = who.Seconds;
        MakeCanvas();
        MakeTray();
        timer.Interval = 15; timer.Tick += delegate { Frame(); };
        Load += delegate { Frame(); timer.Start(); };
    }

    protected override bool ShowWithoutActivation { get { return true; } }

    protected override CreateParams CreateParams
    {
        get
        {
            CreateParams p = base.CreateParams;
            // LAYERED | TRANSPARENT (clicks go through) | TOOLWINDOW (not in Alt+Tab) | NOACTIVATE | TOPMOST
            p.ExStyle |= 0x80000 | 0x20 | 0x80 | 0x8000000 | 0x8;
            return p;
        }
    }

    void Frame()
    {
        double now = watch.Elapsed.TotalSeconds;
        float dt = (float)Math.Min(0.1, now - last); last = now;
        if (now - checkedAt >= 1) { CheckBreak(Math.Min(5, now - checkedAt)); checkedAt = now; }
        if (bubble != null && now > bubbleUntil) { bubble = null; cat.Calling = false; }

        Rectangle screen = Screen.FromPoint(Cursor.Position).Bounds;
        Listen(now);
        cat.Step(dt, Cursor.Position, screen);
        Render(screen, now);
        Snore(now);
        if (now - raised > 2)      // other "always on top" windows may have covered the cat
        { raised = now; Native.SetWindowPos(Handle, new IntPtr(-1), 0, 0, 0, 0, 0x1 | 0x2 | 0x10); }
        int pause = cat.Mood == Mood.Run ? 15 : cat.Mood == Mood.Sleep ? 60 : 25;   // save the processor when he rests
        if (timer.Interval != pause) timer.Interval = pause;
    }

    // Tapping without a keyboard hook: Windows tells the time of the last input. If it changed
    // while the mouse stood still, a key or button was pressed (or the wheel was turned).
    void Listen(double now)
    {
        uint input = Native.LastInput(); Point mouse = Cursor.Position;
        bool pressed = input != lastInput && mouse == lastMouse;
        if (mouse != lastMouse) cat.Stir();              // no sleeping while the mouse moves
        lastInput = input; lastMouse = mouse;
        if (tapAt >= 0 && now - tapAt >= Config.TapSeconds) tapAt = -1;
        if (!tapping.Checked) { tapLater = false; return; }
        if (pressed) cat.Stir();
        // Pressed while he was running: tap once he sits down. Nothing is remembered during a tap:
        // Windows does not tell a release from a press, so every tap would become a double one.
        if (pressed && cat.Mood == Mood.Run) tapLater = true;
        if ((pressed || tapLater) && tapAt < 0 && cat.Mood == Mood.Sit)
        { tapAt = now; tapRight = !tapRight; tapLater = false; }
    }

    void CheckBreak(double dt)
    {
        BreakTimer.Signal s = breaks.Step(dt, Native.IdleSeconds(), Native.Busy());
        if (s == BreakTimer.Signal.Call) Say(Config.CallText, Config.CallSeconds, true, who.Call);
        if (s == BreakTimer.Signal.Again) Say(Config.AgainText, Config.CallSeconds, true, who.Call);
        if (s == BreakTimer.Signal.Done) Say(Config.DoneText, 6, false, who.Done);
    }

    // Snores for a while after falling asleep, then sleeps quietly. Never during a presentation.
    void Snore(double now)
    {
        if (cat.Mood != Mood.Sleep) { if (snoreUntil > 0) who.Snore.Stop(); snoreUntil = -1; return; }
        if (snoreUntil < 0)
        {
            snoreUntil = 0;
            if (who.Snore == null || !sound.Checked || Native.Busy()) return;
            try { who.Snore.PlayLooping(); snoreUntil = now + Config.SnoreSeconds; } catch (Exception) { }
        }
        else if (snoreUntil > 0 && (now > snoreUntil || !sound.Checked)) { who.Snore.Stop(); snoreUntil = 0; }
    }

    void Change(string id)
    {
        if (id == who.Id) return;
        Character next = new Character(id, unit);
        if (snoreUntil > 0) who.Snore.Stop();
        snoreUntil = -1; tapAt = -1;
        Character old = who; who = next; cat.Seconds = who.Seconds; cat.Stir(); old.Dispose();
        Character.Save(id); DrawIcon();
    }

    void Say(string text, double seconds, bool call, SoundPlayer voice)
    {
        bubble = text; bubbleUntil = watch.Elapsed.TotalSeconds + seconds; cat.Calling = call;
        if (sound.Checked) try { voice.Play(); } catch (Exception) { }     // no sound card is no reason to crash
    }

    void Render(Rectangle screen, double now)
    {
        g.Clear(Color.Transparent);
        double tap = tapAt >= 0 && cat.Mood == Mood.Sit ? (now - tapAt) / Config.TapSeconds : -1;
        Bitmap f = tap >= 0 && tap < 1 ? who.Tap(tapRight, tap) : who.Frame(cat.Mood, cat.FacesLeft, cat.Phase);
        if (tap >= 0.5) DrawTap((float)Math.Min(1, tap * 2 - 1));
        g.DrawImage(f, new Rectangle((w - f.Width) / 2, bubbleSpace, f.Width, f.Height), 0, 0, f.Width, f.Height, GraphicsUnit.Pixel);
        if (cat.Mood != Mood.Sleep) dozedAt = -1;
        else if (dozedAt < 0) dozedAt = now;
        if (dozedAt >= 0 && bubble == null) DrawZ(f, now - dozedAt);
        if (bubble != null) DrawBubble(screen);
        g.Flush(FlushIntention.Sync);
        Native.GdiFlush();

        Native.XY at = new Native.XY((int)Math.Round(cat.Pos.X - w / 2f), (int)Math.Round(cat.Pos.Y - bubbleSpace - Art.Ground * unit));
        Native.XY size = new Native.XY(w, h), from = new Native.XY(0, 0);
        Native.Blend blend = new Native.Blend(); blend.Alpha = 255; blend.Format = 1;
        Native.UpdateLayeredWindow(Handle, IntPtr.Zero, ref at, ref size, dc, ref from, 0, ref blend, 2);
    }

    // Turquoise ring on the floor under the tap. The right paw is on the viewer's left.
    void DrawTap(float k)
    {
        float x = w / 2f + who.Ring(tapRight) * unit, y = bubbleSpace + (Art.Ground + 3) * unit;
        float rw = (30 + k * 26) * unit, rh = (10 + k * 8) * unit;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        using (Pen p = new Pen(Color.FromArgb((int)(210 * (1 - k * 0.7f)), 18, 181, 168), 3f * unit))
            g.DrawArc(p, x - rw / 2, y - rh / 2, rw, rh, 8, 164);
    }

    // Three letters Z float up from the sleeping head, one after another, growing and fading.
    void DrawZ(Bitmap f, double t)
    {
        const double Rise = 3.6;                         // seconds for one letter
        float x0 = (w - f.Width) / 2 + who.Head.X + 8 * unit, y0 = bubbleSpace + who.Head.Y;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        for (int i = 0; i < 3; i++)
        {
            double age = t - i * Rise / 3;
            if (age < 0) continue;
            float k = (float)(age % Rise / Rise);
            int alpha = (int)(255 * Math.Min(1, Math.Min(k * 6, (1 - k) * 2.5f)));
            float size = (22 + 20 * k) * unit;
            float x = x0 + (48 * k + 5 * (float)Math.Sin(k * 9)) * unit, y = y0 - (2 + 98 * k) * unit - size;
            using (GraphicsPath p = new GraphicsPath())
            using (Pen edge = new Pen(Color.FromArgb(alpha, 255, 255, 255), 5 * unit))
            using (SolidBrush ink = new SolidBrush(Color.FromArgb(alpha, 14, 140, 131)))
            {
                edge.LineJoin = LineJoin.Round;
                p.AddString("Z", font.FontFamily, (int)FontStyle.Bold, size, new PointF(x, y), StringFormat.GenericTypographic);
                g.DrawPath(edge, p); g.FillPath(ink, p);
            }
        }
    }

    void DrawBubble(Rectangle screen)
    {
        SizeF t = g.MeasureString(bubble, font);
        float bw = t.Width + 24 * dpi, bh = t.Height + 16 * dpi, left = cat.Pos.X - w / 2f;
        float top = cat.Pos.Y - bubbleSpace - Art.Ground * unit;
        // The bubble moves aside and down when the cat is near the edge of the screen.
        float x = Math.Max(screen.Left + 4 - left, Math.Min(screen.Right - 4 - left - bw, (w - bw) / 2));
        x = Math.Max(0, Math.Min(w - bw - 1, x));
        float y = bubbleSpace - bh + 6 * dpi;
        if (top + y < screen.Top) y = Math.Min(h - bh - 1, screen.Top - top + 4);
        using (GraphicsPath p = new GraphicsPath())
        using (SolidBrush paper = new SolidBrush(Color.FromArgb(250, 255, 255, 255)))
        using (Pen edge = new Pen(Color.FromArgb(18, 181, 168), 2 * dpi))
        using (SolidBrush ink = new SolidBrush(Color.FromArgb(29, 20, 56)))
        {
            float r = 20 * dpi; RectangleF b = new RectangleF(x + 2, y, bw - 4, bh - 2);
            p.AddArc(b.X, b.Y, r, r, 180, 90); p.AddArc(b.Right - r, b.Y, r, r, 270, 90);
            p.AddArc(b.Right - r, b.Bottom - r, r, r, 0, 90); p.AddArc(b.X, b.Bottom - r, r, r, 90, 90); p.CloseFigure();
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
            g.FillPath(paper, p); g.DrawPath(edge, p);
            g.DrawString(bubble, font, ink, x + 12 * dpi, y + 7 * dpi);
        }
    }

    // Memory shared by GDI+ (draws) and Windows (shows), so frames are not copied.
    void MakeCanvas()
    {
        Native.BitmapInfo info = new Native.BitmapInfo();
        info.Size = 40; info.Width = w; info.Height = -h; info.Planes = 1; info.Bits = 32;
        IntPtr memory;
        dc = Native.CreateCompatibleDC(IntPtr.Zero);
        dib = Native.CreateDIBSection(dc, ref info, 0, out memory, IntPtr.Zero, 0);
        if (dib == IntPtr.Zero) throw new InvalidOperationException("Could not create the picture for the window.");
        oldBitmap = Native.SelectObject(dc, dib);
        canvas = new Bitmap(w, h, w * 4, PixelFormat.Format32bppPArgb, memory);
        g = Graphics.FromImage(canvas);
    }

    // The face near the clock: the upper part of the sitting pose.
    void DrawIcon()
    {
        IntPtr old = iconHandle;
        using (Bitmap icon = new Bitmap(64, 64)) using (Graphics ig = Graphics.FromImage(icon))
        {
            ig.InterpolationMode = InterpolationMode.HighQualityBicubic;
            bool bzik = who.Id == Character.Main;
            using (System.IO.Stream s = Art.Open(bzik ? "sit_r.png" : who.Id + "/idle.png")) using (Bitmap sheet = new Bitmap(s))
                ig.DrawImage(sheet, new Rectangle(0, 0, 64, 64), bzik ? new Rectangle(92, 20, 124, 124) : new Rectangle(48, 26, 208, 208), GraphicsUnit.Pixel);
            iconHandle = icon.GetHicon();
        }
        tray.Icon = Icon.FromHandle(iconHandle); tray.Text = Character.Name(who.Id);
        if (old != IntPtr.Zero) Native.DestroyIcon(old);
    }

    void MakeTray()
    {
        ContextMenuStrip menu = new ContextMenuStrip();
        status = new ToolStripMenuItem(""); status.Enabled = false;
        ToolStripMenuItem show = Toggle(Words.Pick("Show on screen", "Показывать на экране"), delegate(bool on)
        { shown = on; checkedAt = last = watch.Elapsed.TotalSeconds; breaks.Reset(); });
        ToolStripMenuItem remind = Toggle(Words.Pick("Call me for breaks", "Звать на перерыв"), delegate(bool on) { breaks.Enabled = on; breaks.Reset(); Quiet(); });
        sound = Toggle(Words.Pick("Sound", "Звук"), delegate { });
        tapping = Toggle(Words.Pick("Tap paws when I type", "Стучать лапками"), delegate { });
        menu.Items.Add(status);
        List<string> all = Character.All();
        if (all.Count > 1)
        {
            ToolStripMenuItem cast = new ToolStripMenuItem(Words.Pick("Character", "Персонаж"));
            foreach (string id in all)
            {
                string one = id;                             // each menu line keeps its own id
                ToolStripMenuItem line = new ToolStripMenuItem(Character.Name(one), null, delegate { Change(one); });
                line.Tag = one; cast.DropDownItems.Add(line);
            }
            cast.DropDownOpening += delegate { foreach (ToolStripMenuItem l in cast.DropDownItems) l.Checked = (string)l.Tag == who.Id; };
            menu.Items.Add(cast);
        }
        menu.Items.Add(show); menu.Items.Add(remind);
        menu.Items.Add(tapping); menu.Items.Add(sound);
        menu.Items.Add(Words.Pick("Test: call me now", "Проверить: позови меня"), null, delegate { if (shown && !cat.Calling) Say(Config.CallText, 12, true, who.Call); });
        menu.Items.Add(Words.Pick("Exit", "Выход"), null, delegate { Close(); });
        menu.Opening += delegate
        {
            status.Text = !shown || !breaks.Enabled ? Words.Pick("Reminders are off", "Напоминания выключены") : Words.Pick("Working: ", "Без перерыва: ") + (int)(breaks.Worked / 60) + Words.Pick(" min", " мин");
            Visible = timer.Enabled = false;                 // otherwise the cat would sit on the menu
        };
        menu.Closed += delegate { if (!IsDisposed) Visible = timer.Enabled = shown; };
        DrawIcon(); tray.ContextMenuStrip = menu; tray.Visible = true;
    }

    void Quiet() { bubble = null; cat.Calling = false; }

    static ToolStripMenuItem Toggle(string text, Action<bool> changed)
    {
        ToolStripMenuItem i = new ToolStripMenuItem(text); i.Checked = true;
        i.Click += delegate { i.Checked = !i.Checked; changed(i.Checked); };
        return i;
    }

    protected override void OnFormClosed(FormClosedEventArgs e)
    {
        timer.Stop(); tray.Visible = false; tray.Dispose(); Native.DestroyIcon(iconHandle);
        g.Dispose(); canvas.Dispose(); font.Dispose(); who.Dispose();
        Native.SelectObject(dc, oldBitmap); Native.DeleteObject(dib); Native.DeleteDC(dc);
        base.OnFormClosed(e);
    }
}

// ---------------------------------------------------------------- WINDOWS
static class Native
{
    [StructLayout(LayoutKind.Sequential)]
    public struct XY { public int X, Y; public XY(int x, int y) { X = x; Y = y; } }

    [StructLayout(LayoutKind.Sequential, Pack = 1)]
    public struct Blend { public byte Op, Flags, Alpha, Format; }

    [StructLayout(LayoutKind.Sequential)]
    public struct BitmapInfo
    {
        public int Size, Width, Height; public short Planes, Bits;
        public int Compression, ImageSize, XPerMeter, YPerMeter, Used, Important, Colors;
    }

    [StructLayout(LayoutKind.Sequential)]
    struct LastInputInfo { public uint cbSize, dwTime; }

    // Seconds since the mouse or keyboard was used. Windows does not say here what was pressed.
    public static double IdleSeconds()
    {
        return unchecked((uint)Environment.TickCount - LastInput()) / 1000.0;
    }

    public static uint LastInput()
    {
        LastInputInfo info = new LastInputInfo(); info.cbSize = 8;
        return GetLastInputInfo(ref info) ? info.dwTime : (uint)Environment.TickCount;
    }

    // Presentation, full-screen game or video: Bzik waits and does not disturb.
    public static bool Busy()
    {
        int state;
        try { return SHQueryUserNotificationState(out state) == 0 && state >= 2 && state <= 4; }
        catch (EntryPointNotFoundException) { return false; }
    }

    const string User = "user32.dll", Gdi = "gdi32.dll";

    [DllImport("shell32.dll")]
    static extern int SHQueryUserNotificationState(out int pquns);

    [DllImport(User)]
    static extern bool GetLastInputInfo(ref LastInputInfo plii);

    [DllImport(User)]
    public static extern bool SetProcessDPIAware();

    [DllImport(User)]
    public static extern bool DestroyIcon(IntPtr hIcon);

    [DllImport(User)]
    public static extern bool SetWindowPos(IntPtr hWnd, IntPtr hWndInsertAfter, int X, int Y, int cx, int cy, uint uFlags);

    [DllImport(User)]
    public static extern bool UpdateLayeredWindow(IntPtr hWnd, IntPtr hdcDst, ref XY pptDst, ref XY psize,
        IntPtr hdcSrc, ref XY pptSrc, int crKey, ref Blend pblend, int dwFlags);

    [DllImport(Gdi)]
    public static extern bool GdiFlush();

    [DllImport(Gdi)]
    public static extern IntPtr CreateCompatibleDC(IntPtr hdc);

    [DllImport(Gdi)]
    public static extern bool DeleteDC(IntPtr hdc);

    [DllImport(Gdi)]
    public static extern IntPtr CreateDIBSection(IntPtr hdc, ref BitmapInfo pbmi, uint usage, out IntPtr ppvBits, IntPtr hSection, uint offset);

    [DllImport(Gdi)]
    public static extern IntPtr SelectObject(IntPtr hdc, IntPtr hgdiobj);

    [DllImport(Gdi)]
    public static extern bool DeleteObject(IntPtr hObject);
}

static class Program
{
    [STAThread]
    static void Main()
    {
        bool first;
        using (Mutex one = new Mutex(true, "Bzik-one-copy", out first))
        {
            Native.SetProcessDPIAware();
            Application.EnableVisualStyles();
            if (!first)
            {
                MessageBox.Show(Words.Pick("Bzik is already running. His icon is near the clock, sometimes under the ^ arrow.", "Бзик уже запущен. Его значок у часов, иногда под стрелкой ^."), Words.Pick("Bzik", "Бзик"));
                return;
            }
            Application.Run(new CatWindow());
        }
    }
}
