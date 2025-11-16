
using System.Collections.Generic;

namespace HueForgeClone.Core.Color
{
    public record Filament(string Id, string Brand, string Name, string Hex, double TransmissionDistanceMm, double Opacity0to1);
    public record Palette(string Id, string Name, List<Filament> Filaments);

    public record ProjectSettings(
        int TargetWidthPx, double PixelSizeMm, double LayerHeightMm,
        double BaseThicknessMm, bool AddBorder, double BorderMm);

    public record LayerPlan(int LayerIndex, string FilamentId, double ThicknessMm);

    public record PixelStack(int X, int Y, IReadOnlyList<(string filamentId, int repeats)> Layers);

    public record ExportResult(string StlPath, IReadOnlyList<double> ColorSwapZs);
}
