using CS2PerformanceSystem.Helpers;
using CS2PerformanceSystem.Licensing;
using CS2PerformanceSystem.Models;
using CS2PerformanceSystem.Optimization;
using CS2PerformanceSystem.Services;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.DirectoryServices.ActiveDirectory;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Windows.Input;
using System.Windows.Threading;
using System.Threading.Tasks;

namespace CS2PerformanceSystem.ViewModels
{
    public class MainViewModel : INotifyPropertyChanged
    {
        // Services
        private readonly SystemMonitoringService monitoringService;
        private readonly ProcessService processService;
        private readonly HardwareMonitoringService hardwareService;
        private readonly PingService pingService;
        private readonly GpuMonitoringService gpuService;

        private readonly AdminService adminService;
        private readonly SettingsService settingsService;
        private readonly CommandRunner commandRunner;

        private readonly LicenseService licenseService;
        private readonly IOptimizer optimizer;

        private readonly PowerPlanOptimizer powerPlanOptimizer;
        private readonly NetworkOptimizer networkOptimizer;

        private readonly SteamService steamService;
        private readonly BackupService backupService;
        private readonly StartupService startupService;

        private readonly DiagnosticsService diagnosticsService;
        private readonly SupportExportService supportExportService;
        private readonly ResetService resetService;

        private readonly PresetService presetService;
        private readonly ToastService toastService;
        private readonly WindowsOptimizerCheckService windowsCheckService;

        private readonly Random _rng = new Random();

        // Busy operation (for Quick Scan / Windows Checks / Fix Now)
        private bool _operationActive;
        public bool OperationActive
        {
            get => _operationActive;
            set
            {
                if (_operationActive == value) return;
                _operationActive = value;
                OnPropertyChanged();
                OnPropertyChanged(nameof(IsBusy));
                OnPropertyChanged(nameof(CanRunAnalyzer));
                OnPropertyChanged(nameof(LiveScanStatusText));
            }
        }

        private int _operationProgress;
        public int OperationProgress
        {
            get => _operationProgress;
            set { if (_operationProgress == value) return; _operationProgress = value; OnPropertyChanged(); }
        }

        private string _operationText = "";
        public string OperationText
        {
            get => _operationText;
            set { _operationText = value ?? ""; OnPropertyChanged(); OnPropertyChanged(nameof(LiveScanStatusText)); }
        }

        // One place for UI to show spinner/progress
        public bool IsBusy => LiveScanActive || OperationActive;

        // update this to use IsBusy (not just LiveScanActive)
        public bool CanRunAnalyzer => !IsBusy;

        public string AnalyzeButtonText =>
            LiveScanActive ? "Scanning..." :
            (IsCS2Running ? "Live Scan (30s)" : "Quick Scan");

        public ObservableCollection<ToastMessage> Toasts => toastService.Items;

        private readonly Queue<SystemStats> _statsSamples = new Queue<SystemStats>();
        private int _lastScore;
        private string _lastSummary = "";

        private DispatcherTimer? _liveScanTimer;
        private int _liveScanSecondsTotal = 12;

        private bool _liveScanActive;
        public bool LiveScanActive
        {
            get => _liveScanActive;
            set { if (_liveScanActive == value) return; _liveScanActive = value;
                OnPropertyChanged();
                OnPropertyChanged(nameof(LiveScanStatusText));
                OnPropertyChanged(nameof(AnalyzeButtonText));
                OnPropertyChanged(nameof(CanRunAnalyzer));
            }
        }

        private int _liveScanRemaining;
        public int LiveScanRemaining
        {
            get => _liveScanRemaining;
            set { if (_liveScanRemaining == value) return; _liveScanRemaining = value; OnPropertyChanged(); OnPropertyChanged(nameof(LiveScanStatusText)); }
        }

        private int _liveScanProgress;
        public int LiveScanProgress
        {
            get => _liveScanProgress;
            set { if (_liveScanProgress == value) return; _liveScanProgress = value; OnPropertyChanged(); }
        }

        public string LiveScanStatusText
        {
            get
            {
                if (OperationActive) return OperationText;
                if (LiveScanActive) return $"Live Scan running… {LiveScanRemaining}s";
                if (IsCS2Running) return "CS2 detected. Run Live Scan for accurate results.";
                return "Tip: Start CS2 and play 2–3 minutes, then run Live Scan.";
            }
        }
        public int AnalyzerScore => _lastScore;

        // Timer
        private readonly DispatcherTimer timer;
        private bool _cs2WasRunning;
        private DateTime _lastAutoApply = DateTime.MinValue;
        private bool _autoApplyInProgress;
        private DateTime _cs2StateChangedAt = DateTime.MinValue;

        private bool _suppressPopups;

        // ===== Confirm Modal =====
        private bool _isConfirmOpen;
        public bool IsConfirmOpen
        {
            get => _isConfirmOpen;
            set { if (_isConfirmOpen == value) return; _isConfirmOpen = value; OnPropertyChanged(); }
        }

        private string _confirmTitle = "";
        public string ConfirmTitle
        {
            get => _confirmTitle;
            set { _confirmTitle = value ?? ""; OnPropertyChanged(); }
        }

        private string _confirmMessage = "";
        public string ConfirmMessage
        {
            get => _confirmMessage;
            set { _confirmMessage = value ?? ""; OnPropertyChanged(); }
        }

        private string _confirmPrimaryText = "Continue";
        public string ConfirmPrimaryText
        {
            get => _confirmPrimaryText;
            set { _confirmPrimaryText = value ?? "Continue"; OnPropertyChanged(); }
        }

        private string _confirmSecondaryText = "Cancel";
        public string ConfirmSecondaryText
        {
            get => _confirmSecondaryText;
            set { _confirmSecondaryText = value ?? "Cancel"; OnPropertyChanged(); }
        }

        private ObservableCollection<AnalyzerFinding> _smartFindings = new();
        public ObservableCollection<AnalyzerFinding> SmartFindings
        {
            get => _smartFindings;
            set { _smartFindings = value ?? new ObservableCollection<AnalyzerFinding>(); OnPropertyChanged(); }
        }

        private TaskCompletionSource<bool>? _confirmTcs;

        public string AnalyzerScoreText => $"{_lastScore}/100";
        public string AnalyzerSummary => _lastSummary;

        public ICommand ConfirmPrimaryCommand { get; }
        public ICommand ConfirmSecondaryCommand { get; }

        // Profiles
        public ObservableCollection<PerformanceProfile> Profiles { get; }

        // Stats
        private SystemStats _currentStats = new SystemStats();
        public SystemStats CurrentStats
        {
            get => _currentStats;
            set
            {
                _currentStats = value ?? new SystemStats();
                OnPropertyChanged();
            }
        }

        // State flags
        private bool _isCS2Running;
        public bool IsCS2Running
        {
            get => _isCS2Running;
            set { if (_isCS2Running == value) return;
                _isCS2Running = value;
                OnPropertyChanged();
                OnPropertyChanged(nameof(AnalyzeButtonText));
            }
        }

        private bool _isPrime;
        public bool IsPrime
        {
            get => _isPrime;
            set
            {
                if (_isPrime == value) return;
                _isPrime = value;
                OnPropertyChanged();

                // refresh CanExecute for PRIME gated commands
                if (ApplyPresetCommand is RelayCommand rc1) rc1.RaiseCanExecuteChanged();
                //if (ApplySelectedCommand is RelayCommand rc2) rc2.RaiseCanExecuteChanged();
            }
        }

        private bool _isAdmin;
        public bool IsAdmin
        {
            get => _isAdmin;
            set { if (_isAdmin == value) return; _isAdmin = value; OnPropertyChanged(); }
        }

        // Diagnostics
        private DiagnosticsInfo _diagnostics = new DiagnosticsInfo();
        public DiagnosticsInfo Diagnostics
        {
            get => _diagnostics;
            set { _diagnostics = value ?? new DiagnosticsInfo(); OnPropertyChanged(); }
        }

        // Settings
        private AppSettings _settings = new AppSettings();
        public AppSettings Settings
        {
            get => _settings;
            set { _settings = value ?? new AppSettings(); OnPropertyChanged(); }
        }

        private readonly BottleneckAnalyzerService bottleneckAnalyzer;

        private string _smartAnalyzerReport = "";
        public string SmartAnalyzerReport
        {
            get => _smartAnalyzerReport;
            set { _smartAnalyzerReport = value ?? ""; OnPropertyChanged(); }
        }

        // UI texts
        private string _lastApplyReport = "";
        public string LastApplyReport
        {
            get => _lastApplyReport;
            set { _lastApplyReport = value ?? ""; OnPropertyChanged(); }
        }

        private string _licenseInput = "";
        public string LicenseInput
        {
            get => _licenseInput;
            set { _licenseInput = value ?? ""; OnPropertyChanged(); }
        }

        private string _launchOptionsAdvice = "";
        public string LaunchOptionsAdvice
        {
            get => _launchOptionsAdvice;
            set { _launchOptionsAdvice = value ?? ""; OnPropertyChanged(); }
        }

        // Presets
        private OptimizationPreset _selectedPreset = OptimizationPreset.Competitive;
        public OptimizationPreset SelectedPreset
        {
            get => _selectedPreset;
            set
            {
                if (_selectedPreset == value)
                    return;

                _selectedPreset = value;

                OnPropertyChanged(); // SelectedPreset
                OnPropertyChanged(nameof(SelectedPresetDescription)); // refresh description
            }
        }



        public ObservableCollection<OptimizationPreset> PresetValues { get; } =
            new ObservableCollection<OptimizationPreset>(
                Enum.GetValues(typeof(OptimizationPreset)).Cast<OptimizationPreset>()
            );

        private string _presetPath = "";
        public string PresetPath
        {
            get => _presetPath;
            set { _presetPath = value ?? ""; OnPropertyChanged(); }
        }

        // Flags Builder (Steam)
        public ObservableCollection<LaunchFlagItem> LaunchFlags { get; } = new()
        {
            new LaunchFlagItem("-novid", "Skip intro video", true),
            new LaunchFlagItem("-fullscreen", "Force fullscreen", true),
            new LaunchFlagItem("-nojoy", "Disable joystick input", true),
            new LaunchFlagItem("-high", "Higher process priority (test stutter)", false),
            new LaunchFlagItem("+fps_max 0", "Unlimited FPS (use with care)", false),
        };

        public ObservableCollection<AnalyzerSession> AnalyzerHistory { get; } = new();

        private string AnalyzerHistoryPath => System.IO.Path.Combine(Paths.AppDataDir, "analyzer_history.json");       

        // Commands
        public ICommand ApplyProfileCommand { get; }
        public ICommand ApplySelectedCommand { get; }
        public ICommand SaveSettingsCommand { get; }
        public ICommand RestartAsAdminCommand { get; }

        public ICommand ActivateLicenseCommand { get; }
        public ICommand RemoveLicenseCommand { get; }

        public ICommand ApplySteamLaunchOptionsCommand { get; }
        public ICommand RestoreSteamBackupCommand { get; }
        public ICommand ToggleStartupCommand { get; }
        public ICommand RestoreAndReapplyCommand { get; }

        public ICommand RefreshDiagnosticsCommand { get; }
        public ICommand ExportSupportBundleCommand { get; }
        public ICommand ResetDefaultsCommand { get; }

        public ICommand ApplyPresetCommand { get; }
        public ICommand ExportPresetCommand { get; }
        public ICommand ImportPresetCommand { get; }

        public ICommand OpenUpdatesPageCommand { get; }

        public ICommand ApplyLaunchTemplateCommand { get; }
        public ICommand AnalyzeLaunchOptionsCommand { get; }
        public ICommand BuildLaunchOptionsCommand { get; }

        public ICommand RunSmartAnalyzerCommand { get; }

        public ICommand FixNowCommand { get; }

        public ICommand EnablePowerPlanCommand { get; }
        public ICommand EnableTcpTweaksCommand { get; }
        public ICommand EnableAutoApplyCommand { get; }

        public ICommand SaveSnapshotCommand { get; }
        public ICommand ClearHistoryCommand { get; }
        public ICommand RunWindowsChecksCommand { get; }

        public ICommand PasteLicenseCommand { get; }
        public ICommand OpenBuyKeyPageCommand { get; }

        public MainViewModel()
        {
            // init services
            monitoringService = new SystemMonitoringService();
            processService = new ProcessService();
            hardwareService = new HardwareMonitoringService();
            pingService = new PingService();
            gpuService = new GpuMonitoringService();
            gpuService.Initialize();

            adminService = new AdminService();
            settingsService = new SettingsService();
            commandRunner = new CommandRunner();

            steamService = new SteamService();
            backupService = new BackupService();
            startupService = new StartupService();
            //Toast
            toastService = new ToastService();
            OnPropertyChanged(nameof(Toasts));
            //bottleNeck
            bottleneckAnalyzer = new BottleneckAnalyzerService();

            // optimizers
            powerPlanOptimizer = new PowerPlanOptimizer(commandRunner);
            networkOptimizer = new NetworkOptimizer(commandRunner);
            optimizer = new CompetitiveOptimizer();


            // licensing
            licenseService = new LicenseService();
            var storedKey = licenseService.GetStoredKey();
            if (!string.IsNullOrWhiteSpace(storedKey))
                LicenseInput = storedKey;

            _isPrime = licenseService.HasPrime();
            _isAdmin = adminService.IsRunningAsAdmin();

            // diagnostics / support / reset
            diagnosticsService = new DiagnosticsService(steamService, adminService);
            supportExportService = new SupportExportService();
            resetService = new ResetService(commandRunner);

            // settings (LOAD first)
            Settings = settingsService.Load() ?? new AppSettings();
            Settings.StartWithWindows = startupService.IsEnabled();
            OnPropertyChanged(nameof(Settings));

            windowsCheckService = new WindowsOptimizerCheckService();


            RunWindowsChecksCommand = new RelayCommand(async () =>
            {
                await RunBusyOperationAsync("Running Windows checks…", async () =>
                {
                    // Run checks off UI thread (da ne zamrzne)
                    var checks = await Task.Run(() => windowsCheckService.Run(IsPrime));

                    // merge on UI thread
                    var merged = new List<AnalyzerFinding>();
                    merged.AddRange(checks);
                    merged.AddRange(SmartFindings);

                    SmartFindings = new ObservableCollection<AnalyzerFinding>(merged);
                });

                ShowToast("Windows optimization checks finished.", ToastType.Info, "Windows Checks");
            });


            // init stats (CPU Name set once)
            CurrentStats = new SystemStats
            {
                CpuUsage = 0,
                RamUsage = 0,
                GpuUsage = 0,
                Ping = 0,
                CurrentFps = 0,
                GpuName = hardwareService.GetGpuName(),
                TotalRamGb = hardwareService.GetTotalPhysicalMemoryGb(),
                CpuName = SystemInfoService.GetCpuName()
            };

            // diagnostics object for UI
            Diagnostics = diagnosticsService.Build(IsPrime);

            // preset service / default path
            presetService = new PresetService();
            PresetPath = System.IO.Path.Combine(Paths.AppDataDir, "preset.json");

            // profiles
            Profiles = new ObservableCollection<PerformanceProfile>
            {
                new PerformanceProfile
                {
                    Name = "Competitive Mode",
                    FpsCap = 300,
                    LowLatencyMode = true,
                    OptimizeNetwork = true,
                    NvidiaBoost = true
                }
            };

            FixNowCommand = new RelayCommand(async () =>
            {
                if (LiveScanActive) return;

                if (!IsPrime)
                {
                    ShowToast("Fix Now is a PRIME feature.", ToastType.Warning, "Upgrade Required");
                    return;
                }

                if (!IsAdmin)
                {
                    ShowToast("Restart as Administrator to apply system tweaks.", ToastType.Warning, "Admin Required");
                    return;
                }

                var ok = await ConfirmOrAbortAsync(
                    title: "Apply Fix Now?",
                    message: "This will apply Power Plan + TCP tweaks and enable Auto-Apply.\n\nContinue?",
                    primary: "Apply",
                    secondary: "Cancel");

                if (!ok) return;

                await RunBusyOperationAsync("Applying fixes…", async () =>
                {
                    // enable + save
                    Settings.ApplyHighPerformancePowerPlan = true;
                    Settings.ApplyTcpTweaks = true;
                    Settings.AutoApplyOnCS2Start = true;
                    settingsService.Save(Settings);
                    OnPropertyChanged(nameof(Settings));

                    // apply tweaks (off UI thread jer netsh/powercfg zna zapeti)
                    var result = await Task.Run(() =>
                    {
                        var r1 = powerPlanOptimizer.ApplyHighPerformance();
                        var r2 = networkOptimizer.ApplyTcpTweaks();
                        return (r1, r2);
                    });

                    var (r1, r2) = result;

                    // refresh analyzer snapshot (UI-friendly)
                    var rep = bottleneckAnalyzer.AnalyzeSnapshot(CurrentStats, isCs2Running: IsCS2Running, Settings ?? new AppSettings());
                    ApplyAnalyzerResult(rep);

                    ShowToast(
                        (r1.Success && r2.Success) ? "Fix Now complete ✅" : "Fix Now finished with warnings ⚠",
                        (r1.Success && r2.Success) ? ToastType.Success : ToastType.Warning,
                        "Fix Now");
                });
            });

            // Clear samples so the next scan is based on fresh data AFTER tweaks
            _statsSamples.Clear();
            ShowToast("Fix applied. Collecting fresh samples…", ToastType.Info, "Smart Analyzer");

            // start a live scan worker (12s) to rebuild samples and then re-score
            StartLiveScan();

            // Commands
            ApplyProfileCommand = new RelayCommand(ApplyProfile);
            ApplySelectedCommand = new RelayCommand(() => ApplySelected(showHeaderLine: true, silent: false));

            SaveSettingsCommand = new RelayCommand(() =>
            {
                settingsService.Save(Settings);
                LastApplyReport = "Settings saved.";
            });

            RestartAsAdminCommand = new RelayCommand(() => adminService.RestartAsAdmin());

            ActivateLicenseCommand = new RelayCommand(ActivateLicense);
            RemoveLicenseCommand = new RelayCommand(RemoveLicense);

            ToggleStartupCommand = new RelayCommand(ToggleStartup);

            ApplySteamLaunchOptionsCommand = new RelayCommand(ApplySteamLaunchOptions);
            RestoreSteamBackupCommand = new RelayCommand(RestoreSteamBackup);

            EnableAutoApplyCommand = new RelayCommand(() =>
            {
                Settings.AutoApplyOnCS2Start = true;
                settingsService.Save(Settings);
                OnPropertyChanged(nameof(Settings));
                ShowToast("Auto-Apply enabled. Optimizations will apply when CS2 starts.", ToastType.Success, "Fix");
            });

            RefreshDiagnosticsCommand = new RelayCommand(() =>
            {
                Diagnostics = diagnosticsService.Build(IsPrime);
                LastApplyReport = "Diagnostics refreshed.";
            });

            EnablePowerPlanCommand = new RelayCommand(() =>
            {
                Settings.ApplyHighPerformancePowerPlan = true;
                settingsService.Save(Settings);
                OnPropertyChanged(nameof(Settings));

                if (!IsAdmin)
                {
                    ShowToast("Power Plan enabled in settings. Run as Administrator to apply now.", ToastType.Warning, "Fix");
                    return;
                }

                var r = powerPlanOptimizer.ApplyHighPerformance();
                ShowToast(r.Success ? "High Performance power plan applied." : "Power plan apply failed.", r.Success ? ToastType.Success : ToastType.Warning, "Fix");
            });

            EnableTcpTweaksCommand = new RelayCommand(() =>
            {
                Settings.ApplyTcpTweaks = true;
                settingsService.Save(Settings);
                OnPropertyChanged(nameof(Settings));

                if (!IsAdmin)
                {
                    ShowToast("TCP tweaks enabled in settings. Run as Administrator to apply now.", ToastType.Warning, "Fix");
                    return;
                }

                var r = networkOptimizer.ApplyTcpTweaks();
                ShowToast(r.Success ? "TCP tweaks applied." : "TCP apply failed.", r.Success ? ToastType.Success : ToastType.Warning, "Fix");
            });

            EnableAutoApplyCommand = new RelayCommand(() =>
            {
                Settings.AutoApplyOnCS2Start = true;
                settingsService.Save(Settings);
                OnPropertyChanged(nameof(Settings));
                ShowToast("Auto-Apply enabled. Optimizations will apply when CS2 starts.", ToastType.Success, "Fix");
            });

            ExportSupportBundleCommand = new RelayCommand(() =>
            {
                var dlg = new Microsoft.Win32.SaveFileDialog
                {
                    Filter = "ZIP files (*.zip)|*.zip",
                    FileName = "norevia_cs2_support_bundle.zip"
                };

                if (dlg.ShowDialog() == true)
                {
                    var path = supportExportService.ExportSupportBundle(dlg.FileName);
                    LastApplyReport = $"Support bundle exported: {path}";
                    System.Windows.MessageBox.Show("Support bundle exported.", "Done");
                }
            });

            RestoreAndReapplyCommand = new RelayCommand(() =>
            {
                // u slučaju da je ostalo nešto "utišano"
                _suppressPopups = false;

                // 1) uvijek uradi restore (FREE)
                LastApplyReport = "Restoring Steam backup…";
                OnPropertyChanged(nameof(LastApplyReport));

                RestoreSteamBackupCommand.Execute(null);

                // 2) ako nije PRIME, stani ovdje (reapply = Write = PRIME)
                if (!IsPrime)
                {
                    LastApplyReport += "\n\nReapply requires PRIME (Write). Backup restore is done.";
                    OnPropertyChanged(nameof(LastApplyReport));
                    return;
                }

                // 3) PRIME: uradi reapply (Write)
                LastApplyReport += "\n\nReapplying launch options…";
                OnPropertyChanged(nameof(LastApplyReport));

                ApplySteamLaunchOptionsCommand.Execute(null);
            });

            ResetDefaultsCommand = new RelayCommand(async () =>
            {
                if (!IsPrime)
                {
                    ShowToast("Reset to Defaults is a PRIME feature.", ToastType.Warning, "Upgrade");
                    return;
                }

                if (!IsAdmin)
                {
                    System.Windows.MessageBox.Show("Restart as Administrator to reset system settings.");

                    return;
                }

                var ok = await ConfirmOrAbortAsync(
    "Reset to Defaults",
    "This will reset Power Plan and TCP settings.\n\nContinue?",
    "Reset",
    "Cancel");

                if (!ok) return;

                var (ok1, msg1) = resetService.ResetPowerPlanToBalanced();
                var (ok2, msg2) = resetService.ResetTcpDefaults();

                LastApplyReport =
                    $"{(ok1 ? "✅" : "❌")} {msg1}\n" +
                    $"{(ok2 ? "✅" : "❌")} {msg2}";

                System.Windows.MessageBox.Show("Reset finished. Restart PC recommended.", "Done");
            });


            ApplyPresetCommand = new RelayCommand(ApplyPreset);

            ExportPresetCommand = new RelayCommand(() =>
            {
                var dlg = new Microsoft.Win32.SaveFileDialog
                {
                    Filter = "JSON files (*.json)|*.json",
                    FileName = "cs2_preset.json"
                };

                if (dlg.ShowDialog() == true)
                {
                    presetService.Export(dlg.FileName, Settings);
                    LastApplyReport = $"Preset exported: {dlg.FileName}";
                }
            });

            ImportPresetCommand = new RelayCommand(() =>
            {
                var dlg = new Microsoft.Win32.OpenFileDialog
                {
                    Filter = "JSON files (*.json)|*.json"
                };

                if (dlg.ShowDialog() == true)
                {
                    Settings = presetService.Import(dlg.FileName);
                    OnPropertyChanged(nameof(Settings));
                    LastApplyReport = $"Preset imported: {dlg.FileName}";
                }
            });

            LoadAnalyzerHistory();

            SaveSnapshotCommand = new RelayCommand(() =>
            {
                var s = BuildSessionSnapshot(isLive: IsCS2Running);
                AnalyzerHistory.Insert(0, s);

                // FREE: keep small history local (10)
                while (AnalyzerHistory.Count > 10) AnalyzerHistory.RemoveAt(AnalyzerHistory.Count - 1);

                SaveAnalyzerHistory();
                ShowToast("Snapshot saved.", ToastType.Success, "Smart Analyzer");
            });

            ClearHistoryCommand = new RelayCommand(async () =>
            {
                var ok = await ConfirmOrAbortAsync("Clear History", "Delete all saved analyzer sessions?", "Clear", "Cancel");
                if (!ok) return;

                AnalyzerHistory.Clear();
                SaveAnalyzerHistory();
                ShowToast("History cleared.", ToastType.Info, "Smart Analyzer");
            });

            // Steam template + analyzer
            ApplyLaunchTemplateCommand = new RelayCommand(() =>
            {
                Settings.CS2LaunchOptions = "-novid -fullscreen";
                LaunchOptionsAdvice = "Template applied: safe baseline (-novid -fullscreen). Select flags below to extend.";
                OnPropertyChanged(nameof(Settings));
            });

            AnalyzeLaunchOptionsCommand = new RelayCommand(() =>
            {
                var s = (Settings.CS2LaunchOptions ?? "").ToLowerInvariant();
                var tips = new System.Collections.Generic.List<string>();

                if (s.Contains("-vulkan") && s.Contains("-dx11"))
                    tips.Add("Conflict: you have both -vulkan and -dx11. Choose one.");

                if (!s.Contains("-novid"))
                    tips.Add("Recommended: add -novid.");

                if (s.Contains("-high"))
                    tips.Add("Note: -high can help, but may increase stutter on some systems. Test on/off.");

                LaunchOptionsAdvice = tips.Count == 0 ? "No obvious conflicts detected." : string.Join(" ", tips);
            });

            // Flags builder -> writes to launch options textbox
            BuildLaunchOptionsCommand = new RelayCommand(() =>
            {
                Settings.CS2LaunchOptions = string.Join(" ", LaunchFlags.Where(x => x.IsSelected).Select(x => x.Flag));
                LaunchOptionsAdvice = "Launch options built from selected flags.";
                OnPropertyChanged(nameof(Settings));
            });

            // Updates
            OpenUpdatesPageCommand = new RelayCommand(() =>
            {
                System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo
                {
                    FileName = "https://norevia.app/downloads/cs2-performance-system",
                    UseShellExecute = true
                });
            });

            RunSmartAnalyzerCommand = new RelayCommand(async () =>
            {
                if (IsBusy) return;

                // Live scan ako CS2 radi (random 7–12s)
                if (IsCS2Running)
                {
                    _liveScanSecondsTotal = _rng.Next(7, 13);
                    StartLiveScan();
                    return;
                }

                // Quick scan (7–12s + progress)
                await RunBusyOperationAsync("Analyzing your system…", async () =>
                {
                    // compute off UI thread
                    var repQuick = await Task.Run(() =>
                        bottleneckAnalyzer.AnalyzeSnapshot(CurrentStats, isCs2Running: false, Settings ?? new AppSettings())
                    );

                    // apply result on UI thread
                    ApplyAnalyzerResult(repQuick);
                });

                ShowToast("Quick Scan finished.", ToastType.Info, "Smart Analyzer");
            });

            ConfirmPrimaryCommand = new RelayCommand(() =>
            {
                var tcs = _confirmTcs;
                _confirmTcs = null;
                IsConfirmOpen = false;
                tcs?.TrySetResult(true);
            });

            ConfirmSecondaryCommand = new RelayCommand(() =>
            {
                var tcs = _confirmTcs;
                _confirmTcs = null;
                IsConfirmOpen = false;
                tcs?.TrySetResult(false);
            });

            PasteLicenseCommand = new RelayCommand(() =>
            {
                try
                {
                    var txt = System.Windows.Clipboard.GetText();
                    if (!string.IsNullOrWhiteSpace(txt))
                        LicenseInput = txt.Trim();
                }
                catch { }
            });

            OpenBuyKeyPageCommand = new RelayCommand(() =>
            {
                System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo
                {
                    FileName = "https://norevia.app/downloads/cs2-performance-system#buy",
                    UseShellExecute = true
                });
            });

            OnPropertyChanged(nameof(IsPrime));
            OnPropertyChanged(nameof(IsAdmin));

            // timer
            timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
            timer.Tick += Timer_Tick;
            timer.Start();

            _ = Task.Run(async () =>
            {
                try
                {
                    var current = typeof(MainViewModel).Assembly.GetName().Version ?? new Version(1, 0, 0, 0);

                    var updater = new UpdateService("https://norevia.app/storage/downloads/cs2-performance-system/update.json");

                    var info = await updater.CheckAsync(current);

                    if (info != null)
                    {
                        System.Windows.Application.Current.Dispatcher.Invoke(() =>
                        {
                            ShowToast($"Update available: v{info.Latest}. Open Updates page.", ToastType.Info, "Update");
                        });
                    }
                }
                catch { }
            });
        }

        private async void Timer_Tick(object? sender, EventArgs e)
        {
            CurrentStats.CpuUsage = monitoringService.GetCpuUsage();
            CurrentStats.RamUsage = monitoringService.GetRamUsage();
            CurrentStats.GpuUsage = gpuService.GetGpuUsage();
            CurrentStats.Ping = await pingService.GetPingAsync("8.8.8.8");

            // refresh admin flag (da UI i logika budu tačni)
            IsAdmin = adminService.IsRunningAsAdmin();

            var runningNow = processService.IsCS2Running();
            if (runningNow != IsCS2Running)
            {
                IsCS2Running = runningNow;
                _cs2StateChangedAt = DateTime.UtcNow;
            }

            if (IsPrime && IsAdmin && Settings.AutoApplyOnCS2Start)
            {
                if (IsCS2Running && !_cs2WasRunning)
                {
                    if ((DateTime.UtcNow - _cs2StateChangedAt).TotalSeconds >= 3)
                    {
                        if ((DateTime.UtcNow - _lastAutoApply).TotalSeconds >= 60 && !_autoApplyInProgress)
                        {
                            _lastAutoApply = DateTime.UtcNow;
                            _autoApplyInProgress = true;
                            try
                            {
                                _suppressPopups = true;
                                ApplySelected(showHeaderLine: false, silent: true);
                            }
                            finally
                            {
                                _suppressPopups = false;
                                _autoApplyInProgress = false;
                            }
                        }
                    }
                }
            }

            _cs2WasRunning = IsCS2Running;
            OnPropertyChanged(nameof(CurrentStats));

            // keep last 12 samples for live analyzer
            _statsSamples.Enqueue(new SystemStats
            {
                CpuUsage = CurrentStats.CpuUsage,
                GpuUsage = CurrentStats.GpuUsage,
                RamUsage = CurrentStats.RamUsage,
                CurrentFps = CurrentStats.CurrentFps,
                Ping = CurrentStats.Ping,
                CpuName = CurrentStats.CpuName,
                GpuName = CurrentStats.GpuName,
                TotalRamGb = CurrentStats.TotalRamGb
            });
            while (_statsSamples.Count > 12)
                _statsSamples.Dequeue();
        }

        private void ShowToast(string message, ToastType type = ToastType.Info, string title = "CS2 Performance System")
        {
            if (_suppressPopups) return;
            toastService.Show(message, title, type);
        }

        private void ApplyProfile()
        {
            if (!IsPrime)
            {
                ShowToast("Competitive optimization is available in PRIME version.", ToastType.Warning, "Upgrade Required");
                return;
            }

            optimizer.Apply();
            ShowToast("Competitive profile applied successfully!", ToastType.Success, "Success");
        }



        private void ApplySelected(bool showHeaderLine, bool silent)
        {
            
            if (!IsAdmin)
            {

                if (!silent)
                    ShowToast("Please restart as Administrator to apply system tweaks.", ToastType.Warning);
                return;
            }

            var plan = new OptimizationPlan();

            if (Settings.ApplyHighPerformancePowerPlan)
            {
                var r = powerPlanOptimizer.ApplyHighPerformance();
                plan.Add(r.Success, r.Title, r.Details);
            }

            if (Settings.ApplyTcpTweaks)
            {
                var r = networkOptimizer.ApplyTcpTweaks();
                plan.Add(r.Success, r.Title, r.Details);
            }

            var lines = new List<string>();
            foreach (var r in plan.Results)
            {
                lines.Add($"{(r.Success ? "✅" : "❌")} {r.Title}");
                if (!string.IsNullOrWhiteSpace(r.Details))
                    lines.Add($"   {r.Details.Replace("\n", "\n   ")}");
            }

            LastApplyReport = string.Join("\n", lines);

            if (showHeaderLine)
                LastApplyReport = "Selected optimizations applied. Check report in UI.\n\n" + LastApplyReport;

            OnPropertyChanged(nameof(LastApplyReport));
        }

        private void ActivateLicense()
        {
            var key = (LicenseInput ?? "").Trim();

            if (!LicenseValidator.IsValid(key))
            {
                ShowToast("Invalid license key format or checksum.", ToastType.Error, "License");
                return;
            }

            licenseService.StoreKey(key);
            IsPrime = licenseService.HasPrime();
            IsAdmin = adminService.IsRunningAsAdmin();
            Diagnostics = diagnosticsService.Build(IsPrime);

            ShowToast("PRIME activated!", ToastType.Success, "License");
        }

        private void RemoveLicense()
        {
            licenseService.RemoveKey();
            IsPrime = licenseService.HasPrime();
            Diagnostics = diagnosticsService.Build(IsPrime);

            ShowToast("License removed. Back to FREE.", ToastType.Info, "License");
        }

        private void ApplyPreset()
        {
            if (!IsPrime)
            {
                ShowToast("Presets are available in PRIME version.", ToastType.Warning, "Upgrade Required");
                return;
            }

            switch (SelectedPreset)
            {
                case OptimizationPreset.Competitive:
                    Settings.ApplyHighPerformancePowerPlan = true;
                    Settings.ApplyTcpTweaks = true;
                    Settings.AutoApplyOnCS2Start = false;
                    Settings.CS2LaunchOptions = "-novid -high";
                    break;

                case OptimizationPreset.UltraLowLatency:
                    Settings.ApplyHighPerformancePowerPlan = true;
                    Settings.ApplyTcpTweaks = true;
                    Settings.AutoApplyOnCS2Start = true;
                    Settings.CS2LaunchOptions = "-novid -high -threads 8";
                    break;

                case OptimizationPreset.LAN:
                    Settings.ApplyHighPerformancePowerPlan = false;
                    Settings.ApplyTcpTweaks = true;
                    Settings.AutoApplyOnCS2Start = false;
                    Settings.CS2LaunchOptions = "-novid";
                    break;
            }

            OnPropertyChanged(nameof(Settings));
            LastApplyReport = $"✅ Preset applied: {SelectedPreset}";
            settingsService.Save(Settings);

            ShowToast($"Preset applied: {SelectedPreset}", ToastType.Success, "Preset");
        }

        private void ToggleStartup()
        {
            if (Settings.StartWithWindows)
                startupService.Enable();
            else
                startupService.Disable();

            LastApplyReport = "Startup setting updated.";
            ShowToast("Startup setting updated.", ToastType.Success, "Startup");
        }

        private async void ApplySteamLaunchOptions()
        {
            if (!IsPrime)
            {
                ShowToast("Steam injection is a PRIME feature.", ToastType.Warning, "Upgrade Required");
                return;
            }

            var steamPath = steamService.DetectSteamPath();
            if (steamPath == null)
            {
                ShowToast("Steam not detected.", ToastType.Error, "Steam");
                return;
            }

            var files = steamService.FindLocalConfigVdfs(steamPath);
            if (files.Count == 0)
            {
                ShowToast("No localconfig.vdf found in Steam userdata.", ToastType.Error, "Steam");
                return;
            }

            if (processService.IsSteamRunning())
            {
                var ok = await ShowConfirmAsync(
                    "Steam is running.\n\nRecommended: close Steam before modifying launch options.\n\nContinue anyway?",
                    "Steam Running",
                    primaryText: "Continue",
                    secondaryText: "Cancel");

                if (!ok)
                {
                    ShowToast("Cancelled.", ToastType.Info, "Steam");
                    return;
                }
            }



            var lines = new System.Collections.Generic.List<string>();
            int okCount = 0, failCount = 0;

            foreach (var f in files)
            {
                backupService.CreateBackup(f);

                var (ok, msg) = steamService.UpsertCs2LaunchOptions(f, Settings.CS2LaunchOptions);
                if (ok) okCount++; else failCount++;

                lines.Add($"{(ok ? "✅" : "❌")} {System.IO.Path.GetFileName(System.IO.Path.GetDirectoryName(f) ?? f)}: {msg}");
            }

            LastApplyReport = string.Join("\n", lines);

            if (failCount == 0)
                ShowToast($"Steam launch options applied ({okCount}/{okCount}).", ToastType.Success, "Steam");
            else
                ShowToast($"Steam launch options finished ({okCount} OK, {failCount} failed). See report.", ToastType.Warning, "Steam");
        }

        private void RestoreSteamBackup()
        {
            var steamPath = steamService.DetectSteamPath();
            if (steamPath == null)
            {
                ShowToast("Steam not detected.", ToastType.Error, "Steam");
                return;
            }

            var files = steamService.FindLocalConfigVdfs(steamPath);
            if (files.Count == 0)
            {
                ShowToast("No localconfig.vdf found.", ToastType.Error, "Steam");
                return;
            }

            int restored = 0;
            foreach (var f in files)
            {
                if (backupService.RestoreBackup(f))
                    restored++;
            }

            LastApplyReport = $"Restored backups: {restored}";
            ShowToast($"Restored backups: {restored}", ToastType.Success, "Steam");
        }

        private Task<bool> ShowConfirmAsync(string message, string title, string primaryText, string secondaryText)
        {
            // ensure on UI thread
            if (!System.Windows.Application.Current.Dispatcher.CheckAccess())
            {
                return System.Windows.Application.Current.Dispatcher.Invoke(() =>
                    ShowConfirmAsync(message, title, primaryText, secondaryText));
            }

            // ako je već otvoren confirm, zatvori prethodni kao "false"
            _confirmTcs?.TrySetResult(false);

            ConfirmTitle = title ?? "";
            ConfirmMessage = message ?? "";
            ConfirmPrimaryText = string.IsNullOrWhiteSpace(primaryText) ? "Continue" : primaryText;
            ConfirmSecondaryText = string.IsNullOrWhiteSpace(secondaryText) ? "Cancel" : secondaryText;

            IsConfirmOpen = true;

            _confirmTcs = new TaskCompletionSource<bool>();
            return _confirmTcs.Task;
        }

        private async Task<bool> ConfirmOrAbortAsync(
            string title,
            string message,
            string primary = "Apply",
            string secondary = "Cancel")
        {
            var ok = await ShowConfirmAsync(message, title, primary, secondary);
            return ok;
        }

        private void ApplyAnalyzerResult(BottleneckReport rep)
        {
            _lastScore = rep.Score;
            _lastSummary = rep.Summary;
            OnPropertyChanged(nameof(AnalyzerScoreText));
            OnPropertyChanged(nameof(AnalyzerSummary));
            OnPropertyChanged(nameof(AnalyzerScoreColor)); // (B)

            SmartFindings = new ObservableCollection<AnalyzerFinding>(rep.Findings);

            SmartAnalyzerReport = $"SYSTEM SCORE: {rep.Score}/100\n{rep.Summary}";
            AppendNextSteps(rep);

            LastApplyReport = "Smart Analyzer finished.";
        }

        private void AppendNextSteps(BottleneckReport rep)
        {
            var next = new System.Collections.Generic.List<string>();

            if (!Settings.ApplyHighPerformancePowerPlan)
                next.Add("• Enable High Performance Power Plan (recommended)");
            if (!Settings.ApplyTcpTweaks)
                next.Add("• Enable TCP tweaks (lower latency)");

            if (next.Count == 0)
                next.Add("• Looks good — consider PRIME for Auto-Apply and deeper diagnostics.");

            var nextStepsText = "NEXT STEPS:\n" + string.Join("\n", next);

            if (IsPrime)
            {
                SmartAnalyzerReport += "\n\n" + nextStepsText +
                                       "\n\nPRIME INSIGHTS:\n" +
                                       $"• Auto-Apply on CS2 start: {(Settings.AutoApplyOnCS2Start ? "ON" : "OFF")}\n" +
                                       $"• Power plan tweak: {(Settings.ApplyHighPerformancePowerPlan ? "ON" : "OFF")}\n" +
                                       $"• TCP tweaks: {(Settings.ApplyTcpTweaks ? "ON" : "OFF")}";
            }
            else
            {
                SmartAnalyzerReport += "\n\n" + nextStepsText +
                                       "\n\nPRIME UNLOCKS:\n" +
                                       "• One-click Fix Now (apply best tweaks)\n" +
                                       "• Auto-Apply when CS2 starts\n" +
                                       "• Deeper diagnostics (drivers, config checks, benchmark)";
            }

            OnPropertyChanged(nameof(SmartAnalyzerReport));
        }

        public string AnalyzerScoreColor
        {
            get
            {
                if (_lastScore >= 85) return "#22C55E";  // green
                if (_lastScore >= 70) return "#FACC15";  // yellow
                return "#EF4444";                        // red
            }
        }

        private void StartLiveScan()
        {
            // reset
            LiveScanActive = true;
            LiveScanProgress = 0;
            LiveScanRemaining = _liveScanSecondsTotal;

            OnPropertyChanged(nameof(CanRunAnalyzer));
            OnPropertyChanged(nameof(AnalyzeButtonText));

            _liveScanTimer?.Stop();
            _liveScanTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };

            _liveScanTimer.Tick += (_, __) =>
            {
                // tick
                LiveScanRemaining--;
                var done = _liveScanSecondsTotal - LiveScanRemaining;
                LiveScanProgress = (int)Math.Round((done / (double)_liveScanSecondsTotal) * 100);

                // finish
                if (LiveScanRemaining <= 0)
                {
                    _liveScanTimer?.Stop();
                    _liveScanTimer = null;

                    LiveScanActive = false;
                    LiveScanRemaining = 0;
                    LiveScanProgress = 100;

                    var repLive = bottleneckAnalyzer.AnalyzeSamples(_statsSamples.ToList(), IsCS2Running, Settings ?? new AppSettings());
                    ApplyAnalyzerResult(repLive);

                    if (IsPrime)
                    {
                        AnalyzerHistory.Insert(0, BuildSessionSnapshot(isLive: IsCS2Running));
                        while (AnalyzerHistory.Count > 50) AnalyzerHistory.RemoveAt(AnalyzerHistory.Count - 1);
                        SaveAnalyzerHistory();
                    }

                    ShowToast("Live Scan finished.", ToastType.Success, "Smart Analyzer");
                }
            };

            _liveScanTimer.Start();
        }

        private AnalyzerSession BuildSessionSnapshot(bool isLive)
        {
            // FPS avg: ako nemaš fps, ostaje 0
            int fpsAvg = 0;
            var fpsSamples = _statsSamples.Where(x => x.CurrentFps > 0).Select(x => x.CurrentFps).ToList();
            if (fpsSamples.Count > 0) fpsAvg = (int)Math.Round(fpsSamples.Average());

            return new AnalyzerSession
            {
                WhenLocal = DateTime.Now,
                IsLive = isLive,
                Score = _lastScore,
                Summary = _lastSummary ?? "",
                Ping = CurrentStats.Ping,
                FpsAvg = fpsAvg
            };
        }

        private void LoadAnalyzerHistory()
        {
            try
            {
                if (!System.IO.File.Exists(AnalyzerHistoryPath)) return;
                var json = System.IO.File.ReadAllText(AnalyzerHistoryPath);
                var list = System.Text.Json.JsonSerializer.Deserialize<System.Collections.Generic.List<AnalyzerSession>>(json);
                if (list == null) return;

                AnalyzerHistory.Clear();
                foreach (var s in list.OrderByDescending(x => x.WhenLocal))
                    AnalyzerHistory.Add(s);
            }
            catch { }
        }

        private void SaveAnalyzerHistory()
        {
            try
            {
                var list = AnalyzerHistory.ToList();
                var json = System.Text.Json.JsonSerializer.Serialize(list, new System.Text.Json.JsonSerializerOptions { WriteIndented = true });
                System.IO.File.WriteAllText(AnalyzerHistoryPath, json);
            }
            catch { }
        }

        private async Task RunBusyOperationAsync(string text, Func<Task> work)
        {
            if (IsBusy) return;

            OperationActive = true;
            OperationText = text;
            OperationProgress = 0;

            int targetMs = _rng.Next(7000, 12001);
            var sw = System.Diagnostics.Stopwatch.StartNew();

            // timer za progres (UI-friendly)
            var progTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(120) };
            progTimer.Tick += (_, __) =>
            {
                var p = (int)Math.Min(99, (sw.ElapsedMilliseconds / (double)targetMs) * 100);
                OperationProgress = p;
            };
            progTimer.Start();

            try
            {
                await work();

                var remaining = targetMs - (int)sw.ElapsedMilliseconds;
                if (remaining > 0)
                    await Task.Delay(remaining);
            }
            finally
            {
                progTimer.Stop();
                OperationProgress = 100;
                OperationActive = false;
                OperationText = "";
            }
        }

        public string SelectedPresetDescription =>
    SelectedPreset switch
    {
        OptimizationPreset.Competitive => "Balanced tweaks for stable FPS and latency.",
        OptimizationPreset.UltraLowLatency => "Aggressive latency-focused settings (test for stutter).",
        OptimizationPreset.LAN => "Network-focused preset for LAN / stable connections.",
        _ => ""
    };

        public event PropertyChangedEventHandler? PropertyChanged;
        protected void OnPropertyChanged([CallerMemberName] string? name = null)
            => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    }
}