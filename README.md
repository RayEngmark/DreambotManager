# Dreambot Manager

A professional Windows desktop application for managing multiple Dreambot clients with automatic layout, profile management, and resource monitoring.

## Features

- **Multi-Client Management**: Launch and organize multiple Dreambot clients in a clean grid layout
- **Profile System**: Save and load client configurations (accounts, scripts, layout preferences)
- **Automatic Login**: Uses Dreambot CLI arguments to auto-login with saved credentials
- **Auto-Script Launch**: Automatically start specified scripts when clients launch
- **Resource Monitoring**: Real-time CPU and memory usage tracking for each client
- **Flexible Grid Layouts**: Choose 1-4 columns for organizing your clients
- **Dark Theme UI**: Professional dark interface optimized for long sessions

## Requirements

- Windows 10/11
- .NET 6.0 Runtime or SDK
- Java Runtime Environment (for Dreambot)
- Dreambot JAR file

## Installation

### Option 1: Install .NET SDK (Recommended for Development)

1. Download and install [.NET 6.0 SDK](https://dotnet.microsoft.com/download/dotnet/6.0)
2. Open Command Prompt or PowerShell
3. Navigate to the DreambotManager folder
4. Run: `dotnet build`
5. Run: `dotnet run`

### Option 2: Install .NET Runtime (For End Users)

1. Download and install [.NET 6.0 Desktop Runtime](https://dotnet.microsoft.com/download/dotnet/6.0)
2. Open the DreambotManager folder in Visual Studio 2022
3. Press F5 to build and run

### Option 3: Build Executable

```bash
cd DreambotManager
dotnet publish -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true
```

The executable will be in: `bin\Release\net6.0-windows\win-x64\publish\DreambotManager.exe`

## Usage

### First Time Setup

1. Launch the application
2. Click the "..." button next to "Dreambot JAR Path"
3. Browse to your Dreambot JAR file and select it
4. The path will be saved for future sessions

### Adding Clients

1. Enter account username (optional)
2. Enter password (optional)
3. Enter script name to auto-start (optional)
4. Click "Add Client"
5. The client will launch with the specified parameters

### Managing Profiles

**Save a Profile:**
1. Add clients with your desired configuration
2. Click "Save Current Profile"
3. Enter a profile name
4. Click Save

**Load a Profile:**
1. Select a profile from the dropdown
2. Click "Load Profile"
3. All clients will launch automatically with saved settings

**Delete a Profile:**
1. Select a profile from the dropdown
2. Click "Delete Profile"

### Resource Monitoring

- Click "Show Resources" to open the resource monitor
- View CPU usage, memory consumption, uptime, and status for each client
- Click "Refresh" to update the statistics

### Grid Layout

- Use the "Grid Columns" dropdown to change layout (1-4 columns)
- Layout automatically adjusts when adding/removing clients
- Layout preference is saved with profiles

## Dreambot CLI Arguments

The application uses the following Dreambot command-line arguments:

```
java -jar dreambot.jar -username "YourUsername" -password "YourPassword" -script "ScriptName"
```

**Note**: Ensure your Dreambot version supports these CLI arguments. Check Dreambot documentation for available parameters.

## Troubleshooting

### "Dreambot JAR file not found"
- Verify the path to your Dreambot JAR is correct
- Make sure the file hasn't been moved or deleted

### Clients not launching
- Ensure Java is installed and accessible from PATH
- Try running `java -version` in Command Prompt to verify
- Check if Dreambot JAR path is correct

### Window embedding not working
- Window embedding requires additional Win32 API implementation
- Current version shows placeholder where client windows would embed
- Clients launch as separate windows that can be manually arranged

### Profile not saving
- Ensure the application has write permissions in its directory
- Check if profiles.json file exists and is not corrupted

## File Structure

```
DreambotManager/
├── DreambotManager.csproj          # Project file
├── App.xaml                         # Application resources
├── App.xaml.cs                      # Application code-behind
├── MainWindow.xaml                  # Main UI layout
├── MainWindow.xaml.cs               # Main window logic
├── ProfileNameDialog.xaml           # Profile save dialog UI
├── ProfileNameDialog.xaml.cs        # Profile save dialog logic
├── ResourceMonitorWindow.xaml       # Resource monitor UI
├── ResourceMonitorWindow.xaml.cs    # Resource monitor logic
├── settings.json                    # Saved settings (auto-generated)
├── profiles.json                    # Saved profiles (auto-generated)
└── README.md                        # This file
```

## Future Enhancements

- True window embedding using Win32 SetParent API
- Live script switching without restarting clients
- Export/import profiles
- Client grouping and tagging
- Network traffic monitoring
- Screenshot capture from clients
- Client restart on crash detection
- Global hotkeys for client control

## Support

For issues or questions:
- Check Dreambot documentation for CLI argument support
- Verify Java and .NET installations
- Ensure all paths are correctly configured

## License

This project is provided as-is for personal use with Dreambot.
