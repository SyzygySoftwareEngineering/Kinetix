using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using Kinetix.App.ViewModels;

namespace Kinetix.App.Features.Gallery;

public partial class GalleryView : UserControl
{
    private UniformGrid? _galleryGrid;

    public GalleryView()
    {
        InitializeComponent();
        SizeChanged += (_, _) => UpdateGridColumns();
    }

    private void OnGalleryGridLoaded(object sender, RoutedEventArgs e)
    {
        _galleryGrid = sender as UniformGrid;
        UpdateGridColumns();
    }

    private void UpdateGridColumns()
    {
        if (_galleryGrid is null)
            return;

        _galleryGrid.Columns = ActualWidth >= 1160 ? 3 : 2;
    }

    private async void OnRateStarClick(object sender, RoutedEventArgs e)
    {
        if (sender is Button btn &&
            btn.Tag is string starsStr &&
            int.TryParse(starsStr, out int stars) &&
            btn.DataContext is ModCardItemViewModel item &&
            DataContext is GalleryViewModel vm)
        {
            await vm.RateModAsync(item, stars);
        }
    }
}
