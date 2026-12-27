using System.Collections.ObjectModel;
using AuroraTweaks.Core.Providers;
using AuroraTweaks.Infrastructure;

namespace AuroraTweaks.ViewModels;

public sealed class AdapterOption
{
    public AdapterOption(NetworkAdapterInfo adapter) => Adapter = adapter;

    public NetworkAdapterInfo Adapter { get; }
    public string Name => Adapter.Name;
    public string DisplayName => $"{Adapter.Name} — {Adapter.InterfaceDescription} ({Adapter.Status})";
    public override string ToString() => DisplayName;
}

public sealed class AdapterPropertyOption
{
    public AdapterPropertyOption(NetworkAdvancedPropertyInfo property) => Property = property;

    public NetworkAdvancedPropertyInfo Property { get; }
    public string DisplayName => $"{Property.DisplayName} [{Property.RegistryKeyword}]";
    public override string ToString() => DisplayName;
}

/// <summary>Live editor for adapter advanced properties (Jumbo Packet, Flow Control, Interrupt Moderation, and others).</summary>
public sealed class NetworkAdapterEditorViewModel : ObservableObject
{
    private readonly NetworkService _network;
    private readonly ToastService _toast;
    private bool _isOpen;
    private bool _isBusy;
    private AdapterOption? _selectedAdapter;
    private AdapterPropertyOption? _selectedProperty;
    private string _newValue = "";
    private string _statusText = "Open the editor to read the active network adapters.";
    private int _loadVersion;

    public NetworkAdapterEditorViewModel(NetworkService network, ToastService toast)
    {
        _network = network;
        _toast = toast;
        ToggleCommand = new RelayCommand(() => _ = ToggleAsync());
        RefreshCommand = new AsyncRelayCommand(_ => RefreshAsync(), _ => !IsBusy);
        ApplyCommand = new AsyncRelayCommand(_ => ApplyAsync(), _ => !IsBusy && SelectedAdapter is not null && SelectedProperty is not null && !string.IsNullOrWhiteSpace(NewValue));
        ResetValueCommand = new RelayCommand(() => NewValue = SelectedProperty?.Property.DisplayValue ?? SelectedProperty?.Property.RegistryValue ?? "");
    }

    public ObservableCollection<AdapterOption> Adapters { get; } = [];
    public ObservableCollection<AdapterPropertyOption> Properties { get; } = [];

    public RelayCommand ToggleCommand { get; }
    public AsyncRelayCommand RefreshCommand { get; }
    public AsyncRelayCommand ApplyCommand { get; }
    public RelayCommand ResetValueCommand { get; }

    public string ToggleLabel => IsOpen ? "Hide adapter editor" : "Adapter properties";

    public bool IsOpen
    {
        get => _isOpen;
        private set
        {
            if (SetProperty(ref _isOpen, value)) OnPropertyChanged(nameof(ToggleLabel));
        }
    }

    public bool IsBusy
    {
        get => _isBusy;
        private set
        {
            if (SetProperty(ref _isBusy, value))
            {
                RefreshCommand.RaiseCanExecuteChanged();
                ApplyCommand.RaiseCanExecuteChanged();
            }
        }
    }

    public AdapterOption? SelectedAdapter
    {
        get => _selectedAdapter;
        set
        {
            if (!SetProperty(ref _selectedAdapter, value)) return;
            NewValue = "";
            OnPropertyChanged(nameof(CurrentInfo));
            OnPropertyChanged(nameof(AllowedInfo));
            ApplyCommand.RaiseCanExecuteChanged();
            if (value is not null) _ = LoadPropertiesAsync(value.Name);
            else Properties.Clear();
        }
    }

    public AdapterPropertyOption? SelectedProperty
    {
        get => _selectedProperty;
        set
        {
            if (!SetProperty(ref _selectedProperty, value)) return;
            NewValue = value?.Property.DisplayValue ?? value?.Property.RegistryValue ?? "";
            OnPropertyChanged(nameof(CurrentInfo));
            OnPropertyChanged(nameof(AllowedInfo));
            ApplyCommand.RaiseCanExecuteChanged();
        }
    }

    public string NewValue
    {
        get => _newValue;
        set
        {
            if (SetProperty(ref _newValue, value ?? "")) ApplyCommand.RaiseCanExecuteChanged();
        }
    }

    public string StatusText
    {
        get => _statusText;
        private set => SetProperty(ref _statusText, value);
    }

    public string CurrentInfo => SelectedProperty is null
        ? "Choose an adapter and a property. Values are applied with Set-NetAdapterAdvancedProperty."
        : $"Current: display \"{SelectedProperty.Property.DisplayValue}\" · registry value {SelectedProperty.Property.RegistryValue} · keyword {SelectedProperty.Property.RegistryKeyword}";

    public string AllowedInfo => SelectedProperty is null || SelectedProperty.Property.AllowedDisplayValues.Count == 0
        ? "Use a value accepted by the adapter driver. Changing an adapter property can briefly reset the link."
        : "Allowed display values: " + string.Join("  ·  ", SelectedProperty.Property.AllowedDisplayValues);

    private async Task ToggleAsync()
    {
        IsOpen = !IsOpen;
        if (IsOpen && Adapters.Count == 0) await RefreshAsync();
    }

    public async Task RefreshAsync()
    {
        if (IsBusy) return;
        IsBusy = true;
        StatusText = "Reading network adapters…";
        try
        {
            var selectedName = SelectedAdapter?.Name;
            var adapters = await _network.GetAdaptersAsync();
            Adapters.Clear();
            foreach (var adapter in adapters.OrderByDescending(a => string.Equals(a.Status, "Up", StringComparison.OrdinalIgnoreCase)).ThenBy(a => a.Name, StringComparer.OrdinalIgnoreCase))
                Adapters.Add(new AdapterOption(adapter));

            if (Adapters.Count == 0)
            {
                Properties.Clear();
                StatusText = "No network adapters were returned. Run Aurora Tweaks on Windows as administrator.";
                return;
            }

            SelectedAdapter = Adapters.FirstOrDefault(a => string.Equals(a.Name, selectedName, StringComparison.OrdinalIgnoreCase))
                              ?? Adapters.FirstOrDefault(a => string.Equals(a.Adapter.Status, "Up", StringComparison.OrdinalIgnoreCase))
                              ?? Adapters[0];
            await LoadPropertiesAsync(SelectedAdapter.Name);
        }
        catch (Exception ex)
        {
            StatusText = "Adapter scan failed: " + ex.Message;
        }
        finally
        {
            IsBusy = false;
        }
    }

    private async Task LoadPropertiesAsync(string adapterName)
    {
        var version = Interlocked.Increment(ref _loadVersion);
        IsBusy = true;
        StatusText = $"Reading advanced properties for {adapterName}…";
        try
        {
            var selectedKeyword = SelectedProperty?.Property.RegistryKeyword;
            var properties = await _network.GetAdvancedPropertiesAsync(adapterName);
            if (version != _loadVersion) return;

            Properties.Clear();
            foreach (var property in properties) Properties.Add(new AdapterPropertyOption(property));
            SelectedProperty = Properties.FirstOrDefault(p => string.Equals(p.Property.RegistryKeyword, selectedKeyword, StringComparison.OrdinalIgnoreCase))
                               ?? Properties.FirstOrDefault();
            StatusText = Properties.Count == 0
                ? $"No advanced properties were returned for {adapterName}."
                : $"{Properties.Count} editable propert{(Properties.Count == 1 ? "y" : "ies")} on {adapterName}.";
        }
        catch (Exception ex)
        {
            if (version == _loadVersion) StatusText = "Could not read advanced properties: " + ex.Message;
        }
        finally
        {
            if (version == _loadVersion) IsBusy = false;
        }
    }

    private async Task ApplyAsync()
    {
        var adapter = SelectedAdapter;
        var property = SelectedProperty;
        var value = NewValue.Trim();
        if (adapter is null || property is null || value.Length == 0) return;

        if (!DialogService.Confirm(
                "Change network adapter property?",
                $"{adapter.Name} · {property.Property.DisplayName} ({property.Property.RegistryKeyword})\n\n" +
                $"Current value: {property.Property.DisplayValue} ({property.Property.RegistryValue})\nNew value: {value}\n\n" +
                "The adapter driver applies the change immediately. The network link can drop for a few seconds. " +
                "This editor changes the property directly and does not create a revert record; note the current value before you apply.",
                "Apply property"))
            return;

        IsBusy = true;
        StatusText = $"Applying {property.Property.RegistryKeyword} = {value} on {adapter.Name}…";
        try
        {
            var ok = await _network.SetAdvancedPropertyAsync(adapter.Name, property.Property.RegistryKeyword, value);
            if (!ok)
            {
                StatusText = "The adapter rejected the change. Check the allowed values and the registry keyword.";
                _toast.Show("Adapter property change failed.");
                return;
            }

            _toast.Show($"{property.Property.DisplayName} set to {value} on {adapter.Name}.");
            await LoadPropertiesAsync(adapter.Name);
        }
        catch (Exception ex)
        {
            StatusText = "Adapter property change failed: " + ex.Message;
            _toast.Show("Adapter property change failed: " + ex.Message);
        }
        finally
        {
            IsBusy = false;
        }
    }
}
