using System;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Threading.Tasks;
using KioscoApp.Application.Services;
using KioscoApp.Domain.Entities;
using KioscoApp.Domain.Enums;

namespace KioscoApp.UI.Views;

public partial class SalesWindow : Window
{
    private readonly IProductService _productService;
    private readonly ISaleService _saleService;
    private readonly ObservableCollection<CartItem> _cart = new();

    public SalesWindow()
    {
        InitializeComponent();
        _productService = new KioscoApp.Infrastructure.Services.ProductService();
        _saleService = new KioscoApp.Infrastructure.Services.SaleService();
        GridCart.ItemsSource = _cart;
        GridCart.CellEditEnding += GridCart_CellEditEnding;
        UpdateTotals();
        TxtBarcode.Focus();
    }

    private async void OnAddByBarcode(object sender, RoutedEventArgs e)
        => await AddByBarcodeAsync();

    private async void OnBarcodeKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter)
        {
            await AddByBarcodeAsync();
            e.Handled = true;
        }
    }

    private async Task AddByBarcodeAsync()
    {
        var code = TxtBarcode.Text?.Trim();
        if (string.IsNullOrWhiteSpace(code)) return;

        try
        {
            var p = await _productService.GetByBarcodeAsync(code);
            if (p == null)
            {
                MessageBox.Show("Producto no encontrado", "Ventas", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }
            var existing = _cart.FirstOrDefault(x => x.ProductId == p.Id);
            if (existing != null)
            {
                existing.Quantity += 1;
                existing.NotifyAll();
            }
            else
            {
                _cart.Add(new CartItem
                {
                    ProductId = p.Id,
                    Barcode = p.Barcode,
                    Name = p.Name,
                    UnitPrice = p.SalePrice,
                    Quantity = 1
                });
            }
            UpdateTotals();
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Error", MessageBoxButton.OK, MessageBoxImage.Error);
        }
        finally
        {
            TxtBarcode.Clear();
            TxtBarcode.Focus();
        }
    }

    private void GridCart_CellEditEnding(object? sender, DataGridCellEditEndingEventArgs e)
    {
        if (e.Row.Item is CartItem item)
        {
            // Ensure quantity is integer >= 1
            if (e.Column is DataGridTextColumn && e.EditingElement is TextBox tb)
            {
                if (!int.TryParse(tb.Text, out var q) || q < 1) q = 1;
                item.Quantity = q;
                item.NotifyAll();
            }
            UpdateTotals();
        }
    }

    private void OnRemoveSelected(object sender, RoutedEventArgs e)
    {
        if (GridCart.SelectedItem is CartItem item)
        {
            _cart.Remove(item);
            UpdateTotals();
        }
    }

    private void UpdateTotals()
    {
        var total = _cart.Sum(i => i.LineTotal);
        TxtTotal.Text = $"${total:0.##}";
    }

    private async void OnConfirmSale(object sender, RoutedEventArgs e)
    {
        if (_cart.Count == 0)
        {
            MessageBox.Show("No hay ítems en el carrito", "Ventas", MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        var payment = PaymentMethod.Cash;
        if (CmbPayment.SelectedItem is ComboBoxItem cbi && cbi.Tag is string tag)
        {
            if (!Enum.TryParse<PaymentMethod>(tag, out payment)) payment = PaymentMethod.Cash;
        }

        var req = new SaleCreateRequest
        {
            PaymentMethod = payment,
            Items = _cart.Select(i => new SaleItemRequest
            {
                ProductId = i.ProductId,
                Quantity = i.Quantity,
                UnitPrice = i.UnitPrice
            }).ToList()
        };

        try
        {
            var sale = await _saleService.CreateAsync(req);
            MessageBox.Show($"Venta registrada (ID {sale.Id})", "Ventas", MessageBoxButton.OK, MessageBoxImage.Information);
            _cart.Clear();
            UpdateTotals();
            TxtBarcode.Focus();
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Error", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private class CartItem : INotifyPropertyChanged
    {
        public int ProductId { get; set; }
        public string Barcode { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public decimal UnitPrice { get; set; }
        private int _quantity;
        public int Quantity
        {
            get => _quantity;
            set { _quantity = value; OnPropertyChanged(nameof(Quantity)); OnPropertyChanged(nameof(LineTotal)); }
        }
        public decimal LineTotal => UnitPrice * Quantity;

        public event PropertyChangedEventHandler? PropertyChanged;
        protected void OnPropertyChanged(string name) => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
        public void NotifyAll()
        {
            OnPropertyChanged(nameof(Quantity));
            OnPropertyChanged(nameof(LineTotal));
        }
    }
}
