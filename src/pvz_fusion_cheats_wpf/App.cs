using System;
using System.CodeDom.Compiler;
using System.Diagnostics;
using System.Windows;

namespace pvz_fusion_cheats_wpf;

public class App : Application
{
	[DebuggerNonUserCode]
	[GeneratedCode("PresentationBuildTasks", "10.0.12.0")]
	public void InitializeComponent()
	{
		base.StartupUri = new Uri("pvz_fusion_cheats_wpf/mainwindow.xaml", UriKind.Relative);
	}

	[STAThread]
	[DebuggerNonUserCode]
	[GeneratedCode("PresentationBuildTasks", "10.0.12.0")]
	public static void Main()
	{
		App app = new App();
		app.InitializeComponent();
		app.Run();
	}
}
