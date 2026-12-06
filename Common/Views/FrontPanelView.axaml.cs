using Avalonia;
using Avalonia.Controls;
using THERadioReceiver.Common.ViewModels;

namespace THERadioReceiver.Common.Views;

public partial class FrontPanelView : UserControl
{
	private readonly FrontPanelViewModel viewModel = new();

	public FrontPanelView()
	{
		InitializeComponent();
		DataContext = viewModel;
		if( !Design.IsDesignMode )
		{
			AttachedToVisualTree += ( _, _ ) => viewModel.Start();
			DetachedFromVisualTree += ( _, _ ) => viewModel.Stop();
		}
	}
}
