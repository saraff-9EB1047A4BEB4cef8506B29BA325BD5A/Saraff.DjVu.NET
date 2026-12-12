// SPDX-License-Identifier: GPL-2.0-or-later
// Copyright (c) SARAFF SOFTWARE 2026

using System;
using System.IO;

namespace Saraff.DjVu {

    internal static class BigEndian {

        public static uint ReadUInt32(Stream stream) {
            byte[] buffer = new byte[4];
            StreamHelper.ReadExactly(stream, buffer, 0, 4);
            return ReadUInt32(buffer, 0);
        }

        public static uint ReadUInt32(byte[] buffer, int offset) {
            return ((uint)buffer[offset] << 24)
                | ((uint)buffer[offset + 1] << 16)
                | ((uint)buffer[offset + 2] << 8)
                | buffer[offset + 3];
        }

        public static void WriteUInt32(Stream stream, uint value) {
            stream.WriteByte((byte)(value >> 24));
            stream.WriteByte((byte)(value >> 16));
            stream.WriteByte((byte)(value >> 8));
            stream.WriteByte((byte)value);
        }

        public static byte[] GetBytes(uint value) {
            return new[] {
                (byte)(value >> 24),
                (byte)(value >> 16),
                (byte)(value >> 8),
                (byte)value
            };
        }
    }

    internal static class StreamHelper {

        public static void ReadExactly(Stream stream, byte[] buffer, int offset, int count) {
            if (stream == null) {
                throw new ArgumentNullException(nameof(stream));
            }
            if (buffer == null) {
                throw new ArgumentNullException(nameof(buffer));
            }
            if (offset < 0 || count < 0 || offset + count > buffer.Length) {
                throw new ArgumentOutOfRangeException(nameof(count));
            }

            int total = 0;
            while (total < count) {
                int read = stream.Read(buffer, offset + total, count - total);
                if (read <= 0) {
                    throw new DjVuFormatException("Unexpected end of the DjVu stream.");
                }
                total += read;
            }
        }

        public static string ReadFourCc(Stream stream) {
            byte[] buffer = new byte[4];
            ReadExactly(stream, buffer, 0, 4);
            for (int i = 0; i < buffer.Length; i++) {
                if (buffer[i] < 0x20 || buffer[i] > 0x7E) {
                    throw new DjVuFormatException(
                        $"Invalid chunk identifier at offset {stream.Position - 4}.",
                        stream.Position - 4);
                }
            }
            return new string(new[] {
                (char)buffer[0],
                (char)buffer[1],
                (char)buffer[2],
                (char)buffer[3]
            });
        }

        public static void WriteFourCc(Stream stream, string value) {
            if (value == null) {
                throw new ArgumentNullException(nameof(value));
            }
            if (value.Length != 4) {
                throw new ArgumentException("An IFF identifier must contain exactly four characters.", nameof(value));
            }
            for (int i = 0; i < value.Length; i++) {
                char c = value[i];
                if (c < 0x20 || c > 0x7E) {
                    throw new ArgumentException("An IFF identifier must contain printable ASCII characters.", nameof(value));
                }
                stream.WriteByte((byte)c);
            }
        }

        public static long Align2(long value) {
            return (value & 1) == 0 ? value : value + 1;
        }
    }
}
