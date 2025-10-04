using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using Newtonsoft.Json;

namespace DreambotManager
{
    public partial class PresetManagerWindow : Window
    {
        private Dictionary<string, CLIPreset> _presets = new Dictionary<string, CLIPreset>();
        private string _presetsPath = "presets.json";
        private string? _currentPresetName = null;

        public PresetManagerWindow()
        {
            InitializeComponent();
            LoadPresets();
            SetupPlaceholders();
            UpdateGeneratedCommand();

            // Wire up change events for live preview
            WireUpChangeEvents();
        }

        private void SetupPlaceholders()
        {
            // Set placeholder text for all TextBoxes
            SetPlaceholder(AccountNicknameTextBox);
            SetPlaceholder(AccountUsernameTextBox);
            SetPlaceholder(BankPinTextBox);
            SetPlaceholder(ScriptNameTextBox);
            SetPlaceholder(ScriptVersionTextBox);
            SetPlaceholder(ScriptParamsTextBox);
            SetPlaceholder(FpsTextBox);
            SetPlaceholder(MouseSpeedTextBox);
            SetPlaceholder(WorldNumberTextBox);
            SetPlaceholder(ProxyNicknameTextBox);
            SetPlaceholder(ProxyHostTextBox);
            SetPlaceholder(ProxyPortTextBox);
            SetPlaceholder(ProxyUserTextBox);
        }

        private void SetPlaceholder(TextBox textBox)
        {
            if (textBox.Tag != null)
            {
                textBox.GotFocus += (s, e) =>
                {
                    if (textBox.Foreground == System.Windows.Media.Brushes.Gray)
                    {
                        textBox.Text = "";
                        textBox.Foreground = System.Windows.Media.Brushes.White;
                    }
                };

                textBox.LostFocus += (s, e) =>
                {
                    if (string.IsNullOrWhiteSpace(textBox.Text))
                    {
                        textBox.Text = textBox.Tag.ToString();
                        textBox.Foreground = System.Windows.Media.Brushes.Gray;
                    }
                };

                // Set initial placeholder
                textBox.Text = textBox.Tag.ToString()!;
                textBox.Foreground = System.Windows.Media.Brushes.Gray;
            }
        }

        private string GetTextBoxValue(TextBox textBox)
        {
            if (textBox.Foreground == System.Windows.Media.Brushes.Gray)
                return "";
            return textBox.Text;
        }

        private void WireUpChangeEvents()
        {
            // Wire up all controls to update the preview
            AccountNicknameTextBox.TextChanged += (s, e) => UpdateGeneratedCommand();
            AccountUsernameTextBox.TextChanged += (s, e) => UpdateGeneratedCommand();
            BankPinTextBox.TextChanged += (s, e) => UpdateGeneratedCommand();
            ScriptNameTextBox.TextChanged += (s, e) => UpdateGeneratedCommand();
            ScriptVersionTextBox.TextChanged += (s, e) => UpdateGeneratedCommand();
            ScriptParamsTextBox.TextChanged += (s, e) => UpdateGeneratedCommand();
            FpsTextBox.TextChanged += (s, e) => UpdateGeneratedCommand();
            MouseSpeedTextBox.TextChanged += (s, e) => UpdateGeneratedCommand();
            WorldNumberTextBox.TextChanged += (s, e) => UpdateGeneratedCommand();
            ProxyNicknameTextBox.TextChanged += (s, e) => UpdateGeneratedCommand();
            ProxyHostTextBox.TextChanged += (s, e) => UpdateGeneratedCommand();
            ProxyPortTextBox.TextChanged += (s, e) => UpdateGeneratedCommand();
            ProxyUserTextBox.TextChanged += (s, e) => UpdateGeneratedCommand();

            CovertModeCheckBox.Checked += (s, e) => UpdateGeneratedCommand();
            CovertModeCheckBox.Unchecked += (s, e) => UpdateGeneratedCommand();
            FreshStartCheckBox.Checked += (s, e) => UpdateGeneratedCommand();
            FreshStartCheckBox.Unchecked += (s, e) => UpdateGeneratedCommand();
            MinimizedCheckBox.Checked += (s, e) => UpdateGeneratedCommand();
            MinimizedCheckBox.Unchecked += (s, e) => UpdateGeneratedCommand();

            LayoutComboBox.SelectionChanged += (s, e) => UpdateGeneratedCommand();
            RenderModeComboBox.SelectionChanged += (s, e) => UpdateGeneratedCommand();
        }

        private void AccountMethod_Changed(object sender, RoutedEventArgs e)
        {
            if (NicknamePanel == null || CredentialsPanel == null) return;

            NicknamePanel.Visibility = UseNicknameRadio.IsChecked == true ? Visibility.Visible : Visibility.Collapsed;
            CredentialsPanel.Visibility = UseCredentialsRadio.IsChecked == true ? Visibility.Visible : Visibility.Collapsed;
            UpdateGeneratedCommand();
        }

        private void WorldMethod_Changed(object sender, RoutedEventArgs e)
        {
            if (WorldNumberTextBox == null) return;

            WorldNumberTextBox.Visibility = WorldSpecificRadio.IsChecked == true ? Visibility.Visible : Visibility.Collapsed;
            UpdateGeneratedCommand();
        }

        private void ProxyMethod_Changed(object sender, RoutedEventArgs e)
        {
            if (ProxyNicknamePanel == null || ProxyManualPanel == null) return;

            ProxyNicknamePanel.Visibility = ProxyNicknameRadio.IsChecked == true ? Visibility.Visible : Visibility.Collapsed;
            ProxyManualPanel.Visibility = ProxyManualRadio.IsChecked == true ? Visibility.Visible : Visibility.Collapsed;
            UpdateGeneratedCommand();
        }

        private void UpdateGeneratedCommand()
        {
            var args = new List<string>();

            // Account settings
            if (UseNicknameRadio.IsChecked == true)
            {
                var nickname = GetTextBoxValue(AccountNicknameTextBox);
                if (!string.IsNullOrWhiteSpace(nickname))
                    args.Add($"-account \"{nickname}\"");
            }
            else if (UseCredentialsRadio.IsChecked == true)
            {
                var username = GetTextBoxValue(AccountUsernameTextBox);
                if (!string.IsNullOrWhiteSpace(username))
                    args.Add($"-accountUsername \"{username}\"");

                var password = AccountPasswordBox.Password;
                if (!string.IsNullOrWhiteSpace(password))
                    args.Add($"-accountPassword \"{password}\"");

                var pin = GetTextBoxValue(BankPinTextBox);
                if (!string.IsNullOrWhiteSpace(pin))
                    args.Add($"-accountPin \"{pin}\"");
            }

            // Script settings
            var scriptName = GetTextBoxValue(ScriptNameTextBox);
            if (!string.IsNullOrWhiteSpace(scriptName))
                args.Add($"-script \"{scriptName}\"");

            var scriptVersion = GetTextBoxValue(ScriptVersionTextBox);
            if (!string.IsNullOrWhiteSpace(scriptVersion))
                args.Add($"-version \"{scriptVersion}\"");

            // Client settings
            if (CovertModeCheckBox.IsChecked == true)
                args.Add("-covert");

            if (FreshStartCheckBox.IsChecked == true)
                args.Add("-fresh");

            if (MinimizedCheckBox.IsChecked == true)
                args.Add("-minimized");

            // Layout
            if (LayoutComboBox.SelectedIndex > 0)
            {
                var layouts = new[] { "", "fixed", "resizable_classic", "resizable_modern" };
                args.Add($"-layout {layouts[LayoutComboBox.SelectedIndex]}");
            }

            // Render mode
            if (RenderModeComboBox.SelectedIndex > 0)
            {
                var modes = new[] { "", "script", "none" };
                args.Add($"-render {modes[RenderModeComboBox.SelectedIndex]}");
            }

            // FPS
            var fps = GetTextBoxValue(FpsTextBox);
            if (!string.IsNullOrWhiteSpace(fps))
                args.Add($"-fps {fps}");

            // Mouse speed
            var mouseSpeed = GetTextBoxValue(MouseSpeedTextBox);
            if (!string.IsNullOrWhiteSpace(mouseSpeed))
                args.Add($"-mouse-speed {mouseSpeed}");

            // World
            if (WorldF2PRadio.IsChecked == true)
                args.Add("-world f2p");
            else if (WorldMembersRadio.IsChecked == true)
                args.Add("-world members");
            else if (WorldSpecificRadio.IsChecked == true)
            {
                var world = GetTextBoxValue(WorldNumberTextBox);
                if (!string.IsNullOrWhiteSpace(world))
                    args.Add($"-world {world}");
            }

            // Proxy
            if (ProxyNicknameRadio.IsChecked == true)
            {
                var proxyName = GetTextBoxValue(ProxyNicknameTextBox);
                if (!string.IsNullOrWhiteSpace(proxyName))
                    args.Add($"-proxy \"{proxyName}\"");
            }
            else if (ProxyManualRadio.IsChecked == true)
            {
                var host = GetTextBoxValue(ProxyHostTextBox);
                if (!string.IsNullOrWhiteSpace(host))
                    args.Add($"-proxyHost {host}");

                var port = GetTextBoxValue(ProxyPortTextBox);
                if (!string.IsNullOrWhiteSpace(port))
                    args.Add($"-proxyPort {port}");

                var user = GetTextBoxValue(ProxyUserTextBox);
                if (!string.IsNullOrWhiteSpace(user))
                    args.Add($"-proxyUser {user}");

                var pass = ProxyPasswordBox.Password;
                if (!string.IsNullOrWhiteSpace(pass))
                    args.Add($"-proxyPass {pass}");
            }

            // Script params (must be last!)
            var scriptParams = GetTextBoxValue(ScriptParamsTextBox);
            if (!string.IsNullOrWhiteSpace(scriptParams))
                args.Add($"-params {scriptParams}");

            GeneratedCommandTextBlock.Text = args.Any()
                ? string.Join(" ", args)
                : "Configure settings above to generate command...";
        }

        private void LoadPresets()
        {
            if (File.Exists(_presetsPath))
            {
                try
                {
                    _presets = JsonConvert.DeserializeObject<Dictionary<string, CLIPreset>>(File.ReadAllText(_presetsPath))
                                ?? new Dictionary<string, CLIPreset>();
                }
                catch
                {
                    _presets = new Dictionary<string, CLIPreset>();
                }
            }

            PresetListBox.ItemsSource = _presets.Keys.ToList();
        }

        private void SavePresets()
        {
            File.WriteAllText(_presetsPath, JsonConvert.SerializeObject(_presets, Formatting.Indented));
        }

        private void NewPreset_Click(object sender, RoutedEventArgs e)
        {
            ClearForm();
            _currentPresetName = null;
            PresetNameTextBox.Focus();
        }

        private void ClearForm()
        {
            PresetNameTextBox.Clear();

            // Reset all controls to defaults
            UseNicknameRadio.IsChecked = true;
            WorldAnyRadio.IsChecked = true;
            NoProxyRadio.IsChecked = true;

            CovertModeCheckBox.IsChecked = false;
            FreshStartCheckBox.IsChecked = false;
            MinimizedCheckBox.IsChecked = false;

            LayoutComboBox.SelectedIndex = 0;
            RenderModeComboBox.SelectedIndex = 0;

            // Re-setup placeholders
            SetupPlaceholders();
            AccountPasswordBox.Clear();
            ProxyPasswordBox.Clear();
        }

        private void DeletePreset_Click(object sender, RoutedEventArgs e)
        {
            if (PresetListBox.SelectedItem == null)
            {
                MessageBox.Show("Please select a preset to delete.", "Info", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            var presetName = PresetListBox.SelectedItem.ToString()!;
            if (MessageBox.Show($"Delete preset '{presetName}'?", "Confirm", MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.Yes)
            {
                _presets.Remove(presetName);
                SavePresets();
                LoadPresets();
                ClearForm();
            }
        }

        private void PresetListBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (PresetListBox.SelectedItem == null) return;

            var presetName = PresetListBox.SelectedItem.ToString()!;
            if (_presets.TryGetValue(presetName, out var preset))
            {
                _currentPresetName = presetName;
                PresetNameTextBox.Text = presetName;

                // TODO: Parse the arguments string and populate the form
                // For now, just show the raw command
                GeneratedCommandTextBlock.Text = preset.Arguments;
            }
        }

        private void SavePreset_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(PresetNameTextBox.Text))
            {
                MessageBox.Show("Please enter a preset name.", "Error", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            var preset = new CLIPreset
            {
                Name = PresetNameTextBox.Text,
                Arguments = GeneratedCommandTextBlock.Text
            };

            _presets[preset.Name] = preset;
            SavePresets();
            LoadPresets();

            MessageBox.Show($"Preset '{preset.Name}' saved!", "Success", MessageBoxButton.OK, MessageBoxImage.Information);
        }

        private void CopyCommand_Click(object sender, RoutedEventArgs e)
        {
            if (!string.IsNullOrWhiteSpace(GeneratedCommandTextBlock.Text) &&
                GeneratedCommandTextBlock.Text != "Configure settings above to generate command...")
            {
                Clipboard.SetText(GeneratedCommandTextBlock.Text);
                MessageBox.Show("Command copied to clipboard!", "Success", MessageBoxButton.OK, MessageBoxImage.Information);
            }
        }
    }
}
