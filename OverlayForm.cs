using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace RageDetect
{
    public class OverlayForm : Form
    {
        [DllImport("user32.dll", SetLastError = true)]
        private static extern int GetWindowLong(IntPtr hWnd, int nIndex);

        [DllImport("user32.dll", SetLastError = true)]
        private static extern int SetWindowLong(IntPtr hWnd, int nIndex, int dwNewLong);

        private const int GWL_EXSTYLE = -20;
        private const int WS_EX_LAYERED = 0x80000;
        private const int WS_EX_TRANSPARENT = 0x20;
        private const int WS_EX_TOPMOST = 0x8;
        private const int WS_EX_TOOLWINDOW = 0x80;

        private const int DotSize = 40;
        private const int DotMargin = 24;

        private AudioState _state = AudioState.Silent;
        private OverlayPosition _position = OverlayPosition.BottomRight;
        private readonly System.Windows.Forms.Timer _blinkTimer;
        private bool _blinkVisible = true;
        private readonly Color _colorNormal = Color.FromArgb(60, 220, 80);
        private readonly Color _colorLoud = Color.FromArgb(255, 40, 40);
        private readonly Color _colorSilent = Color.FromArgb(120, 120, 120);
        private readonly Color _colorNoDevice = Color.FromArgb(120, 120, 120);
        private readonly Color _transparencyKey = Color.FromArgb(1, 1, 1);

        public OverlayForm()
        {
            FormBorderStyle = FormBorderStyle.None;
            TopMost = true;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.Manual;

            int dotAreaSize = DotSize + DotMargin * 2;
            Size = new Size(dotAreaSize, dotAreaSize);

            BackColor = _transparencyKey;
            TransparencyKey = _transparencyKey;

            SetStyle(ControlStyles.SupportsTransparentBackColor
                     | ControlStyles.OptimizedDoubleBuffer
                     | ControlStyles.AllPaintingInWmPaint
                     | ControlStyles.UserPaint, true);

            _blinkTimer = new System.Windows.Forms.Timer { Interval = 250 };
            _blinkTimer.Tick += (s, e) =>
            {
                _blinkVisible = !_blinkVisible;
                Invalidate();
            };

            ApplyPosition();
        }

        protected override CreateParams CreateParams
        {
            get
            {
                var cp = base.CreateParams;
                cp.ExStyle |= WS_EX_LAYERED | WS_EX_TRANSPARENT | WS_EX_TOPMOST | WS_EX_TOOLWINDOW;
                return cp;
            }
        }

        public void SetPosition(OverlayPosition position)
        {
            if (InvokeRequired)
            {
                Invoke(new Action(() => SetPosition(position)));
                return;
            }

            _position = position;
            ApplyPosition();
        }

        private void ApplyPosition()
        {
            var workingArea = Screen.PrimaryScreen!.WorkingArea;
            int margin = 8;

            Location = _position switch
            {
                OverlayPosition.TopLeft => new Point(
                    workingArea.Left + margin,
                    workingArea.Top + margin),

                OverlayPosition.TopCenter => new Point(
                    workingArea.Left + (workingArea.Width - Width) / 2,
                    workingArea.Top + margin),

                OverlayPosition.TopRight => new Point(
                    workingArea.Right - Width - margin,
                    workingArea.Top + margin),

                OverlayPosition.BottomLeft => new Point(
                    workingArea.Left + margin,
                    workingArea.Bottom - Height - margin),

                OverlayPosition.BottomCenter => new Point(
                    workingArea.Left + (workingArea.Width - Width) / 2,
                    workingArea.Bottom - Height - margin),

                OverlayPosition.BottomRight => new Point(
                    workingArea.Right - Width - margin,
                    workingArea.Bottom - Height - margin),

                _ => new Point(
                    workingArea.Right - Width - margin,
                    workingArea.Bottom - Height - margin)
            };
        }

        public void UpdateState(AudioState state)
        {
            if (InvokeRequired)
            {
                Invoke(new Action(() => UpdateState(state)));
                return;
            }

            _state = state;

            if (state == AudioState.Loud)
            {
                _blinkVisible = true;
                _blinkTimer.Start();
            }
            else
            {
                _blinkTimer.Stop();
                _blinkVisible = true;
            }

            Invalidate();
        }

        public void SetPaused(bool paused)
        {
            if (InvokeRequired)
            {
                Invoke(new Action(() => SetPaused(paused)));
                return;
            }

            if (paused)
            {
                _blinkTimer.Stop();
                _blinkVisible = true;
                Visible = false;
            }
            else
            {
                Visible = true;
                Invalidate();
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);

            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            e.Graphics.Clear(_transparencyKey);

            Color dotColor = _state switch
            {
                AudioState.Normal => _colorNormal,
                AudioState.Loud => _blinkVisible ? _colorLoud : _transparencyKey,
                AudioState.Silent => _colorSilent,
                AudioState.NoDevice => _colorNoDevice,
                _ => _colorSilent
            };

            if (dotColor == _transparencyKey)
                return;

            int x = (Width - DotSize) / 2;
            int y = (Height - DotSize) / 2;

            using var shadow = new SolidBrush(Color.FromArgb(60, 0, 0, 0));
            e.Graphics.FillEllipse(shadow, x + 2, y + 2, DotSize, DotSize);

            using var brush = new SolidBrush(dotColor);
            e.Graphics.FillEllipse(brush, x, y, DotSize, DotSize);

            int glareSize = DotSize / 3;
            int glareX = x + DotSize / 4;
            int glareY = y + DotSize / 6;
            using var glareBrush = new SolidBrush(Color.FromArgb(80, 255, 255, 255));
            e.Graphics.FillEllipse(glareBrush, glareX, glareY, glareSize, glareSize);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _blinkTimer.Stop();
                _blinkTimer.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}