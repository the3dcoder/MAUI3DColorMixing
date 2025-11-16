
using System;
using System.Buffers.Binary;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Numerics;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.PixelFormats;
using SixLabors.ImageSharp.Processing;
using HueForgeClone.Core.Color;

namespace HueForgeClone.Core.Export
{
    public static class HeightMapStlExporter
    {
        /// <summary>
        /// MVP path: build a lithophane-like height map from luminance (inverted), quantized to layer height,
        /// then triangulate to a binary STL. Replace the "ComputeHeight" with your PixelStack sum to mirror
        /// HueForge-style filament painting.
        /// </summary>
        public static ExportResult ExportImageToStl(
            string imagePath,
            string outStlPath,
            int targetWidthPx,
            double pixelSizeMm,
            double layerHeightMm,
            double baseThicknessMm = 0.6,
            bool addBorder = true,
            double borderMm = 1.0)
        {
            using var img = Image.Load<Rgba32>(imagePath);
            int w = targetWidthPx;
            int h = (int)Math.Round(img.Height * (targetWidthPx / (double)img.Width));
            img.Mutate(x => x.Resize(w, h));

            var heights = new float[h, w];
            img.ProcessPixelRows(accessor =>
            {
                for (int y = 0; y < h; y++)
                {
                    var row = accessor.GetRowSpan(y);
                    for (int x = 0; x < w; x++)
                    {
                        var p = row[x];
                        double l = (0.2126 * p.R + 0.7152 * p.G + 0.0722 * p.B) / 255.0;
                        double t = (1.0 - l); // darker -> thicker
                        int steps = Math.Max(0, (int)Math.Round(t / Math.Clamp(layerHeightMm, 0.04, 0.32)));
                        double quantized = steps * layerHeightMm;
                        heights[y, x] = (float)(baseThicknessMm + quantized);
                    }
                }
            });

            if (addBorder) AddBorder(heights, (float)borderMm, (float)pixelSizeMm);
            WriteBinaryStlFromHeightMap(outStlPath, heights, (float)pixelSizeMm);

            var swapHeights = UniqueSwapHeights(heights, (float)baseThicknessMm)
                .Select(z => Math.Round(z, 3))
                .OrderBy(z => z)
                .ToList();

            return new ExportResult(outStlPath, swapHeights);
        }

        // If integrating a PixelStack: set heights[y,x] = base + sum(layer.repeats * layerHeightMm) @ that pixel.
        public static ExportResult ExportHeightMapToStl(
            float[,] heights, string outStlPath, double pixelSizeMm, double baseThicknessMm = 0.6)
        {
            WriteBinaryStlFromHeightMap(outStlPath, heights, (float)pixelSizeMm);
            var swapHeights = UniqueSwapHeights(heights, (float)baseThicknessMm)
                .Select(z => Math.Round(z, 3))
                .OrderBy(z => z)
                .ToList();
            return new ExportResult(outStlPath, swapHeights);
        }

        private static IEnumerable<double> UniqueSwapHeights(float[,] h, float baseMm)
        {
            var s = new HashSet<double>();
            int rows = h.GetLength(0);
            int cols = h.GetLength(1);
            for (int y = 0; y < rows; y++)
                for (int x = 0; x < cols; x++)
                    if (h[y, x] > baseMm) s.Add(h[y, x]);
            return s;
        }

        private static void AddBorder(float[,] h, float borderMm, float pixelSizeMm)
        {
            int pad = Math.Max(1, (int)Math.Round(borderMm / pixelSizeMm));
            int rows = h.GetLength(0);
            int cols = h.GetLength(1);
            for (int y = 0; y < rows; y++)
            for (int x = 0; x < cols; x++)
            {
                bool edge = (y < pad || y >= rows - pad || x < pad || x >= cols - pad);
                if (edge) h[y, x] += 0.2f;
            }
        }

        private static void WriteBinaryStlFromHeightMap(string path, float[,] heights, float pixelSizeMm)
        {
            int rows = heights.GetLength(0);
            int cols = heights.GetLength(1);
            uint triCount = (uint)((rows - 1) * (cols - 1) * 2);

            using var fs = File.Create(path);
            Span<byte> header = stackalloc byte[80];
            fs.Write(header);
            Span<byte> u32 = stackalloc byte[4];
            BinaryPrimitives.WriteUInt32LittleEndian(u32, triCount);
            fs.Write(u32);

            for (int y = 0; y < rows - 1; y++)
            for (int x = 0; x < cols - 1; x++)
            {
                var v00 = new Vector3(x * pixelSizeMm,     y * pixelSizeMm,     heights[y, x]);
                var v10 = new Vector3((x+1)*pixelSizeMm,   y * pixelSizeMm,     heights[y, x+1]);
                var v01 = new Vector3(x * pixelSizeMm,     (y+1)*pixelSizeMm,   heights[y+1, x]);
                var v11 = new Vector3((x+1)*pixelSizeMm,   (y+1)*pixelSizeMm,   heights[y+1, x+1]);

                WriteTri(fs, v00, v10, v11);
                WriteTri(fs, v00, v11, v01);
            }
        }

        private static void WriteTri(Stream s, Vector3 a, Vector3 b, Vector3 c)
        {
            var n = Vector3.Normalize(Vector3.Cross(b - a, c - a));
            Span<byte> buf = stackalloc byte[50];
            WriteVec3(buf, 0, n);
            WriteVec3(buf, 12, a);
            WriteVec3(buf, 24, b);
            WriteVec3(buf, 36, c);
            s.Write(buf);
        }

        private static void WriteVec3(Span<byte> buf, int offset, Vector3 v)
        {
            BinaryPrimitives.WriteSingleLittleEndian(buf.Slice(offset + 0, 4), v.X);
            BinaryPrimitives.WriteSingleLittleEndian(buf.Slice(offset + 4, 4), v.Y);
            BinaryPrimitives.WriteSingleLittleEndian(buf.Slice(offset + 8, 4), v.Z);
        }
    }
}
