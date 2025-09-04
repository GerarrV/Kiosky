using System.Collections.ObjectModel;
using System.Windows;
using KioscoApp.Application.Services;
using KioscoApp.Domain.Entities;
using KioscoApp.Infrastructure.Services;

namespace KioscoApp.UI.Views;

public partial class StockHistoryWindow : Window
{
    private readonly IStockService _stockService = new StockService();
    private readonly Product _product;
    private readonly ObservableCollection<StockMovement> _items = new();

    public StockHistoryWindow(Product product)
    {
        _product = product;
        InitializeComponent();
        GridHistory.ItemsSource = _items;
        Loaded += OnLoaded;
    }

    private async void OnLoaded(object sender, RoutedEventArgs e)
    {
        TxtTitle.Text = $"Historial de stock - {_product.Name} (Actual: {_product.Stock})";
        var list = await _stockService.GetByProductAsync(_product.Id);
        _items.Clear();
        foreach (var m in list) _items.Add(m);
    }
}
