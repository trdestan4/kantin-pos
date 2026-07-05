using System.ComponentModel;
using System.Windows.Controls;
using KantinPOS.Client.ViewModels;

namespace KantinPOS.Client.Views;

public partial class StockIntakeView : UserControl
{
    public StockIntakeView()
    {
        InitializeComponent();
        DataContextChanged += (_, _) => Subscribe();
    }

    private void Subscribe()
    {
        if (DataContext is StockIntakeViewModel viewModel)
        {
            viewModel.PropertyChanged += ViewModelOnPropertyChanged;
        }
    }

    private void ViewModelOnPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(StockIntakeViewModel.ShouldFocusBarcode)
            && sender is StockIntakeViewModel { ShouldFocusBarcode: true })
        {
            BarcodeBox.Focus();
        }
    }
}
