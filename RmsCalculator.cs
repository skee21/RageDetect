using System;
using NAudio.Wave;

namespace RageDetect
{
    public static class RmsCalculator
    {
        public static double Compute(byte[] buffer, int bytesRecorded, WaveFormat format)
        {
            if (bytesRecorded == 0)
                return 0.0;

            double sum = 0;
            int sampleCount = 0;

            if (format.BitsPerSample == 32 && format.Encoding == WaveFormatEncoding.IeeeFloat)
            {
                for (int i = 0; i < bytesRecorded - 3; i += 4)
                {
                    float sample = BitConverter.ToSingle(buffer, i);
                    sum += sample * sample;
                    sampleCount++;
                }
            }
            else if (format.BitsPerSample == 16)
            {
                for (int i = 0; i < bytesRecorded - 1; i += 2)
                {
                    double sample = BitConverter.ToInt16(buffer, i) / 32768.0;
                    sum += sample * sample;
                    sampleCount++;
                }
            }
            else if (format.BitsPerSample == 32)
            {
                for (int i = 0; i < bytesRecorded - 3; i += 4)
                {
                    double sample = BitConverter.ToInt32(buffer, i) / 2147483648.0;
                    sum += sample * sample;
                    sampleCount++;
                }
            }

            if (sampleCount == 0)
                return 0.0;

            return Math.Sqrt(sum / sampleCount);
        }
    }
}
