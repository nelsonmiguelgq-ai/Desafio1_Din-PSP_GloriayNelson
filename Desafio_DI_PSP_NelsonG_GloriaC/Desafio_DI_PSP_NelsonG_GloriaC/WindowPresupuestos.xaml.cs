using Desafio_DI_PSP_NelsonG_GloriaC.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using System;
using System.Diagnostics;
using System.IO;
using System.IO.Pipes;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;

namespace Desafio_DI_PSP_NelsonG_GloriaC
{
    public partial class WindowPresupuestos : Window
    {
        private readonly IDbContextFactory<EscuelaBasicContext> _dbContextFactory;

        public WindowPresupuestos()
        {
            InitializeComponent();
            _dbContextFactory = App.proveedorServicios.GetRequiredService<IDbContextFactory<EscuelaBasicContext>>();
            _ = CargarPresupuestosAsync();
        }

        private async Task CargarPresupuestosAsync()
        {
            try
            {
                using (var context = _dbContextFactory.CreateDbContext())
                {
                    // Cargamos los presupuestos junto con sus detalles asociados
                    var lista = await context.Presupuestos
                                             .Include(p => p.PresupuestoDetalles)
                                             .AsNoTracking()
                                             .OrderBy(p => p.IdPresupuesto)
                                             .ToListAsync();

                    NavPresupuestos.ItemsSource = lista;
                    txtEstadoPresupuestos.Text = $"Presupuestos cargados ({lista.Count}) - {DateTime.Now:HH:mm:ss}";
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error al cargar presupuestos: {ex.InnerException?.Message ?? ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private async void BtnRecargar_Click(object sender, RoutedEventArgs e)
        {
            await CargarPresupuestosAsync();
        }

        private void BtnVerDetallesJson_Click(object sender, RoutedEventArgs e)
        {
            if (NavPresupuestos.SelectedItem is Presupuesto presupuestoSeleccionado)
            {
                try
                {
                    // Opciones para evitar referencias circulares al serializar entidades relacionadas de EF Core
                    var opcionesJson = new JsonSerializerOptions
                    {
                        WriteIndented = true,
                        ReferenceHandler = System.Text.Json.Serialization.ReferenceHandler.IgnoreCycles
                    };

                    // Serializamos el objeto completo a formato JSON
                    string jsonPresupuesto = JsonSerializer.Serialize(presupuestoSeleccionado, opcionesJson);

                    // Mostramos el JSON generado (este mismo string es el que puedes enviar por Named Pipes)
                    MessageBox.Show(jsonPresupuesto, $"JSON del Presupuesto #{presupuestoSeleccionado.Codigo}", MessageBoxButton.OK, MessageBoxImage.Information);
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Error al serializar a JSON: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
            else
            {
                MessageBox.Show("Por favor, selecciona un presupuesto de la lista.", "Aviso", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        private async void BtnEliminar_Click(object sender, RoutedEventArgs e)
        {
            if (NavPresupuestos.SelectedItem is Presupuesto presupuestoSeleccionado)
            {
                var resultado = MessageBox.Show($"¿Deseas eliminar el presupuesto con código {presupuestoSeleccionado.Codigo}?", "Confirmar", MessageBoxButton.YesNo, MessageBoxImage.Question);

                if (resultado == MessageBoxResult.Yes)
                {
                    try
                    {
                        using (var context = _dbContextFactory.CreateDbContext())
                        {
                            var presupuestoDb = await context.Presupuestos
                                .Include(p => p.PresupuestoDetalles)
                                .FirstOrDefaultAsync(p => p.IdPresupuesto == presupuestoSeleccionado.IdPresupuesto);

                            if (presupuestoDb != null)
                            {
                                // Borramos los detalles dependientes primero si no hay cascada en BD
                                context.PresupuestoDetalles.RemoveRange(presupuestoDb.PresupuestoDetalles);
                                context.Presupuestos.Remove(presupuestoDb);
                                await context.SaveChangesAsync();
                            }
                        }

                        await CargarPresupuestosAsync();
                        txtEstadoPresupuestos.Text = "Presupuesto eliminado correctamente.";
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show($"Error al eliminar: {ex.InnerException?.Message ?? ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
                    }
                }
            }
            else
            {
                MessageBox.Show("Selecciona un presupuesto para eliminar.", "Aviso", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }


        private void BtnGuardarNotaJson_Click(object sender, RoutedEventArgs e)
        {
            // 1. Comprobamos que hay un presupuesto seleccionado en la tabla
            if (NavPresupuestos.SelectedItem is Presupuesto presupuestoSeleccionado)
            {
                try
                {
                    // Creamos la nota vinculada a los datos del presupuesto seleccionado y al TextBox
                    var nuevaNota = new NotaPresupuesto
                    {
                        IdPresupuesto = presupuestoSeleccionado.IdPresupuesto,
                        CodigoPresupuesto = presupuestoSeleccionado.Codigo.ToString(),
                        Titulo = $"Nota de Seguimiento - Presupuesto #{presupuestoSeleccionado.Codigo}",
                        Contenido = txtContenidoNota.Text, // <--- AQUÍ LEEMOS TU BLOQUE DE TEXTO LIBRE
                        FechaCreacion = DateTime.Now
                    };

                    // Opciones para que el JSON guardado tenga formato legible (con sangrías)
                    var opciones = new JsonSerializerOptions { WriteIndented = true };

                    // SERIALIZACIÓN: Convertimos el objeto C# a texto plano JSON
                    string jsonString = JsonSerializer.Serialize(nuevaNota, opciones);

                    // Definimos la ruta y el nombre único del archivo (ej: nota_presupuesto_5.json)
                    string nombreArchivo = $"nota_presupuesto_{presupuestoSeleccionado.IdPresupuesto}.json";
                    string rutaArchivo = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, nombreArchivo);

                    // Guardamos el archivo físicamente en el disco
                    File.WriteAllText(rutaArchivo, jsonString);

                    MessageBox.Show($"¡Archivo '{nombreArchivo}' creado y serializado con éxito!", "Serialización JSON", MessageBoxButton.OK, MessageBoxImage.Information);
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Error al serializar y guardar: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }


        }
        private void BtnLeerNotaJson_Click(object sender, RoutedEventArgs e)
        {
            if (NavPresupuestos.SelectedItem is Presupuesto presupuestoSeleccionado)
            {
                try
                {
                    string nombreArchivo = $"nota_presupuesto_{presupuestoSeleccionado.IdPresupuesto}.json";
                    string rutaArchivo = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, nombreArchivo);

                    // Verificamos si el archivo físico existe
                    if (File.Exists(rutaArchivo))
                    {
                        // Leemos el contenido del archivo JSON
                        string jsonString = File.ReadAllText(rutaArchivo);

                        // DESERIALIZACIÓN: Convertimos el texto JSON otra vez en un objeto C#
                        NotaPresupuesto? notaRecuperada = JsonSerializer.Deserialize<NotaPresupuesto>(jsonString);

                        if (notaRecuperada != null)

                        {
                            txtContenidoNota.Text = notaRecuperada.Contenido;
                            MessageBox.Show($"[¡Nota Deserializada con Éxito!]\n\n" +
                                            $"Presupuesto ID: {notaRecuperada.IdPresupuesto}\n" +
                                            $"Código: #{notaRecuperada.CodigoPresupuesto}\n" +
                                            $"Título: {notaRecuperada.Titulo}\n" +
                                            $"Mensaje: {notaRecuperada.Contenido}\n" +
                                            $"Fecha: {notaRecuperada.FechaCreacion}",
                                            "Lectura / Deserialización JSON",
                                            MessageBoxButton.OK,
                                            MessageBoxImage.Information);
                        }
                    }
                    else
                    {
                        MessageBox.Show("Aún no existe un archivo JSON guardado para este presupuesto. Pulsa primero el botón de 'Guardar Nota'.", "Archivo no encontrado", MessageBoxButton.OK, MessageBoxImage.Warning);
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Error al leer y deserializar el archivo: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
            else
            {
                MessageBox.Show("Por favor, selecciona un presupuesto de la lista para leer su nota.", "Aviso", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }



        private void BtnGuardarTxt_Click(object sender, RoutedEventArgs e)
        {
            if (NavPresupuestos.SelectedItem is Presupuesto p)
            {
                try
                {
                    string nombreArchivo = $"presupuesto_{p.IdPresupuesto}.txt";
                    string rutaArchivo = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, nombreArchivo);

                    // Guardamos todo el contenido modificado del TextBox directamente en el archivo
                    File.WriteAllText(rutaArchivo, txtContenidoNota.Text);

                    ActualizarListaArchivos();
                    MessageBox.Show($"¡Archivo '{nombreArchivo}' guardado y actualizado con éxito!", "Bloc de Notas", MessageBoxButton.OK, MessageBoxImage.Information);
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Error al guardar el archivo: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
            else
            {
                MessageBox.Show("Selecciona un presupuesto de la tabla antes de guardar.", "Aviso", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        private void BtnLeerTxt_Click(object sender, RoutedEventArgs e)
        {
            if (NavPresupuestos.SelectedItem is Presupuesto p)
            {
                try
                {
                    // Nombramos el archivo usando el ID único del presupuesto seleccionado
                    string nombreArchivo = $"presupuesto_{p.IdPresupuesto}.txt";
                    txtNombreArchivo.Text = nombreArchivo;
                    string rutaArchivo = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, nombreArchivo);

                    if (File.Exists(rutaArchivo))
                    {
                        // Si ya habías guardado notas editadas antes, las cargamos
                        txtContenidoNota.Text = File.ReadAllText(rutaArchivo);
                    }
                    else
                    {
                        // Si es la primera vez, creamos una plantilla editable con los datos de la tabla
                        string plantilla = $"=== NOTA / PRESUPUESTO ID: {p.IdPresupuesto} ===\n" +
                                           $"Código: {p.Codigo}\n" +
                                           $"Cliente ID: {p.IdCliente}\n" +
                                           $"Fecha: {p.Fecha}\n" +
                                           $"Estado: {p.Estado}\n" +
                                           $"Total General: {p.Total}\n\n" +
                                           $"[Escribe tus notas u observaciones editables aquí...]";
                        txtContenidoNota.Text = plantilla;
                    }

                    ActualizarListaArchivos();
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Error al cargar los datos del presupuesto: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
            else
            {
                MessageBox.Show("Por favor, selecciona primero un presupuesto de la tabla superior.", "Aviso", MessageBoxButton.OK, MessageBoxImage.Warning);
            }


        }

        private void BtnCargarDesdePc_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                // Creamos el explorador de archivos de Windows (WPF OpenFileDialog)
                Microsoft.Win32.OpenFileDialog openFileDialog = new Microsoft.Win32.OpenFileDialog
                {
                    Filter = "Archivos de texto (*.txt)|*.txt|Todos los archivos (*.*)|*.*",
                    Title = "Seleccionar documento de texto"
                };

                // Si el usuario selecciona un archivo y pulsa "Abrir"
                if (openFileDialog.ShowDialog() == true)
                {
                    string rutaCompleta = openFileDialog.FileName;

                    // Leemos el contenido de texto plano del archivo seleccionado
                    string contenido = File.ReadAllText(rutaCompleta);

                    // Volcamos el texto en el cuadro de edición grande
                    txtContenidoNota.Text = contenido;

                    // Actualizamos la caja de texto superior con el nombre del archivo
                    string nombreSolo = Path.GetFileName(rutaCompleta);
                    txtNombreArchivo.Text = nombreSolo;

                    MessageBox.Show($"¡Archivo '{nombreSolo}' cargado con éxito desde tu equipo!", "Archivo Abierto", MessageBoxButton.OK, MessageBoxImage.Information);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error al abrir el archivo del equipo: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void ActualizarListaArchivos()
        {
            try
            {
                string directorio = AppDomain.CurrentDomain.BaseDirectory;
                var archivos = Directory.GetFiles(directorio, "presupuesto_*.txt");

                List<string> nombresArchivos = new List<string>();
                foreach (var archivo in archivos)
                {
                    nombresArchivos.Add(Path.GetFileName(archivo));
                }

                LstArchivosGuardados.ItemsSource = nombresArchivos;
            }
            catch (Exception)
            {
                // Control de excepciones silencioso para la lista de archivos
            }
        }

        private void LstArchivosGuardados_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (LstArchivosGuardados.SelectedItem is string archivoSeleccionado)
            {
                try
                {
                    string rutaArchivo = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, archivoSeleccionado);
                    if (File.Exists(rutaArchivo))
                    {
                        txtNombreArchivo.Text = archivoSeleccionado;
                        txtContenidoNota.Text = File.ReadAllText(rutaArchivo);
                    }
                }
                catch (Exception) { }
            }
        }
        // Método auxiliar para abrir el ejecutable de la consola hija automáticamente
        private void LanzarProcesoHijoConsola()
        {
            try
            {
                // Ruta donde se compila la aplicación de consola hija
                string rutaHijo = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "ClientePresupuestoConsola.exe");

                if (File.Exists(rutaHijo))
                {
                    Process.Start(new ProcessStartInfo
                    {
                        FileName = rutaHijo,
                        UseShellExecute = true // Abre una ventana de consola independiente para el hijo
                    });
                }
            }
            catch (Exception)
            {
                // Control de excepciones por si la ruta difiere en modo depuración de VS
            }
        }


        private async void BtnAbrirHijoManual_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                // 1. Preparamos los datos en formato JSON
                var datosPresupuesto = new
                {
                    Id = 1,
                    Cliente = "Empresa Ejemplo S.L.",
                    Total = 1500.50,
                    Estado = "Pendiente"
                };
                string jsonEnviar = System.Text.Json.JsonSerializer.Serialize(datosPresupuesto);

                // 2. CREAMOS EL SERVIDOR PIPE CON SOPORTE MULTI-INSTANCIA (Evita el error de canalizaciones en uso)
                _ = Task.Run(async () =>
                {
                    try
                    {
                        // El '10' al final permite hasta 10 conexiones simultáneas o en cola del mismo pipe
                        using (NamedPipeServerStream servidorPipe = new NamedPipeServerStream("PipePresupuestosNet", PipeDirection.Out, 10))
                        {
                            // El padre espera a que el hijo se conecte
                            await servidorPipe.WaitForConnectionAsync();

                            // Envía el JSON a través del tubo
                            using (StreamWriter escritor = new StreamWriter(servidorPipe))
                            {
                                await escritor.WriteAsync(jsonEnviar);
                                await escritor.FlushAsync();
                            }
                        }
                    }
                    catch (Exception ex)
                    {
                        System.Diagnostics.Debug.WriteLine($"Error en el pipe del padre: {ex.Message}");
                    }
                });

                // 3. Pequeña pausa de seguridad para asegurar que el servidor pipe esté escuchando
                await Task.Delay(100);

                // 4. Buscamos y lanzamos el ejecutable hijo
                string rutaHijo = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "ClientepresuWPF.exe");

                // Comprobación de la ruta exacta
                MessageBox.Show($"Buscando ejecutable en:\n{rutaHijo}\n\n¿Existe?: {File.Exists(rutaHijo)}");

                if (File.Exists(rutaHijo))
                {
                    Process.Start(new ProcessStartInfo
                    {
                        FileName = rutaHijo,
                        UseShellExecute = true
                    });

                    txtEstadoPresupuestos.Text = "Estado: Ventana hija lanzada y esperando conexión.";
                }
                else
                {
                    MessageBox.Show($"¡ERROR! El archivo NO está ahí. Cópialo manualmente o añade la referencia de proyecto.");
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error general al abrir la ventana hija: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
    }
}
