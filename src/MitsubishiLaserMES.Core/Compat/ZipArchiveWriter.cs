using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Text;

namespace MitsubishiLaserMES.Core.Compat
{
    /// <summary>.NET 4.0 沒有 ZipFile，此類別將資料夾壓縮為標準 ZIP (單檔與總量上限 2 GB)。</summary>
    public static class ZipArchiveWriter
    {
        private const ushort Utf8Flag = 0x0800;
        private const ushort Deflate = 8;
        private static readonly uint[] CrcTable = BuildCrcTable();

        /// <summary>先寫入暫存檔，完整成功後才改名，避免中斷時留下看似正常的壞檔。</summary>
        public static void CreateFromDirectory(string sourceDirectory, string zipPath)
        {
            string temp = zipPath + ".tmp";
            File.Delete(temp);
            try
            {
                using (var output = new FileStream(temp, FileMode.CreateNew, FileAccess.ReadWrite))
                {
                    WriteArchive(Path.GetFullPath(sourceDirectory), output);
                }
                File.Move(temp, zipPath);
            }
            catch
            {
                File.Delete(temp);
                throw;
            }
        }

        private static void WriteArchive(string root, Stream output)
        {
            var writer = new BinaryWriter(output);
            var central = new MemoryStream();
            var centralWriter = new BinaryWriter(central);
            ushort count = 0;

            foreach (string file in Directory.GetFiles(root, "*", SearchOption.AllDirectories))
            {
                string entryName = file.Substring(root.Length).TrimStart('\\', '/').Replace('\\', '/');
                byte[] name = Encoding.UTF8.GetBytes(entryName);
                uint time = ToDosTime(File.GetLastWriteTime(file));
                uint headerOffset = checked((uint)output.Position);

                writer.Write(0x04034b50u);
                WriteCommon(writer, time, 0, 0, 0, name.Length);
                writer.Write(name);

                long dataStart = output.Position;
                uint crc = 0xFFFFFFFF;
                long size = 0;
                using (var input = new FileStream(file, FileMode.Open, FileAccess.Read, FileShare.Read))
                using (var deflate = new DeflateStream(output, CompressionMode.Compress, true))
                {
                    var buffer = new byte[65536];
                    int read;
                    while ((read = input.Read(buffer, 0, buffer.Length)) > 0)
                    {
                        deflate.Write(buffer, 0, read);
                        crc = UpdateCrc(crc, buffer, read);
                        size += read;
                    }
                }

                // 4.0 的 DeflateStream 對空檔案不輸出任何資料，須補上空的 Deflate 區塊
                if (size == 0 && output.Position == dataStart) writer.Write(new byte[] { 0x03, 0x00 });

                long end = output.Position;
                uint compressed = checked((uint)(end - dataStart));
                uint original = checked((uint)size);
                crc ^= 0xFFFFFFFF;

                // 資料寫完才知道大小，回填本地標頭
                output.Position = headerOffset + 4;
                WriteCommon(writer, time, crc, compressed, original, name.Length);
                output.Position = end;

                centralWriter.Write(0x02014b50u);
                centralWriter.Write((ushort)20);
                WriteCommon(centralWriter, time, crc, compressed, original, name.Length);
                centralWriter.Write((ushort)0);
                centralWriter.Write((ushort)0);
                centralWriter.Write((ushort)0);
                centralWriter.Write(0u);
                centralWriter.Write(headerOffset);
                centralWriter.Write(name);
                count = checked((ushort)(count + 1));
            }

            uint centralOffset = checked((uint)output.Position);
            central.WriteTo(output);
            writer.Write(0x06054b50u);
            writer.Write(0u);
            writer.Write(count);
            writer.Write(count);
            writer.Write((uint)central.Length);
            writer.Write(centralOffset);
            writer.Write((ushort)0);
            writer.Flush();
        }

        private static void WriteCommon(BinaryWriter writer, uint time, uint crc, uint compressed, uint original, int nameLength)
        {
            writer.Write((ushort)20);
            writer.Write(Utf8Flag);
            writer.Write(Deflate);
            writer.Write(time);
            writer.Write(crc);
            writer.Write(compressed);
            writer.Write(original);
            writer.Write((ushort)nameLength);
            writer.Write((ushort)0);
        }

        private static uint ToDosTime(DateTime time)
        {
            if (time.Year < 1980) time = new DateTime(1980, 1, 1);
            return (uint)(((time.Year - 1980) << 25) | (time.Month << 21) | (time.Day << 16)
                | (time.Hour << 11) | (time.Minute << 5) | (time.Second / 2));
        }

        private static uint UpdateCrc(uint crc, byte[] buffer, int count)
        {
            for (int i = 0; i < count; i++) crc = CrcTable[(crc ^ buffer[i]) & 0xFF] ^ (crc >> 8);
            return crc;
        }

        private static uint[] BuildCrcTable()
        {
            var table = new uint[256];
            for (uint i = 0; i < 256; i++)
            {
                uint value = i;
                for (int bit = 0; bit < 8; bit++) value = (value & 1) != 0 ? 0xEDB88320 ^ (value >> 1) : value >> 1;
                table[i] = value;
            }
            return table;
        }
    }
}
