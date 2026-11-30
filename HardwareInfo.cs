namespace MyPC
{
    // This class simply stores the hardware information after it has been detected.
    // It has no logic inside it - it is just a container for data.
    // This kind of simple data-holder class is often called a "model".
    public class HardwareInfo
    {
        public string Cpu { get; set; } = "Not detected";

        // Number of physical cores and logical processors (threads), e.g. "6 Cores / 12 Threads".
        public string CpuCores { get; set; } = "Not detected";

        public string Gpu { get; set; } = "Not detected";
        public string Motherboard { get; set; } = "Not detected";

        // Total physical RAM installed, e.g. "16 GB".
        public string RamInstalled { get; set; } = "Not detected";

        // RAM clock speed, e.g. "3200 MHz".
        public string RamSpeed { get; set; } = "Not detected";

        // The memory technology used, e.g. "DDR4" or "DDR5".
        public string RamType { get; set; } = "Not detected";

        public string Storage { get; set; } = "Not detected";
        public string WindowsVersion { get; set; } = "Not detected";
        public string ComputerName { get; set; } = "Not detected";

        // BIOS manufacturer and version, e.g. "American Megatrends Inc. F.60".
        public string BiosInfo { get; set; } = "Not detected";

        // Summary of PCI Express expansion slots found on the motherboard.
        public string PcieInfo { get; set; } = "Not detected";
    }
}
