using System.Windows.Input;
using KantinPOS.Client.Commands;
using KantinPOS.Client.Navigation;
using KantinPOS.Client.Services;

namespace KantinPOS.Client.ViewModels;

public sealed class MainViewModel : ViewModelBase
{
    private readonly INavigationService _navigation;
    private PageViewModel _current;
    private string _serverStatusText = "Sunucu: yeniden bağlanıyor";
    public MainViewModel(INavigationService navigation, ServerConnectionStatusService status)
    {
        _navigation = navigation;
        _current = navigation.Current;
        NavigationItems = navigation.Items;
        NavigateCommand = new RelayCommand(p => { if (p is NavigationItem i) navigation.NavigateTo(i); });
        navigation.Navigated += (_, _) => CurrentViewModel = navigation.Current;
        status.StateChanged += (_, state) => ServerStatusText = Format(state);
        status.Start();
        ServerStatusText = Format(status.State);
    }
    public IReadOnlyList<NavigationItem> NavigationItems { get; }
    public ICommand NavigateCommand { get; }
    public PageViewModel CurrentViewModel { get => _current; private set { _current = value; OnPropertyChanged(); } }
    public string ServerStatusText { get => _serverStatusText; private set { _serverStatusText = value; OnPropertyChanged(); } }
    private static string Format(ServerConnectionState state) => state switch
    {
        ServerConnectionState.ServerAvailable => "Sunucu: kullanılabilir • Yerel ağ modu",
        ServerConnectionState.Reconnecting => "Sunucu: yeniden bağlanıyor",
        _ => "Sunucu: ulaşılamıyor"
    };
}
