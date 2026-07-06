using System.Windows.Input;
using KantinPOS.Client.Commands;
using KantinPOS.Client.Infrastructure;
using KantinPOS.Client.Navigation;
using KantinPOS.Client.Services;

namespace KantinPOS.Client.ViewModels;

public sealed class MainViewModel : ViewModelBase
{
    private readonly INavigationService _navigation;
    private readonly IUiDispatcher _uiDispatcher;
    private PageViewModel _current;
    private ServerConnectionState _serverConnectionState = ServerConnectionState.Reconnecting;
    private string _serverStatusText = "Sunucu: yeniden bağlanıyor";

    public MainViewModel(INavigationService navigation, ServerConnectionStatusService status, IUiDispatcher uiDispatcher)
    {
        _navigation = navigation;
        _uiDispatcher = uiDispatcher;
        _current = navigation.Current;
        NavigationItems = navigation.Items;
        NavigateCommand = new RelayCommand(parameter =>
        {
            if (parameter is NavigationItem item)
            {
                navigation.NavigateTo(item);
            }
        });

        navigation.Navigated += (_, _) => CurrentViewModel = navigation.Current;
        status.StateChanged += (_, state) => _uiDispatcher.Post(() => ApplyServerState(state));
        status.Start();
        ApplyServerState(status.State);
    }

    public IReadOnlyList<NavigationItem> NavigationItems { get; }
    public ICommand NavigateCommand { get; }
    public PageViewModel CurrentViewModel { get => _current; private set { _current = value; OnPropertyChanged(); } }
    public ServerConnectionState ServerConnectionState { get => _serverConnectionState; private set { _serverConnectionState = value; OnPropertyChanged(); } }
    public string ServerStatusText { get => _serverStatusText; private set { _serverStatusText = value; OnPropertyChanged(); } }

    private void ApplyServerState(ServerConnectionState state)
    {
        ServerConnectionState = state;
        ServerStatusText = state switch
        {
            ServerConnectionState.ServerAvailable => "Sunucu: kullanılabilir • Yerel ağ modu",
            ServerConnectionState.Reconnecting => "Sunucu: yeniden bağlanıyor",
            _ => "Sunucu: ulaşılamıyor"
        };
    }
}
