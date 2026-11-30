using System;
using System.IO;
using System.IO.Pipes;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;

namespace ClientepresuWPF
{
    public partial class MainWindow : Window
    {
        public MainWindow()
        {
            InitializeComponent();

            // 1. Al abrir la ventana, buscamos y cargamos los archivos .txt automáticamente
            CargarArchivosTxt();
        }

        private void CargarArchivosTxt()
        {
            try
            {
                // Apunta a la carpeta de salida del ejecutable donde deben estar los .txt
                string carpetaPresupuestos = AppDomain.CurrentDomain.BaseDirectory;

                if (Directory.Exists(carpetaPresupuestos))
                {
                    // Busca todos los ficheros con extensión .txt
                    string[] archivos = Directory.GetFiles(carpetaPresupuestos, "*.txt");

                    lstArchivosTxt.Items.Clear();
                    foreach (string archivo in archivos)
                    {
                        // Añadimos solo el nombre del fichero a la lista visual
                        lstArchivosTxt.Items.Add(Path.GetFileName(archivo));
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error al buscar los archivos: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        // Evento que se dispara al hacer clic en un archivo de la lista
        private void LstArchivosTxt_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (lstArchivosTxt.SelectedItem != null)
            {
                string nombreArchivo = lstArchivosTxt.SelectedItem.ToString();
                string rutaCompleta = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, nombreArchivo);

                if (File.Exists(rutaCompleta))
                {
                    // Leemos el contenido del archivo de texto seleccionado
                    string contenido = File.ReadAllText(rutaCompleta);

                    // Lo mostramos en el cuadro de texto central
                    txtJsonRecibido.Text = $"--- Archivo: {nombreArchivo} ---\n{contenido}";
                }
            }
        }

        // Evento del botón para conectar por Named Pipe con el proceso padre
        private async void BtnConectar_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                if (sender is Button btn)
                    btn.IsEnabled = false;

                using (var clientePipe = new NamedPipeClientStream(".", "PipePresupuestosNet", PipeDirection.In))
                {
                    // Espera la conexión del padre (con un límite de 5 segundos)
                    await clientePipe.ConnectAsync(5000);

                    using (var lector = new StreamReader(clientePipe))
                    {
                        string jsonRecibido = await lector.ReadToEndAsync();

                        Dispatcher.Invoke(() =>
                        {
                            txtJsonRecibido.Text = $"[Desde Named Pipe]:\n{jsonRecibido}";
                            MessageBox.Show($"¡Datos recibidos del padre con éxito!\n\n{jsonRecibido}", "Cliente WPF");
                        });
                    }
                }
            }
            catch (Exception ex)
            {
                Dispatcher.Invoke(() =>
                {
                    MessageBox.Show($"Error al conectar con el pipe del padre: {ex.Message}", "Timeout / Error", MessageBoxButton.OK, MessageBoxImage.Warning);
                });
            }
            finally
            {
                if (sender is Button btn)
                    btn.IsEnabled = true;
            }
        }
    }
}