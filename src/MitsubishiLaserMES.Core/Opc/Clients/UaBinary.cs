using System;
using System.Globalization;
using System.IO;
using System.Text;

namespace MitsubishiLaserOpc.Clients
{
    /// <summary>OPC UA Binary 編碼寫入器。</summary>
    internal sealed class UaWriter
    {
        private readonly MemoryStream _stream = new MemoryStream();

        public void Raw(byte[] value) { _stream.Write(value, 0, value.Length); }
        public void Byte(byte value) { _stream.WriteByte(value); }
        public void U16(ushort value) { Raw(BitConverter.GetBytes(value)); }
        public void U32(uint value) { Raw(BitConverter.GetBytes(value)); }
        public void I32(int value) { Raw(BitConverter.GetBytes(value)); }
        public void I64(long value) { Raw(BitConverter.GetBytes(value)); }
        public void F64(double value) { Raw(BitConverter.GetBytes(value)); }
        public byte[] ToArray() { return _stream.ToArray(); }

        public void Bytes(byte[] value)
        {
            if (value == null)
            {
                I32(-1);
                return;
            }
            I32(value.Length);
            Raw(value);
        }

        public void Str(string value) { Bytes(value == null ? null : Encoding.UTF8.GetBytes(value)); }

        public void NumericNodeId(ushort id)
        {
            Byte(1);
            Byte(0);
            U16(id);
        }

        /// <summary>寫入純量；型別必須與節點一致，不做隱含轉換。</summary>
        public void Variant(object value)
        {
            if (value is bool) { Byte(1); Byte((bool)value ? (byte)1 : (byte)0); }
            else if (value is short) { Byte(4); Raw(BitConverter.GetBytes((short)value)); }
            else if (value is ushort) { Byte(5); U16((ushort)value); }
            else if (value is int) { Byte(6); I32((int)value); }
            else if (value is ulong) { Byte(9); Raw(BitConverter.GetBytes((ulong)value)); }
            else if (value is float) { Byte(10); Raw(BitConverter.GetBytes((float)value)); }
            else if (value is string) { Byte(12); Str((string)value); }
            else throw new NotSupportedException("不支援寫入的型別: " + (value == null ? "null" : value.GetType().Name));
        }

        /// <summary>支援 ns=N;s=文字 與 ns=N;i=數字。</summary>
        public static byte[] ParseNodeId(string text)
        {
            ushort ns = 0;
            string rest = text;
            if (rest.StartsWith("ns=", StringComparison.Ordinal))
            {
                int split = rest.IndexOf(';');
                if (split < 0) throw new FormatException("NodeId 格式錯誤: " + text);
                ns = ushort.Parse(rest.Substring(3, split - 3), CultureInfo.InvariantCulture);
                rest = rest.Substring(split + 1);
            }

            var writer = new UaWriter();
            if (rest.StartsWith("s=", StringComparison.Ordinal))
            {
                writer.Byte(3);
                writer.U16(ns);
                writer.Str(rest.Substring(2));
            }
            else if (rest.StartsWith("i=", StringComparison.Ordinal))
            {
                writer.Byte(2);
                writer.U16(ns);
                writer.U32(uint.Parse(rest.Substring(2), CultureInfo.InvariantCulture));
            }
            else throw new FormatException("NodeId 格式錯誤: " + text);
            return writer.ToArray();
        }
    }

    /// <summary>OPC UA Binary 編碼讀取器；長度一律先檢查，避免異常回覆造成越界。</summary>
    internal sealed class UaReader
    {
        private readonly byte[] _data;
        private int _position;

        public UaReader(byte[] data) { _data = data; }

        private int Take(int count)
        {
            if (count < 0 || count > _data.Length - _position) throw new InvalidDataException("OPC UA 回覆資料長度不足");
            int start = _position;
            _position += count;
            return start;
        }

        public byte Byte() { return _data[Take(1)]; }
        public ushort U16() { return BitConverter.ToUInt16(_data, Take(2)); }
        public uint U32() { return BitConverter.ToUInt32(_data, Take(4)); }
        public int I32() { return BitConverter.ToInt32(_data, Take(4)); }
        public long I64() { return BitConverter.ToInt64(_data, Take(8)); }

        /// <summary>陣列筆數；null 陣列 (-1) 視為 0。</summary>
        public int Count() { return Math.Max(0, I32()); }

        public byte[] Bytes()
        {
            int length = I32();
            return length < 0 ? null : Copy(length);
        }

        public string Str()
        {
            byte[] bytes = Bytes();
            return bytes == null ? null : Encoding.UTF8.GetString(bytes);
        }

        public byte[] Rest() { return Copy(_data.Length - _position); }

        private byte[] Copy(int count)
        {
            int start = Take(count);
            var result = new byte[count];
            Buffer.BlockCopy(_data, start, result, 0, count);
            return result;
        }

        public uint NumericNodeId()
        {
            byte kind = Byte();
            if (kind == 0) return Byte();
            if (kind == 1)
            {
                Byte();
                return U16();
            }
            if (kind == 2)
            {
                U16();
                return U32();
            }
            throw new InvalidDataException("非數字型 NodeId: " + kind);
        }

        /// <summary>原樣取出 NodeId 編碼，供 AuthenticationToken 回送。</summary>
        public byte[] NodeIdBytes()
        {
            int start = _position;
            switch (Byte())
            {
                case 0: Take(1); break;
                case 1: Take(3); break;
                case 2: Take(6); break;
                case 3:
                case 5: Take(2); Bytes(); break;
                case 4: Take(18); break;
                default: throw new InvalidDataException("NodeId 編碼不支援");
            }
            var result = new byte[_position - start];
            Buffer.BlockCopy(_data, start, result, 0, result.Length);
            return result;
        }

        public uint ResponseHeader()
        {
            Take(12);
            uint result = U32();
            SkipDiagnostic(0);
            int count = Count();
            for (int i = 0; i < count; i++) Str();
            NodeIdBytes();
            if (Byte() != 0) Bytes();
            return result;
        }

        private void SkipDiagnostic(int depth)
        {
            if (depth > 16) throw new InvalidDataException("DiagnosticInfo 層數過深");
            byte mask = Byte();
            for (int bit = 1; bit <= 8; bit <<= 1)
            {
                if ((mask & bit) != 0) Take(4);
            }
            if ((mask & 0x10) != 0) Str();
            if ((mask & 0x20) != 0) Take(4);
            if ((mask & 0x40) != 0) SkipDiagnostic(depth + 1);
        }

        public void SkipApplicationDescription()
        {
            Str();
            Str();
            LocalizedText();
            I32();
            Str();
            Str();
            int urls = Count();
            for (int i = 0; i < urls; i++) Str();
        }

        private string LocalizedText()
        {
            byte mask = Byte();
            if ((mask & 1) != 0) Str();
            return (mask & 2) != 0 ? Str() : null;
        }

        /// <summary>支援純量與一維純量陣列；本系統節點皆為純量。</summary>
        public object Variant()
        {
            byte kind = Byte();
            int type = kind & 0x3F;
            if ((kind & 0x40) != 0) throw new NotSupportedException("不支援多維陣列");
            if ((kind & 0x80) == 0) return Scalar(type);

            int count = Count();
            // 每個元素至少佔一個位元組，先行檢查以免配置過大陣列
            if (count > _data.Length - _position) throw new InvalidDataException("陣列長度異常");
            var values = new object[count];
            for (int i = 0; i < count; i++) values[i] = Scalar(type);
            return values;
        }

        private object Scalar(int type)
        {
            switch (type)
            {
                case 0: return null;
                case 1: return Byte() != 0;
                case 2: return unchecked((sbyte)Byte());
                case 3: return Byte();
                case 4: return BitConverter.ToInt16(_data, Take(2));
                case 5: return U16();
                case 6: return I32();
                case 7: return U32();
                case 8: return I64();
                case 9: return BitConverter.ToUInt64(_data, Take(8));
                case 10: return BitConverter.ToSingle(_data, Take(4));
                case 11: return BitConverter.ToDouble(_data, Take(8));
                case 12: return Str();
                case 13:
                    long ticks = I64();
                    return ticks <= 0 || ticks > DateTime.MaxValue.ToFileTimeUtc() ? DateTime.MinValue : DateTime.FromFileTimeUtc(ticks);
                case 15: return Bytes();
                case 21: return LocalizedText();
                default: throw new NotSupportedException("不支援的 OPC UA 資料型別代碼 " + type);
            }
        }
    }
}
