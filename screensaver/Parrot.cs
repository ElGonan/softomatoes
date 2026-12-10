using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using System.Windows.Forms;


class ParrotForm : Form
{
    // Measured from the stream: frames are 50 columns by 18 rows.
    const int FrameColumns = 50;
    const int FrameRows = 18;

    readonly Font parrotFont;
    readonly Point frameOrigin;
    Point? firstMousePosition;

    public ParrotForm(Rectangle bounds)
    {
        FormBorderStyle = FormBorderStyle.None;
        StartPosition = FormStartPosition.Manual;
        Bounds = bounds;
        BackColor = Color.Black;
        TopMost = true;
        ShowInTaskbar = false;
        DoubleBuffered = true;
        Cursor.Hide();

        string sampleBlock = string.Join("\n", BuildSampleRows());
        Size sampleSize;
        using (Font sampleFont = new Font("Consolas", 20f))
        {
            sampleSize = TextRenderer.MeasureText(sampleBlock, sampleFont);
        }
        float scale = Math.Min(0.8f * bounds.Width / sampleSize.Width, 0.8f * bounds.Height / sampleSize.Height);
        parrotFont = new Font("Consolas", 20f * scale);
        Size blockSize = TextRenderer.MeasureText(sampleBlock, parrotFont);
        frameOrigin = new Point((bounds.Width - blockSize.Width) / 2, (bounds.Height - blockSize.Height) / 2);

        Timer repaintTimer = new Timer();
        repaintTimer.Interval = 30;
        repaintTimer.Tick += delegate { Invalidate(); };
        repaintTimer.Start();

        KeyDown += delegate { Application.Exit(); };
        MouseDown += delegate { Application.Exit(); };
        MouseMove += OnMouseMoved;
    }

    static string[] BuildSampleRows()
    {
        string[] rows = new string[FrameRows];
        for (int i = 0; i < FrameRows; i++)
        {
            rows[i] = new string('M', FrameColumns);
        }
        return rows;
    }

    void OnMouseMoved(object sender, MouseEventArgs e)
    {
        // Windows sends a MouseMove when the form appears; only a real move closes it.
        if (firstMousePosition == null)
        {
            firstMousePosition = e.Location;
            return;
        }
        if (Math.Abs(e.X - firstMousePosition.Value.X) > 5 || Math.Abs(e.Y - firstMousePosition.Value.Y) > 5)
        {
            Application.Exit();
        }
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        TextRenderer.DrawText(e.Graphics, Program.CurrentFrame, parrotFont, frameOrigin, Program.ToColor(Program.CurrentColorCode));
    }
}


static class Program
{
    // Captured once with curl and embedded at compile time, so no internet is needed.
    const string FramesResource = "parrot-frames.txt";
    const int FrameIntervalMs = 70; // measured: parrot.live sends a frame every ~70 ms
    // parrot.live clears the terminal before each frame: ESC[2J ESC[3J ESC[H
    const string FrameSeparator = "\u001b[2J\u001b[3J\u001b[H";
    static readonly Regex AnsiCode = new Regex("\u001b\\[[0-9;]*[A-Za-z]");
    static readonly int[] ColorCodes = { 31, 32, 33, 34, 35, 36, 37 };

    public static string CurrentFrame = "parrot.scr se compilo sin " + FramesResource;
    public static int CurrentColorCode = 37;

    [STAThread]
    static void Main(string[] args)
    {
        string mode = args.Length > 0 ? args[0].ToLowerInvariant() : "/s";
        if (mode.StartsWith("/c"))
        {
            MessageBox.Show("Este salvapantallas no tiene opciones.", "Parrot");
            return;
        }
        if (mode.StartsWith("/p"))
        {
            return; // ponytail: no preview in the settings dialog thumbnail, add it if you miss it
        }

        string[] frames = LoadFrames();
        if (frames.Length > 0)
        {
            StartAnimation(frames);
        }

        foreach (Screen screen in Screen.AllScreens)
        {
            new ParrotForm(screen.Bounds).Show();
        }
        Application.Run();
    }

    static string[] LoadFrames()
    {
        Stream resource = typeof(Program).Assembly.GetManifestResourceStream(FramesResource);
        if (resource == null)
        {
            return new string[0];
        }
        string raw;
        using (StreamReader reader = new StreamReader(resource, Encoding.UTF8))
        {
            raw = reader.ReadToEnd();
        }

        // The capture repeats the 10-frame loop several times and is cut mid-frame:
        // drop the last (possibly partial) part and keep each frame once, in order.
        string[] parts = raw.Split(new string[] { FrameSeparator }, StringSplitOptions.None);
        List<string> frames = new List<string>();
        for (int i = 0; i < parts.Length - 1; i++)
        {
            string frame = AnsiCode.Replace(parts[i], "");
            if (frame.Length > 0 && !frames.Contains(frame))
            {
                frames.Add(frame);
            }
        }
        return frames.ToArray();
    }

    static void StartAnimation(string[] frames)
    {
        Random random = new Random();
        int frameIndex = 0;
        CurrentFrame = frames[0];

        Timer animationTimer = new Timer();
        animationTimer.Interval = FrameIntervalMs;
        animationTimer.Tick += delegate
        {
            frameIndex = (frameIndex + 1) % frames.Length;
            CurrentFrame = frames[frameIndex];
            CurrentColorCode = NextColor(random, CurrentColorCode);
        };
        animationTimer.Start();
    }

    // parrot.live picks a random color per frame and never repeats the previous one.
    static int NextColor(Random random, int previousColorCode)
    {
        int nextColorCode = previousColorCode;
        while (nextColorCode == previousColorCode)
        {
            nextColorCode = ColorCodes[random.Next(ColorCodes.Length)];
        }
        return nextColorCode;
    }

    public static Color ToColor(int ansiCode)
    {
        switch (ansiCode)
        {
            case 31: return Color.Red;
            case 32: return Color.Lime;
            case 33: return Color.Yellow;
            case 34: return Color.DodgerBlue;
            case 35: return Color.Magenta;
            case 36: return Color.Cyan;
            default: return Color.White;
        }
    }
}
