using System.Windows;
using KantinPOS.Client.ViewModels;
namespace KantinPOS.Client;
public partial class MainWindow : Window { public MainWindow(MainViewModel vm) { InitializeComponent(); DataContext = vm; } }
