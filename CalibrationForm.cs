using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using NAudio.Wave;
using NAudio.CoreAudioApi;

namespace RageDetect
{
    public class CalibrationForm : Form
    {
        public double CalculatedThreshold { get; private set; }

        private readonly Label _lblStep;
        private readonly Label _lblSentence;
        private readonly Label _lblCountdown;
        private readonly ProgressBar _progressBar;
        private readonly Button _btnAction;
        private readonly Button _btnFinish;

        private WasapiCapture? _capture;
        private double _accumulatedSum;
        private int _accumulatedSamples;
        private double _normalRms;
        private double _loudRms;
        private System.Windows.Forms.Timer? _countdownTimer;
        private int _remainingSeconds;
        private bool _isRecording;
        private CalibrationStep _currentStep = CalibrationStep.ReadyNormal;

        private const string TargetSentence = "\"The strong breeze swept the dark clouds across the sky.\"";
        private const int RecordDurationSeconds = 10;

        private enum CalibrationStep
        {
            ReadyNormal,
            RecordingNormal,
            ReadyLoud,
            RecordingLoud
        }

        public CalibrationForm()
        {
            Text = "RageDetect — Calibration Wizard";
            Size = new Size(520, 340);
            StartPosition = FormStartPosition.CenterScreen;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            BackColor = Color.FromArgb(30, 30, 30);
            ForeColor = Color.White;
            Font = new Font("Segoe UI", 10f);

            _lblStep = new Label
            {
                Text = "Step 1 of 2 — Normal Volume",
                Dock = DockStyle.Top,
                Height = 36,
                TextAlign = ContentAlignment.MiddleCenter,
                Font = new Font("Segoe UI", 12f, FontStyle.Bold),
                ForeColor = Color.FromArgb(100, 200, 255),
                Padding = new Padding(0, 8, 0, 0)
            };

            var lblInstruction = new Label
            {
                Text = "Read the following sentence multiple times at your normal, conversational volume:",
                Dock = DockStyle.Top,
                Height = 32,
                TextAlign = ContentAlignment.MiddleCenter,
                ForeColor = Color.FromArgb(200, 200, 200)
            };

            _lblSentence = new Label
            {
                Text = TargetSentence,
                Dock = DockStyle.Top,
                Height = 48,
                TextAlign = ContentAlignment.MiddleCenter,
                Font = new Font("Segoe UI", 11f, FontStyle.Italic),
                ForeColor = Color.FromArgb(255, 220, 120),
                Padding = new Padding(16, 0, 16, 0)
            };

            _lblCountdown = new Label
            {
                Text = "",
                Dock = DockStyle.Top,
                Height = 36,
                TextAlign = ContentAlignment.MiddleCenter,
                Font = new Font("Segoe UI", 14f, FontStyle.Bold),
                ForeColor = Color.FromArgb(255, 100, 100)
            };

            _progressBar = new ProgressBar
            {
                Dock = DockStyle.Top,
                Height = 20,
                Style = ProgressBarStyle.Continuous,
                Maximum = RecordDurationSeconds,
                Value = 0,
                Visible = false
            };

            var buttonPanel = new Panel
            {
                Dock = DockStyle.Bottom,
                Height = 60,
                Padding = new Padding(16, 8, 16, 8)
            };

            _btnAction = new Button
            {
                Text = "Start Recording",
                Width = 200,
                Height = 40,
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(60, 140, 60),
                ForeColor = Color.White,
                Font = new Font("Segoe UI", 10f, FontStyle.Bold),
                Cursor = Cursors.Hand
            };
            _btnAction.FlatAppearance.BorderColor = Color.FromArgb(80, 180, 80);
            _btnAction.Click += OnActionClick;

            _btnFinish = new Button
            {
                Text = "Finish Early",
                Width = 140,
                Height = 40,
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(80, 80, 80),
                ForeColor = Color.White,
                Font = new Font("Segoe UI", 10f),
                Cursor = Cursors.Hand,
                Visible = false
            };
            _btnFinish.FlatAppearance.BorderColor = Color.FromArgb(120, 120, 120);
            _btnFinish.Click += OnFinishEarlyClick;

            buttonPanel.Controls.Add(_btnFinish);
            buttonPanel.Controls.Add(_btnAction);

            buttonPanel.Layout += (s, e) =>
            {
                int totalWidth = _btnAction.Width + (_btnFinish.Visible ? _btnFinish.Width + 12 : 0);
                int startX = (buttonPanel.ClientSize.Width - totalWidth) / 2;
                _btnAction.Location = new Point(startX, (buttonPanel.ClientSize.Height - _btnAction.Height) / 2);
                _btnFinish.Location = new Point(_btnAction.Right + 12, (buttonPanel.ClientSize.Height - _btnFinish.Height) / 2);
            };

            Controls.Add(buttonPanel);
            Controls.Add(_progressBar);
            Controls.Add(_lblCountdown);
            Controls.Add(_lblSentence);
            Controls.Add(lblInstruction);
            Controls.Add(_lblStep);
        }

        private void OnActionClick(object? sender, EventArgs e)
        {
            switch (_currentStep)
            {
                case CalibrationStep.ReadyNormal:
                    _currentStep = CalibrationStep.RecordingNormal;
                    StartRecording();
                    break;

                case CalibrationStep.ReadyLoud:
                    _currentStep = CalibrationStep.RecordingLoud;
                    StartRecording();
                    break;
            }
        }

        private void OnFinishEarlyClick(object? sender, EventArgs e)
        {
            if (_isRecording)
                StopRecordingAndProcess();
        }

        private void StartRecording()
        {
            _accumulatedSum = 0;
            _accumulatedSamples = 0;
            _remainingSeconds = RecordDurationSeconds;
            _isRecording = true;

            _btnAction.Enabled = false;
            _btnAction.Text = "Recording...";
            _btnFinish.Visible = true;
            _progressBar.Visible = true;
            _progressBar.Value = 0;
            _lblCountdown.Text = $"{_remainingSeconds}s remaining";

            try
            {
                var enumerator = new MMDeviceEnumerator();
                var device = enumerator.GetDefaultAudioEndpoint(DataFlow.Capture, Role.Communications);
                _capture = new WasapiCapture(device);
                _capture.DataAvailable += OnCaptureData;
                _capture.StartRecording();
            }
            catch
            {
                MessageBox.Show(
                    "Could not access the microphone. Please check your audio device settings.",
                    "Microphone Error",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
                DialogResult = DialogResult.Cancel;
                Close();
                return;
            }

            _countdownTimer = new System.Windows.Forms.Timer { Interval = 1000 };
            _countdownTimer.Tick += OnCountdownTick;
            _countdownTimer.Start();
        }

        private void OnCaptureData(object? sender, WaveInEventArgs e)
        {
            if (_capture == null) return;

            int bytesPerSample = _capture.WaveFormat.BitsPerSample / 8;
            bool isFloat = _capture.WaveFormat.Encoding == WaveFormatEncoding.IeeeFloat
                           && _capture.WaveFormat.BitsPerSample == 32;

            for (int i = 0; i <= e.BytesRecorded - bytesPerSample; i += bytesPerSample)
            {
                double sample;
                if (isFloat)
                    sample = BitConverter.ToSingle(e.Buffer, i);
                else if (bytesPerSample == 2)
                    sample = BitConverter.ToInt16(e.Buffer, i) / 32768.0;
                else
                    sample = BitConverter.ToInt32(e.Buffer, i) / 2147483648.0;

                _accumulatedSum += sample * sample;
                _accumulatedSamples++;
            }
        }

        private void OnCountdownTick(object? sender, EventArgs e)
        {
            _remainingSeconds--;
            _progressBar.Value = Math.Min(RecordDurationSeconds - _remainingSeconds, RecordDurationSeconds);
            _lblCountdown.Text = _remainingSeconds > 0 ? $"{_remainingSeconds}s remaining" : "Processing...";

            if (_remainingSeconds <= 0)
                StopRecordingAndProcess();
        }

        private void StopRecordingAndProcess()
        {
            _isRecording = false;
            _countdownTimer?.Stop();
            _countdownTimer?.Dispose();
            _countdownTimer = null;

            if (_capture != null)
            {
                _capture.DataAvailable -= OnCaptureData;
                try { _capture.StopRecording(); } catch { }
                _capture.Dispose();
                _capture = null;
            }

            double rms = _accumulatedSamples > 0
                ? Math.Sqrt(_accumulatedSum / _accumulatedSamples)
                : 0.0;

            _btnFinish.Visible = false;
            _progressBar.Visible = false;

            if (_currentStep == CalibrationStep.RecordingNormal)
            {
                _normalRms = rms;
                _currentStep = CalibrationStep.ReadyLoud;

                _lblStep.Text = "Step 2 of 2 — Loud Volume";
                _lblCountdown.Text = $"Normal level captured: {rms:F5}";
                _btnAction.Text = "Start Recording";
                _btnAction.Enabled = true;
                _btnAction.BackColor = Color.FromArgb(180, 60, 60);
                _btnAction.FlatAppearance.BorderColor = Color.FromArgb(220, 80, 80);

                Controls[Controls.Count - 4].Text = "Now repeat the same sentence LOUDLY (shouting tone):";
            }
            else if (_currentStep == CalibrationStep.RecordingLoud)
            {
                _loudRms = rms;
                ComputeThreshold();
            }
        }

        private void ComputeThreshold()
        {
            double sixtyAboveNormal = _normalRms * 1.6;
            double fortyOfLoud = _loudRms * 0.4;

            if (sixtyAboveNormal <= fortyOfLoud)
                CalculatedThreshold = (sixtyAboveNormal + fortyOfLoud) / 2.0;
            else
                CalculatedThreshold = (_normalRms + _loudRms) / 2.0;

            var data = new CalibrationData
            {
                BaselineRms = _normalRms,
                LoudRms = _loudRms,
                Threshold = CalculatedThreshold
            };
            data.Save();

            DialogResult = DialogResult.OK;
            Close();
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if (_isRecording)
            {
                _countdownTimer?.Stop();
                _countdownTimer?.Dispose();
                _capture?.StopRecording();
                _capture?.Dispose();
            }
            base.OnFormClosing(e);
        }
    }
}