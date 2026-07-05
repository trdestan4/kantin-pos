using System.Windows.Input;
using KantinPOS.Client.Commands;
using KantinPOS.Client.Navigation;
using KantinPOS.Client.Services;
namespace KantinPOS.Client.ViewModels;
public sealed class MainViewModel : ViewModelBase
{
    private readonly INavigationService _navigation; private readonly ServerConnectionStatusService _status; private PageViewModel _current; private string _serverStatusText="Sunucu: yeniden bağlanıyor";
    public MainViewModel(INavigationService navigation, ServerConnectionStatusService status){ _navigation=navigation; _status=status; _current=navigation.Current; NavigationItems=navigation.Items; NavigateCommand=new RelayCommand(p=>{ if(p is NavigationItem i) navigation.NavigateTo(i);}); navigation.Navigated += (_,_)=>{ CurrentViewModel=navigation.Current;}; _=RefreshServerStatusAsync(); }
    public IReadOnlyList<NavigationItem> NavigationItems { get; } public ICommand NavigateCommand { get; }
    public PageViewModel CurrentViewModel { get=>_current; private set{_current=value; OnPropertyChanged();} }
    public string ServerStatusText { get=>_serverStatusText; private set{_serverStatusText=value; OnPropertyChanged();} }
    private async Task RefreshServerStatusAsync(){ ServerStatusText="Sunucu: yeniden bağlanıyor"; var state=await _status.CheckAsync(CancellationToken.None); ServerStatusText=state switch { ServerConnectionState.ServerAvailable => "Sunucu: kullanılabilir • Yerel ağ modu", ServerConnectionState.Reconnecting => "Sunucu: yeniden bağlanıyor", _ => "Sunucu: ulaşılamıyor" }; }
}
