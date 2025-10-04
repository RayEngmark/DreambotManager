using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Forms.Integration;
using System.Windows.Media;
using Microsoft.Win32;
using Newtonsoft.Json;
using System.Threading.Tasks;

namespace DreambotManager
{
    public partial class MainWindow : Window
    {
        private List<ClientInstance> _clients = new List<ClientInstance>();
        private string _presetsPath = "farm_presets.json";
        private Dictionary<string, FarmPreset> _farmPresets = new Dictionary<string, FarmPreset>();
        private HashSet<IntPtr> _embeddedWindows = new HashSet<IntPtr>();

        // Grid layout settings
        private const int CLIENT_WIDTH = 765;
        private const int CLIENT_HEIGHT = 503;
        private const int TOPBAR_HEIGHT = 35;
        private const int LEFT_PANEL_WIDTH = 300;
        private int _gridColumns = 2; // Default 2 columns
        private System.Windows.Threading.DispatcherTimer _updateTimer;

        public MainWindow()
        {
            InitializeComponent();
            LoadFarmPresets();
            LoadSettings();
            LoadCLIPresets();

            // Timer to update embedded window positions (60 FPS)
            _updateTimer = new System.Windows.Threading.DispatcherTimer();
            _updateTimer.Interval = TimeSpan.FromMilliseconds(16);
            _updateTimer.Tick += UpdateTimer_Tick;
            _updateTimer.Start();

            // Set initial window size and show empty state
            ResizeWindowForClients();
            RebuildGrid();
        }

        private void UpdateTimer_Tick(object? sender, EventArgs e)
        {
            // Just ensure embedded windows stay in sync with their panels
            foreach (var client in _clients)
            {
                if (client.WindowHandle != IntPtr.Zero && client.Panel != null)
                {
                    Win32Helper.MoveWindow(client.WindowHandle, 0, 0, CLIENT_WIDTH, CLIENT_HEIGHT, true);
                }
            }
        }

        private void ResizeWindowForClients()
        {
            if (_clients.Count == 0)
            {
                // Default size with no clients
                Width = LEFT_PANEL_WIDTH + 800;
                Height = 600;
                return;
            }

            // Calculate actual columns needed (don't use full _gridColumns if not needed)
            int actualColumns = Math.Min(_clients.Count, _gridColumns);
            int rows = (int)Math.Ceiling((double)_clients.Count / _gridColumns);

            // Calculate required window size based on actual clients
            int clientAreaWidth = actualColumns * CLIENT_WIDTH;
            int clientAreaHeight = rows * (CLIENT_HEIGHT + TOPBAR_HEIGHT);

            // Get screen dimensions
            double screenWidth = SystemParameters.PrimaryScreenWidth;
            double screenHeight = SystemParameters.PrimaryScreenHeight;

            // Cap the window size to screen bounds
            int targetWidth = Math.Min(LEFT_PANEL_WIDTH + clientAreaWidth, (int)screenWidth);
            int targetHeight = Math.Min(clientAreaHeight + 80, (int)screenHeight); // +80 for window chrome and status bar

            Width = targetWidth;
            Height = targetHeight;

            // Center window
            Left = (screenWidth - Width) / 2;
            Top = (screenHeight - Height) / 2;
        }

        private void LoadSettings()
        {
            // Load saved settings if exists
            if (File.Exists("settings.json"))
            {
                try
                {
                    var settings = JsonConvert.DeserializeObject<Dictionary<string, string>>(File.ReadAllText("settings.json"));
                    if (settings != null)
                    {
                        if (settings.ContainsKey("JarPath"))
                            JarPathTextBox.Text = settings["JarPath"];
                    }
                }
                catch { }
            }
        }

        private void SaveSettings()
        {
            var settings = new Dictionary<string, string>
            {
                ["JarPath"] = JarPathTextBox.Text
            };
            File.WriteAllText("settings.json", JsonConvert.SerializeObject(settings, Formatting.Indented));
        }

        private void LoadFarmPresets()
        {
            if (File.Exists(_presetsPath))
            {
                try
                {
                    _farmPresets = JsonConvert.DeserializeObject<Dictionary<string, FarmPreset>>(File.ReadAllText(_presetsPath))
                                ?? new Dictionary<string, FarmPreset>();
                }
                catch
                {
                    _farmPresets = new Dictionary<string, FarmPreset>();
                }
            }

            PresetComboBox.ItemsSource = _farmPresets.Keys.ToList();
            if (_farmPresets.Any())
            {
                PresetComboBox.SelectedIndex = 0;
            }
        }

        private void SaveFarmPresets()
        {
            File.WriteAllText(_presetsPath, JsonConvert.SerializeObject(_farmPresets, Formatting.Indented));
        }

        private void AddClient_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(JarPathTextBox.Text))
            {
                MessageBox.Show("Please set the Dreambot JAR path first!", "Error", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (!File.Exists(JarPathTextBox.Text))
            {
                MessageBox.Show("Dreambot JAR file not found at specified path!", "Error", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            SaveSettings();

            var client = new ClientInstance
            {
                CustomArgs = ""
            };

            _clients.Add(client);
            RebuildGrid();
            ResizeWindowForClients();
            LaunchClient(client, "");
        }

        private void LaunchPreset_Click(object sender, RoutedEventArgs e)
        {
            if (CLIPresetComboBox.SelectedItem == null)
            {
                MessageBox.Show("Please select a preset first.", "Info", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            if (string.IsNullOrWhiteSpace(JarPathTextBox.Text) || !File.Exists(JarPathTextBox.Text))
            {
                MessageBox.Show("Please set the Dreambot JAR path first!", "Error", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            try
            {
                var presets = JsonConvert.DeserializeObject<Dictionary<string, CLIPreset>>(File.ReadAllText("presets.json"));
                var presetName = CLIPresetComboBox.SelectedItem.ToString()!;

                if (presets != null && presets.TryGetValue(presetName, out var preset))
                {
                    var client = new ClientInstance
                    {
                        CustomArgs = preset.Arguments
                    };

                    _clients.Add(client);
                    RebuildGrid();
                    ResizeWindowForClients();
                    LaunchClient(client, preset.Arguments);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Failed to launch preset: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void ManagePresets_Click(object sender, RoutedEventArgs e)
        {
            var presetWindow = new PresetManagerWindow();
            presetWindow.ShowDialog();

            // Reload presets after closing
            LoadCLIPresets();
        }

        private void LoadCLIPresets()
        {
            if (File.Exists("presets.json"))
            {
                try
                {
                    var presets = JsonConvert.DeserializeObject<Dictionary<string, CLIPreset>>(File.ReadAllText("presets.json"));
                    if (presets != null)
                    {
                        CLIPresetComboBox.ItemsSource = presets.Keys.ToList();
                        if (presets.Any())
                            CLIPresetComboBox.SelectedIndex = 0;
                    }
                }
                catch { }
            }
        }


        private void LaunchClient(ClientInstance client, string? customArgs = null)
        {
            try
            {
                string args;

                if (customArgs != null)
                {
                    // Using custom CLI arguments from preset
                    args = $"-jar \"{JarPathTextBox.Text}\" {customArgs}";
                }
                else
                {
                    // Simple launch - no arguments
                    args = $"-jar \"{JarPathTextBox.Text}\"";
                }

                // Get initial Java process count to track new process
                var initialJavaProcesses = Process.GetProcessesByName("java").Select(p => p.Id).ToHashSet();

                var startInfo = new ProcessStartInfo
                {
                    FileName = "java",
                    Arguments = args,
                    UseShellExecute = false,
                    CreateNoWindow = true,
                    WindowStyle = ProcessWindowStyle.Hidden
                };

                // Launch java
                Process.Start(startInfo);
                client.LaunchTime = DateTime.Now;

                // Wait for new Java process to appear
                Task.Run(async () =>
                {
                    await Task.Delay(2000); // Wait for process to spawn

                    var newJavaProcesses = Process.GetProcessesByName("java")
                        .Where(p => !initialJavaProcesses.Contains(p.Id))
                        .ToList();

                    if (newJavaProcesses.Any())
                    {
                        var newProcess = newJavaProcesses.OrderByDescending(p => p.StartTime).First();
                        client.ProcessId = newProcess.Id;
                        client.Process = newProcess;
                        File.AppendAllText("debug.log", $"[{DateTime.Now}] Tracked new Java process: {newProcess.Id}\n");
                    }

                    await Task.Delay(3000); // Wait for DreamBot window to load
                    await Dispatcher.InvokeAsync(() => EmbedClientWindow(client));
                });
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Failed to launch client: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void EmbedClientWindow(ClientInstance client, int retryCount = 0)
        {
            if (client.HostControl == null)
            {
                File.AppendAllText("debug.log", $"[{DateTime.Now}] EmbedClientWindow: Early exit - HostControl is null\n");
                return;
            }

            try
            {
                File.AppendAllText("debug.log", $"[{DateTime.Now}] Searching for DreamBot window for process {client.ProcessId} (attempt {retryCount + 1})...\n");

                // Find the DreamBot window for this specific client
                IntPtr windowHandle = FindDreamBotWindowForProcess(client.ProcessId);

                if (windowHandle == IntPtr.Zero)
                {
                    File.AppendAllText("debug.log", $"[{DateTime.Now}] Window not found for PID {client.ProcessId}, retrying in 3 seconds...\n");
                    // Retry up to 10 times (30 seconds total)
                    if (retryCount < 10)
                    {
                        Task.Run(async () =>
                        {
                            await Task.Delay(3000);
                            await Dispatcher.InvokeAsync(() => EmbedClientWindow(client, retryCount + 1));
                        });
                    }
                    return;
                }

                // Check if this is the launcher window and we should keep looking for main window
                string windowTitle = Win32Helper.GetWindowTitle(windowHandle);
                bool isLauncher = windowTitle.Contains("Launcher");

                // If we embedded the launcher, schedule a check for the main window
                if (isLauncher && retryCount < 10)
                {
                    File.AppendAllText("debug.log", $"[{DateTime.Now}] Embedded launcher, will check for main window in 5 seconds...\n");
                    Task.Run(async () =>
                    {
                        await Task.Delay(5000);
                        await Dispatcher.InvokeAsync(() =>
                        {
                            // Try to find and re-embed the main window
                            IntPtr mainWindow = FindDreamBotWindowForProcess(client.ProcessId);
                            if (mainWindow != IntPtr.Zero && mainWindow != client.WindowHandle)
                            {
                                string mainTitle = Win32Helper.GetWindowTitle(mainWindow);
                                if (mainTitle.Contains("DreamBot") && !mainTitle.Contains("Launcher"))
                                {
                                    File.AppendAllText("debug.log", $"[{DateTime.Now}] Found main client window, re-embedding...\n");
                                    ReEmbedWindow(client, mainWindow);
                                }
                                else if (retryCount < 10)
                                {
                                    // Keep checking
                                    EmbedClientWindow(client, retryCount + 1);
                                }
                            }
                        });
                    });
                }

                File.AppendAllText("debug.log", $"[{DateTime.Now}] Found window: {windowHandle} for PID {client.ProcessId}, Title: '{Win32Helper.GetWindowTitle(windowHandle)}'\n");

                // Create a WindowsFormsHost at fixed client size
                var host = new WindowsFormsHost();
                host.Width = CLIENT_WIDTH;
                host.Height = CLIENT_HEIGHT;

                var panel = new System.Windows.Forms.Panel();
                panel.BackColor = System.Drawing.Color.Black;
                panel.Size = new System.Drawing.Size(CLIENT_WIDTH, CLIENT_HEIGHT);
                host.Child = panel;

                // Replace the placeholder in the border
                client.HostControl.Child = host;
                client.Panel = panel;

                // Embed the window as a child
                Win32Helper.SetParent(windowHandle, panel.Handle);

                // Modify window style to be a proper child window
                int style = Win32Helper.GetWindowLong(windowHandle, Win32Helper.GWL_STYLE);
                style &= ~(Win32Helper.WS_CAPTION | Win32Helper.WS_THICKFRAME | Win32Helper.WS_MINIMIZE | Win32Helper.WS_MAXIMIZE | Win32Helper.WS_SYSMENU);
                style |= Win32Helper.WS_CHILD | Win32Helper.WS_VISIBLE;
                Win32Helper.SetWindowLong(windowHandle, Win32Helper.GWL_STYLE, style);

                // Apply style changes
                Win32Helper.SetWindowPos(windowHandle, IntPtr.Zero, 0, 0, 0, 0,
                    Win32Helper.SWP_FRAMECHANGED | Win32Helper.SWP_NOMOVE | Win32Helper.SWP_NOSIZE | Win32Helper.SWP_NOZORDER);

                // Initial sizing at fixed client size
                Win32Helper.MoveWindow(windowHandle, 0, 0, CLIENT_WIDTH, CLIENT_HEIGHT, true);
                Win32Helper.ShowWindow(windowHandle, Win32Helper.SW_SHOW);
                Win32Helper.InvalidateRect(windowHandle, IntPtr.Zero, true);
                Win32Helper.UpdateWindow(windowHandle);

                client.WindowHandle = windowHandle;
                _embeddedWindows.Add(windowHandle);
                File.AppendAllText("debug.log", $"[{DateTime.Now}] Window embedded successfully at {CLIENT_WIDTH}x{CLIENT_HEIGHT}!\n");
            }
            catch (Exception ex)
            {
                File.AppendAllText("debug.log", $"[{DateTime.Now}] ERROR: {ex.Message}\n{ex.StackTrace}\n");
            }
        }

        private void ReEmbedWindow(ClientInstance client, IntPtr newWindowHandle)
        {
            try
            {
                // Remove old window from embedded list
                if (client.WindowHandle != IntPtr.Zero)
                {
                    _embeddedWindows.Remove(client.WindowHandle);
                }

                // Update to new window
                client.WindowHandle = newWindowHandle;
                _embeddedWindows.Add(newWindowHandle);

                // Get the panel
                if (client.Panel != null)
                {
                    // Embed the new window
                    Win32Helper.SetParent(newWindowHandle, client.Panel.Handle);

                    // Modify window style
                    int style = Win32Helper.GetWindowLong(newWindowHandle, Win32Helper.GWL_STYLE);
                    style &= ~(Win32Helper.WS_CAPTION | Win32Helper.WS_THICKFRAME | Win32Helper.WS_MINIMIZE | Win32Helper.WS_MAXIMIZE | Win32Helper.WS_SYSMENU);
                    style |= Win32Helper.WS_CHILD | Win32Helper.WS_VISIBLE;
                    Win32Helper.SetWindowLong(newWindowHandle, Win32Helper.GWL_STYLE, style);

                    // Apply changes
                    Win32Helper.SetWindowPos(newWindowHandle, IntPtr.Zero, 0, 0, 0, 0,
                        Win32Helper.SWP_FRAMECHANGED | Win32Helper.SWP_NOMOVE | Win32Helper.SWP_NOSIZE | Win32Helper.SWP_NOZORDER);

                    // Size and show
                    Win32Helper.MoveWindow(newWindowHandle, 0, 0, CLIENT_WIDTH, CLIENT_HEIGHT, true);
                    Win32Helper.ShowWindow(newWindowHandle, Win32Helper.SW_SHOW);
                    Win32Helper.InvalidateRect(newWindowHandle, IntPtr.Zero, true);
                    Win32Helper.UpdateWindow(newWindowHandle);

                    File.AppendAllText("debug.log", $"[{DateTime.Now}] Successfully re-embedded main client window!\n");
                }
            }
            catch (Exception ex)
            {
                File.AppendAllText("debug.log", $"[{DateTime.Now}] ReEmbed ERROR: {ex.Message}\n");
            }
        }

        private IntPtr FindDreamBotWindow()
        {
            IntPtr foundWindow = IntPtr.Zero;

            // Get all java processes (DreamBot launches as separate java process)
            var javaProcesses = Process.GetProcessesByName("java");
            var javaProcessIds = new HashSet<uint>(javaProcesses.Select(p => (uint)p.Id));

            File.AppendAllText("debug.log", $"[{DateTime.Now}] Found {javaProcesses.Length} java processes\n");

            Win32Helper.EnumWindows((hWnd, lParam) =>
            {
                Win32Helper.GetWindowThreadProcessId(hWnd, out uint pid);

                // Check if this window belongs to any java process
                if (javaProcessIds.Contains(pid) && Win32Helper.IsWindowVisible(hWnd))
                {
                    string title = Win32Helper.GetWindowTitle(hWnd);
                    File.AppendAllText("debug.log", $"[{DateTime.Now}]   Checking window: '{title}' (already embedded: {_embeddedWindows.Contains(hWnd)})\n");

                    // Look for DreamBot window that hasn't been embedded yet
                    if (!string.IsNullOrEmpty(title) &&
                        title.Contains("DreamBot") &&
                        !_embeddedWindows.Contains(hWnd))
                    {
                        foundWindow = hWnd;
                        return false; // Stop enumeration
                    }
                }

                return true; // Continue enumeration
            }, IntPtr.Zero);

            return foundWindow;
        }

        private IntPtr FindDreamBotWindowForProcess(int processId)
        {
            IntPtr foundWindow = IntPtr.Zero;
            IntPtr backupWindow = IntPtr.Zero;
            uint targetPid = (uint)processId;

            File.AppendAllText("debug.log", $"[{DateTime.Now}] Searching for window belonging to PID {processId}\n");

            Win32Helper.EnumWindows((hWnd, lParam) =>
            {
                Win32Helper.GetWindowThreadProcessId(hWnd, out uint pid);

                // Check if this window belongs to our specific process
                if (pid == targetPid && Win32Helper.IsWindowVisible(hWnd))
                {
                    string title = Win32Helper.GetWindowTitle(hWnd);
                    File.AppendAllText("debug.log", $"[{DateTime.Now}]   Found window for PID {processId}: '{title}'\n");

                    if (!string.IsNullOrEmpty(title) && !_embeddedWindows.Contains(hWnd))
                    {
                        // Prioritize windows with "DreamBot" in the title (main client)
                        if (title.Contains("DreamBot") && !title.Contains("Launcher"))
                        {
                            foundWindow = hWnd;
                            File.AppendAllText("debug.log", $"[{DateTime.Now}]   ✓ Selected main DreamBot window: '{title}'\n");
                            return false; // Stop enumeration - found the main window
                        }

                        // Keep launcher as backup if main window not found yet
                        if (backupWindow == IntPtr.Zero)
                        {
                            backupWindow = hWnd;
                        }
                    }
                }

                return true; // Continue enumeration
            }, IntPtr.Zero);

            // If we didn't find the main DreamBot window, use the backup (launcher)
            if (foundWindow == IntPtr.Zero && backupWindow != IntPtr.Zero)
            {
                foundWindow = backupWindow;
                File.AppendAllText("debug.log", $"[{DateTime.Now}]   Using backup window (launcher)\n");
            }

            return foundWindow;
        }

        private void RebuildGrid()
        {
            ClientGrid.Children.Clear();
            ClientGrid.RowDefinitions.Clear();
            ClientGrid.ColumnDefinitions.Clear();

            // Update empty state visibility
            if (EmptyStatePanel != null)
            {
                EmptyStatePanel.Visibility = _clients.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
            }

            // Update status bar
            UpdateStatusBar();

            if (_clients.Count == 0) return;

            // Calculate actual columns needed (don't create more than we need)
            int actualColumns = Math.Min(_clients.Count, _gridColumns);
            int rows = (int)Math.Ceiling((double)_clients.Count / _gridColumns);

            // Create grid structure - only create columns we actually need
            for (int i = 0; i < rows; i++)
            {
                ClientGrid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(CLIENT_HEIGHT + TOPBAR_HEIGHT) });
            }

            for (int i = 0; i < actualColumns; i++)
            {
                ClientGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(CLIENT_WIDTH) });
            }

            // Add clients to grid
            for (int i = 0; i < _clients.Count; i++)
            {
                int row = i / _gridColumns;
                int col = i % _gridColumns;

                var border = CreateClientBorder(_clients[i], i + 1);
                Grid.SetRow(border, row);
                Grid.SetColumn(border, col);
                ClientGrid.Children.Add(border);
            }
        }

        private Border CreateClientBorder(ClientInstance client, int clientNumber)
        {
            // Create container border
            var border = new Border
            {
                Width = CLIENT_WIDTH,
                Height = CLIENT_HEIGHT + TOPBAR_HEIGHT,
                BorderBrush = System.Windows.Media.Brushes.CornflowerBlue,
                BorderThickness = new Thickness(2),
                Background = System.Windows.Media.Brushes.Black,
                CornerRadius = new CornerRadius(5),
                Tag = client
            };

            var panel = new DockPanel();

            // Top bar with info and close button
            var topBar = new Border
            {
                Background = System.Windows.Media.Brushes.DarkSlateGray,
                Padding = new Thickness(10, 5, 10, 5),
                Height = TOPBAR_HEIGHT
            };

            var topStack = new StackPanel { Orientation = Orientation.Horizontal };

            var infoText = new TextBlock
            {
                Text = $"Client #{clientNumber}",
                Foreground = System.Windows.Media.Brushes.White,
                VerticalAlignment = VerticalAlignment.Center
            };

            var closeBtn = new Button
            {
                Content = "×",
                Width = 30,
                Height = 25,
                Background = System.Windows.Media.Brushes.DarkRed,
                Foreground = System.Windows.Media.Brushes.White,
                BorderThickness = new Thickness(0),
                Margin = new Thickness(10, 0, 0, 0),
                FontSize = 16,
                FontWeight = FontWeights.Bold,
                Tag = client
            };
            closeBtn.Click += CloseClient_Click;

            topStack.Children.Add(infoText);
            topStack.Children.Add(closeBtn);
            topBar.Child = topStack;

            DockPanel.SetDock(topBar, Dock.Top);
            panel.Children.Add(topBar);

            // Use existing HostControl if it exists, otherwise create new placeholder
            if (client.HostControl == null)
            {
                // Client window host - create placeholder for new clients
                var clientHost = new Border
                {
                    Width = CLIENT_WIDTH,
                    Height = CLIENT_HEIGHT,
                    Background = System.Windows.Media.Brushes.Black,
                    Child = new TextBlock
                    {
                        Text = "Launching DreamBot...",
                        Foreground = System.Windows.Media.Brushes.Gray,
                        HorizontalAlignment = HorizontalAlignment.Center,
                        VerticalAlignment = VerticalAlignment.Center,
                        TextAlignment = TextAlignment.Center
                    }
                };
                client.HostControl = clientHost;
            }

            // Add the existing HostControl (preserves embedded window)
            panel.Children.Add(client.HostControl);
            border.Child = panel;

            return border;
        }

        private void CloseClient_Click(object sender, RoutedEventArgs e)
        {
            var button = sender as Button;
            var client = button?.Tag as ClientInstance;

            if (client != null)
            {
                try
                {
                    client.Process?.Kill();
                }
                catch { }

                _clients.Remove(client);
                _embeddedWindows.Remove(client.WindowHandle);

                RebuildGrid();
                ResizeWindowForClients();
            }
        }

        private void StopAll_Click(object sender, RoutedEventArgs e)
        {
            if (MessageBox.Show("Stop all clients?", "Confirm", MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.Yes)
            {
                foreach (var client in _clients)
                {
                    try
                    {
                        client.Process?.Kill();
                    }
                    catch { }
                }

                _clients.Clear();
                _embeddedWindows.Clear();
                ClientGrid.Children.Clear();
                ResizeWindowForClients();
            }
        }

        private void Browse_Click(object sender, RoutedEventArgs e)
        {
            var dialog = new OpenFileDialog
            {
                Filter = "JAR Files (*.jar)|*.jar|All Files (*.*)|*.*",
                Title = "Select Dreambot JAR File"
            };

            if (dialog.ShowDialog() == true)
            {
                JarPathTextBox.Text = dialog.FileName;
                SaveSettings();
            }
        }


        private void SaveCurrentSetup_Click(object sender, RoutedEventArgs e)
        {
            if (!_clients.Any())
            {
                MessageBox.Show("No clients are running. Launch some clients first!", "Info", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            var dialog = new ProfileNameDialog { Title = "Save Farm Preset" };
            if (dialog.ShowDialog() == true)
            {
                var presetName = dialog.ProfileName;
                var preset = new FarmPreset
                {
                    Clients = _clients.Select(c => new FarmClient
                    {
                        CustomArgs = c.CustomArgs
                    }).ToList(),
                    JarPath = JarPathTextBox.Text
                };

                _farmPresets[presetName] = preset;
                SaveFarmPresets();
                LoadFarmPresets();
                PresetComboBox.SelectedItem = presetName;

                MessageBox.Show($"Preset '{presetName}' saved with {_clients.Count} client(s)!", "Success", MessageBoxButton.OK, MessageBoxImage.Information);
            }
        }


        private void LoadPreset_Click(object sender, RoutedEventArgs e)
        {
            if (PresetComboBox.SelectedItem == null) return;

            var presetName = PresetComboBox.SelectedItem.ToString()!;
            if (_farmPresets.TryGetValue(presetName, out var preset))
            {
                // Stop existing clients
                foreach (var client in _clients)
                {
                    try { client.Process?.Kill(); } catch { }
                }

                _clients.Clear();
                _embeddedWindows.Clear();

                // Load preset settings
                JarPathTextBox.Text = preset.JarPath;

                // Launch clients with their saved CLI args
                foreach (var farmClient in preset.Clients)
                {
                    var client = new ClientInstance
                    {
                        CustomArgs = farmClient.CustomArgs
                    };
                    _clients.Add(client);
                    LaunchClient(client, farmClient.CustomArgs);
                }

                RebuildGrid();
                ResizeWindowForClients();
                MessageBox.Show($"Preset '{presetName}' loaded - {preset.Clients.Count} client(s) launched!", "Success", MessageBoxButton.OK, MessageBoxImage.Information);
            }
        }

        private void DeletePreset_Click(object sender, RoutedEventArgs e)
        {
            if (PresetComboBox.SelectedItem == null) return;

            var presetName = PresetComboBox.SelectedItem.ToString()!;
            if (MessageBox.Show($"Delete preset '{presetName}'?", "Confirm", MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.Yes)
            {
                _farmPresets.Remove(presetName);
                SaveFarmPresets();
                LoadFarmPresets();
            }
        }

        private void PresetComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            // Optional: Auto-preview preset details
        }

        private void ShowResources_Click(object sender, RoutedEventArgs e)
        {
            var resourceWindow = new ResourceMonitorWindow(_clients);
            resourceWindow.Show();
        }

        private void UpdateStatusBar()
        {
            if (ClientCountText != null)
            {
                ClientCountText.Text = $"{_clients.Count} Client{(_clients.Count != 1 ? "s" : "")}";
            }

            if (StatusText != null)
            {
                if (_clients.Count == 0)
                {
                    StatusText.Text = "Ready";
                }
                else
                {
                    StatusText.Text = $"Running {_clients.Count} client{(_clients.Count != 1 ? "s" : "")}";
                }
            }
        }

        protected override void OnClosed(EventArgs e)
        {
            // Cleanup: optionally ask to close all clients
            base.OnClosed(e);
        }
    }

    public class ClientInstance
    {
        public string CustomArgs { get; set; } = "";
        public Process? Process { get; set; }
        public Border? HostControl { get; set; }
        public DateTime LaunchTime { get; set; }
        public IntPtr WindowHandle { get; set; } = IntPtr.Zero;
        public System.Windows.Forms.Panel? Panel { get; set; }
        public int ProcessId { get; set; }
    }

    public class FarmPreset
    {
        public List<FarmClient> Clients { get; set; } = new List<FarmClient>();
        public string JarPath { get; set; } = "";
    }

    public class FarmClient
    {
        public string CustomArgs { get; set; } = "";
    }

    public class CLIPreset
    {
        public string Name { get; set; } = "";
        public string Arguments { get; set; } = "";
    }
}
