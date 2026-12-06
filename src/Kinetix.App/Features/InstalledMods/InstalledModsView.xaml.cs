using System.Windows;
using System.Windows.Controls;
using Kinetix.App.Controls;
using Kinetix.App.ViewModels;

namespace Kinetix.App.Features.InstalledMods;

public partial class InstalledModsView : UserControl
{
    public InstalledModsView()
    {
        InitializeComponent();
    }

    private void OnModSwitchToggled(object sender, RoutedEventArgs e)
    {
        if (sender is PlasticToggleSwitch sw &&
            sw.Tag is ModCardItemViewModel item &&
            DataContext is InstalledModsViewModel vm)
        {
            vm.ToggleEnabledCommand.Execute(item);
        }
    }
}
