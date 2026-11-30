using System;
using System.Management; // This namespace lets us query WMI (Windows Management Instrumentation)
using System.Text;

namespace MyPC
{
    // This class is responsible for detecting the computer's hardware.
    // It uses WMI, which is a built-in Windows technology that stores
    // information about the computer (CPU, GPU, RAM, disks, etc).
    //
    // Every method below follows the same pattern:
    // 1. Try to ask Windows for the information.
    // 2. If something goes wrong (missing driver, permission issue, etc),
    //    catch the error and return "Not detected" instead of crashing.
    public class HardwareDetector
    {
        // This is the main method the UI will call.
        // It collects everything into one HardwareInfo object.
        public HardwareInfo DetectAll()
        {
            HardwareInfo info = new HardwareInfo();

            info.Cpu = GetCpuInfo();
            info.CpuCores = GetCpuCoreInfo();
            info.Gpu = GetGpuInfo();
            info.Motherboard = GetMotherboardInfo();
            info.RamInstalled = GetRamInstalled();
            info.RamSpeed = GetRamSpeed();
            info.RamType = GetRamType();
            info.Storage = GetStorageInfo();
            info.WindowsVersion = GetWindowsVersion();
            info.ComputerName = GetComputerName();
            info.BiosInfo = GetBiosInfo();
            info.PcieInfo = GetPcieInfo();

            return info;
        }

        // ---------------- CPU ----------------
        private string GetCpuInfo()
        {
            try
            {
                // "Win32_Processor" is the WMI class that describes the CPU.
                using ManagementObjectSearcher searcher =
                    new ManagementObjectSearcher("SELECT Name FROM Win32_Processor");

                foreach (ManagementObject item in searcher.Get())
                {
                    // We only need the first CPU found (most PCs only have one).
                    string? name = item["Name"]?.ToString();
                    if (!string.IsNullOrWhiteSpace(name))
                    {
                        return name.Trim();
                    }
                }

                return "Not detected";
            }
            catch
            {
                // If WMI fails for any reason, we don't want the app to crash.
                return "Not detected";
            }
        }

        // ---------------- CPU core count ----------------
        private string GetCpuCoreInfo()
        {
            try
            {
                // "NumberOfCores" is the physical core count.
                // "NumberOfLogicalProcessors" includes virtual cores from
                // technologies like Hyper-Threading (usually double the cores).
                using ManagementObjectSearcher searcher =
                    new ManagementObjectSearcher("SELECT NumberOfCores, NumberOfLogicalProcessors FROM Win32_Processor");

                foreach (ManagementObject item in searcher.Get())
                {
                    object? coresRaw = item["NumberOfCores"];
                    object? threadsRaw = item["NumberOfLogicalProcessors"];

                    if (coresRaw != null)
                    {
                        int cores = Convert.ToInt32(coresRaw);
                        string result = cores == 1 ? "1 Core" : $"{cores} Cores";

                        if (threadsRaw != null)
                        {
                            int threads = Convert.ToInt32(threadsRaw);
                            result += threads == 1 ? " / 1 Thread" : $" / {threads} Threads";
                        }

                        return result;
                    }
                }

                return "Not detected";
            }
            catch
            {
                return "Not detected";
            }
        }

        // ---------------- GPU ----------------
        private string GetGpuInfo()
        {
            try
            {
                // "Win32_VideoController" describes graphics cards (GPUs).
                using ManagementObjectSearcher searcher =
                    new ManagementObjectSearcher("SELECT Name FROM Win32_VideoController");

                StringBuilder gpuNames = new StringBuilder();

                foreach (ManagementObject item in searcher.Get())
                {
                    string? name = item["Name"]?.ToString();
                    if (!string.IsNullOrWhiteSpace(name))
                    {
                        if (gpuNames.Length > 0)
                        {
                            // Some PCs have more than one GPU (e.g. laptop with
                            // integrated + dedicated graphics). We separate them
                            // with a comma so both are visible.
                            gpuNames.Append(", ");
                        }
                        gpuNames.Append(name.Trim());
                    }
                }

                return gpuNames.Length > 0 ? gpuNames.ToString() : "Not detected";
            }
            catch
            {
                return "Not detected";
            }
        }

        // ---------------- Motherboard ----------------
        private string GetMotherboardInfo()
        {
            try
            {
                // "Win32_BaseBoard" describes the motherboard.
                using ManagementObjectSearcher searcher =
                    new ManagementObjectSearcher("SELECT Manufacturer, Product FROM Win32_BaseBoard");

                foreach (ManagementObject item in searcher.Get())
                {
                    string? manufacturer = item["Manufacturer"]?.ToString();
                    string? product = item["Product"]?.ToString();

                    // Combine manufacturer and model, e.g. "MSI PRIME B450M-A".
                    // Long official manufacturer names are shortened first
                    // (e.g. "Micro-Star International Co., Ltd." -> "MSI").
                    if (!string.IsNullOrWhiteSpace(manufacturer) || !string.IsNullOrWhiteSpace(product))
                    {
                        string shortManufacturer = ShortenManufacturerName(manufacturer);
                        string result = $"{shortManufacturer} {product}".Trim();
                        return string.IsNullOrWhiteSpace(result) ? "Not detected" : result;
                    }
                }

                return "Not detected";
            }
            catch
            {
                return "Not detected";
            }
        }

        // ---------------- RAM installed quantity ----------------
        private string GetRamInstalled()
        {
            try
            {
                // Prefer summing the Capacity of every Win32_PhysicalMemory
                // instance (one per installed module). This yields the actual
                // physically installed RAM (e.g. two 8GB sticks -> 16 GB)
                // even if part of it is reserved by the iGPU/BIOS.
                try
                {
                    using ManagementObjectSearcher pmSearch =
                        new ManagementObjectSearcher("SELECT Capacity FROM Win32_PhysicalMemory");

                    double totalBytes = 0;
                    foreach (ManagementObject mod in pmSearch.Get())
                    {
                        object? capRaw = mod["Capacity"];
                        if (capRaw != null)
                        {
                            // Capacity may be returned as a string containing bytes.
                            // Convert to double to avoid overflow on 32-bit types.
                            double cap = Convert.ToDouble(capRaw);
                            totalBytes += cap;
                        }
                    }

                    if (totalBytes > 0)
                    {
                        double totalGigabytes = totalBytes / (1024.0 * 1024.0 * 1024.0);
                        return $"{Math.Round(totalGigabytes)} GB";
                    }
                }
                catch
                {
                    // If enumerating Win32_PhysicalMemory fails, fall through to
                    // the fallback below that uses Win32_ComputerSystem.
                }

                // Fallback: if Win32_PhysicalMemory returned nothing, use the
                // previous approach (TotalPhysicalMemory) so the field is
                // never empty.
                using ManagementObjectSearcher searcher =
                    new ManagementObjectSearcher("SELECT TotalPhysicalMemory FROM Win32_ComputerSystem");

                foreach (ManagementObject item in searcher.Get())
                {
                    object? rawValue = item["TotalPhysicalMemory"];
                    if (rawValue != null)
                    {
                        double totalBytes = Convert.ToDouble(rawValue);
                        double totalGigabytes = totalBytes / (1024.0 * 1024.0 * 1024.0);
                        return $"{Math.Round(totalGigabytes)} GB";
                    }
                }

                return "Not detected";
            }
            catch
            {
                return "Not detected";
            }
        }

        // ---------------- RAM speed (MHz) ----------------
        private string GetRamSpeed()
        {
            try
            {
                // "Win32_PhysicalMemory" describes each individual memory stick.
                // "Speed" is its configured clock speed in MHz. We only need
                // to read the first stick, since all sticks in a PC are
                // normally running at the same speed.
                using ManagementObjectSearcher searcher =
                    new ManagementObjectSearcher("SELECT Speed FROM Win32_PhysicalMemory");

                foreach (ManagementObject item in searcher.Get())
                {
                    object? rawValue = item["Speed"];
                    if (rawValue != null)
                    {
                        int speed = Convert.ToInt32(rawValue);
                        return $"{speed} MHz";
                    }
                }

                return "Not detected";
            }
            catch
            {
                return "Not detected";
            }
        }

        // ---------------- RAM Type (DDR3, DDR4, DDR5...) ----------------
        private string GetRamType()
        {
            try
            {
                // "Win32_PhysicalMemory" describes each individual memory stick.
                // "SMBIOSMemoryType" is a numeric code that tells us the memory
                // technology (DDR3, DDR4, DDR5, etc). We only need to read the
                // first stick, since all sticks in a PC are normally the same type.
                using ManagementObjectSearcher searcher =
                    new ManagementObjectSearcher("SELECT SMBIOSMemoryType FROM Win32_PhysicalMemory");

                foreach (ManagementObject item in searcher.Get())
                {
                    object? rawValue = item["SMBIOSMemoryType"];
                    if (rawValue != null)
                    {
                        int code = Convert.ToInt32(rawValue);
                        string memoryType = MapMemoryTypeCode(code);

                        if (memoryType != "Unknown")
                        {
                            return memoryType;
                        }
                    }
                }

                return "Not detected";
            }
            catch
            {
                return "Not detected";
            }
        }

        // Converts the numeric SMBIOS memory type code into a readable name.
        // These numbers come from the official SMBIOS specification.
        private string MapMemoryTypeCode(int code)
        {
            switch (code)
            {
                case 20: return "DDR";
                case 21: return "DDR2";
                case 22: return "DDR2 FB-DIMM";
                case 24: return "DDR3";
                case 26: return "DDR4";
                case 34: return "DDR5";
                default: return "Unknown";
            }
        }

        // ---------------- Storage ----------------
        private string GetStorageInfo()
        {
            try
            {
                // "Win32_DiskDrive" describes physical storage drives
                // (hard disks and SSDs). This does not include USB drives
                // that are "logical" only, just actual physical disks.
                using ManagementObjectSearcher searcher =
                    new ManagementObjectSearcher("SELECT Model, Size FROM Win32_DiskDrive");

                StringBuilder drives = new StringBuilder();

                foreach (ManagementObject item in searcher.Get())
                {
                    string? model = item["Model"]?.ToString();
                    object? sizeRaw = item["Size"];

                    string sizeText = "Unknown size";
                    if (sizeRaw != null)
                    {
                        double sizeBytes = Convert.ToDouble(sizeRaw);
                        double sizeGigabytes = sizeBytes / (1024.0 * 1024.0 * 1024.0);
                        sizeText = $"{Math.Round(sizeGigabytes)} GB";
                    }

                    if (drives.Length > 0)
                    {
                        drives.Append(" | ");
                    }

                    string shortModel = ShortenStorageModelName(model);
                    drives.Append($"{shortModel} ({sizeText})");
                }

                return drives.Length > 0 ? drives.ToString() : "Not detected";
            }
            catch
            {
                return "Not detected";
            }
        }

        // ---------------- Windows Version ----------------
        private string GetWindowsVersion()
        {
            try
            {
                // "Win32_OperatingSystem" gives details about the installed Windows version.
                using ManagementObjectSearcher searcher =
                    new ManagementObjectSearcher("SELECT Caption, Version FROM Win32_OperatingSystem");

                foreach (ManagementObject item in searcher.Get())
                {
                    string? caption = item["Caption"]?.ToString(); // e.g. "Microsoft Windows 11 Pro"
                    string? version = item["Version"]?.ToString(); // e.g. "10.0.22631"

                    if (!string.IsNullOrWhiteSpace(caption))
                    {
                        string result = caption.Trim();
                        if (!string.IsNullOrWhiteSpace(version))
                        {
                            result += $" (Build {version})";
                        }
                        return result;
                    }
                }

                return "Not detected";
            }
            catch
            {
                return "Not detected";
            }
        }

        // ---------------- BIOS ----------------
        private string GetBiosInfo()
        {
            try
            {
                // "Win32_BIOS" describes the motherboard's BIOS/UEFI firmware.
                using ManagementObjectSearcher searcher =
                    new ManagementObjectSearcher("SELECT Manufacturer, SMBIOSBIOSVersion FROM Win32_BIOS");

                foreach (ManagementObject item in searcher.Get())
                {
                    string? manufacturer = item["Manufacturer"]?.ToString();
                    string? version = item["SMBIOSBIOSVersion"]?.ToString();

                    string result = $"{manufacturer} {version}".Trim();
                    return string.IsNullOrWhiteSpace(result) ? "Not detected" : result;
                }

                return "Not detected";
            }
            catch
            {
                return "Not detected";
            }
        }

        // ---------------- PCI Express slots ----------------
        private string GetPcieInfo()
        {
            try
            {
                // "Win32_SystemSlot" lists the physical expansion slots on the
                // motherboard (PCI Express, M.2, etc). Not every motherboard
                // reports this accurately, so we simply count how many slots
                // mention "PCI" in their description.
                using ManagementObjectSearcher searcher =
                    new ManagementObjectSearcher("SELECT SlotDesignation, Description FROM Win32_SystemSlot");

                int pcieSlotCount = 0;

                foreach (ManagementObject item in searcher.Get())
                {
                    string? designation = item["SlotDesignation"]?.ToString();
                    string? description = item["Description"]?.ToString();

                    bool mentionsPci =
                        (designation != null && designation.Contains("PCI", StringComparison.OrdinalIgnoreCase)) ||
                        (description != null && description.Contains("PCI", StringComparison.OrdinalIgnoreCase));

                    if (mentionsPci)
                    {
                        pcieSlotCount++;
                    }
                }

                return pcieSlotCount > 0
                    ? $"{pcieSlotCount} PCI Express slot(s) detected"
                    : "Not detected";
            }
            catch
            {
                return "Not detected";
            }
        }

        // ---------------- Name shortening helpers ----------------
        // Windows/WMI often reports very long official company names.
        // These helpers turn them into the short names people actually use.
        // This is just a simple lookup - nothing fancy.
        private string ShortenManufacturerName(string? manufacturer)
        {
            if (string.IsNullOrWhiteSpace(manufacturer))
            {
                return string.Empty;
            }

            string name = manufacturer.Trim();

            // We check with "Contains" (case-insensitive) because the exact
            // legal name can vary slightly between motherboard models.
            if (name.Contains("Micro-Star", StringComparison.OrdinalIgnoreCase))
            {
                return "MSI";
            }
            if (name.Contains("ASUSTeK", StringComparison.OrdinalIgnoreCase))
            {
                return "ASUS";
            }
            if (name.Contains("Gigabyte", StringComparison.OrdinalIgnoreCase))
            {
                return "Gigabyte";
            }
            if (name.Contains("ASRock", StringComparison.OrdinalIgnoreCase))
            {
                return "ASRock";
            }
            if (name.Contains("Hewlett-Packard", StringComparison.OrdinalIgnoreCase) ||
                name.Contains("HP Inc", StringComparison.OrdinalIgnoreCase))
            {
                return "HP";
            }
            if (name.Contains("Dell Inc", StringComparison.OrdinalIgnoreCase))
            {
                return "Dell";
            }
            if (name.Contains("Lenovo", StringComparison.OrdinalIgnoreCase))
            {
                return "Lenovo";
            }

            // If we don't recognize it, just return the original name as-is.
            return name;
        }

        // Storage model strings from WMI sometimes contain extra text like
        // "ATA" or long suffixes. We trim the most common noisy parts.
        private string ShortenStorageModelName(string? model)
        {
            if (string.IsNullOrWhiteSpace(model))
            {
                return "Unknown drive";
            }

            string name = model.Trim();

            // Remove common noisy suffixes/prefixes that don't help the reader.
            name = name.Replace("ATA", "", StringComparison.OrdinalIgnoreCase).Trim();

            return name;
        }

        // ---------------- Computer Name (optional field) ----------------
        private string GetComputerName()
        {
            try
            {
                // This is a simple .NET API call, no WMI needed here.
                string name = Environment.MachineName;
                return string.IsNullOrWhiteSpace(name) ? "Not detected" : name;
            }
            catch
            {
                return "Not detected";
            }
        }
    }
}
