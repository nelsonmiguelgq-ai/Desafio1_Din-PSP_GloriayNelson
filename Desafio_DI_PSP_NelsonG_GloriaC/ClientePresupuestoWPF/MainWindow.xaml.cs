using System;
using System.IO;
using System.IO.Pipes;
using System.Threading.Tasks;
using System.Windows;

namespace ClientePresupuestoWPF
{
    public partial class MainWindow : Window
    {
        public MainWindow()
        {
            InitializeComponent();
            // Opcional: Iniciar la escucha automáticamente al abrir la ventana
            _ = EscucharServidorPipeAsync();
        }

        private async void BtnConectar_Click(object sender, RoutedEventArgs e)
        {
            txtJsonRecibido.Text = "Conectando con el proceso padre...";
            await EscucharServidorPipeAsync();
        }

        private async Task EscucharServidorPipeAsync()
        {
            try
            {
                using (NamedPipeClientStream clientePipe = new NamedPipeClientStream(".", "PipePresupuestosNet", PipeDirection.In))
                {
                    // Se conecta al servidor pipe abierto por la ventana WPF principal
                    await clientePipe.ConnectAsync(5000); // Espera hasta 5 segundos

                    using (StreamReader lector = new StreamReader(clientePipe))
                    {
                        string jsonRecibido = await lector.ReadToEndAsync();

                        // Actualizamos la interfaz gráfica de forma segura
                        Dispatcher.Invoke(() =>
                        {
                            txtJsonRecibido.Text = $"[¡Conexión Exitosa con el Padre!]\n\n{jsonRecibido}";
                        });
                    }
                }
            }
            catch (Exception ex)
            {
                Dispatcher.Invoke(() =>
                {
                    txtJsonRecibido.Text = $"Error de conexión con el padre: {ex.Message}\n\n(Asegúrate de pulsar primero 'Guardar Nota (Serializar)' en la aplicación principal).";
                });
            }
        }
    }
}