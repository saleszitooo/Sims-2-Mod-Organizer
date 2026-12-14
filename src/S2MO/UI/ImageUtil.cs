using System.Runtime.InteropServices;
using Avalonia;
using Avalonia.Media.Imaging;
using Avalonia.Platform;

namespace S2MO.UI;

/// <summary>Converte bytes de imagem (PNG/JPEG/DDS) em Bitmap.</summary>
public static class ImageUtil
{
    public static Bitmap? TryLoad(byte[] data)
    {
        try
        {
            if (data.Length > 8 && data[0] == 0x89 && data[1] == 'P' && data[2] == 'N' && data[3] == 'G')
                return new Bitmap(new MemoryStream(data));
            if (data.Length > 3 && data[0] == 0xFF && data[1] == 0xD8)
                return new Bitmap(new MemoryStream(data));
            if (data.Length > 128 && data[0] == 'D' && data[1] == 'D' && data[2] == 'S' && data[3] == ' ')
                return Dds(data);
        }
        catch { }
        return null;
    }

    private static Bitmap? Dds(byte[] d)
    {
        int h = BitConverter.ToInt32(d, 12), w = BitConverter.ToInt32(d, 16);
        if (w <= 0 || h <= 0 || w > 8192 || h > 8192) return null;
        uint pfFlags = BitConverter.ToUInt32(d, 80);
        string fourCC = System.Text.Encoding.ASCII.GetString(d, 84, 4);
        var bgra = new byte[w * h * 4];
        int pos = 128;

        if ((pfFlags & 0x4) != 0 && (fourCC == "DXT1" || fourCC == "DXT3" || fourCC == "DXT5"))
        {
            int blockSize = fourCC == "DXT1" ? 8 : 16;
            var px = new byte[16 * 4];
            for (int by = 0; by < (h + 3) / 4; by++)
                for (int bx = 0; bx < (w + 3) / 4; bx++)
                {
                    if (pos + blockSize > d.Length) return null;
                    DecodeBlock(d, pos, fourCC, px);
                    pos += blockSize;
                    for (int y = 0; y < 4; y++)
                        for (int x = 0; x < 4; x++)
                        {
                            int X = bx * 4 + x, Y = by * 4 + y;
                            if (X >= w || Y >= h) continue;
                            Array.Copy(px, (y * 4 + x) * 4, bgra, (Y * w + X) * 4, 4);
                        }
                }
        }
        else if (BitConverter.ToUInt32(d, 88) == 32) // 32 bits sem compressão (BGRA)
        {
            if (pos + w * h * 4 > d.Length) return null;
            Array.Copy(d, pos, bgra, 0, w * h * 4);
        }
        else return null;

        var wb = new WriteableBitmap(new PixelSize(w, h), new Vector(96, 96), PixelFormat.Bgra8888, AlphaFormat.Unpremul);
        using (var fb = wb.Lock())
        {
            for (int y = 0; y < h; y++)
                Marshal.Copy(bgra, y * w * 4, fb.Address + y * fb.RowBytes, w * 4);
        }
        return wb;
    }

    private static void DecodeBlock(byte[] d, int pos, string fourCC, byte[] outPx)
    {
        int colorPos = fourCC == "DXT1" ? pos : pos + 8;
        ushort c0 = BitConverter.ToUInt16(d, colorPos), c1 = BitConverter.ToUInt16(d, colorPos + 2);
        var pal = new byte[4][];
        pal[0] = Rgb565(c0);
        pal[1] = Rgb565(c1);
        bool opaque = fourCC != "DXT1" || c0 > c1;
        if (opaque)
        {
            pal[2] = Mix(pal[0], pal[1], 2, 1, 3);
            pal[3] = Mix(pal[0], pal[1], 1, 2, 3);
        }
        else
        {
            pal[2] = Mix(pal[0], pal[1], 1, 1, 2);
            pal[3] = new byte[] { 0, 0, 0, 0 };
        }
        uint bits = BitConverter.ToUInt32(d, colorPos + 4);
        var alpha = new byte[16];
        for (int i = 0; i < 16; i++) alpha[i] = 255;
        if (fourCC == "DXT3")
        {
            for (int i = 0; i < 16; i++)
            {
                int v = (d[pos + i / 2] >> ((i % 2) * 4)) & 0xF;
                alpha[i] = (byte)(v * 17);
            }
        }
        else if (fourCC == "DXT5")
        {
            int a0 = d[pos], a1 = d[pos + 1];
            var ap = new int[8];
            ap[0] = a0; ap[1] = a1;
            if (a0 > a1) for (int i = 1; i <= 6; i++) ap[i + 1] = ((7 - i) * a0 + i * a1) / 7;
            else
            {
                for (int i = 1; i <= 4; i++) ap[i + 1] = ((5 - i) * a0 + i * a1) / 5;
                ap[6] = 0; ap[7] = 255;
            }
            ulong ab = 0;
            for (int i = 0; i < 6; i++) ab |= (ulong)d[pos + 2 + i] << (8 * i);
            for (int i = 0; i < 16; i++) alpha[i] = (byte)ap[(int)((ab >> (3 * i)) & 7)];
        }
        for (int i = 0; i < 16; i++)
        {
            var c = pal[(bits >> (2 * i)) & 3];
            outPx[i * 4] = c[0];
            outPx[i * 4 + 1] = c[1];
            outPx[i * 4 + 2] = c[2];
            outPx[i * 4 + 3] = (fourCC == "DXT1") ? c[3] : alpha[i];
        }
    }

    private static byte[] Rgb565(ushort c)
    {
        int r = (c >> 11) & 31, g = (c >> 5) & 63, b = c & 31;
        return new[] { (byte)(b * 255 / 31), (byte)(g * 255 / 63), (byte)(r * 255 / 31), (byte)255 }; // BGRA
    }

    private static byte[] Mix(byte[] a, byte[] b, int wa, int wb, int div)
        => new[]
        {
            (byte)((a[0] * wa + b[0] * wb) / div), (byte)((a[1] * wa + b[1] * wb) / div),
            (byte)((a[2] * wa + b[2] * wb) / div), (byte)255
        };
}
