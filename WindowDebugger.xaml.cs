using System;
using System.Text;
using System.Windows;

namespace DreambotManager
{
    public partial class WindowDebugger : Window
    {
        public WindowDebugger(int processId)
        {
            InitializeComponent();
            LoadWindowInfo(processId);
        }

        private void LoadWindowInfo(int processId)
        {
            var sb = new StringBuilder();
            sb.AppendLine($"Process ID: {processId}\n");
            sb.AppendLine("All visible windows for this process:\n");

            Win32Helper.EnumWindows((hWnd, lParam) =>
            {
                Win32Helper.GetWindowThreadProcessId(hWnd, out uint pid);

                if (pid == processId)
                {
                    string title = Win32Helper.GetWindowTitle(hWnd);
                    bool visible = Win32Helper.IsWindowVisible(hWnd);

                    sb.AppendLine($"Handle: {hWnd}");
                    sb.AppendLine($"  Title: '{title}'");
                    sb.AppendLine($"  Visible: {visible}");
                    sb.AppendLine();
                }

                return true;
            }, IntPtr.Zero);

            WindowListTextBox.Text = sb.ToString();
        }

        private void Copy_Click(object sender, RoutedEventArgs e)
        {
            if (!string.IsNullOrWhiteSpace(WindowListTextBox.Text))
            {
                Clipboard.SetText(WindowListTextBox.Text);
                MessageBox.Show("Copied to clipboard!", "Success", MessageBoxButton.OK, MessageBoxImage.Information);
            }
        }

        private void Close_Click(object sender, RoutedEventArgs e)
        {
            Close();
        }
    }
}
