using System.Configuration;
using System.Data;
using System.Windows;

namespace ClientepresuWPF
{
    /// <summary>
    /// Interaction logic for App.xaml
    /// </summary>
    public partial class App : Application
    {
        protected override void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);

            // Esto intercepta cualquier error invisible que mate al hijo al arrancar
            AppDomain.CurrentDomain.UnhandledException += (sender, args) =>
            {
                Exception ex = (Exception)args.ExceptionObject;
                MessageBox.Show($"¡CRASH EN EL HIJO!\n\nMensaje: {ex.Message}\n\nDetalles:\n{ex.StackTrace}",
                                "Error Crítico en Ventana Hija",
                                MessageBoxButton.OK,
                                MessageBoxImage.Error);
            };
        }
    }
}


