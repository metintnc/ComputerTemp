# ComputerTemp

Cross-platform hardware temperature & system monitoring application.

## Platforms

| Platform | Folder | Tech Stack |
| :--- | :--- | :--- |
| **Windows** | [`windows/`](windows/) | C# / .NET 8 Windows Forms, LibreHardwareMonitorLib |
| **macOS** | [`macos/`](macos/) | Swift 5.9 / SwiftUI, IOKit (AppleSMC), Swift Charts |

See each folder's documentation (`windows/Temp.sln` or [`macos/README.md`](macos/README.md)) for build and run instructions.

## Windows safety actions

Safety actions are disabled by default, and test mode is enabled by default. Windows safety settings are stored in `%LOCALAPPDATA%\CpuMonitor\settings.json`; the safety temperature is constrained to 85–115 °C and the sustained duration to 5–3600 seconds. Disable test mode only when you have checked the threshold, duration, action, and (for `RunExecutable`) the absolute path to the intended `.exe`. Executable actions do not use shell file associations.
