using System;
using System.Collections.Generic;
using System.Linq;
using NAudio.Wave;
using NAudio.CoreAudioApi;

namespace RageDetect
{
    public class AudioMonitor : IDisposable
    {
        private WasapiCapture? _capture;
        private MMDevice? _device;
        private double _loudThreshold;
        private readonly Queue<double> _rmsWindow = new();
        private int _silenceChunkCount;
        private bool _isRunning;
        private bool _disposed;
        private const int WindowSize = 10;
        private const int SilenceChunkLimit = 50;

        public event Action<AudioState>? StateChanged;
        public AudioState CurrentState { get; private set; } = AudioState.Silent;
        public double CurrentRms { get; private set; }
        public bool IsRunning => _isRunning;

        public void StartMonitoring(double threshold)
        {
            _loudThreshold = threshold;
            _silenceChunkCount = 0;
            _rmsWindow.Clear();

            try
            {
                var enumerator = new MMDeviceEnumerator();
                _device = enumerator.GetDefaultAudioEndpoint(DataFlow.Capture, Role.Communications);

                if (_device == null || _device.State != DeviceState.Active)
                {
                    TransitionState(AudioState.NoDevice);
                    return;
                }

                _capture = new WasapiCapture(_device);
                _capture.DataAvailable += OnDataAvailable;
                _capture.RecordingStopped += OnRecordingStopped;
                _capture.StartRecording();
                _isRunning = true;
            }
            catch
            {
                TransitionState(AudioState.NoDevice);
            }
        }

        public void Pause()
        {
            if (!_isRunning) return;
            _capture?.StopRecording();
            _isRunning = false;
        }

        public void Resume()
        {
            if (_isRunning || _disposed) return;

            try
            {
                if (_capture != null)
                {
                    _capture.DataAvailable -= OnDataAvailable;
                    _capture.RecordingStopped -= OnRecordingStopped;
                    _capture.Dispose();
                }

                var enumerator = new MMDeviceEnumerator();
                _device = enumerator.GetDefaultAudioEndpoint(DataFlow.Capture, Role.Communications);

                if (_device == null || _device.State != DeviceState.Active)
                {
                    TransitionState(AudioState.NoDevice);
                    return;
                }

                _capture = new WasapiCapture(_device);
                _capture.DataAvailable += OnDataAvailable;
                _capture.RecordingStopped += OnRecordingStopped;
                _silenceChunkCount = 0;
                _rmsWindow.Clear();
                _capture.StartRecording();
                _isRunning = true;
            }
            catch
            {
                TransitionState(AudioState.NoDevice);
            }
        }

        private void OnDataAvailable(object? sender, WaveInEventArgs e)
        {
            if (_capture == null) return;

            double chunkRms = RmsCalculator.Compute(e.Buffer, e.BytesRecorded, _capture.WaveFormat);

            _rmsWindow.Enqueue(chunkRms);
            while (_rmsWindow.Count > WindowSize)
                _rmsWindow.Dequeue();

            CurrentRms = _rmsWindow.Count > 0
                ? Math.Sqrt(_rmsWindow.Sum(v => v * v) / _rmsWindow.Count)
                : 0.0;

            if (chunkRms < 0.0001)
            {
                _silenceChunkCount++;
                if (_silenceChunkCount > SilenceChunkLimit)
                {
                    TransitionState(AudioState.Silent);
                    return;
                }
            }
            else
            {
                _silenceChunkCount = 0;
            }

            if (CurrentRms >= _loudThreshold)
                TransitionState(AudioState.Loud);
            else if (chunkRms >= 0.0001)
                TransitionState(AudioState.Normal);
        }

        private void OnRecordingStopped(object? sender, StoppedEventArgs e)
        {
            if (e.Exception != null)
                TransitionState(AudioState.NoDevice);
        }

        private void TransitionState(AudioState newState)
        {
            if (CurrentState == newState) return;
            CurrentState = newState;
            StateChanged?.Invoke(newState);
        }

        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;
            _isRunning = false;

            if (_capture != null)
            {
                _capture.DataAvailable -= OnDataAvailable;
                _capture.RecordingStopped -= OnRecordingStopped;
                try { _capture.StopRecording(); } catch { }
                _capture.Dispose();
                _capture = null;
            }

            _device?.Dispose();
            _device = null;
        }
    }
}