using System.Drawing;
using System.Windows.Forms;

namespace AutoFlicker.App.Services;

/// <summary>Optional tray icon so the app can keep working while hidden.</summary>
internal sealed class TrayService : IDisposable
{
    private readonly NotifyIcon _icon;
    private readonly ToolStripMenuItem _showItem;
    private readonly ToolStripMenuItem _exitItem;

    public event Action? ShowRequested;
    public event Action? ExitRequested;

    public TrayService()
    {
        _showItem = new ToolStripMenuItem("Fenster anzeigen");
        _showItem.Click += (_, _) => ShowRequested?.Invoke();
        _exitItem = new ToolStripMenuItem("Beenden");
        _exitItem.Click += (_, _) => ExitRequested?.Invoke();

        var menu = new ContextMenuStrip
        {
            ShowImageMargin = false,
            BackColor = Color.FromArgb(23, 27, 38),
            ForeColor = Color.FromArgb(238, 242, 255),
        };
        menu.Items.Add(_showItem);
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add(_exitItem);
        menu.Renderer = new ToolStripProfessionalRenderer(new DarkColors());

        _icon = new NotifyIcon
        {
            Icon = LoadIcon(),
            Text = "AutoFlicker",
            Visible = false,
            ContextMenuStrip = menu,
        };
        _icon.DoubleClick += (_, _) => ShowRequested?.Invoke();
    }

    public bool Visible
    {
        get => _icon.Visible;
        set => _icon.Visible = value;
    }

    public void SetLanguage(string language, string status)
    {
        _showItem.Text = language == "en" ? "Show window" : "Fenster anzeigen";
        _exitItem.Text = language == "en" ? "Exit" : "Beenden";
        SetTooltip(status, language);
    }

    public void SetTooltip(string status, string language)
    {
        // Windows allows 63 characters in a tray tooltip.
        var text = language == "en" ? $"AutoFlicker – {status}" : $"AutoFlicker – {status}";
        _icon.Text = text.Length > 63 ? text[..63] : text;
    }

    public void Notify(string title, string text)
    {
        try
        {
            _icon.ShowBalloonTip(3000, title, text, ToolTipIcon.Info);
        }
        catch (Exception)
        {
            // Balloons are a nicety, never a reason to fail.
        }
    }

    private static Icon LoadIcon()
    {
        try
        {
            var path = Environment.ProcessPath;
            if (!string.IsNullOrEmpty(path))
            {
                var icon = Icon.ExtractAssociatedIcon(path);
                if (icon is not null) return icon;
            }
        }
        catch (Exception)
        {
            // Fall through to the system icon.
        }

        return SystemIcons.Application;
    }

    private sealed class DarkColors : ProfessionalColorTable
    {
        private static readonly Color Background = Color.FromArgb(23, 27, 38);
        private static readonly Color Hover = Color.FromArgb(48, 56, 78);

        public override Color ToolStripDropDownBackground => Background;
        public override Color ImageMarginGradientBegin => Background;
        public override Color ImageMarginGradientMiddle => Background;
        public override Color ImageMarginGradientEnd => Background;
        public override Color MenuBorder => Color.FromArgb(56, 66, 92);
        public override Color MenuItemBorder => Hover;
        public override Color MenuItemSelected => Hover;
        public override Color SeparatorDark => Color.FromArgb(56, 66, 92);
        public override Color SeparatorLight => Background;
    }

    public void Dispose()
    {
        _icon.Visible = false;
        _icon.Dispose();
    }
}
