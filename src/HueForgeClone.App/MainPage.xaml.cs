
using System;
using System.IO;
using System.Linq;
using Microsoft.Maui.Controls;
using HueForgeClone.Core.Export;

namespace HueForgeClone.App
{
    public partial class MainPage : ContentPage
    {
        string? _pickedImage;
        string? _lastPlanJson;

        public MainPage()
        {
            InitializeComponent();
            LoadMixerHtml();
            MixerWebView.Navigating += OnWebViewNavigating; // JS -> C# bridge via URL scheme
        }

        async void LoadMixerHtml()
        {
            try
            {
                using var stream = await FileSystem.OpenAppPackageFileAsync("wwwroot/mixer.html");
                using var reader = new StreamReader(stream);
                var html = await reader.ReadToEndAsync();
                MixerWebView.Source = new HtmlWebViewSource { Html = html };
            }
            catch (Exception ex)
            {
                MixerWebView.Source = new HtmlWebViewSource { Html = $"<pre>Failed to load mixer.html\n{ex}</pre>" };
            }
        }

        void OnWebViewNavigating(object sender, WebNavigatingEventArgs e)
        {
            // Intercept messages like: app://plan?data=<urlencoded json>
            if (e.Url.StartsWith("app://plan", StringComparison.OrdinalIgnoreCase))
            {
                e.Cancel = true;
                try
                {
                    var uri = new Uri(e.Url);
                    var query = System.Web.HttpUtility.ParseQueryString(uri.Query);
                    _lastPlanJson = query["data"];
                    ResultLabel.Text = $"Received plan JSON ({_lastPlanJson?.Length ?? 0} chars) from mixer.";
                }
                catch (Exception ex)
                {
                    ResultLabel.Text = $"Failed to parse plan: {ex.Message}";
                }
            }
        }

        async void OnPickImageClicked(object sender, EventArgs e)
        {
            try
            {
                var file = await FilePicker.Default.PickAsync(new PickOptions
                {
                    PickerTitle = "Select an image"
                });
                if (file != null)
                {
                    _pickedImage = file.FullPath;
                    SelectedImageLabel.Text = $"Image: {Path.GetFileName(_pickedImage)}";
                }
            }
            catch (Exception ex)
            {
                await DisplayAlert("Error", ex.Message, "OK");
            }
        }

        async void OnExportClicked(object sender, EventArgs e)
        {
            if (string.IsNullOrWhiteSpace(_pickedImage))
            {
                await DisplayAlert("No image", "Pick an image first.", "OK");
                return;
            }
            try
            {
                int targetWidth = int.Parse(TargetWidthEntry.Text?.Trim() ?? "200");
                double pixelSize = double.Parse(PixelSizeEntry.Text?.Trim() ?? "0.2");
                double layerHeight = double.Parse(LayerHeightEntry.Text?.Trim() ?? "0.12");
                double baseTh = double.Parse(BaseThicknessEntry.Text?.Trim() ?? "0.6");
                double borderMm = double.Parse(BorderEntry.Text?.Trim() ?? "1.0");

                var outPath = Path.Combine(FileSystem.CacheDirectory, $"output_{DateTime.Now:yyyyMMdd_HHmmss}.stl");
                var export = HeightMapStlExporter.ExportImageToStl(
                    _pickedImage, outPath, targetWidth, pixelSize, layerHeight, baseTh, true, borderMm);

                var swaps = string.Join(", ", export.ColorSwapZs.Select(z => $"{z:F3}mm"));
                ResultLabel.Text = $"Exported: {outPath}\nSwap Z heights: {swaps}";
            }
            catch (Exception ex)
            {
                await DisplayAlert("Export failed", ex.Message, "OK");
            }
        }
    }
}
