using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Windows;

namespace DreambotManager
{
    public partial class ResourceMonitorWindow : Window
    {
        private List<ClientInstance> _clients;

        public ResourceMonitorWindow(List<ClientInstance> clients)
        {
            InitializeComponent();
            _clients = clients;
            RefreshData();
        }

        private void Refresh_Click(object sender, RoutedEventArgs e)
        {
            RefreshData();
        }

        private void RefreshData()
        {
            var data = new List<ResourceInfo>();

            for (int i = 0; i < _clients.Count; i++)
            {
                var client = _clients[i];
                var info = new ResourceInfo
                {
                    Account = $"Client #{i + 1}",
                    Script = "N/A",
                    Status = "Unknown"
                };

                try
                {
                    if (client.Process != null && !client.Process.HasExited)
                    {
                        client.Process.Refresh();

                        // Get CPU usage (approximate)
                        var startTime = DateTime.Now;
                        var startCpuUsage = client.Process.TotalProcessorTime;
                        System.Threading.Thread.Sleep(100);
                        client.Process.Refresh();
                        var endTime = DateTime.Now;
                        var endCpuUsage = client.Process.TotalProcessorTime;

                        var cpuUsedMs = (endCpuUsage - startCpuUsage).TotalMilliseconds;
                        var totalMsPassed = (endTime - startTime).TotalMilliseconds;
                        var cpuUsageTotal = cpuUsedMs / (Environment.ProcessorCount * totalMsPassed);
                        info.CpuUsage = $"{(cpuUsageTotal * 100):F1}%";

                        // Memory usage
                        var memoryMB = client.Process.WorkingSet64 / 1024.0 / 1024.0;
                        info.MemoryUsage = $"{memoryMB:F1}";

                        // Uptime
                        var uptime = DateTime.Now - client.LaunchTime;
                        info.Uptime = $"{uptime.Hours:D2}:{uptime.Minutes:D2}:{uptime.Seconds:D2}";

                        info.Status = "Running";
                    }
                    else
                    {
                        info.Status = "Stopped";
                        info.CpuUsage = "0%";
                        info.MemoryUsage = "0";
                        info.Uptime = "00:00:00";
                    }
                }
                catch
                {
                    info.Status = "Error";
                    info.CpuUsage = "N/A";
                    info.MemoryUsage = "N/A";
                    info.Uptime = "N/A";
                }

                data.Add(info);
            }

            ResourceDataGrid.ItemsSource = data;
        }
    }

    public class ResourceInfo
    {
        public string Account { get; set; } = "";
        public string Script { get; set; } = "";
        public string CpuUsage { get; set; } = "";
        public string MemoryUsage { get; set; } = "";
        public string Uptime { get; set; } = "";
        public string Status { get; set; } = "";
    }
}
