using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using KioscoApp.Application.Services;
using KioscoApp.Domain.Entities;
using KioscoApp.Infrastructure.Services;
using Microsoft.Win32;

namespace KioscoApp.UI.Views;

public partial class ProductsWindow : Window
{
    private readonly IProductService _service = new ProductService();
    private readonly ObservableCollection<Product> _items = new();

    public ProductsWindow()
    {
        InitializeComponent();
        GridProducts.ItemsSource = _items;
        Loaded += OnLoaded;
    }

    private async void OnLoaded(object sender, RoutedEventArgs e)
    {
        await LoadCategoriesAsync();
        await LoadDataAsync();
    }

    private async Task LoadCategoriesAsync()
    {
        var cats = await _service.GetCategoriesAsync();
        CmbCategory.ItemsSource = new[] { "(Todas)" }.Concat(cats).ToList();
        CmbCategory.SelectedIndex = 0;
    }

    private async Task LoadDataAsync()
    {
        var filter = new ProductFilter
        {
            Text = string.IsNullOrWhiteSpace(TxtSearch.Text) ? null : TxtSearch.Text,
            Category = (CmbCategory.SelectedItem as string) == "(Todas)" ? null : CmbCategory.SelectedItem as string
        };
        var list = await _service.GetAllAsync(filter);
        _items.Clear();
        foreach (var p in list) _items.Add(p);
    }

    private async void OnSearch(object sender, RoutedEventArgs e) => await LoadDataAsync();
    private async void OnRefresh(object sender, RoutedEventArgs e)
    {
        TxtSearch.Text = string.Empty;
        if (CmbCategory.Items.Count > 0) CmbCategory.SelectedIndex = 0;
        await LoadDataAsync();
    }

    private Product? SelectedProduct => GridProducts.SelectedItem as Product;

    private async void OnNew(object sender, RoutedEventArgs e)
    {
        var form = new ProductFormWindow { Owner = this };
        if (form.ShowDialog() == true && form.ResultProduct != null)
        {
            await _service.CreateAsync(form.ResultProduct);
            await LoadDataAsync();
        }
    }

    private async void OnEdit(object sender, RoutedEventArgs e)
    {
        var sel = SelectedProduct;
        if (sel == null) return;
        var form = new ProductFormWindow(sel) { Owner = this };
        if (form.ShowDialog() == true && form.ResultProduct != null)
        {
            var p = form.ResultProduct;
            p.Id = sel.Id; // maintain id
            await _service.UpdateAsync(p);
            await LoadDataAsync();
        }
    }

    private async void OnDelete(object sender, RoutedEventArgs e)
    {
        var sel = SelectedProduct;
        if (sel == null) return;
        if (MessageBox.Show($"¿Eliminar producto '{sel.Name}'?", "Confirmar", MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.Yes)
        {
            await _service.DeleteAsync(sel.Id);
            await LoadDataAsync();
        }
    }

    private async void OnImportCsv(object sender, RoutedEventArgs e)
    {
        var ofd = new OpenFileDialog { Filter = "CSV (*.csv)|*.csv" };
        if (ofd.ShowDialog(this) == true)
        {
            await using var fs = File.OpenRead(ofd.FileName);
            var n = await _service.ImportCsvAsync(fs);
            await LoadDataAsync();
            MessageBox.Show($"Importados: {n}");
        }
    }

    private async void OnExportCsv(object sender, RoutedEventArgs e)
    {
        var sfd = new SaveFileDialog { Filter = "CSV (*.csv)|*.csv", FileName = "productos.csv" };
        if (sfd.ShowDialog(this) == true)
        {
            var bytes = await _service.ExportCsvAsync(new ProductFilter
            {
                Text = string.IsNullOrWhiteSpace(TxtSearch.Text) ? null : TxtSearch.Text,
                Category = (CmbCategory.SelectedItem as string) == "(Todas)" ? null : CmbCategory.SelectedItem as string
            });
            await File.WriteAllBytesAsync(sfd.FileName, bytes);
            MessageBox.Show("Exportado");
        }
    }
}
