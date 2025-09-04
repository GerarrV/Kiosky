using System;
using System.Globalization;
using System.IO;
using System.Windows;
using System.Windows.Media.Imaging;
using KioscoApp.Domain.Entities;
using KioscoApp.Application.Services;
using KioscoApp.Infrastructure.Services;
using Microsoft.Win32;

namespace KioscoApp.UI.Views;

public partial class ProductFormWindow : Window
{
    public Product? ResultProduct { get; private set; }
    private readonly ISupplierService _supplierService = new SupplierService();
    private int? _initialSupplierId;

    public ProductFormWindow()
    {
        InitializeComponent();
    }

    public ProductFormWindow(Product existing) : this()
    {
        TxtBarcode.Text = existing.Barcode;
        TxtName.Text = existing.Name;
        TxtCategory.Text = existing.Category;
        TxtPurchase.Text = existing.PurchasePrice.ToString(CultureInfo.InvariantCulture);
        TxtSale.Text = existing.SalePrice.ToString(CultureInfo.InvariantCulture);
        TxtStock.Text = existing.Stock.ToString(CultureInfo.InvariantCulture);
        TxtMin.Text = existing.StockMinimum.ToString(CultureInfo.InvariantCulture);
        ChkActive.IsChecked = existing.IsActive;
        TxtMax.Text = existing.StockMaximum?.ToString(CultureInfo.InvariantCulture) ?? string.Empty;
        TxtBrand.Text = existing.Brand ?? string.Empty;
        DtExpiration.SelectedDate = existing.ExpirationDate?.Date;
        _initialSupplierId = existing.SupplierId;
        ChkFeatured.IsChecked = existing.IsFeatured;
        if (!string.IsNullOrWhiteSpace(existing.MainImagePath))
        {
            TxtImagePath.Text = existing.MainImagePath;
            TryLoadPreview(existing.MainImagePath);
        }
        UpdateMargin();
    }

    private async void OnWindowLoaded(object sender, RoutedEventArgs e)
    {
        await LoadSuppliersAsync();
        if (_initialSupplierId.HasValue)
        {
            CmbSupplier.SelectedValue = _initialSupplierId.Value;
        }
        // Focus first field for faster data entry
        TxtBarcode.Focus();
        TxtBarcode.SelectAll();
    }

    private async Task LoadSuppliersAsync()
    {
        try
        {
            var list = await _supplierService.GetAllAsync();
            CmbSupplier.ItemsSource = list;
        }
        catch (Exception ex)
        {
            MessageBox.Show($"No se pudieron cargar los proveedores: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private void OnSave(object sender, RoutedEventArgs e)
    {
        if (string.IsNullOrWhiteSpace(TxtName.Text))
        {
            MessageBox.Show("Nombre es requerido");
            return;
        }
        if (!decimal.TryParse(TxtPurchase.Text, NumberStyles.Any, CultureInfo.InvariantCulture, out var purchase))
        {
            MessageBox.Show("Precio de compra inválido");
            return;
        }
        if (!decimal.TryParse(TxtSale.Text, NumberStyles.Any, CultureInfo.InvariantCulture, out var sale))
        {
            MessageBox.Show("Precio de venta inválido");
            return;
        }
        if (!int.TryParse(TxtStock.Text, NumberStyles.Any, CultureInfo.InvariantCulture, out var stock))
        {
            MessageBox.Show("Stock inválido");
            return;
        }
        if (!int.TryParse(TxtMin.Text, NumberStyles.Any, CultureInfo.InvariantCulture, out var min))
        {
            MessageBox.Show("Stock mínimo inválido");
            return;
        }
        int? max = null;
        if (!string.IsNullOrWhiteSpace(TxtMax.Text))
        {
            if (int.TryParse(TxtMax.Text, NumberStyles.Any, CultureInfo.InvariantCulture, out var parsed))
                max = parsed;
            else
            {
                MessageBox.Show("Stock máximo inválido");
                return;
            }
        }
        DateTime? expiration = DtExpiration.SelectedDate;

        // If image path is absolute outside app folder, copy to Images and store relative path
        var imagePath = string.IsNullOrWhiteSpace(TxtImagePath.Text) ? null : TxtImagePath.Text;
        if (!string.IsNullOrWhiteSpace(imagePath) && File.Exists(imagePath) && !IsUnderBaseDirectory(imagePath))
        {
            try
            {
                var baseDir = AppDomain.CurrentDomain.BaseDirectory;
                var imagesDir = Path.Combine(baseDir, "Images");
                Directory.CreateDirectory(imagesDir);
                var ext = Path.GetExtension(imagePath);
                var newName = Guid.NewGuid().ToString("N") + ext;
                var dest = Path.Combine(imagesDir, newName);
                File.Copy(imagePath, dest, overwrite: true);
                imagePath = Path.Combine("Images", newName);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"No se pudo copiar la imagen: {ex.Message}");
                return;
            }
        }

        ResultProduct = new Product
        {
            Barcode = TxtBarcode.Text?.Trim() ?? string.Empty,
            Name = TxtName.Text.Trim(),
            Category = TxtCategory.Text?.Trim() ?? string.Empty,
            PurchasePrice = purchase,
            SalePrice = sale,
            Stock = stock,
            StockMinimum = min,
            IsActive = ChkActive.IsChecked == true,
            StockMaximum = max,
            Brand = string.IsNullOrWhiteSpace(TxtBrand.Text) ? null : TxtBrand.Text.Trim(),
            ExpirationDate = expiration,
            IsFeatured = ChkFeatured.IsChecked == true,
            MainImagePath = imagePath,
            SupplierId = CmbSupplier.SelectedValue is int id ? id : null
        };
        DialogResult = true;
    }

    private void OnCancel(object sender, RoutedEventArgs e)
    {
        DialogResult = false;
    }

    private void OnPriceChanged(object sender, System.Windows.Controls.TextChangedEventArgs e)
    {
        UpdateMargin();
    }

    private void UpdateMargin()
    {
        if (decimal.TryParse(TxtPurchase.Text, NumberStyles.Any, CultureInfo.InvariantCulture, out var purchase)
            && decimal.TryParse(TxtSale.Text, NumberStyles.Any, CultureInfo.InvariantCulture, out var sale)
            && purchase > 0)
        {
            var margin = (sale - purchase) / purchase * 100m;
            TxtMargin.Text = margin.ToString("0.##", CultureInfo.InvariantCulture);
        }
        else
        {
            TxtMargin.Text = string.Empty;
        }
    }

    private void OnSelectImage(object sender, RoutedEventArgs e)
    {
        var ofd = new OpenFileDialog
        {
            Filter = "Imágenes|*.png;*.jpg;*.jpeg;*.bmp;*.gif",
            Title = "Seleccionar imagen"
        };
        if (ofd.ShowDialog(this) == true)
        {
            TxtImagePath.Text = ofd.FileName;
            TryLoadPreview(ofd.FileName);
        }
    }

    private void TryLoadPreview(string path)
    {
        try
        {
            var img = new BitmapImage();
            img.BeginInit();
            img.CacheOption = BitmapCacheOption.OnLoad;
            if (!Path.IsPathRooted(path))
            {
                path = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, path);
            }
            img.UriSource = new Uri(path);
            img.EndInit();
            ImgPreview.Source = img;
        }
        catch
        {
            ImgPreview.Source = null;
        }
    }

    private static bool IsUnderBaseDirectory(string path)
    {
        try
        {
            var baseDir = AppDomain.CurrentDomain.BaseDirectory.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
            var full = Path.GetFullPath(path).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
            return full.StartsWith(baseDir, StringComparison.OrdinalIgnoreCase);
        }
        catch { return false; }
    }
}
