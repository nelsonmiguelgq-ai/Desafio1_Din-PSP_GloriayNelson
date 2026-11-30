using Desafio_DI_PSP_NelsonG_GloriaC.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using System;
using System.Windows;

namespace Desafio_DI_PSP_NelsonG_GloriaC
{
    /// <summary>
    /// Interaction logic for App.xaml
    /// </summary>
    public partial class App : Application
    {
        private const string CadenaConexion =
            "Server=localhost;Database=bdatos_inicio;Uid=root;Pwd=271020;";

        public static IServiceProvider proveedorServicios { get; private set; } = null!;

        protected override void OnStartup(StartupEventArgs arg)
        {
            try
            {
                base.OnStartup(arg);

                ServiceCollection servicios = new ServiceCollection();

                servicios.AddPooledDbContextFactory<EscuelaBasicContext>(ConfiContext);

                proveedorServicios = servicios.BuildServiceProvider();

                // Mostramos la ventana principal de forma controlada
                new MainWindow().Show();
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.ToString(), "Error crítico al arrancar", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        // Este método configura la conexión a MySQL
        private void ConfiContext(DbContextOptionsBuilder opciones)
        {
            opciones.UseMySql(CadenaConexion, ServerVersion.AutoDetect(CadenaConexion));
        }
    }
}