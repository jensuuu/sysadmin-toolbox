using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using System.Diagnostics;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Text;
using Windows.ApplicationModel.DataTransfer;

namespace SystemAdministrator_ToolBox;

public sealed partial class MainPage : Page
{
    private const int DefaultPort = 443;
    private const int PingTimeoutMs = 2000;
    private const int TcpTimeoutSeconds = 3;
    private const double BytesPerGb = 1024d * 1024 * 1024;

    private record PageInfo(string Eyebrow, string Title, string Description);
    private record SearchItem(string Title, string Summary, string Tag, string Group);

    private static readonly SearchItem[] SearchCatalog =
    {
        new("Port checker", "Test TCP connectivity, ping, and DNS resolution", "Network", "Network & DNS"),
        new("DNS lookup", "Resolve a hostname and inspect returned addresses", "Network", "Network & DNS"),
        new("Windows activation settings", "Open the supported Windows activation page", "activation", "Windows Health"),
        new("Activate Windows", "Run slmgr /ato in elevated PowerShell", "activate-windows", "PowerShell Actions"),
        new("Install a product key", "Enter a 25-character Windows key and activate it", "install-key", "PowerShell Actions"),
        new("Deactivate Windows", "Remove the installed product key with slmgr /upk", "deactivate-windows", "PowerShell Actions"),
        new("Activation status", "Run slmgr /dlv and show detailed licensing status", "activation-status", "PowerShell Actions"),
        new("Join a domain", "Run Add-Computer with a credential prompt", "join-domain", "PowerShell Actions"),
        new("Disconnect from domain", "Run Remove-Computer with a credential prompt", "disconnect-domain", "PowerShell Actions"),
        new("Windows Update", "Open Windows Update settings", "updates", "Windows Health"),
        new("System File Checker", "Run elevated sfc /scannow", "sfc", "Windows Health"),
        new("DISM repair", "Run elevated component store repair", "dism", "Windows Health"),
        new("Pending reboot check", "Check whether Windows is waiting for a restart", "pending-reboot", "Repair & Maintenance"),
        new("Reset Windows Update", "Rebuild Windows Update's working caches", "windows-update-reset", "Repair & Maintenance"),
        new("Reset network stack", "Reset Winsock, TCP/IP, and DNS cache", "network-reset", "Repair & Maintenance"),
        new("Flush DNS cache", "Clear the local DNS resolver cache", "flush-dns", "Repair & Maintenance"),
        new("Create restore point", "Create a rollback point before maintenance", "restore-point", "Repair & Maintenance"),
        new("Clear user temp files", "Remove files from the current user's temp folder", "clear-temp", "Repair & Maintenance"),
        new("Restart Windows Explorer", "Restart the desktop shell", "restart-explorer", "Repair & Maintenance"),
        new("Restart Print Spooler", "Restart the Windows print service", "restart-spooler", "Repair & Maintenance"),
        new("Health snapshot", "Collect a concise Windows health summary", "health-snapshot", "Repair & Maintenance"),
        new("Recent error summary", "Summarize recent System and Application errors", "event-summary", "Repair & Maintenance"),
        new("Battery report", "Generate a battery report on the desktop", "battery-report", "Repair & Maintenance"),
        new("Domain and workgroup settings", "Open System Properties", "domain", "Identity & Domain"),
        new("Local users", "Manage local users and groups", "users", "Identity & Domain"),
        new("Device Manager", "Inspect and manage hardware", "devices", "Identity & Domain"),
        new("Services", "Open the Windows Services console", "services", "Services & Events"),
        new("Event Viewer", "Inspect Windows event logs", "events", "Services & Events"),
        new("Task Scheduler", "Inspect scheduled tasks", "tasks", "Services & Events"),
        new("Disk Management", "Manage partitions and disks", "disk", "Storage & Performance"),
        new("Resource Monitor", "Inspect CPU, memory, disk, and network load", "resmon", "Storage & Performance"),
        new("Windows Security", "Open Defender and security controls", "security", "Security"),
        new("WinUtil", "Run Chris Titus Tech's Windows Utility", "winutil", "PowerShell Actions"),
        new("Firewall", "Open Windows Defender Firewall with Advanced Security", "firewall", "Security")
    };

    private static readonly Dictionary<string, PageInfo> PageInfos = new()
    {
        ["Dashboard"] = new("OVERVIEW", "Administrator dashboard",
            "A fast, safe starting point for diagnosing and maintaining this Windows machine."),
        ["Network"] = new("DIAGNOSTICS", "Network & DNS",
            "Test reachability, name resolution, and TCP connectivity from this machine."),
        ["Identity"] = new("IDENTITY", "Identity & domain",
            "Review computer membership and open supported Windows management surfaces."),
        ["Windows"] = new("PLATFORM", "Windows health",
            "Activation, servicing, updates, repair, and recovery entry points."),
        ["Maintenance"] = new("MAINTENANCE", "Repair & maintenance",
            "Guided reset, cleanup, recovery, and health actions for this Windows machine."),
        ["Services"] = new("OPERATIONS", "Services & events",
            "Control services and inspect logs, tasks, shares, and performance."),
        ["Storage"] = new("PERFORMANCE", "Storage & performance",
            "Inspect drives and launch built-in tools for resource pressure and cleanup."),
        ["Security"] = new("SECURITY", "Security center",
            "Review firewall, Defender, policy, certificates, and BitLocker surfaces.")
    };

    private static readonly string Slmgr32Path =
        Path.Combine(Environment.SystemDirectory, "slmgr.vbs");

    private static readonly Dictionary<string, (string File, string Args)> Tools = new()
    {
        // Windows health
        ["activation"] = ("ms-settings:activation", ""),
        ["updates"] = ("ms-settings:windowsupdate", ""),
        ["recovery"] = ("ms-settings:recovery", ""),
        ["slmgr"] = ("cscript.exe", $"//NoLogo \"{Slmgr32Path}\" /dlv"),
        ["sfc"] = ("powershell.exe", RunAsAdminArgs("sfc /scannow")),
        ["dism"] = ("powershell.exe",
                           RunAsAdminArgs("DISM /Online /Cleanup-Image /RestoreHealth")),

        // Identity
        ["domain"] = ("sysdm.cpl", ""),
        ["users"] = ("lusrmgr.msc", ""),
        ["devices"] = ("devmgmt.msc", ""),
        ["adusers"] = ("dsa.msc", ""),
        ["credentials"] = ("rundll32.exe", "keymgr.dll,KRShowKeyMgr"),

        // Services and events
        ["events"] = ("eventvwr.msc", ""),
        ["services"] = ("services.msc", ""),
        ["tasks"] = ("taskschd.msc", ""),
        ["computer"] = ("compmgmt.msc", ""),
        ["shares"] = ("fsmgmt.msc", ""),
        ["perfmon"] = ("perfmon.msc", ""),

        // Storage and performance
        ["disk"] = ("diskmgmt.msc", ""),
        ["resmon"] = ("resmon.exe", ""),
        ["cleanmgr"] = ("cleanmgr.exe", ""),
        ["msinfo"] = ("msinfo32.exe", ""),

        // Security
        ["security"] = ("windowsdefender:", ""),
        ["firewall"] = ("wf.msc", ""),
        ["secpol"] = ("secpol.msc", ""),
        ["certmgr"] = ("certmgr.msc", ""),
        ["gpedit"] = ("gpedit.msc", ""),
        ["bitlocker"] = ("control.exe", "/name Microsoft.BitLockerDriveEncryption")
    };

    // Panels are built after InitializeComponent, so this stays null until then
    private Dictionary<string, UIElement>? _panels;
    private string _snapshot = string.Empty;

    public MainPage()
    {
        // The XAML elements must exist before we read them
        InitializeComponent();

        _panels = new Dictionary<string, UIElement>
        {
            ["Dashboard"] = DashboardPanel,
            ["Network"] = NetworkPanel,
            ["Identity"] = IdentityPanel,
            ["Windows"] = WindowsPanel,
            ["Maintenance"] = MaintenancePanel,
            ["Services"] = ServicesPanel,
            ["Storage"] = StoragePanel,
            ["Security"] = SecurityPanel
        };

        Loaded += MainPage_Loaded;
    }

    // Shows the first panel and loads the system facts
    private void MainPage_Loaded(object sender, RoutedEventArgs e)
    {
        if (NavigationList.SelectedItem is null)
        {
            // This raises SelectionChanged, which shows the panel
            NavigationList.SelectedIndex = 0;
        }
        else
        {
            ShowSelectedPanel();
        }

        RefreshSystemFacts();
        _ = CheckForUpdatesAsync();
    }

    private void NavigationList_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        ShowSelectedPanel();
    }

    private void NavigationList_ItemClick(object sender, ItemClickEventArgs e)
    {
        // Clicking the already-selected navigation item does not raise SelectionChanged.
        // Re-applying the panel state makes navigation self-healing after a failed tool launch.
        ShowSelectedPanel();
    }

    // Shows the panel and page title for the selected navigation item
    private void ShowSelectedPanel()
    {
        // The event can fire inside InitializeComponent, before _panels exists
        if (_panels is null) return;

        if (NavigationList.SelectedItem is not ListViewItem item) return;
        if (item.Tag is not string key) return;
        if (!_panels.TryGetValue(key, out var selectedPanel)) return;
        if (!PageInfos.TryGetValue(key, out var info)) return;

        foreach (var panel in _panels.Values)
        {
            panel.Visibility = Visibility.Collapsed;
        }

        selectedPanel.Visibility = Visibility.Visible;

        // A shorter panel can otherwise appear blank when the previous panel left the
        // ScrollViewer at a large vertical offset.
        ContentScrollViewer.ChangeView(null, 0, null);
        SearchResultsCard.Visibility = Visibility.Collapsed;

        PageEyebrow.Text = info.Eyebrow;
        PageTitle.Text = info.Title;
        PageDescription.Text = info.Description;
    }

    private void Refresh_Click(object sender, RoutedEventArgs e)
    {
        RefreshSystemFacts();
        ShowSelectedPanel();
    }

    // Reads computer, user, OS, and drive info into the UI
    private void RefreshSystemFacts()
    {
        var os = Environment.OSVersion.Version;
        var user = Environment.UserName;
        var domain = Environment.UserDomainName;
        var architecture = Environment.Is64BitOperatingSystem ? "64-bit" : "32-bit";

        ComputerNameText.Text = Environment.MachineName;
        ComputerDetailText.Text = $"{Environment.ProcessorCount} logical processors";
        UserNameText.Text = user;
        UserDetailText.Text = $"Context: {domain}";
        OsText.Text = "Windows";
        OsDetailText.Text = $"Version {os.Major}.{os.Minor}.{os.Build} · {architecture}";

        var driveSummary = GetDriveSummary();
        DriveOutput.Text = driveSummary;

        _snapshot = $"Computer: {Environment.MachineName}\n" +
                    $"User: {domain}\\{user}\n" +
                    $"OS: Windows {os}\n" +
                    $"Architecture: {architecture}\n" +
                    $"Drives:\n{driveSummary}";

        SnapshotText.Text = _snapshot;
        IdentityOutput.Text = $"Computer: {Environment.MachineName}\n" +
                              $"Membership context: {domain}\n" +
                              $"User: {domain}\\{user}";
        HealthBadge.Text = "Ready · facts refreshed";

        _ = LoadSpecsAsync();
    }

    // Asks Windows (CIM) for hardware details; the generation is worked out from the CPU name
    private const string SpecsScript = """
        $ProgressPreference = 'SilentlyContinue'
        [Console]::OutputEncoding = [Text.Encoding]::UTF8
        $pc = Get-CimInstance Win32_ComputerSystem
        $os = Get-CimInstance Win32_OperatingSystem
        $board = Get-CimInstance Win32_BaseBoard
        $bios = Get-CimInstance Win32_BIOS
        "PC:          $($pc.Manufacturer) $($pc.Model)"
        foreach ($cpu in Get-CimInstance Win32_Processor) {
            $name = $cpu.Name.Trim()
            $gen = 'Not detected from the name'
            if ($name -match 'Ultra\s+\d\s+(\d)\d\d') { $gen = "Core Ultra Series $($Matches[1])" }
            elseif ($name -match 'i[3579]-(\d{4,5})') {
                $model = $Matches[1]
                if ($model.Length -eq 5 -or $model.StartsWith('1')) { $gen = 'Intel generation ' + $model.Substring(0, 2) }
                else { $gen = 'Intel generation ' + $model.Substring(0, 1) }
            }
            elseif ($name -match 'Ryzen.*?(\d)\d{3}') { $gen = "Ryzen $($Matches[1])000 series" }
            "CPU:         $name"
            "  Maker:     $($cpu.Manufacturer)"
            "  Generation: $gen"
            "  Cores:     $($cpu.NumberOfCores) cores / $($cpu.NumberOfLogicalProcessors) threads"
            "  Max clock: $($cpu.MaxClockSpeed) MHz"
            "  L3 cache:  $([math]::Round($cpu.L3CacheSize / 1024, 1)) MB"
        }
        "RAM:         $([math]::Round($pc.TotalPhysicalMemory / 1GB, 1)) GB usable"
        foreach ($ram in Get-CimInstance Win32_PhysicalMemory) {
            "  Module:    $([math]::Round($ram.Capacity / 1GB)) GB, $($ram.ConfiguredClockSpeed) MT/s, $($ram.Manufacturer) $($ram.PartNumber)"
        }
        foreach ($gpu in Get-CimInstance Win32_VideoController) {
            "GPU:         $($gpu.Name) (driver $($gpu.DriverVersion))"
        }
        foreach ($disk in Get-CimInstance Win32_DiskDrive) {
            "Disk:        $($disk.Model), $([math]::Round($disk.Size / 1GB)) GB"
        }
        "Motherboard: $($board.Manufacturer) $($board.Product)"
        "BIOS:        $($bios.SMBIOSBIOSVersion)"
        "OS:          $($os.Caption), build $($os.BuildNumber), $($os.OSArchitecture)"
        """;

    private async Task LoadSpecsAsync()
    {
        SpecsText.Text = "Reading hardware…";

        try
        {
            var encoded = Convert.ToBase64String(Encoding.Unicode.GetBytes(SpecsScript));
            var info = new ProcessStartInfo("powershell.exe", $"-NoProfile -NonInteractive -EncodedCommand {encoded}")
            {
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardOutput = true,
                StandardOutputEncoding = Encoding.UTF8
            };

            using var process = Process.Start(info)!;
            var output = await process.StandardOutput.ReadToEndAsync();
            await process.WaitForExitAsync();

            SpecsText.Text = string.IsNullOrWhiteSpace(output) ? "Could not read hardware details." : output.TrimEnd();
        }
        catch (Exception ex)
        {
            SpecsText.Text = $"Could not read hardware details: {ex.Message}";
        }
    }

    // Returns one line per ready drive with free and total space
    private static string GetDriveSummary()
    {
        var lines = new List<string>();

        foreach (var drive in DriveInfo.GetDrives())
        {
            if (!drive.IsReady) continue;

            try
            {
                var name = drive.Name.TrimEnd('\\');
                var freeGb = drive.TotalFreeSpace / BytesPerGb;
                var totalGb = drive.TotalSize / BytesPerGb;
                lines.Add($"{name}  {freeGb:0.0} GB free / {totalGb:0.0} GB");
            }
            catch (IOException ex)
            {
                lines.Add($"{drive.Name.TrimEnd('\\')}  unavailable ({ex.Message})");
            }
        }

        if (lines.Count == 0) return "No ready drives reported.";

        return string.Join(Environment.NewLine, lines);
    }

    private void PowerShell_Click(object sender, RoutedEventArgs e)
    {
        Launch("powershell.exe");
    }

    // Downloads and runs the latest WinUtil script, only after the user confirms
    private async void WinUtil_Click(object sender, RoutedEventArgs e)
    {
        await ConfirmAndRunPowerShellAsync(
            "WinUtil",
            "This downloads the latest script from christitus.com and runs it as administrator. Continue?",
            "irm https://christitus.com/win | iex");
    }

    private const string LatestReleaseApi = "https://api.github.com/repos/jensuuu/sysadmin-toolbox/releases/latest";
    private const string LatestReleasePage = "https://github.com/jensuuu/sysadmin-toolbox/releases/latest";
    private bool _updateAvailable;

    // Opens the download page if an update was found, otherwise checks again
    private async void Update_Click(object sender, RoutedEventArgs e)
    {
        if (_updateAvailable)
        {
            Launch(LatestReleasePage);
            return;
        }

        HealthBadge.Text = "Checking for updates…";
        HealthBadge.Text = await CheckForUpdatesAsync();
    }

    // Compares this app's version with the newest GitHub release and returns a status message
    private async Task<string> CheckForUpdatesAsync()
    {
        try
        {
            using var client = new System.Net.Http.HttpClient { Timeout = TimeSpan.FromSeconds(10) };
            // GitHub rejects requests without a User-Agent
            client.DefaultRequestHeaders.UserAgent.ParseAdd("SysAdmin-Toolbox");

            var json = await client.GetStringAsync(LatestReleaseApi);
            using var release = System.Text.Json.JsonDocument.Parse(json);
            var tag = release.RootElement.GetProperty("tag_name").GetString() ?? string.Empty;

            if (!Version.TryParse(tag.TrimStart('v', 'V'), out var latest)) return "Could not read the release version";

            var current = typeof(App).Assembly.GetName().Version ?? new Version(1, 0, 0);

            // Compare the first three numbers, the same way the installer does
            var latestShort = new Version(latest.Major, latest.Minor, Math.Max(latest.Build, 0));
            var currentShort = new Version(current.Major, current.Minor, Math.Max(current.Build, 0));

            if (latestShort <= currentShort) return "You have the latest version";

            _updateAvailable = true;
            UpdateButton.Content = $"Update available ({tag})";
            return "Update available";
        }
        catch (Exception)
        {
            return "Could not check for updates";
        }
    }

    private void SearchBox_TextChanged(object sender, TextChangedEventArgs e)
    {
        var query = SearchBox.Text.Trim();
        SearchResultsList.Items.Clear();

        if (query.Length < 2)
        {
            SearchResultsCard.Visibility = Visibility.Collapsed;
            SearchHint.Text = "Search is ready";
            return;
        }

        var matches = SearchCatalog
            .Where(item => $"{item.Title} {item.Summary} {item.Group}".Contains(query, StringComparison.OrdinalIgnoreCase))
            .Take(12)
            .ToList();

        foreach (var match in matches)
        {
            var item = new ListViewItem
            {
                Tag = match,
                Padding = new Thickness(10, 9, 10, 9),
                Content = new StackPanel
                {
                    Spacing = 2,
                    Children =
                    {
                        new TextBlock { Text = match.Title, FontWeight = Microsoft.UI.Text.FontWeights.SemiBold },
                        new TextBlock { Text = $"{match.Group} · {match.Summary}", FontSize = 12, Foreground = new Microsoft.UI.Xaml.Media.SolidColorBrush(Microsoft.UI.Colors.Gray) }
                    }
                }
            };
            SearchResultsList.Items.Add(item);
        }

        SearchResultsCard.Visibility = matches.Count == 0 ? Visibility.Collapsed : Visibility.Visible;
        SearchHint.Text = matches.Count == 0 ? "No matching tools" : $"{matches.Count} result{(matches.Count == 1 ? "" : "s")} · click to open";
    }

    private void SearchResultsList_ItemClick(object sender, ItemClickEventArgs e)
    {
        if (e.ClickedItem is not ListViewItem item || item.Tag is not SearchItem result) return;
        SearchBox.Text = string.Empty;
        SearchResultsCard.Visibility = Visibility.Collapsed;

        if (result.Tag == "Network")
        {
            SelectNavigation("Network");
            HostInput.Focus(FocusState.Programmatic);
            return;
        }

        if (result.Tag is "join-domain" or "disconnect-domain")
        {
            SelectNavigation("Identity");
            if (result.Tag == "join-domain") JoinDomain_Click(this, new RoutedEventArgs());
            else DisconnectDomain_Click(this, new RoutedEventArgs());
            return;
        }

        if (result.Tag is "activate-windows" or "deactivate-windows" or "activation-status")
        {
            SelectNavigation("Windows");
            _ = RunPowerShellActionAsync(result.Tag);
            return;
        }

        if (result.Tag == "winutil")
        {
            WinUtil_Click(this, new RoutedEventArgs());
            return;
        }

        if (result.Tag == "install-key")
        {
            SelectNavigation("Windows");
            ProductKeyInput.Focus(FocusState.Programmatic);
            return;
        }

        if (result.Group == "Repair & Maintenance")
        {
            SelectNavigation("Maintenance");
            _ = RunMaintenanceActionAsync(result.Tag);
            return;
        }

        if (result.Tag is string tag && Tools.ContainsKey(tag)) LaunchTool(tag);
    }

    private void SelectNavigation(string key)
    {
        foreach (var item in NavigationList.Items.OfType<ListViewItem>())
        {
            if (item.Tag as string == key)
            {
                NavigationList.SelectedItem = item;
                break;
            }
        }
    }

    private void PowerShellTool_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button button && button.Tag is string action)
        {
            _ = RunPowerShellActionAsync(action);
        }
    }

    private void PowerShellMaintenance_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button button && button.Tag is string action)
        {
            _ = RunMaintenanceActionAsync(action);
        }
    }

    private async Task RunMaintenanceActionAsync(string action)
    {
        var scripts = new Dictionary<string, string>
        {
            ["pending-reboot"] = "$keys = @('HKLM:\\SOFTWARE\\Microsoft\\Windows\\CurrentVersion\\Component Based Servicing\\RebootPending','HKLM:\\SOFTWARE\\Microsoft\\Windows\\CurrentVersion\\WindowsUpdate\\Auto Update\\RebootRequired'); $pending = $keys | Where-Object { Test-Path $_ }; if ($pending) { Write-Host 'RESTART PENDING' -ForegroundColor Yellow; $pending } else { Write-Host 'No restart is currently pending.' -ForegroundColor Green }; Read-Host 'Press Enter to close'",
            ["health-snapshot"] = "$os = Get-CimInstance Win32_OperatingSystem; $disk = Get-CimInstance Win32_LogicalDisk -Filter \"DeviceID='C:'\"; Write-Host ('Computer: ' + $env:COMPUTERNAME); Write-Host ('OS: ' + $os.Caption + ' ' + $os.Version); Write-Host ('Memory free: ' + [math]::Round($os.FreePhysicalMemory / 1MB, 1) + ' GB'); Write-Host ('C: free: ' + [math]::Round($disk.FreeSpace / 1GB, 1) + ' GB / ' + [math]::Round($disk.Size / 1GB, 1) + ' GB'); Get-Service | Where-Object Status -eq 'Stopped' | Sort-Object Name | Select-Object -First 15 Name,DisplayName | Format-Table -AutoSize; Read-Host 'Press Enter to close'",
            ["event-summary"] = "$events = Get-WinEvent -FilterHashtable @{ LogName = @('System','Application'); Level = @(1,2); StartTime = (Get-Date).AddDays(-1) } -ErrorAction SilentlyContinue; if ($events) { $events | Group-Object ProviderName,Id | Sort-Object Count -Descending | Select-Object -First 15 Count,Name | Format-Table -AutoSize } else { Write-Host 'No System or Application errors found in the last 24 hours.' -ForegroundColor Green }; Read-Host 'Press Enter to close'",
            ["flush-dns"] = "Clear-DnsClientCache; ipconfig /flushdns; Write-Host 'DNS cache flushed.' -ForegroundColor Green; Read-Host 'Press Enter to close'",
            ["network-reset"] = "netsh winsock reset; netsh int ip reset; ipconfig /flushdns; Write-Host 'Network reset complete. A restart may be required.' -ForegroundColor Yellow; Read-Host 'Press Enter to close'",
            ["windows-update-reset"] = "$services = @('wuauserv','bits','cryptsvc','msiserver'); $services | ForEach-Object { Stop-Service $_ -Force -ErrorAction SilentlyContinue }; $stamp = Get-Date -Format yyyyMMddHHmmss; Rename-Item \"$env:SystemRoot\\SoftwareDistribution\" \"$env:SystemRoot\\SoftwareDistribution.old-$stamp\" -ErrorAction SilentlyContinue; Rename-Item \"$env:SystemRoot\\System32\\catroot2\" \"$env:SystemRoot\\System32\\catroot2.old-$stamp\" -ErrorAction SilentlyContinue; $services | ForEach-Object { Start-Service $_ -ErrorAction SilentlyContinue }; Write-Host 'Windows Update caches were rebuilt. Restart Windows before retrying updates.' -ForegroundColor Green; Read-Host 'Press Enter to close'",
            ["restore-point"] = "Checkpoint-Computer -Description 'SysAdmin Toolbox restore point' -RestorePointType MODIFY_SETTINGS; Write-Host 'Restore point request completed.' -ForegroundColor Green; Read-Host 'Press Enter to close'",
            ["clear-temp"] = "Get-ChildItem -LiteralPath $env:TEMP -Force -ErrorAction SilentlyContinue | Remove-Item -Recurse -Force -ErrorAction SilentlyContinue; Write-Host 'Current-user temporary files were cleared where permitted.' -ForegroundColor Green; Read-Host 'Press Enter to close'",
            ["restart-explorer"] = "Stop-Process -Name explorer -Force -ErrorAction SilentlyContinue; Start-Process explorer.exe; Write-Host 'Windows Explorer restarted.' -ForegroundColor Green; Read-Host 'Press Enter to close'",
            ["restart-spooler"] = "Restart-Service Spooler -Force; Write-Host 'Print Spooler restarted.' -ForegroundColor Green; Read-Host 'Press Enter to close'",
            ["battery-report"] = "$path = Join-Path ([Environment]::GetFolderPath('Desktop')) 'battery-report.html'; powercfg /batteryreport /output $path; Write-Host ('Battery report: ' + $path) -ForegroundColor Green; Start-Process $path; Read-Host 'Press Enter to close'"
        };

        if (!scripts.TryGetValue(action, out var script)) return;

        var readOnly = action is "pending-reboot" or "health-snapshot" or "event-summary";
        if (readOnly)
        {
            LaunchElevatedPowerShell(script);
            HealthBadge.Text = "Started: maintenance check";
            return;
        }

        var titles = new Dictionary<string, string>
        {
            ["flush-dns"] = "Flush DNS cache",
            ["network-reset"] = "Reset network stack",
            ["windows-update-reset"] = "Reset Windows Update",
            ["restore-point"] = "Create restore point",
            ["clear-temp"] = "Clear user temp files",
            ["restart-explorer"] = "Restart Windows Explorer",
            ["restart-spooler"] = "Restart Print Spooler",
            ["battery-report"] = "Generate battery report"
        };
        var title = titles.TryGetValue(action, out var knownTitle) ? knownTitle : "Run maintenance action";
        var warning = action switch
        {
            "network-reset" => "This resets Winsock and TCP/IP and may temporarily disconnect networking. Continue?",
            "windows-update-reset" => "This stops update services and renames the Windows Update caches so they can be rebuilt. Continue?",
            "clear-temp" => "This removes files from the current user's temporary folder where Windows permits it. Continue?",
            "restore-point" => "Create a system restore point before making further changes?",
            _ => $"Run '{title}' in an elevated PowerShell window?"
        };
        await ConfirmAndRunPowerShellAsync(title, warning, script);
    }

    private async Task RunPowerShellActionAsync(string action)
    {
        // Build the path inside PowerShell so cscript receives one complete .vbs path.
        // The previous expression expanded to separate arguments: C:\\WINDOWS, +, and the script path.
        const string scriptPath = "$slmgr = Join-Path $env:SystemRoot 'System32\\slmgr.vbs'; & cscript.exe $slmgr";
        var script = action switch
        {
            "activation-status" => $"{scriptPath} /dlv; Read-Host 'Press Enter to close'",
            "activate-windows" => $"{scriptPath} /ato; Read-Host 'Press Enter to close'",
            "deactivate-windows" => $"{scriptPath} /upk; Read-Host 'Press Enter to close'",
            _ => string.Empty
        };

        if (string.IsNullOrEmpty(script)) return;
        var title = action switch
        {
            "activate-windows" => "Activate Windows",
            "deactivate-windows" => "Deactivate Windows",
            _ => "Check activation status"
        };
        var warning = action == "deactivate-windows"
            ? "This removes the installed product key from this Windows installation. You will need a valid key or digital license to activate it again. Continue?"
            : action == "activate-windows"
                ? "This asks Windows to activate using its current digital license or product key. Continue with an elevated PowerShell window?"
                : "Open an elevated PowerShell window and display detailed Windows licensing status?";

        await ConfirmAndRunPowerShellAsync(title, warning, script);
    }

    private async void InstallProductKey_Click(object sender, RoutedEventArgs e)
    {
        var productKey = NormalizeProductKey(ProductKeyInput.Password);
        if (productKey is null)
        {
            HealthBadge.Text = "Enter a valid 25-character product key";
            ProductKeyInput.Focus(FocusState.Programmatic);
            return;
        }

        var safeKey = EscapePowerShellLiteral(productKey);
        const string scriptPath = "$slmgr = Join-Path $env:SystemRoot 'System32\\slmgr.vbs'; & cscript.exe $slmgr";
        var script = $"{scriptPath} /ipk '{safeKey}'; {scriptPath} /ato; Read-Host 'Press Enter to close'";

        try
        {
            await ConfirmAndRunPowerShellAsync(
                "Install product key",
                "Windows will install this product key and then request activation. The key field will be cleared after launching the elevated PowerShell window. Continue?",
                script);
        }
        finally
        {
            ProductKeyInput.Password = string.Empty;
        }
    }

    private static string? NormalizeProductKey(string value)
    {
        var compact = new string(value.Where(char.IsLetterOrDigit).ToArray()).ToUpperInvariant();
        if (compact.Length != 25 || compact.Any(character => !char.IsLetterOrDigit(character))) return null;
        return string.Join("-", Enumerable.Range(0, 5).Select(index => compact.Substring(index * 5, 5)));
    }

    private async void JoinDomain_Click(object sender, RoutedEventArgs e)
    {
        var domain = DomainNameInput.Text.Trim();
        var user = DomainUserInput.Text.Trim();
        if (!IsSafeDomainName(domain))
        {
            IdentityOutput.Text = "Enter a valid DNS-style domain name, for example contoso.local.";
            return;
        }

        var safeDomain = EscapePowerShellLiteral(domain);
        var credential = string.IsNullOrWhiteSpace(user)
            ? "Get-Credential -Message 'Enter credentials allowed to join this computer to the domain'"
            : $"Get-Credential -UserName '{EscapePowerShellLiteral(user)}' -Message 'Enter domain credentials'";
        var script = $"$credential = {credential}; Add-Computer -DomainName '{safeDomain}' -Credential $credential -Force -Restart";
        await ConfirmAndRunPowerShellAsync("Join domain", $"Join this computer to '{domain}'? Windows may restart after the operation completes.", script);
    }

    private async void DisconnectDomain_Click(object sender, RoutedEventArgs e)
    {
        var user = DomainUserInput.Text.Trim();
        var credential = string.IsNullOrWhiteSpace(user)
            ? "Get-Credential -Message 'Enter domain credentials allowed to unjoin this computer'"
            : $"Get-Credential -UserName '{EscapePowerShellLiteral(user)}' -Message 'Enter domain credentials'";
        var script = $"$credential = {credential}; Remove-Computer -UnjoinDomainCredential $credential -Force -Restart";
        await ConfirmAndRunPowerShellAsync("Disconnect from domain", "This removes domain membership and may restart the computer. Continue?", script);
    }

    private async Task ConfirmAndRunPowerShellAsync(string title, string message, string script)
    {
        var dialog = new ContentDialog
        {
            Title = title,
            Content = message,
            PrimaryButtonText = "Continue",
            CloseButtonText = "Cancel",
            DefaultButton = ContentDialogButton.Close,
            XamlRoot = XamlRoot
        };

        if (await dialog.ShowAsync() == ContentDialogResult.Primary)
        {
            LaunchElevatedPowerShell(script);
            HealthBadge.Text = $"Started: {title}";
        }
    }

    private void LaunchElevatedPowerShell(string script)
    {
        try
        {
            var encoded = Convert.ToBase64String(Encoding.Unicode.GetBytes($"$Host.UI.RawUI.WindowTitle = 'System Administrator Toolbox'; {script}"));
            var info = new ProcessStartInfo("powershell.exe", $"-NoProfile -NoExit -EncodedCommand {encoded}")
            {
                UseShellExecute = true,
                Verb = "runas"
            };
            Process.Start(info);
        }
        catch (Exception ex)
        {
            HealthBadge.Text = $"PowerShell cancelled: {ex.Message}";
        }
    }

    private static bool IsSafeDomainName(string value)
    {
        return value.Length > 0 && value.Length <= 253 &&
               value.All(character => char.IsLetterOrDigit(character) || character is '.' or '-' or '_');
    }

    private static string EscapePowerShellLiteral(string value) => value.Replace("'", "''", StringComparison.Ordinal);

    private async void NetworkCheck_Click(object sender, RoutedEventArgs e)
    {
        var host = HostInput.Text.Trim();

        if (string.IsNullOrWhiteSpace(host))
        {
            NetworkOutput.Text = "Enter a hostname or IP address first.";
            return;
        }

        if (!TryReadPort(PortInput.Text, out var port))
        {
            NetworkOutput.Text = "Port must be a number between 1 and 65535.";
            return;
        }

        NetworkOutput.Text = $"Checking {host}…";

        var lines = new List<string> { $"Target: {host}:{port}" };
        lines.Add(await CheckDnsAsync(host));
        lines.Add(await CheckPingAsync(host));
        lines.Add(await CheckTcpAsync(host, port));

        NetworkOutput.Text = string.Join(Environment.NewLine, lines);
    }

    // Reads the port text; an empty box means the default port
    private static bool TryReadPort(string text, out int port)
    {
        port = DefaultPort;

        var trimmed = text.Trim();
        if (trimmed.Length == 0) return true;

        if (!int.TryParse(trimmed, out port)) return false;

        return port >= 1 && port <= 65535;
    }

    // Resolves the host name and reports the first addresses
    private static async Task<string> CheckDnsAsync(string host)
    {
        try
        {
            var addresses = await Dns.GetHostAddressesAsync(host);
            var firstThree = addresses.Take(3).Select(address => address.ToString());
            return $"DNS: OK ({string.Join(", ", firstThree)})";
        }
        catch (Exception ex)
        {
            return $"DNS: FAILED ({ex.Message})";
        }
    }

    // Sends one ping and reports the result
    private static async Task<string> CheckPingAsync(string host)
    {
        try
        {
            using var ping = new Ping();
            var reply = await ping.SendPingAsync(host, PingTimeoutMs);

            if (reply.Status == IPStatus.Success)
            {
                return $"Ping: OK ({reply.RoundtripTime} ms)";
            }

            return $"Ping: {reply.Status}";
        }
        catch (Exception ex)
        {
            return $"Ping: FAILED ({ex.Message})";
        }
    }

    // Tries a TCP connection with a short timeout
    private static async Task<string> CheckTcpAsync(string host, int port)
    {
        try
        {
            using var client = new TcpClient();
            var timeout = TimeSpan.FromSeconds(TcpTimeoutSeconds);
            await client.ConnectAsync(host, port).WaitAsync(timeout);
            return "TCP: OPEN";
        }
        catch (Exception)
        {
            return "TCP: CLOSED or unreachable";
        }
    }

    private void Utility_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not Button button) return;
        if (button.Tag is not string command) return;

        LaunchTool(command);
    }

    // Opens the Windows tool that matches the button tag
    private void LaunchTool(string command)
    {
        if (!Tools.TryGetValue(command, out var target))
        {
            HealthBadge.Text = $"Unknown tool: {command}";
            return;
        }

        Launch(target.File, target.Args);
    }

    // Starts a program or settings page and shows any error in the status badge
    private void Launch(string file, string args = "")
    {
        try
        {
            var startInfo = new ProcessStartInfo(file, args) { UseShellExecute = true };
            Process.Start(startInfo);
        }
        catch (Exception ex)
        {
            HealthBadge.Text = $"Could not open {file}: {ex.Message}";
            // Restore the page immediately after a missing optional console such as dsa.msc.
            DispatcherQueue.TryEnqueue(ShowSelectedPanel);
        }
    }

    // Builds PowerShell arguments that run a command in an elevated cmd window
    private static string RunAsAdminArgs(string command)
    {
        return "-NoProfile -Command Start-Process cmd.exe -Verb RunAs " +
               $"-ArgumentList '/k {command}'";
    }

    private void CopySnapshot_Click(object sender, RoutedEventArgs e)
    {
        var package = new DataPackage();
        package.SetText($"{_snapshot}\n\n{SpecsText.Text}");
        Clipboard.SetContent(package);

        HealthBadge.Text = "Snapshot copied";
    }
}
