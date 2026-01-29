# 🎨 Met Museum Daily Wallpaper

[![License: MIT](https://img.shields.io/badge/License-MIT-yellow.svg)](https://opensource.org/licenses/MIT)
[![.NET](https://img.shields.io/badge/.NET-6.0-512BD4)](https://dotnet.microsoft.com/)
[![Windows](https://img.shields.io/badge/Platform-Windows-0078D6)](https://www.microsoft.com/windows)

Transform your desktop into an art gallery with daily masterpieces from The Metropolitan Museum of Art.

![App Screenshot](screenshots/main-window.png)

## ✨ Features

🖼️ **Daily Art Delivery**
- Automatic wallpaper updates every day at 10:00 AM
- Curated paintings only (no sculptures, artifacts, or photos)
- 500,000+ masterpieces from The Met's public domain collection

📚 **Educational Experience**
- Wikipedia-integrated descriptions and historical context
- Artist biographies and artwork details
- Beautiful overlay with painting information

⚡ **Smart & Efficient**
- Internet connectivity verification before API calls
- API called only once per day with smart caching
- Offline mode with cached paintings and descriptions
- Runs silently in system tray

🎨 **Beautiful Design**
- High-quality image rendering for any screen resolution
- Elegant semi-transparent information panel
- Professional typography and layout
- Dark-themed overlay that doesn't interfere with desktop

💡 **User-Friendly**
- One-click installation and setup
- In-app preview of current painting
- Manual refresh for instant new artwork
- Rich notifications with painting details
- Auto-start with Windows option

## 🚀 Getting Started

### Prerequisites

- Windows 10 or later
- .NET 6.0 Runtime or later
- Internet connection (for initial setup and daily updates)

### Installation

1. **Download the latest release**
   - Go to [Releases](https://github.com/yourusername/met-museum-daily-wallpaper/releases)
   - Download `MetMuseumWallpaper-Setup.exe`

2. **Run the installer**
   - Execute the downloaded file
   - Follow the installation wizard

3. **Launch the application**
   - The app will start automatically
   - Configure your preferences
   - Your first painting will be set at 10:00 AM or immediately if after scheduled time

### Building from Source
```bash
# Clone the repository
git clone https://github.com/yourusername/met-museum-daily-wallpaper.git

# Navigate to project directory
cd met-museum-daily-wallpaper

# Restore dependencies
dotnet restore

# Build the project
dotnet build --configuration Release

# Run the application
dotnet run
```

## 📖 How It Works

1. **Scheduled Update**: Every day at 10:00 AM, the app checks for internet connectivity
2. **API Call**: Fetches a random painting from The Met Museum's collection API
3. **Validation**: Ensures the artwork is a painting with a high-quality public domain image
4. **Description Fetch**: Retrieves historical context from Wikipedia
5. **Wallpaper Creation**: Generates a beautiful wallpaper with artwork details overlay
6. **Display**: Sets the wallpaper and shows a notification with painting information
7. **Caching**: Stores the wallpaper and data locally for offline access
```
10:00 AM → Check Internet → Fetch Painting → Get Description → Create Wallpaper → Display
```

## 🎯 Usage

### Main Window
- **Set Today's Painting**: Manually fetch today's scheduled painting
- **Get New Random**: Get a different random painting immediately
- **Preview**: View current wallpaper and full description
- **Activity Log**: Monitor all application activities

### System Tray
- Double-click icon to show/hide main window
- Right-click for quick actions menu
- Runs silently in background

### Customization

Change the scheduled update time in `Form1.cs`:
```csharp
private const int SCHEDULED_HOUR = 10;   // Change to desired hour (0-23)
private const int SCHEDULED_MINUTE = 0;  // Change to desired minute (0-59)
```

## 📸 Screenshots

| Main Window | Wallpaper Example | Notification |
|-------------|-------------------|--------------|
| ![Main](screenshots/main.png) | ![Wallpaper](screenshots/wallpaper.png) | ![Notification](screenshots/notification.png) |

## 🛠️ Tech Stack

- **Framework**: .NET 6.0 Windows Forms
- **Language**: C# 10
- **APIs**: 
  - [Met Museum Collection API](https://metmuseum.github.io/)
  - [Wikipedia REST API](https://en.wikipedia.org/api/rest_v1/)
- **Libraries**:
  - System.Text.Json (JSON parsing)
  - System.Net.Http (API calls)
  - System.Drawing (Image processing)

## 🗺️ Roadmap

- [ ] Multi-monitor support
- [ ] Custom art preference filters (artists, time periods, styles)
- [ ] Collection history and favorites
- [ ] Social sharing features
- [ ] Dark/Light theme for UI
- [ ] Mobile companion app
- [ ] Multiple museum support (Louvre, Rijksmuseum, etc.)
- [ ] Custom scheduling options
- [ ] Export high-resolution wallpapers

## 🤝 Contributing

Contributions are welcome! Please feel free to submit a Pull Request.

1. Fork the repository
2. Create your feature branch (`git checkout -b feature/AmazingFeature`)
3. Commit your changes (`git commit -m 'Add some AmazingFeature'`)
4. Push to the branch (`git push origin feature/AmazingFeature`)
5. Open a Pull Request

## 📝 License

This project is licensed under the MIT License - see the [LICENSE](LICENSE) file for details.

## 🙏 Acknowledgments

- [The Metropolitan Museum of Art](https://www.metmuseum.org/) for their incredible open access collection
- [Wikipedia](https://www.wikipedia.org/) for providing rich historical context
- All the artists whose masterpieces inspire us daily



⭐ If you found this project useful, please consider giving it a star!

Made with ❤️ and ☕
