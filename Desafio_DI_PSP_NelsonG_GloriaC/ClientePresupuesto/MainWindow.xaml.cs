using System.IO;
using System.IO.Pipes;
using System.Text;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using System.Windows.Shapes;

namespace ClientePresupuesto
{
    /// <summary>
    /// Interaction logic for MainWindow.xaml
    /// </summary>
    public partial class MainWindow : Window
    {
        public MainWindow()
        {
            InitializeComponent();
        }
    }
}
using System;
using System.IO;
using System.IO.Pipes;
using System.Text.Json;
using System.Threading.Tasks;

class Program
{
    static async Task Main(string[] args)
    {
        Console.WriteLine("[HIJO/CLIENTE] Iniciando proceso hijo...");
        Console.WriteLine("[HIJO/CLIENTE] Conectando con el Servidor WPF mediante Named Pipes...");

        try
        {
            // Nos conectamos al Named Pipe abierto por el proceso padre (WPF)
            using (NamedPipeClientStream clientePipe = new NamedPipeClientStream(".", "PipePresupuestosNet", PipeDirection.In))
            {
                await clientePipe.ConnectAsync();
                Console.WriteLine("[HIJO/CLIENTE] ¡Conexión establecida con éxito con el Padre!");

                using (StreamReader lector = new StreamReader(clientePipe))
                {
                    string jsonRecibido = await lector.ReadToEndAsync();

                    Console.WriteLine("\n[HIJO/CLIENTE] JSON recibido del Servidor:");
                    Console.WriteLine("--------------------------------------------------");
                    Console.WriteLine(jsonRecibido);
                    Console.WriteLine("--------------------------------------------------");

                    // Deserializamos el JSON recibido para demostrar que el hijo lo procesa
                    var datos = JsonSerializer.Deserialize<PresupuestoDetalladoDTO>(jsonRecibido);
                    if (datos != null)
                    {
                        Console.WriteLine($"\n[HIJO/CLIENTE] Deserialización Exitosa:");
                        Console.WriteLine($" -> Presupuesto ID: {datos.IdPresupuesto}");
                        Console.WriteLine($" -> Nota del Usuario: {datos.NotaPersonalizada}");
                    }
                }
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[HIJO/CLIENTE] Error: {ex.Message}");
        }

        Console.WriteLine("\n[HIJO/CLIENTE] Proceso finalizado. Presiona cualquier tecla para cerrar...");
        Console.ReadKey();
    }
}

// Clase espejo para deserializar el JSON en el hijo
public class PresupuestoDetalladoDTO
{
    public int IdPresupuesto { get; set; }
    public string Codigo { get; set; }
    public decimal TotalGeneral { get; set; }
    public string NotaPersonalizada { get; set; }
    public DateTime FechaExportacion { get; set; }
}