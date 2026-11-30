using System.IO;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;
using QRCoder;

namespace MyPC
{
    // This is the "code-behind" file for MainWindow.xaml.
    // It contains the logic that runs when the user interacts with the window,
    // such as clicking the "Detect Hardware" or "Copy Specifications" buttons.
    public partial class MainWindow : Window
    {
        // We create one HardwareDetector object that we reuse whenever
        // the user clicks the button.
        private readonly HardwareDetector _hardwareDetector = new HardwareDetector();

        // We keep the last detected results in memory so the
        // "Copy Specifications" button can use them without
        // running detection again.
        private HardwareInfo? _lastDetectedInfo;

        public MainWindow()
        {
            // This call loads and builds everything defined in MainWindow.xaml.
            InitializeComponent();
        }

        // This method runs automatically when the "Detect Hardware" button is clicked.
        // The connection between the button and this method is made in MainWindow.xaml
        // through the "Click" property (Click="DetectButton_Click").
        private async void DetectButton_Click(object sender, RoutedEventArgs e)
        {
            // Show the loading state: disable the button, change its text,
            // and start the spinning icon animation.
            SetLoadingState(isLoading: true);

            try
            {
                // Reading hardware info from Windows (WMI) can take a moment.
                // We run it on a background thread with Task.Run so the
                // window stays responsive and the spinner keeps animating
                // smoothly instead of freezing.
                HardwareInfo info = await Task.Run(() => _hardwareDetector.DetectAll());

                // Remember the results so the Copy button can use them later.
                _lastDetectedInfo = info;

                // Update each card on screen with the detected values.
                ComputerNameValueText.Text = info.ComputerName;
                CpuValueText.Text = info.Cpu;
                CpuCoresValueText.Text = info.CpuCores;
                GpuValueText.Text = info.Gpu;
                MotherboardValueText.Text = info.Motherboard;
                StorageValueText.Text = info.Storage;
                WindowsValueText.Text = info.WindowsVersion;

                // Memory is shown as two lines: total quantity, and type + speed combined.
                RamInstalledValueText.Text = info.RamInstalled;
                RamTypeValueText.Text = $"{info.RamType} · {info.RamSpeed}";

                // Newly added fields.
                BiosValueText.Text = info.BiosInfo;
                PcieValueText.Text = info.PcieInfo;
            }
            catch
            {
                // As a final safety net, if anything unexpected happens,
                // we show a friendly message instead of crashing the app.
                MessageBox.Show(
                    "Something went wrong while detecting hardware. Please try again.",
                    "MyPC",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);
            }
            finally
            {
                // Always return the button to its normal state, whether
                // detection succeeded or failed.
                SetLoadingState(isLoading: false);
            }
        }

        // Turns the loading visuals on or off. Keeping this in one place
        // avoids repeating the same lines in both the try and finally blocks.
        private void SetLoadingState(bool isLoading)
        {
            DetectButton.IsEnabled = !isLoading;

            if (isLoading)
            {
                DetectButtonText.Text = "Detecting...";
                LoadingSpinner.Visibility = Visibility.Visible;

                // Start the rotation animation defined as a resource in MainWindow.xaml.
                Storyboard spinStoryboard = (Storyboard)FindResource("SpinAnimation");
                spinStoryboard.Begin();
            }
            else
            {
                DetectButtonText.Text = "Detect Hardware";
                LoadingSpinner.Visibility = Visibility.Collapsed;

                // Stop the animation so it doesn't keep running in the background.
                Storyboard spinStoryboard = (Storyboard)FindResource("SpinAnimation");
                spinStoryboard.Stop();
            }
        }

        // This method runs when the "View update history" link is clicked.
        // It simply shows the panel if it's hidden, or hides it if it's visible.
        private void VersionHistoryButton_Click(object sender, RoutedEventArgs e)
        {
            VersionHistoryPanel.Visibility = VersionHistoryPanel.Visibility == Visibility.Visible
                ? Visibility.Collapsed
                : Visibility.Visible;
        }

        // This method runs when the "Copy Specifications" button is clicked.
        private void CopyButton_Click(object sender, RoutedEventArgs e)
        {
            // If the user hasn't detected hardware yet, there is nothing to copy.
            if (_lastDetectedInfo == null)
            {
                MessageBox.Show(
                    "Please click \"Detect Hardware\" first.",
                    "MyPC",
                    MessageBoxButton.OK,
                    MessageBoxImage.Information);
                return;
            }

            try
            {
                string report = BuildReportText(_lastDetectedInfo);

                // Clipboard.SetText copies the given text to the Windows clipboard,
                // so the user can paste it anywhere (Notepad, email, chat, etc).
                Clipboard.SetText(report);

                MessageBox.Show(
                    "Specifications copied successfully.",
                    "MyPC",
                    MessageBoxButton.OK,
                    MessageBoxImage.Information);
            }
            catch
            {
                // Copying to the clipboard can occasionally fail if another
                // application is holding onto it. We fail gracefully here too.
                MessageBox.Show(
                    "Could not copy to the clipboard. Please try again.",
                    "MyPC",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);
            }
        }

        // This method runs when the "Generate QR Code" button is clicked.
        private void QrCodeButton_Click(object sender, RoutedEventArgs e)
        {
            // If the user hasn't detected hardware yet, there is nothing to encode.
            if (_lastDetectedInfo == null)
            {
                MessageBox.Show(
                    "Please click \"Detect Hardware\" first.",
                    "MyPC",
                    MessageBoxButton.OK,
                    MessageBoxImage.Information);
                return;
            }

            try
            {
                // Step 1: turn the hardware info into a compact JSON string.
                string json = BuildCompactJson(_lastDetectedInfo);

                // Step 2: turn that JSON string into a QR Code image.
                BitmapImage qrImage = GenerateQrCodeImage(json);

                // Step 3: show the image and reveal the card that holds it.
                QrCodeImage.Source = qrImage;
                QrCodeCard.Visibility = Visibility.Visible;
            }
            catch
            {
                // If anything goes wrong (e.g. the data is too long for a QR Code),
                // we fail gracefully instead of crashing the app.
                MessageBox.Show(
                    "Could not generate the QR code. Please try again.",
                    "MyPC",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);
            }
        }

        // Builds a small JSON object using short property names, so the
        // resulting QR Code stays as simple (and scannable) as possible.
        private string BuildCompactJson(HardwareInfo info)
        {
            var qrData = new
            {
                pc = info.ComputerName,
                cpu = info.Cpu,
                cpuCores = info.CpuCores,
                gpu = info.Gpu,
                mobo = info.Motherboard,
                ramGb = info.RamInstalled,
                ramType = info.RamType,
                ramSpeed = info.RamSpeed,
                storage = info.Storage,
                os = info.WindowsVersion,
                bios = info.BiosInfo,
                pcie = info.PcieInfo
            };

            return JsonSerializer.Serialize(qrData);
        }

        // Converts a plain text string into a QR Code image that WPF can display.
        // This uses the QRCoder library, which does all the actual QR Code math for us.
        private BitmapImage GenerateQrCodeImage(string content)
        {
            QRCodeGenerator qrGenerator = new QRCodeGenerator();

            // "ECCLevel.Q" adds a good amount of error correction, so the QR Code
            // can still be read even if part of the phone camera image is unclear.
            QRCodeData qrCodeData = qrGenerator.CreateQrCode(content, QRCodeGenerator.ECCLevel.Q);

            // PngByteQRCode draws the QR Code directly as PNG image bytes,
            // which keeps things simple (no extra image libraries needed).
            PngByteQRCode pngQrCode = new PngByteQRCode(qrCodeData);
            byte[] qrCodePngBytes = pngQrCode.GetGraphic(20);

            // WPF images are loaded from a stream, so we wrap the bytes in a MemoryStream.
            using MemoryStream memoryStream = new MemoryStream(qrCodePngBytes);

            BitmapImage bitmap = new BitmapImage();
            bitmap.BeginInit();
            bitmap.CacheOption = BitmapCacheOption.OnLoad;
            bitmap.StreamSource = memoryStream;
            bitmap.EndInit();
            bitmap.Freeze(); // Makes the image safe to use outside the loading thread.

            return bitmap;
        }

        // Builds a clean, readable text report from the detected hardware info.
        // Kept separate from CopyButton_Click so the formatting logic is easy to find.
        private string BuildReportText(HardwareInfo info)
        {
            // StringBuilder is more efficient than joining strings with "+"
            // when building up a longer block of text like this.
            StringBuilder report = new StringBuilder();

            report.AppendLine("MyPC Report");
            report.AppendLine();

            report.AppendLine("Computer:");
            report.AppendLine(info.ComputerName);
            report.AppendLine();

            report.AppendLine("Processor:");
            report.AppendLine(info.Cpu);
            report.AppendLine(info.CpuCores);
            report.AppendLine();

            report.AppendLine("Graphics:");
            report.AppendLine(info.Gpu);
            report.AppendLine();

            report.AppendLine("Motherboard:");
            report.AppendLine(info.Motherboard);
            report.AppendLine();

            report.AppendLine("Memory:");
            report.AppendLine(info.RamInstalled);
            report.AppendLine($"{info.RamType} · {info.RamSpeed}");
            report.AppendLine();

            report.AppendLine("Storage:");
            report.AppendLine(info.Storage);
            report.AppendLine();

            report.AppendLine("Windows:");
            report.AppendLine(info.WindowsVersion);
            report.AppendLine();

            report.AppendLine("BIOS:");
            report.AppendLine(info.BiosInfo);
            report.AppendLine();

            report.AppendLine("PCI Express:");
            report.AppendLine(info.PcieInfo);

            return report.ToString();
        }
    }
}
