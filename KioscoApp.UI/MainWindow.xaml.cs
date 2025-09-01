using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;

namespace KioscoApp.UI;

/// <summary>
/// Interaction logic for MainWindow.xaml
/// </summary>
public partial class MainWindow : Window
{
    private readonly DispatcherTimer _timer = new DispatcherTimer();

    public MainWindow()
    {
        InitializeComponent();

        // Clock setup
        _timer.Interval = TimeSpan.FromSeconds(1);
        _timer.Tick += (s, e) => TimeText.Text = DateTime.Now.ToString("HH:mm:ss");
        _timer.Start();

        // Default page
        MainContent.Content = new Views.HomeDashboard();
    }

    private void OpenHome(object sender, RoutedEventArgs e)
        => MainContent.Content = new Views.HomeDashboard();

    private void OpenProducts(object sender, RoutedEventArgs e)
        => MainContent.Content = new Views.ProductsPage();

    private void OpenSales(object sender, RoutedEventArgs e)
        => MainContent.Content = new TextBlock { Text = "Ventas (POS) - próximamente", Margin = new Thickness(16) };

    private void OpenCash(object sender, RoutedEventArgs e)
        => MainContent.Content = new TextBlock { Text = "Caja - próximamente", Margin = new Thickness(16) };

    private void OpenSuppliers(object sender, RoutedEventArgs e)
        => MainContent.Content = new TextBlock { Text = "Proveedores - próximamente", Margin = new Thickness(16) };

    private void OpenReports(object sender, RoutedEventArgs e)
        => MainContent.Content = new TextBlock { Text = "Reportes - próximamente", Margin = new Thickness(16) };

    private void OpenUsers(object sender, RoutedEventArgs e)
        => MainContent.Content = new TextBlock { Text = "Usuarios - próximamente", Margin = new Thickness(16) };

    private void OpenSettings(object sender, RoutedEventArgs e)
        => MainContent.Content = new TextBlock { Text = "Configuración - próximamente", Margin = new Thickness(16) };
}