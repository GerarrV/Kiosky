using System;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using KioscoApp.Application.Services;
using KioscoApp.Domain.Entities;
using KioscoApp.Infrastructure.Services;
using Microsoft.Win32;

namespace KioscoApp.UI.Views;

public partial class ProductsPage : UserControl
{
    private readonly IProductService _service = new ProductService();
    private readonly ObservableCollection<Product> _items = new();

    public ProductsPage()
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
        try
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
        catch (Exception ex)
        {
            MessageBox.Show($"Error al cargar productos: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
        }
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
        var form = new ProductFormWindow { Owner = Window.GetWindow(this), Title = "Nuevo producto" };
        if (form.ShowDialog() == true && form.ResultProduct != null)
        {
            try
            {
                await _service.CreateAsync(form.ResultProduct);
                await LoadDataAsync();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"No se pudo crear el producto: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
    }

    private async void OnEdit(object sender, RoutedEventArgs e)
    {
        var sel = SelectedProduct;
        if (sel == null) return;
        var form = new ProductFormWindow(sel) { Owner = Window.GetWindow(this), Title = "Editar producto" };
        if (form.ShowDialog() == true && form.ResultProduct != null)
        {
            try
            {
                var p = form.ResultProduct;
                p.Id = sel.Id;
                await _service.UpdateAsync(p);
                await LoadDataAsync();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"No se pudo actualizar el producto: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
    }

    private async void OnDelete(object sender, RoutedEventArgs e)
    {
        var sel = SelectedProduct;
        if (sel == null) return;
        if (MessageBox.Show($"¿Eliminar producto '{sel.Name}'?", "Confirmar", MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.Yes)
        {
            try
            {
                await _service.DeleteAsync(sel.Id);
                await LoadDataAsync();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"No se pudo eliminar: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
    }

    private async void OnImportCsv(object sender, RoutedEventArgs e)
    {
        var ofd = new OpenFileDialog { Filter = "CSV (*.csv)|*.csv" };
        if (ofd.ShowDialog(Window.GetWindow(this)) == true)
        {
            try
            {
                await using var fs = File.OpenRead(ofd.FileName);
                var n = await _service.ImportCsvAsync(fs);
                await LoadDataAsync();
                MessageBox.Show($"Importados: {n}");
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error al importar CSV: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
    }

    private async void OnExportCsv(object sender, RoutedEventArgs e)
    {
        var sfd = new SaveFileDialog { Filter = "CSV (*.csv)|*.csv", FileName = "productos.csv" };
        if (sfd.ShowDialog(Window.GetWindow(this)) == true)
        {
            try
            {
                var bytes = await _service.ExportCsvAsync(new ProductFilter
                {
                    Text = string.IsNullOrWhiteSpace(TxtSearch.Text) ? null : TxtSearch.Text,
                    Category = (CmbCategory.SelectedItem as string) == "(Todas)" ? null : CmbCategory.SelectedItem as string
                });
                await File.WriteAllBytesAsync(sfd.FileName, bytes);
                MessageBox.Show("Exportado");
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error al exportar CSV: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
    }

    private async void OnRowDoubleClick(object sender, MouseButtonEventArgs e)
    {
        if (GridProducts.SelectedItem is Product)
        {
            OnEdit(sender, new RoutedEventArgs());
        }
    }

    private async void OnSearchBoxKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter)
        {
            await LoadDataAsync();
            e.Handled = true;
        }
        else if (e.Key == Key.Escape)
        {
            TxtSearch.Text = string.Empty;
            await LoadDataAsync();
            e.Handled = true;
        }
    }
}
