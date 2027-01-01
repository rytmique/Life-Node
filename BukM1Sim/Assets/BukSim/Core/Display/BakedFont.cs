using System;
using System.Collections.Generic;

namespace BukSim.Core
{
    /// <summary>Растровий шрифт із Tools/make_fonts.py. Працює без Unity, тому екрани можна перевіряти тестами.</summary>
    public sealed class BakedFont
    {
        public struct Glyph { public int X, Y, W, H, Offset; public float Advance; }

        public readonly int Size, Ascent, Descent;
        public readonly byte[] Data;
        public readonly int DataStart;
        private readonly Dictionary<char, Glyph> glyphs = new Dictionary<char, Glyph>();

        public BakedFont(byte[] file)
        {
            if (file.Length < 12 || file[0] != 'B' || file[1] != 'K' || file[2] != 'F') throw new ArgumentException("не схоже на файл шрифту");
            Size = BitConverter.ToUInt16(file, 4);
            Ascent = BitConverter.ToUInt16(file, 6);
            Descent = BitConverter.ToUInt16(file, 8);
            int n = BitConverter.ToUInt16(file, 10), p = 12;
            for (int i = 0; i < n; i++, p += 18)
            {
                glyphs[(char)BitConverter.ToUInt16(file, p)] = new Glyph
                {
                    X = BitConverter.ToInt16(file, p + 2), Y = BitConverter.ToInt16(file, p + 4),
                    W = BitConverter.ToUInt16(file, p + 6), H = BitConverter.ToUInt16(file, p + 8),
                    Advance = BitConverter.ToSingle(file, p + 10), Offset = BitConverter.ToInt32(file, p + 14)
                };
            }
            Data = file; DataStart = p;
        }

        public bool Has(char c) => glyphs.ContainsKey(c);
        public Glyph Get(char c) => glyphs.TryGetValue(c, out Glyph g) ? g : glyphs['?'];

        public double Width(string text, double size)
        {
            double w = 0;
            foreach (char c in text) w += Get(c).Advance;
            return w * size / Size;
        }
    }
}
