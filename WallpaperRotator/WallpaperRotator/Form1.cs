using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Runtime.InteropServices;
using System.Text.Json;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace WallpaperRotator
{
    public partial class Form1 : Form
    {
        [DllImport("user32.dll", CharSet = CharSet.Auto)]
        private static extern int SystemParametersInfo(int uAction, int uParam, string lpvParam, int fuWinIni);

        private const int SPI_SETDESKWALLPAPER = 20;
        private const int SPIF_UPDATEINIFILE = 0x01;
        private const int SPIF_SENDWININICHANGE = 0x02;

        private Button btnFetchToday;
        private Button btnFetchNew;
        private ListBox lstLog;
        private Label lblStatus;
        private Label lblTitle;
        private Label lblArtist;
        private Label lblDate;
        private PictureBox picPreview;
        private CheckBox chkAutoStart;
        private System.Windows.Forms.Timer dailyTimer;
        private System.Windows.Forms.Timer scheduledTimer;
        private NotifyIcon trayIcon;
        private Label lblNextUpdate;

        private static readonly HttpClient httpClient = new HttpClient();
        private string appDataPath;
        private string cacheFilePath;
        private string wallpaperFolderPath;
        private TextBox txtDescription;
        private const int SCHEDULED_HOUR = 10; // 10:00 AM
        private const int SCHEDULED_MINUTE = 0;

        public Form1()
        {
            InitializeComponent();
            InitializeCustomComponents();
            SetupTrayIcon();
            InitializePaths();
            SetupScheduledTimer();
            CheckAndSetDailyWallpaper();
        }

        private void InitializePaths()
        {
            appDataPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "MetWallpaper");
            cacheFilePath = Path.Combine(appDataPath, "lastFetch.json");
            wallpaperFolderPath = Path.Combine(appDataPath, "Wallpapers");

            if (!Directory.Exists(appDataPath))
                Directory.CreateDirectory(appDataPath);
            if (!Directory.Exists(wallpaperFolderPath))
                Directory.CreateDirectory(wallpaperFolderPath);
        }

        private void InitializeCustomComponents()
        {
            this.Text = "Met Museum Daily Wallpaper";
            this.Size = new Size(700, 750);
            this.StartPosition = FormStartPosition.CenterScreen;
            this.FormBorderStyle = FormBorderStyle.FixedSingle;
            this.MaximizeBox = false;

            // Title
            Label lblMain = new Label();
            lblMain.Text = "Metropolitan Museum of Art - Daily Wallpaper";
            lblMain.Location = new Point(20, 20);
            lblMain.Size = new Size(650, 25);
            lblMain.Font = new Font("Segoe UI", 14, FontStyle.Bold);
            lblMain.ForeColor = Color.FromArgb(68, 68, 68);
            this.Controls.Add(lblMain);

            // Preview
            picPreview = new PictureBox();
            picPreview.Location = new Point(20, 60);
            picPreview.Size = new Size(650, 200);
            picPreview.SizeMode = PictureBoxSizeMode.Zoom;
            picPreview.BorderStyle = BorderStyle.FixedSingle;
            this.Controls.Add(picPreview);

            // Artwork Info
            lblTitle = new Label();
            lblTitle.Text = "Title: Not loaded yet";
            lblTitle.Location = new Point(20, 275);
            lblTitle.Size = new Size(650, 25);
            lblTitle.Font = new Font("Segoe UI", 10, FontStyle.Bold);
            this.Controls.Add(lblTitle);

            lblArtist = new Label();
            lblArtist.Text = "Artist: -";
            lblArtist.Location = new Point(20, 305);
            lblArtist.Size = new Size(650, 20);
            this.Controls.Add(lblArtist);

            lblDate = new Label();
            lblDate.Text = "Date: -";
            lblDate.Location = new Point(20, 330);
            lblDate.Size = new Size(650, 20);
            this.Controls.Add(lblDate);

            // Next Update Info
            lblNextUpdate = new Label();
            lblNextUpdate.Text = "Next update: -";
            lblNextUpdate.Location = new Point(20, 355);
            lblNextUpdate.Size = new Size(650, 20);
            lblNextUpdate.Font = new Font("Segoe UI", 9, FontStyle.Italic);
            lblNextUpdate.ForeColor = Color.Gray;
            this.Controls.Add(lblNextUpdate);

            // Description/History
            Label lblDescTitle = new Label();
            lblDescTitle.Text = "About this Painting:";
            lblDescTitle.Location = new Point(20, 385);
            lblDescTitle.Size = new Size(200, 20);
            lblDescTitle.Font = new Font("Segoe UI", 9, FontStyle.Bold);
            this.Controls.Add(lblDescTitle);

            txtDescription = new TextBox();
            txtDescription.Location = new Point(20, 410);
            txtDescription.Size = new Size(650, 80);
            txtDescription.Multiline = true;
            txtDescription.ScrollBars = ScrollBars.Vertical;
            txtDescription.ReadOnly = true;
            txtDescription.Text = "Description will appear here after fetching a painting...";
            txtDescription.BackColor = Color.FromArgb(250, 250, 250);
            this.Controls.Add(txtDescription);

            // Control Buttons
            btnFetchToday = new Button();
            btnFetchToday.Text = "Set Today's Painting";
            btnFetchToday.Location = new Point(20, 505);
            btnFetchToday.Size = new Size(200, 40);
            btnFetchToday.BackColor = Color.FromArgb(33, 150, 243);
            btnFetchToday.ForeColor = Color.White;
            btnFetchToday.FlatStyle = FlatStyle.Flat;
            btnFetchToday.Font = new Font("Segoe UI", 10, FontStyle.Bold);
            btnFetchToday.Click += BtnFetchToday_Click;
            this.Controls.Add(btnFetchToday);

            btnFetchNew = new Button();
            btnFetchNew.Text = "Get New Random";
            btnFetchNew.Location = new Point(230, 505);
            btnFetchNew.Size = new Size(200, 40);
            btnFetchNew.BackColor = Color.FromArgb(76, 175, 80);
            btnFetchNew.ForeColor = Color.White;
            btnFetchNew.FlatStyle = FlatStyle.Flat;
            btnFetchNew.Font = new Font("Segoe UI", 10, FontStyle.Bold);
            btnFetchNew.Click += BtnFetchNew_Click;
            this.Controls.Add(btnFetchNew);

            // Auto-start checkbox
            chkAutoStart = new CheckBox();
            chkAutoStart.Text = "Auto-start with Windows";
            chkAutoStart.Location = new Point(450, 515);
            chkAutoStart.Size = new Size(200, 25);
            chkAutoStart.Checked = IsInStartup();
            chkAutoStart.CheckedChanged += ChkAutoStart_CheckedChanged;
            this.Controls.Add(chkAutoStart);

            // Status
            lblStatus = new Label();
            lblStatus.Text = "Status: Ready";
            lblStatus.Location = new Point(20, 560);
            lblStatus.Size = new Size(650, 20);
            lblStatus.Font = new Font("Segoe UI", 9, FontStyle.Bold);
            this.Controls.Add(lblStatus);

            // Log
            Label lblLog = new Label();
            lblLog.Text = "Activity Log:";
            lblLog.Location = new Point(20, 590);
            lblLog.Size = new Size(100, 20);
            this.Controls.Add(lblLog);

            lstLog = new ListBox();
            lstLog.Location = new Point(20, 615);
            lstLog.Size = new Size(650, 100);
            this.Controls.Add(lstLog);

            // Daily Timer - check every hour if a new day has started
            dailyTimer = new System.Windows.Forms.Timer();
            dailyTimer.Interval = 3600000; // 1 hour
            dailyTimer.Tick += DailyTimer_Tick;
            dailyTimer.Start();

            this.FormClosing += MainForm_FormClosing;
        }

        private void SetupScheduledTimer()
        {
            // Timer to check every minute if it's time for scheduled update
            scheduledTimer = new System.Windows.Forms.Timer();
            scheduledTimer.Interval = 60000; // 1 minute
            scheduledTimer.Tick += ScheduledTimer_Tick;
            scheduledTimer.Start();

            UpdateNextUpdateLabel();
        }

        private void UpdateNextUpdateLabel()
        {
            DateTime now = DateTime.Now;
            DateTime nextUpdate = new DateTime(now.Year, now.Month, now.Day, SCHEDULED_HOUR, SCHEDULED_MINUTE, 0);

            if (now >= nextUpdate)
            {
                // If we've passed today's scheduled time, show tomorrow's
                nextUpdate = nextUpdate.AddDays(1);
            }

            lblNextUpdate.Text = $"Next scheduled update: {nextUpdate:MMM dd, yyyy} at {SCHEDULED_HOUR:D2}:{SCHEDULED_MINUTE:D2} AM";
        }

        private async void ScheduledTimer_Tick(object sender, EventArgs e)
        {
            DateTime now = DateTime.Now;

            // Check if it's the scheduled time (10:00 AM)
            if (now.Hour == SCHEDULED_HOUR && now.Minute == SCHEDULED_MINUTE)
            {
                if (ShouldFetchToday())
                {
                    AddLog($"Scheduled time reached ({SCHEDULED_HOUR:D2}:{SCHEDULED_MINUTE:D2} AM) - fetching painting...");

                    if (await CheckInternetConnection())
                    {
                        await FetchAndSetWallpaper(false);
                        UpdateNextUpdateLabel();
                    }
                    else
                    {
                        AddLog("No internet connection - will retry later");
                        lblStatus.Text = "Status: No internet connection";
                        lblStatus.ForeColor = Color.Orange;
                    }
                }
            }
        }

        private async Task<bool> CheckInternetConnection()
        {
            try
            {
                AddLog("Checking internet connection...");

                // Try to reach Google's DNS
                using (var client = new System.Net.NetworkInformation.Ping())
                {
                    var reply = await Task.Run(() => client.Send("8.8.8.8", 3000));

                    if (reply.Status == System.Net.NetworkInformation.IPStatus.Success)
                    {
                        AddLog("? Internet connection confirmed");
                        return true;
                    }
                }

                AddLog("? No internet connection detected");
                return false;
            }
            catch (Exception ex)
            {
                AddLog($"? Internet check failed: {ex.Message}");
                return false;
            }
        }

        private void SetupTrayIcon()
        {
            trayIcon = new NotifyIcon();
            trayIcon.Text = "Met Museum Wallpaper";
            trayIcon.Icon = SystemIcons.Application;
            trayIcon.Visible = false;
            trayIcon.DoubleClick += TrayIcon_DoubleClick;

            ContextMenuStrip trayMenu = new ContextMenuStrip();
            trayMenu.Items.Add("Fetch Today's Painting", null, (s, e) => FetchAndSetWallpaper(false));
            trayMenu.Items.Add("Show", null, (s, e) => { this.Show(); this.WindowState = FormWindowState.Normal; });
            trayMenu.Items.Add("Exit", null, (s, e) => Application.Exit());
            trayIcon.ContextMenuStrip = trayMenu;
        }

        private async void CheckAndSetDailyWallpaper()
        {
            if (ShouldFetchToday())
            {
                DateTime now = DateTime.Now;
                DateTime scheduledTime = new DateTime(now.Year, now.Month, now.Day, SCHEDULED_HOUR, SCHEDULED_MINUTE, 0);

                // Only auto-fetch if we're past the scheduled time or it's the first run
                if (now >= scheduledTime || !File.Exists(cacheFilePath))
                {
                    AddLog("Checking for today's painting...");

                    if (await CheckInternetConnection())
                    {
                        await FetchAndSetWallpaper(false);
                    }
                    else
                    {
                        AddLog("No internet connection - will try again at scheduled time");
                        lblStatus.Text = "Status: Waiting for internet connection";
                        lblStatus.ForeColor = Color.Orange;
                    }
                }
                else
                {
                    AddLog($"Waiting for scheduled time ({SCHEDULED_HOUR:D2}:{SCHEDULED_MINUTE:D2} AM)");
                    UpdateNextUpdateLabel();
                }
            }
            else
            {
                AddLog("Already fetched today's painting");
                LoadCachedInfo();
                UpdateNextUpdateLabel();
            }
        }

        private bool ShouldFetchToday()
        {
            if (!File.Exists(cacheFilePath))
                return true;

            try
            {
                string json = File.ReadAllText(cacheFilePath);
                var cache = JsonSerializer.Deserialize<CacheData>(json);
                return cache.LastFetchDate.Date != DateTime.Now.Date;
            }
            catch
            {
                return true;
            }
        }

        private async void BtnFetchToday_Click(object sender, EventArgs e)
        {
            if (!await CheckInternetConnection())
            {
                MessageBox.Show("No internet connection detected. Please check your connection and try again.",
                    "No Internet", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            await FetchAndSetWallpaper(false);
            UpdateNextUpdateLabel();
        }

        private async void BtnFetchNew_Click(object sender, EventArgs e)
        {
            if (!await CheckInternetConnection())
            {
                MessageBox.Show("No internet connection detected. Please check your connection and try again.",
                    "No Internet", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            await FetchAndSetWallpaper(true);
        }

        private async void DailyTimer_Tick(object sender, EventArgs e)
        {
            // This is a backup check - main scheduling is done by scheduledTimer
            if (ShouldFetchToday())
            {
                DateTime now = DateTime.Now;
                if (now.Hour >= SCHEDULED_HOUR)
                {
                    AddLog("Daily check - fetching today's painting");

                    if (await CheckInternetConnection())
                    {
                        await FetchAndSetWallpaper(false);
                        UpdateNextUpdateLabel();
                    }
                }
            }
        }

        private async Task FetchAndSetWallpaper(bool forceNew)
        {
            btnFetchToday.Enabled = false;
            btnFetchNew.Enabled = false;
            lblStatus.Text = "Status: Fetching painting from Met Museum...";
            lblStatus.ForeColor = Color.Orange;
            AddLog("Connecting to Met Museum API...");

            try
            {
                // Step 1: Get paintings only using search endpoint
                AddLog("Retrieving random painting from Met collection...");

                // Search for paintings specifically
                var searchResponse = await httpClient.GetStringAsync("https://collectionapi.metmuseum.org/public/collection/v1/search?hasImages=true&q=painting&medium=Paintings");
                var searchData = JsonSerializer.Deserialize<ObjectsResponse>(searchResponse);

                if (searchData.objectIDs == null || searchData.objectIDs.Length == 0)
                {
                    throw new Exception("No paintings found in the Met collection");
                }

                AddLog($"Found {searchData.total} paintings with images");

                // Filter for paintings with images - try multiple times
                ArtworkDetail artwork = null;
                int attempts = 0;
                int maxAttempts = 30;

                while (artwork == null && attempts < maxAttempts)
                {
                    Random random = new Random(DateTime.Now.Millisecond + attempts);
                    int randomIndex = random.Next(0, Math.Min(searchData.objectIDs.Length, 1000)); // Use first 1000 for faster results
                    int objectId = searchData.objectIDs[randomIndex];

                    AddLog($"Fetching details for painting ID: {objectId}...");

                    try
                    {
                        var detailResponse = await httpClient.GetStringAsync($"https://collectionapi.metmuseum.org/public/collection/v1/objects/{objectId}");
                        var detail = JsonSerializer.Deserialize<ArtworkDetail>(detailResponse);

                        // Verify it's actually a painting with an image
                        bool isPainting = detail.objectName?.ToLower().Contains("painting") == true ||
                                        detail.medium?.ToLower().Contains("paint") == true ||
                                        detail.classification?.ToLower().Contains("painting") == true;

                        if (!string.IsNullOrEmpty(detail.primaryImage) && detail.isPublicDomain && isPainting)
                        {
                            artwork = detail;
                            AddLog($"? Found suitable painting: {detail.title}");
                        }
                        else
                        {
                            string reason = string.IsNullOrEmpty(detail.primaryImage) ? "no image" :
                                          !detail.isPublicDomain ? "not public domain" :
                                          !isPainting ? "not a painting" : "unknown";
                            AddLog($"? Artwork not suitable ({reason})");
                        }
                    }
                    catch (Exception ex)
                    {
                        AddLog($"? Error fetching object {objectId}: {ex.Message}");
                    }

                    attempts++;
                    await Task.Delay(200); // Be nice to the API
                }

                if (artwork == null)
                {
                    throw new Exception("Could not find a suitable painting after multiple attempts");
                }

                // Step 2: Download the image
                AddLog($"Downloading image: {artwork.primaryImage}");
                byte[] imageBytes = await httpClient.GetByteArrayAsync(artwork.primaryImage);

                using (MemoryStream ms = new MemoryStream(imageBytes))
                using (Image originalImage = Image.FromStream(ms))
                {
                    // Step 3: Create wallpaper with painting info
                    AddLog("Creating wallpaper with painting information...");
                    string wallpaperPath = Path.Combine(wallpaperFolderPath, $"wallpaper_{DateTime.Now:yyyyMMdd}.jpg");

                    Image wallpaper = CreateWallpaperWithInfo(originalImage, artwork);
                    wallpaper.Save(wallpaperPath, ImageFormat.Jpeg);
                    wallpaper.Dispose();

                    // Step 4: Set as wallpaper
                    AddLog("Setting as desktop wallpaper...");
                    SystemParametersInfo(SPI_SETDESKWALLPAPER, 0, wallpaperPath, SPIF_UPDATEINIFILE | SPIF_SENDWININICHANGE);

                    // Step 5: Fetch description and history using web search
                    AddLog("Fetching painting description and history...");
                    string description = await FetchPaintingDescription(artwork);

                    // Step 6: Update cache
                    var cacheData = new CacheData
                    {
                        LastFetchDate = DateTime.Now,
                        ObjectId = artwork.objectID,
                        Title = artwork.title,
                        Artist = artwork.artistDisplayName,
                        Date = artwork.objectDate,
                        Medium = artwork.medium,
                        WallpaperPath = wallpaperPath,
                        Description = description
                    };
                    File.WriteAllText(cacheFilePath, JsonSerializer.Serialize(cacheData));

                    // Update UI
                    UpdateUI(artwork, wallpaperPath, description);

                    lblStatus.Text = $"Status: Success! Wallpaper set at {DateTime.Now:HH:mm:ss}";
                    lblStatus.ForeColor = Color.Green;
                    AddLog("? Wallpaper successfully set!");
                    UpdateNextUpdateLabel();

                    ShowEnhancedBalloonTip(artwork, description);
                }
            }
            catch (Exception ex)
            {
                lblStatus.Text = "Status: Error occurred";
                lblStatus.ForeColor = Color.Red;
                AddLog($"? Error: {ex.Message}");
                MessageBox.Show($"Failed to fetch painting: {ex.Message}", "Error",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                btnFetchToday.Enabled = true;
                btnFetchNew.Enabled = true;
            }
        }

        private Image CreateWallpaperWithInfo(Image originalImage, ArtworkDetail artwork)
        {
            // Get screen resolution
            int screenWidth = Screen.PrimaryScreen.Bounds.Width;
            int screenHeight = Screen.PrimaryScreen.Bounds.Height;

            // Create a bitmap with screen dimensions
            Bitmap wallpaper = new Bitmap(screenWidth, screenHeight);

            using (Graphics g = Graphics.FromImage(wallpaper))
            {
                g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                g.SmoothingMode = SmoothingMode.HighQuality;
                g.TextRenderingHint = TextRenderingHint.AntiAlias;
                g.CompositingQuality = CompositingQuality.HighQuality;

                // Fill background with dark color
                g.Clear(Color.FromArgb(20, 20, 20));

                // Calculate image dimensions to fit screen while maintaining aspect ratio
                float imageRatio = (float)originalImage.Width / originalImage.Height;
                float screenRatio = (float)screenWidth / screenHeight;

                int drawWidth, drawHeight, drawX, drawY;

                if (imageRatio > screenRatio)
                {
                    // Image is wider than screen
                    drawWidth = screenWidth;
                    drawHeight = (int)(screenWidth / imageRatio);
                    drawX = 0;
                    drawY = (screenHeight - drawHeight) / 2;
                }
                else
                {
                    // Image is taller than screen
                    drawHeight = screenHeight;
                    drawWidth = (int)(screenHeight * imageRatio);
                    drawX = (screenWidth - drawWidth) / 2;
                    drawY = 0;
                }

                // Draw the painting
                g.DrawImage(originalImage, drawX, drawY, drawWidth, drawHeight);

                // Create semi-transparent panel for text
                int panelWidth = 500;
                int panelHeight = 180;
                int panelX = screenWidth - panelWidth - 40;
                int panelY = screenHeight - panelHeight - 40;

                using (SolidBrush panelBrush = new SolidBrush(Color.FromArgb(200, 0, 0, 0)))
                {
                    g.FillRoundedRectangle(panelBrush, panelX, panelY, panelWidth, panelHeight, 15);
                }

                // Draw painting information
                int textX = panelX + 20;
                int textY = panelY + 15;

                using (Font titleFont = new Font("Segoe UI", 16, FontStyle.Bold))
                using (Font regularFont = new Font("Segoe UI", 11))
                using (Font smallFont = new Font("Segoe UI", 9, FontStyle.Italic))
                using (SolidBrush textBrush = new SolidBrush(Color.White))
                {
                    // Title
                    string title = TruncateText(artwork.title ?? "Untitled", 50);
                    g.DrawString(title, titleFont, textBrush, textX, textY);
                    textY += 35;

                    // Artist
                    string artist = artwork.artistDisplayName ?? "Unknown Artist";
                    g.DrawString($"Artist: {TruncateText(artist, 45)}", regularFont, textBrush, textX, textY);
                    textY += 28;

                    // Date
                    string date = artwork.objectDate ?? "Date unknown";
                    g.DrawString($"Date: {TruncateText(date, 45)}", regularFont, textBrush, textX, textY);
                    textY += 28;

                    // Medium
                    if (!string.IsNullOrEmpty(artwork.medium))
                    {
                        g.DrawString($"Medium: {TruncateText(artwork.medium, 45)}", regularFont, textBrush, textX, textY);
                        textY += 28;
                    }

                    // Department
                    if (!string.IsNullOrEmpty(artwork.department))
                    {
                        g.DrawString(TruncateText(artwork.department, 50), smallFont, textBrush, textX, textY);
                        textY += 25;
                    }

                    // Met Museum credit
                    g.DrawString("The Metropolitan Museum of Art", smallFont, textBrush, textX, panelY + panelHeight - 30);
                }
            }

            return wallpaper;
        }

        private async Task<string> FetchPaintingDescription(ArtworkDetail artwork)
        {
            try
            {
                string searchQuery = $"{artwork.title} {artwork.artistDisplayName} painting history description";
                AddLog($"Searching for: {searchQuery}");

                // Use a simple web search to find information about the painting
                string apiUrl = $"https://en.wikipedia.org/api/rest_v1/page/summary/{Uri.EscapeDataString(artwork.title)}";

                try
                {
                    var response = await httpClient.GetStringAsync(apiUrl);
                    var wikiData = JsonSerializer.Deserialize<WikipediaResponse>(response);

                    if (!string.IsNullOrEmpty(wikiData.extract))
                    {
                        AddLog("? Found Wikipedia description");
                        return wikiData.extract;
                    }
                }
                catch
                {
                    AddLog("Wikipedia lookup failed, using Met Museum data");
                }

                // Fallback: Use Met Museum's own description or create a basic one
                string description = "";

                if (!string.IsNullOrEmpty(artwork.title))
                    description += $"Title: {artwork.title}. ";

                if (!string.IsNullOrEmpty(artwork.artistDisplayName))
                    description += $"Created by {artwork.artistDisplayName}";

                if (!string.IsNullOrEmpty(artwork.objectDate))
                    description += $" in {artwork.objectDate}. ";

                if (!string.IsNullOrEmpty(artwork.medium))
                    description += $"Medium: {artwork.medium}. ";

                if (!string.IsNullOrEmpty(artwork.department))
                    description += $"Part of the {artwork.department} collection at The Metropolitan Museum of Art.";

                return string.IsNullOrEmpty(description)
                    ? "A beautiful painting from The Metropolitan Museum of Art collection."
                    : description;
            }
            catch (Exception ex)
            {
                AddLog($"Error fetching description: {ex.Message}");
                return $"A painting by {artwork.artistDisplayName ?? "an unknown artist"} from The Metropolitan Museum of Art.";
            }
        }

        private void ShowEnhancedBalloonTip(ArtworkDetail artwork, string description)
        {
            // Create a more informative balloon tip
            string title = "New Painting Set! ??";
            string shortDesc = description.Length > 100 ? description.Substring(0, 100) + "..." : description;
            string message = $"{artwork.title}\nBy: {artwork.artistDisplayName ?? "Unknown"}\n\n{shortDesc}\n\nClick to view full details in the app!";

            // Show balloon tip
            trayIcon.BalloonTipTitle = title;
            trayIcon.BalloonTipText = message;
            trayIcon.BalloonTipIcon = ToolTipIcon.Info;
            trayIcon.ShowBalloonTip(10000); // Show for 10 seconds

            AddLog("? Notification displayed with painting details");
        }

        private string TruncateText(string text, int maxLength)
        {
            if (string.IsNullOrEmpty(text))
                return text;
            return text.Length > maxLength ? text.Substring(0, maxLength) + "..." : text;
        }

        private void LoadCachedInfo()
        {
            try
            {
                if (File.Exists(cacheFilePath))
                {
                    string json = File.ReadAllText(cacheFilePath);
                    var cache = JsonSerializer.Deserialize<CacheData>(json);

                    lblTitle.Text = $"Title: {cache.Title}";
                    lblArtist.Text = $"Artist: {cache.Artist ?? "Unknown"}";
                    lblDate.Text = $"Date: {cache.Date ?? "Unknown"}";

                    if (File.Exists(cache.WallpaperPath))
                    {
                        using (var fs = new FileStream(cache.WallpaperPath, FileMode.Open, FileAccess.Read))
                        {
                            picPreview.Image = Image.FromStream(fs);
                        }
                    }

                    lblStatus.Text = $"Status: Last updated {cache.LastFetchDate:MMM dd, yyyy HH:mm}";
                    lblStatus.ForeColor = Color.Green;
                    UpdateNextUpdateLabel();

                    if (!string.IsNullOrEmpty(cache.Description))
                    {
                        txtDescription.Text = cache.Description;
                    }
                }
            }
            catch (Exception ex)
            {
                AddLog($"Error loading cached info: {ex.Message}");
            }
        }

        private void UpdateUI(ArtworkDetail artwork, string wallpaperPath, string description)
        {
            lblTitle.Text = $"Title: {artwork.title ?? "Untitled"}";
            lblArtist.Text = $"Artist: {artwork.artistDisplayName ?? "Unknown"}";
            lblDate.Text = $"Date: {artwork.objectDate ?? "Unknown"}";

            try
            {
                if (File.Exists(wallpaperPath))
                {
                    using (var fs = new FileStream(wallpaperPath, FileMode.Open, FileAccess.Read))
                    {
                        picPreview.Image = Image.FromStream(fs);
                    }
                }
            }
            catch { }
        }

        private void AddLog(string message)
        {
            string logEntry = $"[{DateTime.Now:HH:mm:ss}] {message}";
            if (lstLog.InvokeRequired)
            {
                lstLog.Invoke(new Action(() => {
                    lstLog.Items.Insert(0, logEntry);
                    if (lstLog.Items.Count > 100)
                        lstLog.Items.RemoveAt(lstLog.Items.Count - 1);
                }));
            }
            else
            {
                lstLog.Items.Insert(0, logEntry);
                if (lstLog.Items.Count > 100)
                    lstLog.Items.RemoveAt(lstLog.Items.Count - 1);
            }
        }

        private bool IsInStartup()
        {
            string startupPath = Environment.GetFolderPath(Environment.SpecialFolder.Startup);
            string shortcutPath = Path.Combine(startupPath, "MetWallpaper.lnk");
            return File.Exists(shortcutPath);
        }

        private void ChkAutoStart_CheckedChanged(object sender, EventArgs e)
        {
            string startupPath = Environment.GetFolderPath(Environment.SpecialFolder.Startup);
            string shortcutPath = Path.Combine(startupPath, "MetWallpaper.lnk");

            try
            {
                if (chkAutoStart.Checked)
                {
                    // Create shortcut (requires IWshRuntimeLibrary - COM reference)
                    // For simplicity, just inform user
                    MessageBox.Show("To enable auto-start, create a shortcut to this application in:\n" + startupPath,
                        "Auto-start", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
                else
                {
                    if (File.Exists(shortcutPath))
                        File.Delete(shortcutPath);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error setting auto-start: {ex.Message}", "Error",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void MainForm_FormClosing(object sender, FormClosingEventArgs e)
        {
            if (e.CloseReason == CloseReason.UserClosing)
            {
                e.Cancel = true;
                this.Hide();
                trayIcon.Visible = true;
                trayIcon.ShowBalloonTip(2000, "Met Museum Wallpaper",
                    "Application minimized to tray. Daily wallpapers will continue.",
                    ToolTipIcon.Info);
            }
        }

        private void TrayIcon_DoubleClick(object sender, EventArgs e)
        {
            this.Show();
            this.WindowState = FormWindowState.Normal;
            trayIcon.Visible = false;
        }
    }

    // Helper extension for rounded rectangles
    public static class GraphicsExtensions
    {
        public static void FillRoundedRectangle(this Graphics g, Brush brush, int x, int y, int width, int height, int radius)
        {
            using (var path = new GraphicsPath())
            {
                path.AddArc(x, y, radius * 2, radius * 2, 180, 90);
                path.AddArc(x + width - radius * 2, y, radius * 2, radius * 2, 270, 90);
                path.AddArc(x + width - radius * 2, y + height - radius * 2, radius * 2, radius * 2, 0, 90);
                path.AddArc(x, y + height - radius * 2, radius * 2, radius * 2, 90, 90);
                path.CloseAllFigures();
                g.FillPath(brush, path);
            }
        }
    }

    // Data models
    public class ObjectsResponse
    {
        public int total { get; set; }
        public int[] objectIDs { get; set; }
    }

    public class ArtworkDetail
    {
        public int objectID { get; set; }
        public bool isPublicDomain { get; set; }
        public string primaryImage { get; set; }
        public string title { get; set; }
        public string artistDisplayName { get; set; }
        public string objectDate { get; set; }
        public string medium { get; set; }
        public string department { get; set; }
        public string objectName { get; set; }
        public string classification { get; set; }
    }

    public class CacheData
    {
        public DateTime LastFetchDate { get; set; }
        public int ObjectId { get; set; }
        public string Title { get; set; }
        public string Artist { get; set; }
        public string Date { get; set; }
        public string Medium { get; set; }
        public string WallpaperPath { get; set; }
        public string Description { get; internal set; }
    }

    public class WikipediaResponse
    {
        public string type { get; set; }
        public string title { get; set; }
        public string displaytitle { get; set; }
        public string extract { get; set; }
        // You can add more properties if you need them from the Wikipedia API response
    }
}