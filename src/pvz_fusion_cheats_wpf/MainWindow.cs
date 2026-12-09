using System;
using System.CodeDom.Compiler;
using System.ComponentModel;
using System.Diagnostics;
using System.Globalization;
using System.Security.Principal;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Threading;

namespace pvz_fusion_cheats_wpf;

public class MainWindow : Window, IComponentConnector
{
	private NativeMemory? pm;

	private nint baseAddress = IntPtr.Zero;

	private DispatcherTimer attachTimer;

	private bool attached;

	private bool ignoreEvents;

	private bool unsupportedBuild;

	private CooldownFeature cooldownFeature = new CooldownFeature();

	private SunFeature sunFeature = new SunFeature();

	private PlacementFeature placementFeature = new PlacementFeature();

	private InvincibleFeature invincibleFeature = new InvincibleFeature();

	private OneHitKillFeature oneHitKillFeature = new OneHitKillFeature();

	private AccelerateFeature accelerateFeature = new AccelerateFeature();

	private SpeedFeature speedFeature = new SpeedFeature();

	internal TextBlock Text_Title;

	internal TextBlock Text_SubTitle;

	internal Border StatusDot;

	internal TextBlock StatusLabel;

	internal Button Btn_Language;

	internal TextBlock Text_CooldownTitle;

	internal TextBlock Text_CooldownDesc;

	internal ToggleButton Toggle_Cooldown;

	internal TextBlock Text_SunTitle;

	internal TextBlock Text_SunDesc;

	internal ToggleButton Toggle_Sun;

	internal TextBlock Text_PlacementTitle;

	internal TextBlock Text_PlacementDesc;

	internal ToggleButton Toggle_Placement;

	internal TextBlock Text_InvincibleTitle;

	internal TextBlock Text_InvincibleDesc;

	internal ToggleButton Toggle_Invincible;

	internal TextBlock Text_OneHitKillTitle;

	internal TextBlock Text_OneHitKillDesc;

	internal ToggleButton Toggle_OneHitKill;

	internal TextBlock Text_AccelerateTitle;

	internal TextBlock Text_AccelerateDesc;

	internal ToggleButton Toggle_Accelerate;

	internal TextBlock Text_SpeedTitle;

	internal TextBlock Text_SpeedDesc;

	internal ToggleButton Toggle_Speed;

	internal Slider Slider_Speed;

	internal TextBlock Text_SpeedValue;

	internal TextBlock Text_SpeedUnit;

	internal Button Btn_AdminRelaunch;

	internal Button Btn_EnableAll;

	internal Button Btn_RestoreAll;

	private bool _contentLoaded;

	public static bool IsEnglish { get; set; }

	public static string T(string zh, string en)
	{
		if (!IsEnglish)
		{
			return zh;
		}
		return en;
	}

	public MainWindow()
	{
		InitializeComponent();
		IsEnglish = !CultureInfo.CurrentUICulture.Name.StartsWith("zh", StringComparison.OrdinalIgnoreCase);
		UpdateLanguageUI();
		attachTimer = new DispatcherTimer();
		attachTimer.Interval = TimeSpan.FromSeconds(1.5);
		attachTimer.Tick += AttachTimer_Tick;
		attachTimer.Start();
	}

	public void UpdateLanguageUI()
	{
		base.Title = T("PVZ Fusion 修改器 v10 · 4.1", "PVZ Fusion Trainer v10 · 4.1");
		Text_Title.Text = T("PVZ Fusion 4.1 修改器", "PVZ Fusion 4.1 Trainer");
		Text_SubTitle.Text = "v10 · 4.1";
		Btn_Language.Content = (IsEnglish ? "中" : "EN");
		if (attached && pm != null && pm.GameProcess != null)
		{
			StatusLabel.Text = T($"已附加进程 PID: {pm.GameProcess.Id}", $"Attached PID: {pm.GameProcess.Id}");
			StatusLabel.Foreground = new SolidColorBrush(Color.FromRgb(16, 185, 129));
		}
		else
		{
			Process[] processesByName = Process.GetProcessesByName("PlantsVsZombiesRH");
			if (processesByName.Length != 0 && unsupportedBuild)
			{
				StatusLabel.Text = T("版本不匹配，仅支持 4.1", "Unsupported build (4.1 required)");
				StatusLabel.Foreground = new SolidColorBrush(Color.FromRgb(245, 158, 11));
			}
			else if (processesByName.Length != 0)
			{
				StatusLabel.Text = T("权限不足，请使用管理员身份运行", "Access denied. Run as Administrator");
				StatusLabel.Foreground = new SolidColorBrush(Color.FromRgb(245, 158, 11));
			}
			else
			{
				StatusLabel.Text = T("等待游戏启动...", "Waiting for game to start...");
				StatusLabel.Foreground = new SolidColorBrush(Color.FromRgb(160, 174, 192));
			}
		}
		Text_CooldownTitle.Text = cooldownFeature.Name;
		Text_CooldownDesc.Text = cooldownFeature.Description;
		Text_SunTitle.Text = sunFeature.Name;
		Text_SunDesc.Text = sunFeature.Description;
		Text_PlacementTitle.Text = placementFeature.Name;
		Text_PlacementDesc.Text = placementFeature.Description;
		Text_InvincibleTitle.Text = invincibleFeature.Name;
		Text_InvincibleDesc.Text = invincibleFeature.Description;
		Text_OneHitKillTitle.Text = oneHitKillFeature.Name;
		Text_OneHitKillDesc.Text = oneHitKillFeature.Description;
		Text_AccelerateTitle.Text = accelerateFeature.Name;
		Text_AccelerateDesc.Text = accelerateFeature.Description;
		Text_SpeedTitle.Text = speedFeature.Name;
		Text_SpeedDesc.Text = speedFeature.Description;
		Btn_AdminRelaunch.Content = T("管理员身份运行", "Run as Administrator");
		Btn_EnableAll.Content = T("一键开启所有", "Enable All");
		Btn_RestoreAll.Content = T("全部还原", "Restore All");
	}

	private void Language_Click(object sender, RoutedEventArgs e)
	{
		IsEnglish = !IsEnglish;
		UpdateLanguageUI();
	}

	private static bool IsAdmin()
	{
		using WindowsIdentity ntIdentity = WindowsIdentity.GetCurrent();
		return new WindowsPrincipal(ntIdentity).IsInRole(WindowsBuiltInRole.Administrator);
	}

	private void AttachTimer_Tick(object? sender, EventArgs e)
	{
		if (attached)
		{
			if (pm == null || !pm.IsGameRunning())
			{
				DetachGame();
			}
		}
		else
		{
			TryAttachGame();
		}
	}

	private void TryAttachGame()
	{
		pm = new NativeMemory();
		if (pm.Attach("PlantsVsZombiesRH", "GameAssembly.dll"))
		{
			unsupportedBuild = false;
			baseAddress = pm.BaseAddress;
			attached = true;
			StatusDot.Background = new SolidColorBrush(Color.FromRgb(16, 185, 129));
			UpdateLanguageUI();
			Toggle_Cooldown.IsEnabled = true;
			Toggle_Sun.IsEnabled = true;
			Toggle_Placement.IsEnabled = true;
			Toggle_Invincible.IsEnabled = true;
			Toggle_OneHitKill.IsEnabled = true;
			Toggle_Accelerate.IsEnabled = true;
			Toggle_Speed.IsEnabled = true;
			Btn_AdminRelaunch.Visibility = Visibility.Collapsed;
			return;
		}
		unsupportedBuild = pm.UnsupportedBuild;
		pm.Dispose();
		pm = null;
		if (Process.GetProcessesByName("PlantsVsZombiesRH").Length != 0)
		{
			StatusDot.Background = new SolidColorBrush(Color.FromRgb(245, 158, 11));
			UpdateLanguageUI();
			if (!unsupportedBuild && !IsAdmin())
			{
				Btn_AdminRelaunch.Visibility = Visibility.Visible;
			}
			else
			{
				Btn_AdminRelaunch.Visibility = Visibility.Collapsed;
			}
		}
		else
		{
			StatusDot.Background = new SolidColorBrush(Color.FromRgb(239, 68, 68));
			UpdateLanguageUI();
			Btn_AdminRelaunch.Visibility = Visibility.Collapsed;
		}
		DisableTogglesUI();
	}

	private void DetachGame()
	{
		attached = false;
		if (pm != null)
		{
			pm.Dispose();
			pm = null;
		}
		StatusDot.Background = new SolidColorBrush(Color.FromRgb(239, 68, 68));
		UpdateLanguageUI();
		DisableTogglesUI();
	}

	private void DisableTogglesUI()
	{
		ignoreEvents = true;
		Toggle_Cooldown.IsChecked = false;
		Toggle_Cooldown.IsEnabled = false;
		Toggle_Sun.IsChecked = false;
		Toggle_Sun.IsEnabled = false;
		Toggle_Placement.IsChecked = false;
		Toggle_Placement.IsEnabled = false;
		Toggle_Invincible.IsChecked = false;
		Toggle_Invincible.IsEnabled = false;
		Toggle_OneHitKill.IsChecked = false;
		Toggle_OneHitKill.IsEnabled = false;
		Toggle_Accelerate.IsChecked = false;
		Toggle_Accelerate.IsEnabled = false;
		Toggle_Speed.IsChecked = false;
		Toggle_Speed.IsEnabled = false;
		Slider_Speed.IsEnabled = false;
		Slider_Speed.Value = 1.0;
		cooldownFeature = new CooldownFeature();
		sunFeature = new SunFeature();
		placementFeature = new PlacementFeature();
		invincibleFeature = new InvincibleFeature();
		oneHitKillFeature = new OneHitKillFeature();
		accelerateFeature = new AccelerateFeature();
		speedFeature = new SpeedFeature();
		ignoreEvents = false;
	}

	private void Header_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
	{
		if (e.LeftButton == MouseButtonState.Pressed)
		{
			DragMove();
		}
	}

	private void Min_Click(object sender, RoutedEventArgs e)
	{
		base.WindowState = WindowState.Minimized;
	}

	private void Close_Click(object sender, RoutedEventArgs e)
	{
		Close();
	}

	private void Feature_Checked(object sender, RoutedEventArgs e)
	{
		if (!ignoreEvents && attached && pm != null)
		{
			ToggleButton toggleButton = (ToggleButton)sender;
			CheatFeature featureFromToggle = GetFeatureFromToggle(toggleButton);
			if (featureFromToggle != null && !featureFromToggle.Enable(pm, baseAddress))
			{
				ignoreEvents = true;
				toggleButton.IsChecked = false;
				ignoreEvents = false;
				MessageBox.Show(T("开启失败: '" + featureFromToggle.Name + "'，请确认已进入关卡。", "Activation failed: '" + featureFromToggle.Name + "', make sure you are in a level."), T("提示", "Tip"), MessageBoxButton.OK, MessageBoxImage.Exclamation);
			}
		}
	}

	private void Feature_Unchecked(object sender, RoutedEventArgs e)
	{
		if (!ignoreEvents && attached && pm != null)
		{
			ToggleButton toggle = (ToggleButton)sender;
			GetFeatureFromToggle(toggle)?.Disable(pm, baseAddress);
		}
	}

	private void SpeedFeature_Checked(object sender, RoutedEventArgs e)
	{
		if (!ignoreEvents && attached && pm != null)
		{
			Slider_Speed.IsEnabled = true;
			double value = Slider_Speed.Value;
			if (!speedFeature.SetSpeed(pm, baseAddress, value))
			{
				ignoreEvents = true;
				Toggle_Speed.IsChecked = false;
				Slider_Speed.IsEnabled = false;
				ignoreEvents = false;
				MessageBox.Show(T("开启游戏变速失败，请确认已进入关卡。", "Failed to activate game speed adjustment, make sure you are in a level."), T("提示", "Tip"), MessageBoxButton.OK, MessageBoxImage.Exclamation);
			}
		}
	}

	private void SpeedFeature_Unchecked(object sender, RoutedEventArgs e)
	{
		if (!ignoreEvents && attached && pm != null)
		{
			Slider_Speed.IsEnabled = false;
			speedFeature.Disable(pm, baseAddress);
		}
	}

	private void Slider_Speed_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
	{
		if (Text_SpeedValue != null)
		{
			Text_SpeedValue.Text = e.NewValue.ToString("0.0");
		}
		if (attached && pm != null && Toggle_Speed != null && Toggle_Speed.IsChecked == true)
		{
			speedFeature.SetSpeed(pm, baseAddress, e.NewValue);
		}
	}

	private void Btn_EnableAll_Click(object sender, RoutedEventArgs e)
	{
		if (attached && pm != null)
		{
			ignoreEvents = true;
			int num = 0;
			if (!cooldownFeature.Enabled && cooldownFeature.Enable(pm, baseAddress))
			{
				Toggle_Cooldown.IsChecked = true;
				num++;
			}
			if (!sunFeature.Enabled && sunFeature.Enable(pm, baseAddress))
			{
				Toggle_Sun.IsChecked = true;
				num++;
			}
			if (!placementFeature.Enabled && placementFeature.Enable(pm, baseAddress))
			{
				Toggle_Placement.IsChecked = true;
				num++;
			}
			if (!invincibleFeature.Enabled && invincibleFeature.Enable(pm, baseAddress))
			{
				Toggle_Invincible.IsChecked = true;
				num++;
			}
			if (!oneHitKillFeature.Enabled && oneHitKillFeature.Enable(pm, baseAddress))
			{
				Toggle_OneHitKill.IsChecked = true;
				num++;
			}
			if (!accelerateFeature.Enabled && accelerateFeature.Enable(pm, baseAddress))
			{
				Toggle_Accelerate.IsChecked = true;
				num++;
			}
			ignoreEvents = false;
			StatusLabel.Text = T($"一键开启完成，已开启 {num} 项功能。", $"Enable-all completed! Newly activated {num} features.");
			StatusLabel.Foreground = new SolidColorBrush(Color.FromRgb(16, 185, 129));
		}
	}

	private void Btn_RestoreAll_Click(object sender, RoutedEventArgs e)
	{
		if (attached && pm != null)
		{
			ignoreEvents = true;
			cooldownFeature.Disable(pm, baseAddress);
			Toggle_Cooldown.IsChecked = false;
			sunFeature.Disable(pm, baseAddress);
			Toggle_Sun.IsChecked = false;
			placementFeature.Disable(pm, baseAddress);
			Toggle_Placement.IsChecked = false;
			invincibleFeature.Disable(pm, baseAddress);
			Toggle_Invincible.IsChecked = false;
			oneHitKillFeature.Disable(pm, baseAddress);
			Toggle_OneHitKill.IsChecked = false;
			accelerateFeature.Disable(pm, baseAddress);
			Toggle_Accelerate.IsChecked = false;
			speedFeature.Disable(pm, baseAddress);
			Toggle_Speed.IsChecked = false;
			Slider_Speed.Value = 1.0;
			Slider_Speed.IsEnabled = false;
			ignoreEvents = false;
			StatusLabel.Text = T("所有修改已恢复。", "All features restored.");
			StatusLabel.Foreground = new SolidColorBrush(Color.FromRgb(16, 185, 129));
		}
	}

	private void Btn_AdminRelaunch_Click(object sender, RoutedEventArgs e)
	{
		try
		{
			Process.Start(new ProcessStartInfo
			{
				FileName = Environment.ProcessPath,
				UseShellExecute = true,
				Verb = "runas"
			});
			Application.Current.Shutdown();
		}
		catch (Exception ex)
		{
			MessageBox.Show(T("提权失败: " + ex.Message, "Elevation failed: " + ex.Message), T("错误", "Error"), MessageBoxButton.OK, MessageBoxImage.Hand);
		}
	}

	private CheatFeature? GetFeatureFromToggle(ToggleButton toggle)
	{
		if (toggle == Toggle_Cooldown)
		{
			return cooldownFeature;
		}
		if (toggle == Toggle_Sun)
		{
			return sunFeature;
		}
		if (toggle == Toggle_Placement)
		{
			return placementFeature;
		}
		if (toggle == Toggle_Invincible)
		{
			return invincibleFeature;
		}
		if (toggle == Toggle_OneHitKill)
		{
			return oneHitKillFeature;
		}
		if (toggle == Toggle_Accelerate)
		{
			return accelerateFeature;
		}
		return null;
	}

	protected override void OnClosed(EventArgs e)
	{
		attachTimer.Stop();
		if (attached && pm != null)
		{
			cooldownFeature.Disable(pm, baseAddress);
			sunFeature.Disable(pm, baseAddress);
			placementFeature.Disable(pm, baseAddress);
			invincibleFeature.Disable(pm, baseAddress);
			oneHitKillFeature.Disable(pm, baseAddress);
			accelerateFeature.Disable(pm, baseAddress);
			speedFeature.Disable(pm, baseAddress);
			cooldownFeature.Cleanup(pm);
			sunFeature.Cleanup(pm);
			placementFeature.Cleanup(pm);
			invincibleFeature.Cleanup(pm);
			oneHitKillFeature.Cleanup(pm);
			accelerateFeature.Cleanup(pm);
			speedFeature.Cleanup(pm);
			pm.Dispose();
		}
		base.OnClosed(e);
	}

	[DebuggerNonUserCode]
	[GeneratedCode("PresentationBuildTasks", "10.0.12.0")]
	public void InitializeComponent()
	{
		if (!_contentLoaded)
		{
			_contentLoaded = true;
			Uri resourceLocator = new Uri("/pvz_fusion_cheats_wpf;component/mainwindow.xaml", UriKind.Relative);
			Application.LoadComponent(this, resourceLocator);
		}
	}

	[DebuggerNonUserCode]
	[GeneratedCode("PresentationBuildTasks", "10.0.12.0")]
	[EditorBrowsable(EditorBrowsableState.Never)]
	void IComponentConnector.Connect(int connectionId, object target)
	{
		switch (connectionId)
		{
		case 1:
			((Grid)target).MouseLeftButtonDown += Header_MouseLeftButtonDown;
			break;
		case 2:
			Text_Title = (TextBlock)target;
			break;
		case 3:
			Text_SubTitle = (TextBlock)target;
			break;
		case 4:
			StatusDot = (Border)target;
			break;
		case 5:
			StatusLabel = (TextBlock)target;
			break;
		case 6:
			Btn_Language = (Button)target;
			Btn_Language.Click += Language_Click;
			break;
		case 7:
			((Button)target).Click += Min_Click;
			break;
		case 8:
			((Button)target).Click += Close_Click;
			break;
		case 9:
			Text_CooldownTitle = (TextBlock)target;
			break;
		case 10:
			Text_CooldownDesc = (TextBlock)target;
			break;
		case 11:
			Toggle_Cooldown = (ToggleButton)target;
			Toggle_Cooldown.Checked += Feature_Checked;
			Toggle_Cooldown.Unchecked += Feature_Unchecked;
			break;
		case 12:
			Text_SunTitle = (TextBlock)target;
			break;
		case 13:
			Text_SunDesc = (TextBlock)target;
			break;
		case 14:
			Toggle_Sun = (ToggleButton)target;
			Toggle_Sun.Checked += Feature_Checked;
			Toggle_Sun.Unchecked += Feature_Unchecked;
			break;
		case 15:
			Text_PlacementTitle = (TextBlock)target;
			break;
		case 16:
			Text_PlacementDesc = (TextBlock)target;
			break;
		case 17:
			Toggle_Placement = (ToggleButton)target;
			Toggle_Placement.Checked += Feature_Checked;
			Toggle_Placement.Unchecked += Feature_Unchecked;
			break;
		case 18:
			Text_InvincibleTitle = (TextBlock)target;
			break;
		case 19:
			Text_InvincibleDesc = (TextBlock)target;
			break;
		case 20:
			Toggle_Invincible = (ToggleButton)target;
			Toggle_Invincible.Checked += Feature_Checked;
			Toggle_Invincible.Unchecked += Feature_Unchecked;
			break;
		case 21:
			Text_OneHitKillTitle = (TextBlock)target;
			break;
		case 22:
			Text_OneHitKillDesc = (TextBlock)target;
			break;
		case 23:
			Toggle_OneHitKill = (ToggleButton)target;
			Toggle_OneHitKill.Checked += Feature_Checked;
			Toggle_OneHitKill.Unchecked += Feature_Unchecked;
			break;
		case 24:
			Text_AccelerateTitle = (TextBlock)target;
			break;
		case 25:
			Text_AccelerateDesc = (TextBlock)target;
			break;
		case 26:
			Toggle_Accelerate = (ToggleButton)target;
			Toggle_Accelerate.Checked += Feature_Checked;
			Toggle_Accelerate.Unchecked += Feature_Unchecked;
			break;
		case 27:
			Text_SpeedTitle = (TextBlock)target;
			break;
		case 28:
			Text_SpeedDesc = (TextBlock)target;
			break;
		case 29:
			Toggle_Speed = (ToggleButton)target;
			Toggle_Speed.Checked += SpeedFeature_Checked;
			Toggle_Speed.Unchecked += SpeedFeature_Unchecked;
			break;
		case 30:
			Slider_Speed = (Slider)target;
			Slider_Speed.ValueChanged += Slider_Speed_ValueChanged;
			break;
		case 31:
			Text_SpeedValue = (TextBlock)target;
			break;
		case 32:
			Text_SpeedUnit = (TextBlock)target;
			break;
		case 33:
			Btn_AdminRelaunch = (Button)target;
			Btn_AdminRelaunch.Click += Btn_AdminRelaunch_Click;
			break;
		case 34:
			Btn_EnableAll = (Button)target;
			Btn_EnableAll.Click += Btn_EnableAll_Click;
			break;
		case 35:
			Btn_RestoreAll = (Button)target;
			Btn_RestoreAll.Click += Btn_RestoreAll_Click;
			break;
		default:
			_contentLoaded = true;
			break;
		}
	}
}
