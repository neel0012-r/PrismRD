using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Shapes;
using Microsoft.Win32;

namespace PrismRD
{
    internal class PackItem
    {
        public string FilePath { get; set; }
        public string Name { get; set; }
        public string Meta { get; set; }
        public string CompatState { get; set; } // READY | MOBILE | UNSUPPORTED | SCAN
        public string CompatDetail { get; set; }
    }

    internal class CatalogItem
    {
        public string Name { get; set; }
        public string Keyword { get; set; }
        public string Tier { get; set; } // VIBRANT | BALANCED | LITE | ULTRA-LITE
        public string Note { get; set; }
        public string Url { get; set; }
        public string DirectUrl { get; set; }
        public string FileName { get; set; }
        public bool Installed { get; set; }
    }

    public class PrismApp
    {
        private const string IOBIT_URL = "https://www.iobit.com/en/iobit-unlocker.php";
        private const string VT_URL = "https://www.virustotal.com/gui/home/upload";

        private string baseDir, mcpacksDir, materialsDir, backupsDir, settingsIni, materialUpdaterExe;
        private string iobitUnlockerExe, mcMaterialsDir, mcVersion = "...";
        private string mcPackageFamily = "Microsoft.MinecraftUWP_8wekyb3d8bbwe";
        private bool isBusy = false;
        private string activePackFile = "";

        private Window win;
        private Border activeBar;
        private Button[] navBtns;
        private UIElement[] pages;
        private TextBlock lblStatus, lblMcSide, lblCompat, lblBkpFiles, lblBkpDate, lblActiveShader, lblModCount, lblUnlStatus, lblCustomUnl;
        private Ellipse dotMcSide;
        private ProgressBar progBar;
        private List<PackItem> allPacks = new List<PackItem>();
        private List<CatalogItem> catalog = new List<CatalogItem>();
        private PackItem selectedPack;
        private TextBox txtSearch;
        private StackPanel packPanel, catalogPanel;
        private Button btnApply, btnRestore, btnUnlBanner, btnToolUnl;
        private CheckBox chkUpdater, chkAutoRestore, chkAutoLaunch;
        private ComboBox cmbTarget;

        private static readonly Brush BrBg = B("#0C0C0E");
        private static readonly Brush BrSide = B("#121215");
        private static readonly Brush BrSurface = B("#18181C");
        private static readonly Brush BrSurfaceHover = B("#202026");
        private static readonly Brush BrActive = B("#24242B");
        private static readonly Brush BrInset = B("#121215");
        private static readonly Brush BrBorder = B("#27272E");
        private static readonly Brush BrBorderStrong = B("#3F3F4A");
        private static readonly Brush BrWhite = B("#F4F4F5");
        private static readonly Brush BrText = B("#ECECF0");
        private static readonly Brush BrSub = B("#9CA0AA");
        private static readonly Brush BrDim = B("#686873");
        private static readonly Brush BrOk = B("#4CC38A");
        private static readonly Brush BrWarn = B("#E5AE4E");
        private static readonly Brush BrErr = B("#E05D5D");
        private static readonly FontFamily UiFont = new FontFamily("Segoe UI Variable Text, Segoe UI");

        private static Brush B(string hex) { return (Brush)new BrushConverter().ConvertFromString(hex); }
        private static string P(string a, string b) { return System.IO.Path.Combine(a, b); }

        public PrismApp()
        {
            baseDir = AppDomain.CurrentDomain.BaseDirectory.TrimEnd('\\');
            mcpacksDir = P(baseDir, "MCPACKS");
            materialsDir = P(baseDir, "MATERIALS");
            backupsDir = P(P(baseDir, "Backups"), "Materials (backup)");
            settingsIni = P(P(baseDir, ".settings"), "prismrd.ini");
            materialUpdaterExe = P(P(baseDir, "modules"), "material-updater.exe");

            InitCatalog();
            // Ensure standalone folders exist on any PC
            try
            {
                if (!Directory.Exists(mcpacksDir)) Directory.CreateDirectory(mcpacksDir);
                if (!Directory.Exists(materialsDir)) Directory.CreateDirectory(materialsDir);
                if (!Directory.Exists(backupsDir)) Directory.CreateDirectory(backupsDir);
                string sDir = System.IO.Path.GetDirectoryName(settingsIni);
                if (!Directory.Exists(sDir)) Directory.CreateDirectory(sDir);
            }
            catch { }
            activePackFile = ReadIni("mt_lastMCPACK");
            BuildWindow();
        }

        private void InitCatalog()
        {
            const string cf = "https://www.curseforge.com/minecraft-bedrock/search?page=1&pageSize=20&sortBy=relevancy&class=texture-packs&search=";
            catalog = new List<CatalogItem>
            {
                // === VIBRANT (CURSEFORGE VERIFIED) ===
                new CatalogItem { Name = "Newb X Dawn", Keyword = "dawn", Tier = "VIBRANT", Note = "Volumetric-style clouds, warm sunsets & clear water (includes REIMAGINED & Lite)", Url = cf + "Newb+X+Dawn" },
                new CatalogItem { Name = "Newb X Dragon", Keyword = "dragon", Tier = "VIBRANT", Note = "Rich Java-style lighting, dramatic skies & waving foliage (Unbound / Lite)", Url = cf + "Newb+X+Dragon" },
                new CatalogItem { Name = "Newb Complementary", Keyword = "complementary", Tier = "VIBRANT", Note = "Complementary-inspired tones, bloom & vivid reflections", Url = cf + "Newb+Complementary" },
                new CatalogItem { Name = "Newb X Sapphire", Keyword = "sapphire", Tier = "VIBRANT", Note = "Vibrant fantasy colors, deep sapphire water & bright nights", Url = cf + "Newb+X+Sapphire" },
                new CatalogItem { Name = "Solar Shaders", Keyword = "solar", Tier = "VIBRANT", Note = "Golden-hour atmosphere, volumetric amber fog & warm rays", Url = cf + "Solar+Shaders" },
                new CatalogItem { Name = "Newb X Ale", Keyword = "newb-x-ale", Tier = "VIBRANT", Note = "Warm daylight, crisp shadows & soft tinted fog", Url = cf + "Newb+X+Ale" },

                // === BALANCED (CURSEFORGE) ===
                new CatalogItem { Name = "Newb X Legacy (Official)", Keyword = "newb-x-legacy", Tier = "BALANCED", Note = "Official base shader — most stable across updates", Url = cf + "Newb+Shader" },
                new CatalogItem { Name = "Newb Shader", Keyword = "newb-shader", Tier = "BALANCED", Note = "Clean enhanced vanilla aesthetics across Windows & mobile", Url = cf + "Newb+Shader" },
                new CatalogItem { Name = "Bicubic Shader", Keyword = "bicubic", Tier = "BALANCED", Note = "Smooth tone-mapping, crisp shadows & clear water", Url = cf + "Bicubic+Shader" },
                new CatalogItem { Name = "Haptic Shader", Keyword = "haptic", Tier = "BALANCED", Note = "Subtle underwater caustics & warm sunset haze", Url = cf + "Haptic+Shader" },

                // === LITE / ULTRA-LITE ===
                new CatalogItem { Name = "RG Shader", Keyword = "rg-shader", Tier = "LITE", Note = "Atmospheric fog, godrays & animated leaves (low GPU load)", Url = cf + "RG+Shader" },
                new CatalogItem { Name = "Newb Classic Smooth", Keyword = "newb-classic", Tier = "LITE", Note = "Gentle shadows, clean daylight & stable FPS", Url = cf + "Newb+Classic" },
                new CatalogItem { Name = "RG Visuals", Keyword = "rg-visuals", Tier = "LITE", Note = "Lightweight visual overhaul tailored for RenderDragon", Url = cf + "RG+Visuals" },
                new CatalogItem { Name = "Origin Shader", Keyword = "origin", Tier = "LITE", Note = "Clean warm sunlight & subtle waving plants", Url = cf + "Origin+Shader" },
                new CatalogItem { Name = "ESBE 2G", Keyword = "esbe", Tier = "ULTRA-LITE", Note = "Classic ultra-light tone-mapping & bright caves", Url = cf + "ESBE" },
                new CatalogItem { Name = "All RenderDragon Shaders", Keyword = "renderdragon", Tier = "ULTRA-LITE", Note = "Browse all latest CurseForge RenderDragon texture-pack shaders", Url = cf + "RenderDragon+Shader" }
            };
        }

        private string BuildGlobalStyles()
        {
            return
@"<ResourceDictionary xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation'
                    xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml'>
  <!-- Ultra-slim dark scrollbar -->
  <Style TargetType='ScrollBar'>
    <Setter Property='Width' Value='6'/>
    <Setter Property='MinWidth' Value='6'/>
    <Setter Property='Background' Value='Transparent'/>
    <Setter Property='Template'>
      <Setter.Value>
        <ControlTemplate TargetType='ScrollBar'>
          <Track x:Name='PART_Track' IsDirectionReversed='True' Margin='1,4,1,4'>
            <Track.Thumb>
              <Thumb>
                <Thumb.Template>
                  <ControlTemplate TargetType='Thumb'>
                    <Border Background='#34343E' CornerRadius='3'/>
                  </ControlTemplate>
                </Thumb.Template>
              </Thumb>
            </Track.Thumb>
          </Track>
        </ControlTemplate>
      </Setter.Value>
    </Setter>
  </Style>

  <!-- Minimal Toggle Switch Style for CheckBox -->
  <Style x:Key='ToggleStyle' TargetType='CheckBox'>
    <Setter Property='Foreground' Value='#C8C8D2'/>
    <Setter Property='FontSize' Value='12'/>
    <Setter Property='Template'>
      <Setter.Value>
        <ControlTemplate TargetType='CheckBox'>
          <StackPanel Orientation='Horizontal' Background='Transparent'>
            <Border x:Name='Track' Width='32' Height='17' CornerRadius='8.5' Background='#2D2D36' VerticalAlignment='Center'>
              <Ellipse x:Name='Knob' Width='11' Height='11' Fill='#9E9EAA' HorizontalAlignment='Left' Margin='3,0,0,0'/>
            </Border>
            <ContentPresenter Margin='10,0,0,0' VerticalAlignment='Center'/>
          </StackPanel>
          <ControlTemplate.Triggers>
            <Trigger Property='IsChecked' Value='True'>
              <Setter TargetName='Track' Property='Background' Value='#F4F4F5'/>
              <Setter TargetName='Knob' Property='Fill' Value='#0C0C0E'/>
              <Setter TargetName='Knob' Property='HorizontalAlignment' Value='Right'/>
              <Setter TargetName='Knob' Property='Margin' Value='0,0,3,0'/>
              <Setter Property='Foreground' Value='#ECECF0'/>
            </Trigger>
          </ControlTemplate.Triggers>
        </ControlTemplate>
      </Setter.Value>
    </Setter>
  </Style>

  <!-- Crisp Flat Rounded Button -->
  <Style x:Key='GhostBtn' TargetType='Button'>
    <Setter Property='FocusVisualStyle' Value='{x:Null}'/>
    <Setter Property='Background' Value='Transparent'/>
    <Setter Property='Foreground' Value='#A6A6B2'/>
    <Setter Property='BorderBrush' Value='Transparent'/>
    <Setter Property='BorderThickness' Value='0'/>
    <Setter Property='FontSize' Value='12'/>
    <Setter Property='Template'>
      <Setter.Value>
        <ControlTemplate TargetType='Button'>
          <Border x:Name='Bd' Background='{TemplateBinding Background}' BorderBrush='{TemplateBinding BorderBrush}' BorderThickness='{TemplateBinding BorderThickness}' CornerRadius='6' Padding='{TemplateBinding Padding}'>
            <ContentPresenter HorizontalAlignment='{TemplateBinding HorizontalContentAlignment}' VerticalAlignment='Center'/>
          </Border>
          <ControlTemplate.Triggers>
            <Trigger Property='IsMouseOver' Value='True'>
              <Setter TargetName='Bd' Property='Background' Value='#1E1E24'/>
              <Setter Property='Foreground' Value='#F2F2F5'/>
            </Trigger>
            <Trigger Property='IsPressed' Value='True'>
              <Setter TargetName='Bd' Property='Background' Value='#26262E'/>
            </Trigger>
            <Trigger Property='IsEnabled' Value='False'>
              <Setter Property='Opacity' Value='0.45'/>
            </Trigger>
          </ControlTemplate.Triggers>
        </ControlTemplate>
      </Setter.Value>
    </Setter>
  </Style>

  <Style x:Key='SecBtn' TargetType='Button'>
    <Setter Property='FocusVisualStyle' Value='{x:Null}'/>
    <Setter Property='Background' Value='#1E1E24'/>
    <Setter Property='Foreground' Value='#E6E6EC'/>
    <Setter Property='BorderBrush' Value='#2D2D36'/>
    <Setter Property='BorderThickness' Value='1'/>
    <Setter Property='FontSize' Value='12'/>
    <Setter Property='Template'>
      <Setter.Value>
        <ControlTemplate TargetType='Button'>
          <Border x:Name='Bd' Background='{TemplateBinding Background}' BorderBrush='{TemplateBinding BorderBrush}' BorderThickness='{TemplateBinding BorderThickness}' CornerRadius='7' Padding='{TemplateBinding Padding}'>
            <ContentPresenter HorizontalAlignment='Center' VerticalAlignment='Center'/>
          </Border>
          <ControlTemplate.Triggers>
            <Trigger Property='IsMouseOver' Value='True'>
              <Setter TargetName='Bd' Property='Background' Value='#282830'/>
              <Setter TargetName='Bd' Property='BorderBrush' Value='#40404C'/>
            </Trigger>
            <Trigger Property='IsPressed' Value='True'>
              <Setter TargetName='Bd' Property='Background' Value='#19191F'/>
            </Trigger>
            <Trigger Property='IsEnabled' Value='False'>
              <Setter Property='Opacity' Value='0.45'/>
            </Trigger>
          </ControlTemplate.Triggers>
        </ControlTemplate>
      </Setter.Value>
    </Setter>
  </Style>

  <Style x:Key='PriBtn' TargetType='Button'>
    <Setter Property='FocusVisualStyle' Value='{x:Null}'/>
    <Setter Property='Background' Value='#F4F4F5'/>
    <Setter Property='Foreground' Value='#0B0B0D'/>
    <Setter Property='FontWeight' Value='SemiBold'/>
    <Setter Property='FontSize' Value='12.5'/>
    <Setter Property='Template'>
      <Setter.Value>
        <ControlTemplate TargetType='Button'>
          <Border x:Name='Bd' Background='{TemplateBinding Background}' CornerRadius='7' Padding='{TemplateBinding Padding}'>
            <ContentPresenter HorizontalAlignment='Center' VerticalAlignment='Center'/>
          </Border>
          <ControlTemplate.Triggers>
            <Trigger Property='IsMouseOver' Value='True'>
              <Setter TargetName='Bd' Property='Background' Value='#E2E2E6'/>
            </Trigger>
            <Trigger Property='IsPressed' Value='True'>
              <Setter TargetName='Bd' Property='Background' Value='#CFCFD6'/>
            </Trigger>
            <Trigger Property='IsEnabled' Value='False'>
              <Setter Property='Opacity' Value='0.45'/>
            </Trigger>
          </ControlTemplate.Triggers>
        </ControlTemplate>
      </Setter.Value>
    </Setter>
  </Style>
</ResourceDictionary>";
        }

        private void BuildWindow()
        {
            win = new Window
            {
                Title = "PrismRD",
                Width = 760,
                Height = 500,
                WindowStartupLocation = WindowStartupLocation.CenterScreen,
                WindowStyle = WindowStyle.None,
                AllowsTransparency = true,
                Background = Brushes.Transparent,
                ResizeMode = ResizeMode.NoResize,
                AllowDrop = true,
                FontFamily = UiFont
            };
            // Razor-sharp DirectWrite hardware text rendering
            TextOptions.SetTextFormattingMode(win, TextFormattingMode.Display);
            TextOptions.SetTextRenderingMode(win, TextRenderingMode.ClearType);
            win.Resources.MergedDictionaries.Add((ResourceDictionary)XamlReader.Parse(BuildGlobalStyles()));

            win.Drop += HandleDrop;
            win.DragOver += delegate(object s, DragEventArgs e) { e.Effects = e.Data.GetDataPresent(DataFormats.FileDrop) ? DragDropEffects.Copy : DragDropEffects.None; e.Handled = true; };

            Border shell = new Border
            {
                Background = BrBg,
                BorderBrush = BrBorder,
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(12),
                ClipToBounds = true
            };

            Grid root = new Grid();
            root.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(168) });
            root.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            // ===== SIDEBAR =====
            Border sideBorder = new Border { Background = BrSide, BorderBrush = BrBorder, BorderThickness = new Thickness(0, 0, 1, 0) };
            sideBorder.MouseLeftButtonDown += DragMove;
            Grid sideGrid = new Grid();
            sideGrid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(56) });
            sideGrid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
            sideGrid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(46) });

            // Minimal Brand Header
            StackPanel brand = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(16, 4, 0, 0) };
            Border logo = new Border { Width = 22, Height = 22, CornerRadius = new CornerRadius(6), Background = BrWhite };
            logo.Child = new Polygon { Points = new PointCollection { new Point(11, 5), new Point(17, 16), new Point(5, 16) }, Fill = B("#0C0C0E") };
            brand.Children.Add(logo);
            brand.Children.Add(new TextBlock { Text = "PrismRD", FontSize = 14, FontWeight = FontWeights.SemiBold, Foreground = BrText, Margin = new Thickness(9, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center });
            sideGrid.Children.Add(brand);

            // Nav stack + smooth sliding indicator
            Grid navHost = new Grid { Margin = new Thickness(10, 8, 10, 0) };
            activeBar = new Border { Width = 3, Height = 16, CornerRadius = new CornerRadius(1.5), Background = BrWhite, HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top, Margin = new Thickness(0, 8, 0, 0), RenderTransform = new TranslateTransform(0, 0) };
            StackPanel navStack = new StackPanel();
            string[] names = { "Install", "Compatible", "Backup", "Tools", "Settings" };
            navBtns = new Button[names.Length];
            for (int i = 0; i < names.Length; i++)
            {
                int idx = i;
                Button nb = new Button
                {
                    Content = names[i],
                    Height = 32,
                    Margin = new Thickness(6, 0, 0, 4),
                    Padding = new Thickness(10, 0, 0, 0),
                    HorizontalContentAlignment = HorizontalAlignment.Left,
                    Style = (Style)win.FindResource("GhostBtn"),
                    FontSize = 12.2
                };
                nb.Click += delegate { SwitchPage(idx); };
                navBtns[i] = nb;
                navStack.Children.Add(nb);
            }
            navHost.Children.Add(navStack);
            navHost.Children.Add(activeBar);
            Grid.SetRow(navHost, 1);
            sideGrid.Children.Add(navHost);

            // Sidebar bottom MC status
            Border sideFoot = new Border { BorderBrush = BrBorder, BorderThickness = new Thickness(0, 1, 0, 0), Padding = new Thickness(16, 0, 12, 0) };
            StackPanel mcRow = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            dotMcSide = new Ellipse { Width = 6, Height = 6, Fill = BrDim, Margin = new Thickness(0, 0, 8, 0) };
            lblMcSide = new TextBlock { Text = "Detecting...", FontSize = 11, Foreground = BrSub };
            mcRow.Children.Add(dotMcSide); mcRow.Children.Add(lblMcSide);
            sideFoot.Child = mcRow;
            Grid.SetRow(sideFoot, 2);
            sideGrid.Children.Add(sideFoot);

            sideBorder.Child = sideGrid;
            root.Children.Add(sideBorder);

            // ===== RIGHT AREA =====
            Grid right = new Grid();
            right.RowDefinitions.Add(new RowDefinition { Height = new GridLength(42) });
            right.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
            right.RowDefinitions.Add(new RowDefinition { Height = new GridLength(32) });

            // Topbar
            Grid topBar = new Grid { Background = BrBg };
            topBar.MouseLeftButtonDown += DragMove;
            StackPanel winBtns = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 10, 0) };
            Button bLaunch = new Button { Content = "Launch MC", Width = 78, Height = 26, Margin = new Thickness(0, 0, 8, 0), FontSize = 11.2, Style = (Style)win.FindResource("SecBtn") };
            bLaunch.Click += delegate { LaunchMinecraft(); };
            Button bMin = new Button { Content = "—", Width = 28, Height = 26, Style = (Style)win.FindResource("GhostBtn"), FontSize = 11 };
            bMin.Click += delegate { win.WindowState = WindowState.Minimized; };
            Button bCls = new Button { Content = "✕", Width = 28, Height = 26, Style = (Style)win.FindResource("GhostBtn"), FontSize = 11.5 };
            bCls.Click += delegate { win.Close(); };
            winBtns.Children.Add(bLaunch); winBtns.Children.Add(bMin); winBtns.Children.Add(bCls);
            topBar.Children.Add(winBtns);
            right.Children.Add(topBar);

            // Pages host
            Grid pageHost = new Grid { Margin = new Thickness(22, 4, 22, 10) };
            pages = new UIElement[]
            {
                BuildInstallPage(),
                BuildCatalogPage(),
                BuildBackupPage(),
                BuildToolsPage(),
                BuildSettingsPage()
            };
            foreach (UIElement pg in pages) pageHost.Children.Add(pg);
            Grid.SetRow(pageHost, 1);
            right.Children.Add(pageHost);

            // Footer + slim bar
            Grid foot = new Grid { Background = BrBg };
            progBar = new ProgressBar { Height = 2, VerticalAlignment = VerticalAlignment.Top, Background = BrBorder, Foreground = BrWhite, BorderThickness = new Thickness(0), Maximum = 100, Value = 0 };
            lblStatus = new TextBlock { Text = "Ready", FontSize = 11, Foreground = BrDim, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(22, 2, 22, 0) };
            foot.Children.Add(progBar); foot.Children.Add(lblStatus);
            Grid.SetRow(foot, 2);
            right.Children.Add(foot);

            Grid.SetColumn(right, 1);
            root.Children.Add(right);
            shell.Child = root;
            win.Content = shell;

            SwitchPage(0);
            win.Loaded += delegate { DetectEnvAsync(); LoadPacks(); };
        }

        private void DragMove(object sender, MouseButtonEventArgs e)
        {
            if (e.ChangedButton == MouseButton.Left) win.DragMove();
        }

        private void SwitchPage(int idx)
        {
            for (int i = 0; i < pages.Length; i++)
            {
                pages[i].Visibility = (i == idx) ? Visibility.Visible : Visibility.Collapsed;
                navBtns[i].Background = (i == idx) ? BrActive : Brushes.Transparent;
                navBtns[i].Foreground = (i == idx) ? BrText : BrSub;
                navBtns[i].FontWeight = (i == idx) ? FontWeights.Medium : FontWeights.Normal;
            }
            DoubleAnimation anim = new DoubleAnimation(idx * 36.0, TimeSpan.FromMilliseconds(200))
            {
                EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
            };
            activeBar.RenderTransform.BeginAnimation(TranslateTransform.YProperty, anim);
            if (idx == 1) RefreshCatalog();
            if (idx == 2) RefreshBackupStats();
        }

        private UIElement BuildInstallPage()
        {
            Grid g = new Grid();
            g.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            g.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            g.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
            g.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            g.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

            StackPanel hdr = new StackPanel { Margin = new Thickness(0, 0, 0, 12) };
            hdr.Children.Add(new TextBlock { Text = "Install Shaders", FontSize = 18, FontWeight = FontWeights.SemiBold, Foreground = BrText });
            hdr.Children.Add(new TextBlock { Text = "Drop .mcpack or .zip anywhere to import.", FontSize = 11.5, Foreground = BrDim, Margin = new Thickness(0, 3, 0, 0) });
            g.Children.Add(hdr);

            // Search + actions
            Grid bar = new Grid { Margin = new Thickness(0, 0, 0, 10) };
            bar.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            bar.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            Border sBox = new Border { Background = BrInset, BorderBrush = BrBorder, BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(7), Height = 30 };
            txtSearch = new TextBox { Background = Brushes.Transparent, BorderThickness = new Thickness(0), Foreground = BrText, CaretBrush = BrText, FontSize = 12, VerticalContentAlignment = VerticalAlignment.Center, Margin = new Thickness(10, 0, 10, 0) };
            txtSearch.TextChanged += delegate { RenderPackList(); };
            sBox.Child = txtSearch;
            bar.Children.Add(sBox);

            StackPanel acts = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(8, 0, 0, 0) };
            Button bAdd = new Button { Content = "+ Add", Width = 62, Height = 30, Margin = new Thickness(0, 0, 6, 0), Style = (Style)win.FindResource("SecBtn") };
            bAdd.Click += delegate { AddPackDialog(); };
            Button bRef = new Button { Content = "Refresh", Width = 60, Height = 30, Margin = new Thickness(0, 0, 6, 0), Style = (Style)win.FindResource("GhostBtn") };
            bRef.Click += delegate { LoadPacks(); };
            Button bRem = new Button { Content = "Remove", Width = 60, Height = 30, Style = (Style)win.FindResource("GhostBtn"), Foreground = B("#E08585") };
            bRem.Click += delegate { DeleteSelectedPack(); };
            acts.Children.Add(bAdd); acts.Children.Add(bRef); acts.Children.Add(bRem);
            Grid.SetColumn(acts, 1);
            bar.Children.Add(acts);
            Grid.SetRow(bar, 1);
            g.Children.Add(bar);

            // Pack list
            Border listWrap = new Border { Background = BrInset, BorderBrush = BrBorder, BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(9), Padding = new Thickness(6) };
            ScrollViewer sv = new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
            packPanel = new StackPanel();
            sv.Content = packPanel;
            listWrap.Child = sv;
            Grid.SetRow(listWrap, 2);
            g.Children.Add(listWrap);

            // Compatibility / Unlocker Banner
            Border banner = new Border { Background = BrSurface, BorderBrush = BrBorder, BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(8), Height = 38, Margin = new Thickness(0, 10, 0, 10), Padding = new Thickness(12, 0, 8, 0) };
            DockPanel bd = new DockPanel();
            btnUnlBanner = new Button { Content = "Get IObit Unlocker", Width = 128, Height = 24, FontSize = 11, Visibility = Visibility.Collapsed, Style = (Style)win.FindResource("PriBtn") };
            btnUnlBanner.Click += delegate { OpenUrl(IOBIT_URL); };
            DockPanel.SetDock(btnUnlBanner, Dock.Right);
            lblCompat = new TextBlock { Text = "Select a pack.", FontSize = 11.5, Foreground = BrSub, VerticalAlignment = VerticalAlignment.Center };
            bd.Children.Add(btnUnlBanner); bd.Children.Add(lblCompat);
            banner.Child = bd;
            Grid.SetRow(banner, 3);
            g.Children.Add(banner);

            // Primary bottom row
            Grid footBtns = new Grid();
            footBtns.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1.6, GridUnitType.Star) });
            footBtns.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            footBtns.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            btnApply = new Button { Content = "Apply Shader", Height = 38, Margin = new Thickness(0, 0, 8, 0), Style = (Style)win.FindResource("PriBtn") };
            btnApply.Click += async delegate { await ApplySelectedAsync(); };
            btnRestore = new Button { Content = "Restore Vanilla", Height = 38, Margin = new Thickness(0, 0, 8, 0), Style = (Style)win.FindResource("SecBtn") };
            btnRestore.Click += async delegate { await RestoreAsync(true); };
            Button bBrowse = new Button { Content = "Compatible", Height = 38, Style = (Style)win.FindResource("SecBtn") };
            bBrowse.Click += delegate { SwitchPage(1); };
            Grid.SetColumn(btnRestore, 1); Grid.SetColumn(bBrowse, 2);
            footBtns.Children.Add(btnApply); footBtns.Children.Add(btnRestore); footBtns.Children.Add(bBrowse);
            Grid.SetRow(footBtns, 4);
            g.Children.Add(footBtns);
            return g;
        }

        private UIElement BuildCatalogPage()
        {
            Grid g = new Grid();
            g.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            g.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });

            DockPanel hdr = new DockPanel { Margin = new Thickness(0, 0, 0, 12) };
            Button bPacks = new Button { Content = "Open MCPACKS", Width = 108, Height = 28, FontSize = 11.2, VerticalAlignment = VerticalAlignment.Center, Style = (Style)win.FindResource("SecBtn") };
            bPacks.Click += delegate { OpenFolder(mcpacksDir); };
            DockPanel.SetDock(bPacks, Dock.Right);
            hdr.Children.Add(bPacks);

            StackPanel ht = new StackPanel();
            ht.Children.Add(new TextBlock { Text = "Compatible Shaders", FontSize = 18, FontWeight = FontWeights.SemiBold, Foreground = BrText });
            ht.Children.Add(new TextBlock { Text = catalog.Count + " packs • Vibrant (top) down to Ultra-Lite FPS (bottom).", FontSize = 11.5, Foreground = BrDim, Margin = new Thickness(0, 3, 0, 0) });
            hdr.Children.Add(ht);
            g.Children.Add(hdr);

            Border wrap = new Border { Background = BrInset, BorderBrush = BrBorder, BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(9), Padding = new Thickness(6, 6, 4, 6) };
            ScrollViewer sv = new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
            catalogPanel = new StackPanel { Margin = new Thickness(0, 0, 4, 0) };
            sv.Content = catalogPanel;
            wrap.Child = sv;
            Grid.SetRow(wrap, 1);
            g.Children.Add(wrap);
            return g;
        }

        private async Task HandleCatalogActionAsync(CatalogItem item, Button btn, Border dlPill, TextBlock dlText, ProgressBar dlBar)
        {
            if (item.Installed)
            {
                string kw = item.Keyword.ToLowerInvariant();
                PackItem match = allPacks.FirstOrDefault(p =>
                {
                    string pn = p.Name.ToLowerInvariant();
                    return pn.Contains(kw) || (kw == "dawn-reimagined" && pn.Contains("dawn") && pn.Contains("reimagined"));
                });
                if (match != null)
                {
                    selectedPack = match;
                    SwitchPage(0);
                    RenderPackList();
                    SetStatus("Selected " + match.Name + " — ready to apply", BrOk);
                    return;
                }
            }

            if (!string.IsNullOrEmpty(item.DirectUrl))
            {
                if (isBusy) return;
                isBusy = true;
                btn.IsEnabled = false;
                btn.Content = "...";
                dlPill.Visibility = Visibility.Visible;
                dlText.Text = "Starting download...";
                dlBar.Value = 0;

                string dest = P(mcpacksDir, item.FileName);
                try
                {
                    if (!Directory.Exists(mcpacksDir)) Directory.CreateDirectory(mcpacksDir);
                    using (System.Net.WebClient wc = new System.Net.WebClient())
                    {
                        wc.Headers.Add("User-Agent", "PrismRD");
                        wc.DownloadProgressChanged += delegate(object s, System.Net.DownloadProgressChangedEventArgs ev)
                        {
                            double gotMb = ev.BytesReceived / 1048576.0;
                            double totMb = ev.TotalBytesToReceive > 0 ? ev.TotalBytesToReceive / 1048576.0 : 0;
                            int pct = ev.ProgressPercentage;
                            win.Dispatcher.BeginInvoke(new Action(delegate
                            {
                                dlBar.Value = pct;
                                progBar.Value = pct;
                                dlText.Text = totMb > 0
                                    ? string.Format("Downloading  {0:0.0} / {1:0.0} MB  •  {2}%", gotMb, totMb, pct)
                                    : string.Format("Downloading  {0:0.0} MB...", gotMb);
                            }));
                        };
                        await wc.DownloadFileTaskAsync(new Uri(item.DirectUrl), dest);
                    }
                    dlBar.Value = 100;
                    dlText.Text = "Imported to MCPACKS";
                    SetStatus("Downloaded & imported " + item.FileName, BrOk);
                    LoadPacks(dest);
                    RefreshCatalog();
                }
                catch
                {
                    dlText.Text = "Direct link failed — opening release page";
                    SetStatus("Opening release page for " + item.Name, BrWarn);
                    OpenUrl(item.Url);
                }
                finally
                {
                    isBusy = false;
                    progBar.Value = 0;
                    btn.IsEnabled = true;
                }
            }
            else
            {
                OpenUrl(item.Url);
                SetStatus("Opened " + item.Name + " download page", BrSub);
            }
        }

        private void RefreshCatalog()
        {
            catalogPanel.Children.Clear();
            foreach (CatalogItem c in catalog)
            {
                string kw = c.Keyword.ToLowerInvariant();
                c.Installed = allPacks.Any(p =>
                {
                    string pn = p.Name.ToLowerInvariant();
                    return pn.Contains(kw) || (kw == "dawn-reimagined" && pn.Contains("dawn") && pn.Contains("reimagined"));
                });
            }

            foreach (CatalogItem c in catalog)
            {
                Border row = new Border { Background = BrSurface, BorderBrush = BrBorder, BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(8), Padding = new Thickness(14, 10, 12, 10), Margin = new Thickness(0, 0, 0, 6) };
                StackPanel rowStack = new StackPanel();
                DockPanel dp = new DockPanel();

                bool hasDirect = !string.IsNullOrEmpty(c.DirectUrl);
                string btnText = c.Installed ? "Select" : (hasDirect ? "Download" : "Open Page");
                Button b = new Button { Content = btnText, Width = 86, Height = 28, FontSize = 11.2, Style = (Style)win.FindResource((c.Installed || hasDirect) ? "PriBtn" : "SecBtn") };

                // Inline live download pill (hidden until direct download starts)
                Border dlPill = new Border { Background = B("#121215"), BorderBrush = BrBorder, BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(6), Padding = new Thickness(10, 6, 10, 6), Margin = new Thickness(0, 8, 0, 0), Visibility = Visibility.Collapsed };
                StackPanel dlStack = new StackPanel();
                TextBlock dlText = new TextBlock { Text = "Downloading...", FontSize = 10.6, Foreground = BrSub, Margin = new Thickness(0, 0, 0, 4) };
                ProgressBar dlBar = new ProgressBar { Height = 3, Maximum = 100, Value = 0, Background = BrBorder, Foreground = BrWhite, BorderThickness = new Thickness(0) };
                dlStack.Children.Add(dlText); dlStack.Children.Add(dlBar);
                dlPill.Child = dlStack;

                CatalogItem itemRef = c;
                b.Click += async delegate { await HandleCatalogActionAsync(itemRef, b, dlPill, dlText, dlBar); };
                DockPanel.SetDock(b, Dock.Right);
                dp.Children.Add(b);

                StackPanel info = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
                StackPanel top = new StackPanel { Orientation = Orientation.Horizontal };
                top.Children.Add(new TextBlock { Text = c.Name, FontSize = 12.6, FontWeight = FontWeights.SemiBold, Foreground = BrText });

                Brush tFg = c.Tier == "VIBRANT" ? B("#C4A6FF") : c.Tier == "BALANCED" ? B("#82C0FF") : BrOk;
                Brush tBg = c.Tier == "VIBRANT" ? B("#211A2C") : c.Tier == "BALANCED" ? B("#172230") : B("#15241D");
                Border pill = new Border { Background = tBg, CornerRadius = new CornerRadius(4), Padding = new Thickness(6, 1.5, 6, 1.5), Margin = new Thickness(8, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center };
                pill.Child = new TextBlock { Text = c.Tier, FontSize = 9.0, FontWeight = FontWeights.SemiBold, Foreground = tFg };
                top.Children.Add(pill);

                if (c.Installed)
                {
                    Border ip = new Border { Background = B("#16261E"), CornerRadius = new CornerRadius(4), Padding = new Thickness(6, 1.5, 6, 1.5), Margin = new Thickness(6, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center };
                    ip.Child = new TextBlock { Text = "INSTALLED", FontSize = 9.0, FontWeight = FontWeights.SemiBold, Foreground = BrOk };
                    top.Children.Add(ip);
                }

                info.Children.Add(top);
                info.Children.Add(new TextBlock { Text = c.Note, FontSize = 11.1, Foreground = BrSub, Margin = new Thickness(0, 3, 12, 0) });
                dp.Children.Add(info);

                rowStack.Children.Add(dp);
                rowStack.Children.Add(dlPill);
                row.Child = rowStack;
                catalogPanel.Children.Add(row);
            }
        }

        private UIElement BuildBackupPage()
        {
            StackPanel sp = new StackPanel();
            sp.Children.Add(new TextBlock { Text = "Backup & Restore", FontSize = 18, FontWeight = FontWeights.SemiBold, Foreground = BrText });
            sp.Children.Add(new TextBlock { Text = "Protect and restore original vanilla files.", FontSize = 11.5, Foreground = BrDim, Margin = new Thickness(0, 3, 0, 14) });

            Border card = new Border { Background = BrSurface, BorderBrush = BrBorder, BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(9), Padding = new Thickness(18, 14, 18, 14), Margin = new Thickness(0, 0, 0, 14) };
            Grid st = new Grid();
            st.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(170) });
            st.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            for (int i = 0; i < 4; i++) st.RowDefinitions.Add(new RowDefinition { Height = new GridLength(30) });

            lblBkpFiles = AddStat(st, 0, "Vanilla backup files");
            lblBkpDate = AddStat(st, 1, "Last backup");
            lblActiveShader = AddStat(st, 2, "Last shader");
            lblModCount = AddStat(st, 3, "Modified files");
            card.Child = st; sp.Children.Add(card);

            StackPanel row = new StackPanel { Orientation = Orientation.Horizontal };
            Button bNow = new Button { Content = "Backup Now", Width = 140, Height = 36, Margin = new Thickness(0, 0, 8, 0), Style = (Style)win.FindResource("PriBtn") };
            bNow.Click += async delegate { await BackupAsync(); };
            Button bMod = new Button { Content = "Restore Modified", Width = 140, Height = 36, Margin = new Thickness(0, 0, 8, 0), Style = (Style)win.FindResource("SecBtn") };
            bMod.Click += async delegate { await RestoreAsync(false); };
            Button bFull = new Button { Content = "Full Restore", Width = 120, Height = 36, Margin = new Thickness(0, 0, 8, 0), Style = (Style)win.FindResource("SecBtn") };
            bFull.Click += async delegate { await RestoreAsync(true); };
            Button bDir = new Button { Content = "Folder", Width = 80, Height = 36, Style = (Style)win.FindResource("GhostBtn") };
            bDir.Click += delegate { OpenFolder(P(baseDir, "Backups")); };
            row.Children.Add(bNow); row.Children.Add(bMod); row.Children.Add(bFull); row.Children.Add(bDir);
            sp.Children.Add(row);
            return sp;
        }

        private TextBlock AddStat(Grid g, int r, string label)
        {
            TextBlock l = new TextBlock { Text = label, FontSize = 12, Foreground = BrSub, VerticalAlignment = VerticalAlignment.Center };
            TextBlock v = new TextBlock { Text = "—", FontSize = 12, FontWeight = FontWeights.Medium, Foreground = BrText, VerticalAlignment = VerticalAlignment.Center };
            Grid.SetRow(l, r); Grid.SetRow(v, r); Grid.SetColumn(v, 1);
            g.Children.Add(l); g.Children.Add(v);
            return v;
        }

        private UIElement BuildToolsPage()
        {
            StackPanel sp = new StackPanel();
            sp.Children.Add(new TextBlock { Text = "Tools & Unlocker", FontSize = 18, FontWeight = FontWeights.SemiBold, Foreground = BrText });
            sp.Children.Add(new TextBlock { Text = "IObit Unlocker, cleanup & quick actions.", FontSize = 11.5, Foreground = BrDim, Margin = new Thickness(0, 3, 0, 14) });

            Border unl = new Border { Background = BrSurface, BorderBrush = BrBorder, BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(9), Padding = new Thickness(16, 14, 16, 14), Margin = new Thickness(0, 0, 0, 12) };
            StackPanel us = new StackPanel();
            us.Children.Add(new TextBlock { Text = "IObit Unlocker", FontSize = 13.5, FontWeight = FontWeights.SemiBold, Foreground = BrText });
            lblUnlStatus = new TextBlock { Text = "Checking...", FontSize = 11.5, Foreground = BrSub, Margin = new Thickness(0, 4, 0, 12) };
            us.Children.Add(lblUnlStatus);
            StackPanel ub = new StackPanel { Orientation = Orientation.Horizontal };
            btnToolUnl = new Button { Content = "Download IObit Unlocker", Width = 176, Height = 30, Margin = new Thickness(0, 0, 8, 0), Style = (Style)win.FindResource("PriBtn") };
            btnToolUnl.Click += delegate { OpenUrl(IOBIT_URL); };
            Button bPick = new Button { Content = "Custom Path", Width = 104, Height = 30, Style = (Style)win.FindResource("SecBtn") };
            bPick.Click += delegate { PickCustomUnlocker(); };
            ub.Children.Add(btnToolUnl); ub.Children.Add(bPick);
            us.Children.Add(ub); unl.Child = us; sp.Children.Add(unl);

            Border quick = new Border { Background = BrSurface, BorderBrush = BrBorder, BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(9), Padding = new Thickness(16, 14, 16, 14) };
            WrapPanel wp = new WrapPanel();
            AddToolBtn(wp, "Launch Minecraft", delegate { LaunchMinecraft(); });
            AddToolBtn(wp, "VirusTotal Scan", delegate { OpenUrl(VT_URL); });
            AddToolBtn(wp, "Clear Temp Cache", delegate { ClearCache(); });
            AddToolBtn(wp, "Open App Folder", delegate { OpenFolder(baseDir); });
            AddToolBtn(wp, "Open MCPACKS", delegate { OpenFolder(mcpacksDir); });
            quick.Child = wp; sp.Children.Add(quick);
            return sp;
        }

        private void AddToolBtn(Panel p, string text, Action act)
        {
            Button b = new Button { Content = text, Height = 34, Padding = new Thickness(16, 0, 16, 0), Margin = new Thickness(0, 0, 8, 8), Style = (Style)win.FindResource("SecBtn") };
            b.Click += delegate { act(); };
            p.Children.Add(b);
        }

        private UIElement BuildSettingsPage()
        {
            StackPanel sp = new StackPanel();
            sp.Children.Add(new TextBlock { Text = "Settings", FontSize = 18, FontWeight = FontWeights.SemiBold, Foreground = BrText });
            sp.Children.Add(new TextBlock { Text = "Saved automatically to .settings\\prismrd.ini.", FontSize = 11.5, Foreground = BrDim, Margin = new Thickness(0, 3, 0, 14) });

            Border card = new Border { Background = BrSurface, BorderBrush = BrBorder, BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(9), Padding = new Thickness(18, 16, 18, 16) };
            StackPanel cs = new StackPanel();

            chkUpdater = new CheckBox { Content = "Auto-run material-updater", IsChecked = ReadIni("mt_useMaterialUpdater").Equals("true", StringComparison.OrdinalIgnoreCase) || File.Exists(materialUpdaterExe), Margin = new Thickness(0, 0, 0, 14), Style = (Style)win.FindResource("ToggleStyle") };
            chkUpdater.Checked += delegate { WriteIni("mt_useMaterialUpdater", "true"); };
            chkUpdater.Unchecked += delegate { WriteIni("mt_useMaterialUpdater", ""); };

            chkAutoRestore = new CheckBox { Content = "Restore previous shader before applying", IsChecked = true, Margin = new Thickness(0, 0, 0, 14), Style = (Style)win.FindResource("ToggleStyle") };
            chkAutoLaunch = new CheckBox { Content = "Launch Minecraft after applying", IsChecked = false, Margin = new Thickness(0, 0, 0, 18), Style = (Style)win.FindResource("ToggleStyle") };

            StackPanel tv = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 14) };
            tv.Children.Add(new TextBlock { Text = "material-updater target:", FontSize = 12, Foreground = BrSub, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 10, 0) });
            cmbTarget = new ComboBox { Width = 130, Height = 26, ItemsSource = new[] { "Auto", "v1-21-20", "v1-20-80", "v1-19-60", "v1-18-30" } };
            string saved = ReadIni("mt_materialUpdaterArg");
            cmbTarget.SelectedIndex = string.IsNullOrEmpty(saved) ? 0 : Math.Max(0, Array.IndexOf(new[] { "Auto", "v1-21-20", "v1-20-80", "v1-19-60", "v1-18-30" }, saved));
            cmbTarget.SelectionChanged += delegate { WriteIni("mt_materialUpdaterArg", cmbTarget.SelectedIndex <= 0 ? "" : cmbTarget.SelectedItem.ToString()); };
            tv.Children.Add(cmbTarget);

            lblCustomUnl = new TextBlock { Text = "Unlocker path: default", FontSize = 11, Foreground = BrDim };

            cs.Children.Add(chkUpdater); cs.Children.Add(chkAutoRestore); cs.Children.Add(chkAutoLaunch); cs.Children.Add(tv); cs.Children.Add(lblCustomUnl);
            card.Child = cs; sp.Children.Add(card);
            return sp;
        }

        private void RenderPackList()
        {
            packPanel.Children.Clear();
            string activeFile = !string.IsNullOrEmpty(activePackFile) ? activePackFile : ReadIni("mt_lastMCPACK");
            string q = (txtSearch != null ? txtSearch.Text.Trim() : "").ToLowerInvariant();
            List<PackItem> filtered = string.IsNullOrEmpty(q) ? allPacks : allPacks.Where(p => p.Name.ToLowerInvariant().Contains(q)).ToList();

            if (filtered.Count == 0)
            {
                packPanel.Children.Add(new TextBlock { Text = "No packs found.", FontSize = 12, Foreground = BrDim, HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 48, 0, 0) });
                selectedPack = null; UpdateBanner(); return;
            }
            if (selectedPack == null || !filtered.Contains(selectedPack)) selectedPack = filtered[0];

            // Clear top active shader summary line in status when not busy
            if (!isBusy)
            {
                string activeLabel = string.IsNullOrEmpty(activeFile) ? "Vanilla (no shader applied)" : System.IO.Path.GetFileNameWithoutExtension(activeFile);
                lblStatus.Text = "Currently applied: " + activeLabel;
                lblStatus.Foreground = string.IsNullOrEmpty(activeFile) ? BrDim : BrOk;
            }

            if (btnApply != null && !isBusy)
            {
                bool selIsApplied = selectedPack != null && !string.IsNullOrEmpty(activeFile) &&
                    string.Equals(System.IO.Path.GetFileName(selectedPack.FilePath), activeFile, StringComparison.OrdinalIgnoreCase);
                btnApply.Content = selIsApplied ? "Reapply Shader" : "Apply Shader";
            }

            foreach (PackItem p in filtered)
            {
                bool sel = (p == selectedPack);
                bool isApplied = !string.IsNullOrEmpty(activeFile) && string.Equals(System.IO.Path.GetFileName(p.FilePath), activeFile, StringComparison.OrdinalIgnoreCase);

                Border row = new Border
                {
                    Background = sel ? BrActive : Brushes.Transparent,
                    BorderBrush = sel ? BrBorderStrong : Brushes.Transparent,
                    BorderThickness = new Thickness(1),
                    CornerRadius = new CornerRadius(7),
                    Padding = new Thickness(12, 8, 10, 8),
                    Margin = new Thickness(0, 0, 0, 3)
                };
                PackItem itemRef = p;
                row.MouseEnter += delegate { if (itemRef != selectedPack) row.Background = BrSurfaceHover; };
                row.MouseLeave += delegate { if (itemRef != selectedPack) row.Background = Brushes.Transparent; };
                row.MouseLeftButtonDown += delegate { selectedPack = itemRef; RenderPackList(); UpdateBanner(); };

                DockPanel dp = new DockPanel();
                StackPanel badges = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
                if (isApplied)
                {
                    Border instPill = new Border { Background = B("#162A20"), BorderBrush = B("#2C5A44"), BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(4), Padding = new Thickness(7, 1.5, 7, 1.5), Margin = new Thickness(0, 0, 6, 0) };
                    instPill.Child = new TextBlock { Text = "CURRENTLY APPLIED", FontSize = 9.0, FontWeight = FontWeights.SemiBold, Foreground = BrOk };
                    badges.Children.Add(instPill);
                }

                string badgeTxt = p.CompatState == "READY" ? "READY" : p.CompatState == "MOBILE" ? "MOBILE ONLY" : p.CompatState == "UNSUPPORTED" ? "UNSUPPORTED" : "SCAN";
                Brush bFg = p.CompatState == "READY" ? BrOk : p.CompatState == "MOBILE" ? BrWarn : p.CompatState == "UNSUPPORTED" ? BrErr : BrDim;
                Brush bBg = p.CompatState == "READY" ? B("#15241D") : p.CompatState == "MOBILE" ? B("#282114") : p.CompatState == "UNSUPPORTED" ? B("#2A1818") : B("#1E1E24");
                Border pill = new Border { Background = bBg, CornerRadius = new CornerRadius(4), Padding = new Thickness(7, 2, 7, 2) };
                pill.Child = new TextBlock { Text = badgeTxt, FontSize = 9.2, FontWeight = FontWeights.SemiBold, Foreground = bFg };
                badges.Children.Add(pill);

                DockPanel.SetDock(badges, Dock.Right);
                dp.Children.Add(badges);

                StackPanel sp = new StackPanel();
                sp.Children.Add(new TextBlock { Text = p.Name, FontSize = 12.2, FontWeight = sel ? FontWeights.SemiBold : FontWeights.Normal, Foreground = sel ? BrText : BrSub, TextTrimming = TextTrimming.CharacterEllipsis });
                sp.Children.Add(new TextBlock { Text = p.Meta, FontSize = 10.6, Foreground = BrDim, Margin = new Thickness(0, 2, 0, 0) });
                dp.Children.Add(sp);
                row.Child = dp;
                packPanel.Children.Add(row);
            }
            UpdateBanner();
        }

        private void UpdateBanner()
        {
            if (string.IsNullOrEmpty(iobitUnlockerExe))
            {
                lblCompat.Text = "IObit Unlocker missing — required for WindowsApps.";
                lblCompat.Foreground = BrWarn;
                btnUnlBanner.Visibility = Visibility.Visible;
                return;
            }
            btnUnlBanner.Visibility = Visibility.Collapsed;
            if (selectedPack == null) { lblCompat.Text = "Select a pack."; lblCompat.Foreground = BrDim; return; }
            lblCompat.Text = selectedPack.CompatDetail ?? "Scanning...";
            lblCompat.Foreground = selectedPack.CompatState == "READY" ? BrSub : selectedPack.CompatState == "MOBILE" ? BrWarn : selectedPack.CompatState == "UNSUPPORTED" ? BrErr : BrDim;
        }

        private void SetStatus(string msg, Brush col)
        {
            win.Dispatcher.Invoke(delegate { lblStatus.Text = msg; lblStatus.Foreground = col; });
        }

        private void SetBusy(bool busy, double prog)
        {
            win.Dispatcher.Invoke(delegate
            {
                isBusy = busy;
                btnApply.IsEnabled = !busy; btnRestore.IsEnabled = !busy;
                progBar.Value = prog;
            });
        }

        private void DetectEnvAsync()
        {
            Task.Run(delegate
            {
                string customUnl = ReadIni("mt_customIObitUnlockerPath");
                foreach (string c in new[] { customUnl, @"C:\Program Files (x86)\IObit\IObit Unlocker\IObitUnlocker.exe", @"C:\Program Files\IObit\IObit Unlocker\IObitUnlocker.exe" })
                    if (!string.IsNullOrEmpty(c) && File.Exists(c)) { iobitUnlockerExe = c; break; }

                try
                {
                    string ps = RunCapture("powershell.exe", "-NoProfile -NonInteractive -Command \"$p = Get-AppxPackage -Name 'Microsoft.MinecraftUWP' | Select-Object -First 1; if ($p) { Write-Output ($p.Version + '|' + $p.InstallLocation + '|' + $p.PackageFamilyName) }\"").Trim();
                    if (!string.IsNullOrEmpty(ps) && ps.Contains("|"))
                    {
                        string[] parts = ps.Split('|');
                        mcVersion = parts[0].Trim(); mcMaterialsDir = P(parts[1].Trim(), @"data\renderer\materials");
                        if (parts.Length >= 3) mcPackageFamily = parts[2].Trim();
                    }
                }
                catch { }

                win.Dispatcher.Invoke(delegate
                {
                    bool hasMc = !string.IsNullOrEmpty(mcMaterialsDir) && Directory.Exists(mcMaterialsDir);
                    lblMcSide.Text = hasMc ? "MC v" + mcVersion : "MC not found";
                    dotMcSide.Fill = hasMc ? BrOk : BrErr;

                    bool hasUnl = !string.IsNullOrEmpty(iobitUnlockerExe);
                    lblUnlStatus.Text = hasUnl ? "Installed • " + iobitUnlockerExe : "Not installed — required to modify WindowsApps.";
                    lblUnlStatus.Foreground = hasUnl ? BrOk : BrWarn;
                    btnToolUnl.Content = hasUnl ? "Open IObit Site" : "Download IObit Unlocker";
                    lblCustomUnl.Text = "Unlocker path: " + (string.IsNullOrEmpty(customUnl) ? "default" : customUnl);
                    UpdateBanner(); RefreshBackupStats();
                });
            });
        }

        private void LoadPacks(string selectPath = null)
        {
            if (!Directory.Exists(mcpacksDir)) Directory.CreateDirectory(mcpacksDir);
            var files = Directory.GetFiles(mcpacksDir, "*.mcpack").Concat(Directory.GetFiles(mcpacksDir, "*.zip")).OrderBy(f => f).ToList();
            allPacks = files.Select(f =>
            {
                FileInfo fi = new FileInfo(f);
                return new PackItem { FilePath = f, Name = System.IO.Path.GetFileNameWithoutExtension(f), Meta = fi.Extension.TrimStart('.').ToUpper() + "  •  " + FormatSize(fi.Length), CompatState = "SCAN", CompatDetail = "Scanning..." };
            }).ToList();
            if (!string.IsNullOrEmpty(selectPath)) selectedPack = allPacks.FirstOrDefault(p => string.Equals(p.FilePath, selectPath, StringComparison.OrdinalIgnoreCase));
            RenderPackList(); RefreshCatalog();
            SetStatus(allPacks.Count + " pack(s) ready", BrDim);

            var snap = allPacks.ToList();
            Task.Run(delegate
            {
                foreach (PackItem p in snap)
                {
                    try
                    {
                        int tot = 0, winCnt = 0, mob = 0;
                        using (ZipArchive z = ZipFile.OpenRead(p.FilePath))
                        {
                            foreach (var e in z.Entries)
                            {
                                if (!e.FullName.EndsWith(".material.bin", StringComparison.OrdinalIgnoreCase)) continue;
                                tot++;
                                string lw = e.FullName.Replace('\\', '/').ToLowerInvariant();
                                if (lw.Contains("/android/") || lw.Contains("/ios/") || lw.Contains("/gles/") || lw.Contains("/essl/")) mob++; else winCnt++;
                            }
                        }
                        if (tot == 0) { p.CompatState = "UNSUPPORTED"; p.CompatDetail = "No RenderDragon .material.bin files found."; }
                        else if (winCnt == 0 && mob > 0) { p.CompatState = "MOBILE"; p.CompatDetail = "Mobile-only pack — incompatible with Windows."; }
                        else { p.CompatState = "READY"; p.CompatDetail = "Compatible • " + winCnt + " Windows material(s)"; }
                    }
                    catch { p.CompatState = "UNSUPPORTED"; p.CompatDetail = "Corrupted or unreadable archive."; }
                }
                win.Dispatcher.Invoke(delegate { RenderPackList(); });
            });
        }

        private void RefreshBackupStats()
        {
            int cnt = Directory.Exists(backupsDir) ? Directory.GetFiles(backupsDir, "*.material.bin").Length : 0;
            lblBkpFiles.Text = cnt > 0 ? cnt + " files" : "None yet";
            string dt = ReadIni("mt_currentBackupDate"); lblBkpDate.Text = string.IsNullOrEmpty(dt) ? "—" : dt;
            string last = ReadIni("mt_lastMCPACK"); lblActiveShader.Text = string.IsNullOrEmpty(last) ? "None" : System.IO.Path.GetFileNameWithoutExtension(last);
            string rl = ReadIni("mt_restoreList");
            lblModCount.Text = string.IsNullOrEmpty(rl) ? "0" : rl.Split(new[] { ',', ';', ' ' }, StringSplitOptions.RemoveEmptyEntries).Length.ToString();
        }

        private void HandleDrop(object sender, DragEventArgs e)
        {
            string[] files = (string[])e.Data.GetData(DataFormats.FileDrop);
            if (files == null) return;
            string last = null;
            foreach (string f in files)
            {
                string ext = System.IO.Path.GetExtension(f).ToLowerInvariant();
                if (ext == ".mcpack" || ext == ".zip")
                {
                    string dst = P(mcpacksDir, System.IO.Path.GetFileName(f));
                    if (!string.Equals(System.IO.Path.GetFullPath(f), System.IO.Path.GetFullPath(dst), StringComparison.OrdinalIgnoreCase)) File.Copy(f, dst, true);
                    last = dst;
                }
            }
            if (last != null) { SwitchPage(0); LoadPacks(last); SetStatus("Imported pack", BrOk); }
        }

        private void AddPackDialog()
        {
            OpenFileDialog ofd = new OpenFileDialog { Filter = "Shader Packs (*.mcpack;*.zip)|*.mcpack;*.zip" };
            if (ofd.ShowDialog() == true)
            {
                string dst = P(mcpacksDir, System.IO.Path.GetFileName(ofd.FileName));
                if (!string.Equals(System.IO.Path.GetFullPath(ofd.FileName), System.IO.Path.GetFullPath(dst), StringComparison.OrdinalIgnoreCase)) File.Copy(ofd.FileName, dst, true);
                LoadPacks(dst); SetStatus("Added pack", BrOk);
            }
        }

        private void DeleteSelectedPack()
        {
            if (selectedPack == null) return;
            if (MessageBox.Show("Remove '" + selectedPack.Name + "'?", "PrismRD", MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.Yes)
            { File.Delete(selectedPack.FilePath); LoadPacks(); SetStatus("Removed pack", BrSub); }
        }

        private void PickCustomUnlocker()
        {
            OpenFileDialog ofd = new OpenFileDialog { Filter = "IObitUnlocker.exe|IObitUnlocker.exe|*.exe|*.exe" };
            if (ofd.ShowDialog() == true) { WriteIni("mt_customIObitUnlockerPath", ofd.FileName); DetectEnvAsync(); }
        }

        private void ClearCache()
        {
            int n = 0;
            if (Directory.Exists(materialsDir)) foreach (string f in Directory.GetFiles(materialsDir, "*.material.bin")) { File.Delete(f); n++; }
            SetStatus("Cleared " + n + " temp file(s)", BrOk);
        }

        private async Task ApplySelectedAsync()
        {
            if (isBusy || selectedPack == null) return;
            if (selectedPack.CompatState != "READY") { MessageBox.Show(selectedPack.CompatDetail, "Incompatible Shader", MessageBoxButton.OK, MessageBoxImage.Warning); return; }
            if (string.IsNullOrEmpty(iobitUnlockerExe)) { if (MessageBox.Show("IObit Unlocker is missing.\nOpen download page?", "PrismRD", MessageBoxButton.YesNo) == MessageBoxResult.Yes) OpenUrl(IOBIT_URL); return; }

            bool useUpd = chkUpdater.IsChecked == true && File.Exists(materialUpdaterExe);
            bool autoRest = chkAutoRestore.IsChecked == true;
            bool autoLaunch = chkAutoLaunch.IsChecked == true;
            PackItem pack = selectedPack;

            SetBusy(true, 10);
            try
            {
                await Task.Run(delegate
                {
                    if (!Directory.Exists(backupsDir) || Directory.GetFiles(backupsDir, "*.material.bin").Length == 0) DoBackup();
                    if (autoRest && !string.IsNullOrEmpty(ReadIni("mt_restoreList"))) DoRestore(false);
                    SetBusy(true, 35);
                    if (!Directory.Exists(materialsDir)) Directory.CreateDirectory(materialsDir);
                    foreach (string o in Directory.GetFiles(materialsDir, "*.material.bin")) File.Delete(o);
                    if (ExtractMaterials(pack.FilePath, materialsDir) == 0) throw new Exception("No Windows materials found.");
                    SetBusy(true, 58);
                    if (useUpd)
                    {
                        string tv = string.IsNullOrEmpty(ReadIni("mt_materialUpdaterArg")) ? "v1-21-20" : ReadIni("mt_materialUpdaterArg");
                        foreach (string m in Directory.GetFiles(materialsDir, "*.material.bin"))
                            using (Process p = Process.Start(new ProcessStartInfo { FileName = materialUpdaterExe, Arguments = "\"" + m + "\" -o \"" + m + "\" -t " + tv, UseShellExecute = false, CreateNoWindow = true })) if (p != null) p.WaitForExit();
                    }
                    SetBusy(true, 78);
                    string[] mats = Directory.GetFiles(materialsDir, "*.material.bin");
                    List<string> del = new List<string>(), rnames = new List<string>();
                    foreach (string f in mats) { string nm = System.IO.Path.GetFileName(f); rnames.Add(nm); string d = P(mcMaterialsDir, nm); if (File.Exists(d)) del.Add(d); }
                    if (del.Count > 0) RunUnlocker("/advanced /delete", del, null);
                    SetBusy(true, 92);
                    RunUnlocker("/advanced /copy", mats.ToList(), mcMaterialsDir);
                    activePackFile = System.IO.Path.GetFileName(pack.FilePath);
                    WriteIni("mt_restoreList", string.Join(",", rnames.ToArray()));
                    WriteIni("mt_lastMCPACK", activePackFile);
                    SetBusy(true, 100); SetStatus("Applied " + pack.Name, BrOk);
                });
                if (autoLaunch) LaunchMinecraft();
            }
            catch (Exception ex) { SetStatus("Error: " + ex.Message, BrErr); MessageBox.Show(ex.Message, "PrismRD"); }
            finally { SetBusy(false, 0); RefreshBackupStats(); RenderPackList(); }
        }

        private async Task RestoreAsync(bool full)
        {
            if (isBusy || string.IsNullOrEmpty(iobitUnlockerExe)) return;
            if (MessageBox.Show("Restore original vanilla files?", "PrismRD", MessageBoxButton.YesNo) != MessageBoxResult.Yes) return;
            SetBusy(true, 30);
            try { await Task.Run(delegate { DoRestore(full); SetBusy(true, 100); SetStatus("Restored vanilla files", BrOk); }); }
            catch (Exception ex) { SetStatus("Error: " + ex.Message, BrErr); }
            finally { SetBusy(false, 0); RefreshBackupStats(); RenderPackList(); }
        }

        private void DoRestore(bool full)
        {
            string rl = ReadIni("mt_restoreList"); List<string> names = new List<string>();
            if (!string.IsNullOrEmpty(rl)) foreach (string s in rl.Split(new[] { ',', ';', ' ' }, StringSplitOptions.RemoveEmptyEntries)) { string cl = s.Trim().Trim('"'); if (cl.EndsWith(".material.bin", StringComparison.OrdinalIgnoreCase)) names.Add(cl); }
            if (names.Count == 0 && full && Directory.Exists(backupsDir)) foreach (string bf in Directory.GetFiles(backupsDir, "*.material.bin")) names.Add(System.IO.Path.GetFileName(bf));
            if (names.Count == 0) return;
            List<string> del = new List<string>(), cpy = new List<string>();
            foreach (string nm in names) { string b = P(backupsDir, nm), d = P(mcMaterialsDir, nm); if (File.Exists(b)) { if (File.Exists(d)) del.Add(d); cpy.Add(b); } }
            if (del.Count > 0) RunUnlocker("/advanced /delete", del, null);
            if (cpy.Count > 0) RunUnlocker("/advanced /copy", cpy, mcMaterialsDir);
            activePackFile = "";
            WriteIni("mt_restoreList", "");
            WriteIni("mt_lastMCPACK", "");
        }

        private async Task BackupAsync()
        {
            if (isBusy || string.IsNullOrEmpty(mcMaterialsDir)) return;
            SetBusy(true, 40);
            try { await Task.Run(delegate { int n = DoBackup(); SetBusy(true, 100); SetStatus("Backed up " + n + " files", BrOk); }); }
            catch (Exception ex) { SetStatus("Error: " + ex.Message, BrErr); }
            finally { SetBusy(false, 0); RefreshBackupStats(); }
        }

        private int DoBackup()
        {
            if (!Directory.Exists(backupsDir)) Directory.CreateDirectory(backupsDir);
            string[] src = Directory.GetFiles(mcMaterialsDir, "*.material.bin");
            foreach (string f in src) File.Copy(f, P(backupsDir, System.IO.Path.GetFileName(f)), true);
            WriteIni("mt_currentBackupDate", DateTime.Now.ToString("dd-MM-yyyy // HH:mm"));
            return src.Length;
        }

        private int ExtractMaterials(string zipPath, string destDir)
        {
            Dictionary<string, string> chosen = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            using (ZipArchive z = ZipFile.OpenRead(zipPath))
            {
                foreach (var e in z.Entries)
                {
                    if (!e.FullName.EndsWith(".material.bin", StringComparison.OrdinalIgnoreCase)) continue;
                    string lw = e.FullName.Replace('\\', '/').ToLowerInvariant();
                    bool mob = lw.Contains("/android/") || lw.Contains("/ios/") || lw.Contains("/gles/") || lw.Contains("/essl/");
                    bool wn = lw.Contains("/windows/") || lw.Contains("/win/") || lw.Contains("/dx11/") || lw.Contains("/dx12/") || lw.Contains("/direct3d/");
                    string fn = System.IO.Path.GetFileName(e.FullName);
                    if (!chosen.ContainsKey(fn)) { if (!mob) chosen[fn] = e.FullName; } else if (wn) chosen[fn] = e.FullName;
                }
                foreach (var kv in chosen) { var e = z.Entries.FirstOrDefault(x => x.FullName == kv.Value); if (e != null) e.ExtractToFile(P(destDir, kv.Key), true); }
            }
            return chosen.Count;
        }

        private void RunUnlocker(string mode, List<string> files, string dest)
        {
            for (int i = 0; i < files.Count; i += 25)
            {
                StringBuilder sb = new StringBuilder(mode);
                foreach (string f in files.Skip(i).Take(25)) sb.Append(" \"").Append(f).Append("\"");
                if (!string.IsNullOrEmpty(dest)) sb.Append(" \"").Append(dest).Append("\"");
                using (Process p = Process.Start(new ProcessStartInfo { FileName = iobitUnlockerExe, Arguments = sb.ToString(), UseShellExecute = true, WindowStyle = ProcessWindowStyle.Hidden })) if (p != null) p.WaitForExit();
            }
        }

        private string RunCapture(string exe, string args) { using (Process p = Process.Start(new ProcessStartInfo { FileName = exe, Arguments = args, UseShellExecute = false, RedirectStandardOutput = true, CreateNoWindow = true })) { string o = p.StandardOutput.ReadToEnd(); p.WaitForExit(); return o; } }
        private string ReadIni(string key) { try { if (!File.Exists(settingsIni)) return ""; string pre = key + "="; foreach (string l in File.ReadAllLines(settingsIni)) if (l.StartsWith(pre, StringComparison.OrdinalIgnoreCase)) return l.Substring(pre.Length).Trim(); } catch { } return ""; }
        private void WriteIni(string key, string val)
        {
            try
            {
                string d = System.IO.Path.GetDirectoryName(settingsIni);
                if (!Directory.Exists(d)) Directory.CreateDirectory(d);
                if (File.Exists(settingsIni))
                {
                    FileAttributes attr = File.GetAttributes(settingsIni);
                    if ((attr & FileAttributes.ReadOnly) == FileAttributes.ReadOnly)
                    {
                        File.SetAttributes(settingsIni, attr & ~FileAttributes.ReadOnly);
                    }
                }
                var lines = File.Exists(settingsIni) ? File.ReadAllLines(settingsIni).ToList() : new List<string>();
                string pre = key + "=";
                bool f = false;
                for (int i = 0; i < lines.Count; i++)
                {
                    if (lines[i].StartsWith(pre, StringComparison.OrdinalIgnoreCase))
                    {
                        lines[i] = pre + val;
                        f = true;
                        break;
                    }
                }
                if (!f) lines.Add(pre + val);
                File.WriteAllLines(settingsIni, lines.ToArray());
            }
            catch (Exception ex)
            {
                SetStatus("Save warning: " + ex.Message, BrWarn);
            }
        }
        private void OpenUrl(string url) { try { Process.Start(new ProcessStartInfo { FileName = url, UseShellExecute = true }); } catch { } }
        private void OpenFolder(string path) { try { if (!Directory.Exists(path)) Directory.CreateDirectory(path); Process.Start("explorer.exe", "\"" + path + "\""); } catch { } }
        private void LaunchMinecraft() { try { Process.Start(new ProcessStartInfo { FileName = "explorer.exe", Arguments = "shell:AppsFolder\\" + mcPackageFamily + "!App", UseShellExecute = true }); SetStatus("Launching Minecraft...", BrSub); } catch { } }
        private static string FormatSize(long b) { return b >= 1048576 ? (b / 1048576.0).ToString("0.0") + " MB" : (b >= 1024 ? (b / 1024.0).ToString("0") + " KB" : b + " B"); }

        [STAThread]
        public static void Main()
        {
            Application app = new Application();
            app.Run(new PrismApp().win);
        }
    }
}
