using System;
using System.Windows;
using System.Windows.Controls;
using KioscoApp.Domain.Enums;

namespace KioscoApp.UI.Views;

public partial class AdjustStockWindow : Window
{
    public StockMovementType SelectedType { get; private set; } = StockMovementType.In;
    public int Quantity { get; private set; }
    public string? Note { get; private set; }

    public AdjustStockWindow()
    {
        InitializeComponent();
        Loaded += OnLoaded;
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        // Default selection
        if (CmbType.Items.Count > 0)
            CmbType.SelectedIndex = 0;
        TxtQuantity.Focus();
        TxtQuantity.SelectAll();
    }

    private void OnOk(object sender, RoutedEventArgs e)
    {
        if (CmbType.SelectedItem is ComboBoxItem item && item.Tag is string tag)
        {
            SelectedType = tag switch
            {
                "In" => StockMovementType.In,
                "Out" => StockMovementType.Out,
                "Adjustment" => StockMovementType.Adjustment,
                _ => StockMovementType.In
            };
        }

        if (!int.TryParse(TxtQuantity.Text, out var qty) || qty < 0)
        {
            MessageBox.Show("Cantidad inválida");
            return;
        }
        Quantity = qty;
        Note = string.IsNullOrWhiteSpace(TxtNote.Text) ? null : TxtNote.Text.Trim();
        DialogResult = true;
    }
}
