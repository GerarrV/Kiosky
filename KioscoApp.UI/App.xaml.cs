using System.Configuration;
using System.Data;
using System.IO;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Threading;
using KioscoApp.Infrastructure.Data;

namespace KioscoApp.UI;

/// <summary>
/// Interaction logic for App.xaml
/// </summary>
public partial class App : System.Windows.Application
{
    protected override async void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        // Global exception handlers
        this.DispatcherUnhandledException += OnDispatcherUnhandledException;
        AppDomain.CurrentDomain.UnhandledException += OnDomainUnhandledException;
        TaskScheduler.UnobservedTaskException += OnUnobservedTaskException;

        // Initialize database and seed demo data
        try
        {
            using var context = new KioscoDbContext();
            await DbInitializer.InitializeAsync(context);
        }
        catch (Exception ex)
        {
            LogAndShow(ex, "Error inicializando la base de datos");
        }
    }

    private static string LogPath => Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "app_errors.log");

    private static void LogAndShow(Exception ex, string? context = null)
    {
        try
        {
            var msg = $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] {context}\n{ex}\n\n";
            File.AppendAllText(LogPath, msg);
        }
        catch { /* ignore logging failures */ }

        MessageBox.Show($"{context}: {ex.Message}\n\nRevisá el log en: {LogPath}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
    }

    private static void OnUnobservedTaskException(object? sender, UnobservedTaskExceptionEventArgs e)
    {
        LogAndShow(e.Exception, "Excepción de tarea no observada");
        e.SetObserved();
    }

    private static void OnDomainUnhandledException(object sender, UnhandledExceptionEventArgs e)
    {
        if (e.ExceptionObject is Exception ex)
            LogAndShow(ex, "Excepción no controlada del dominio de la app");
    }

    private static void OnDispatcherUnhandledException(object sender, DispatcherUnhandledExceptionEventArgs e)
    {
        LogAndShow(e.Exception, "Excepción no controlada del Dispatcher");
        e.Handled = true;
    }
}
