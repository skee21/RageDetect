using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace RageDetect
{
    static class Program
    {
        [STAThread]
        static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.SetHighDpiMode(HighDpiMode.SystemAware);
            Application.Run(new TrayApplicationContext());
        }
    }

    public class TrayApplicationContext : ApplicationContext
    {
        private readonly NotifyIcon _trayIcon;
        private readonly OverlayForm _overlay;
        private readonly AudioMonitor _monitor;
        private readonly ToolStripMenuItem _pauseItem;
        private AppSettings _settings;
        private bool _isPaused;

        public TrayApplicationContext()
        {
            _settings = AppSettings.Load();
            _monitor = new AudioMonitor();
            _overlay = new OverlayForm();
            _overlay.SetPosition(_settings.Position);

            _pauseItem = new ToolStripMenuItem("Pause", null, OnTogglePause);

            var relocateMenu = new ToolStripMenuItem("Relocate");
            relocateMenu.DropDownItems.Add(CreatePositionItem("Top Left", OverlayPosition.TopLeft));
            relocateMenu.DropDownItems.Add(CreatePositionItem("Top Center", OverlayPosition.TopCenter));
            relocateMenu.DropDownItems.Add(CreatePositionItem("Top Right", OverlayPosition.TopRight));
            relocateMenu.DropDownItems.Add(new ToolStripSeparator());
            relocateMenu.DropDownItems.Add(CreatePositionItem("Bottom Left", OverlayPosition.BottomLeft));
            relocateMenu.DropDownItems.Add(CreatePositionItem("Bottom Center", OverlayPosition.BottomCenter));
            relocateMenu.DropDownItems.Add(CreatePositionItem("Bottom Right", OverlayPosition.BottomRight));

            var exitItem = new ToolStripMenuItem("Exit", null, OnExit);

            var menu = new ContextMenuStrip();
            menu.Items.Add(_pauseItem);
            menu.Items.Add(relocateMenu);
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add(exitItem);

            _trayIcon = new NotifyIcon
            {
                Icon = CreateTrayIcon(Color.Gray),
                ContextMenuStrip = menu,
                Visible = true,
                Text = "RageDetect"
            };

            _monitor.StateChanged += OnAudioStateChanged;

            _overlay.Show();

            if (CalibrationData.Exists())
            {
                var data = CalibrationData.Load();
                if (data != null)
                {
                    _monitor.StartMonitoring(data.Threshold);
                    return;
                }
            }

            RunCalibration();
        }

        private ToolStripMenuItem CreatePositionItem(string label, OverlayPosition position)
        {
            var item = new ToolStripMenuItem(label, null, (s, e) =>
            {
                _settings.Position = position;
                _settings.Save();
                _overlay.SetPosition(position);
            });
            return item;
        }

        private void RunCalibration()
        {
            using var calibForm = new CalibrationForm();
            if (calibForm.ShowDialog() == DialogResult.OK)
            {
                var data = CalibrationData.Load();
                if (data != null)
                    _monitor.StartMonitoring(data.Threshold);
            }
            else
            {
                OnExit(this, EventArgs.Empty);
            }
        }

        private void OnAudioStateChanged(AudioState state)
        {
            if (_isPaused) return;

            _overlay.UpdateState(state);

            Color iconColor = state switch
            {
                AudioState.Normal => Color.FromArgb(60, 220, 80),
                AudioState.Loud => Color.FromArgb(255, 40, 40),
                AudioState.Silent => Color.Gray,
                AudioState.NoDevice => Color.DarkRed,
                _ => Color.Gray
            };

            try
            {
                if (_trayIcon != null)
                {
                    var newIcon = CreateTrayIcon(iconColor);
                    var oldIcon = _trayIcon.Icon;
                    _trayIcon.Icon = newIcon;
                    oldIcon?.Dispose();
                }
            }
            catch { }

            if (state == AudioState.NoDevice && _trayIcon != null)
            {
                _trayIcon.ShowBalloonTip(
                    3000,
                    "RageDetect",
                    "Microphone error or persistent silence detected. Check your audio device.",
                    ToolTipIcon.Warning);
            }
        }

        private void OnTogglePause(object? sender, EventArgs e)
        {
            _isPaused = !_isPaused;
            _pauseItem.Text = _isPaused ? "Resume" : "Pause";

            if (_isPaused)
            {
                _monitor.Pause();
                _overlay.SetPaused(true);
                _trayIcon.Icon = CreateTrayIcon(Color.Gray);
            }
            else
            {
                _overlay.SetPaused(false);
                _monitor.Resume();
            }
        }

        private void OnExit(object? sender, EventArgs e)
        {
            _trayIcon.Visible = false;
            _monitor.Dispose();
            _overlay.Close();
            _overlay.Dispose();
            Application.Exit();
        }

        private static Icon CreateTrayIcon(Color color)
        {
            using var bmp = new Bitmap(16, 16);
            using var g = Graphics.FromImage(bmp);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Color.Transparent);
            using var brush = new SolidBrush(color);
            g.FillEllipse(brush, 1, 1, 14, 14);
            return Icon.FromHandle(bmp.GetHicon());
        }
    }
}