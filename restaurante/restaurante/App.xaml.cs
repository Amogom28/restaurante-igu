using restaurante.Models;
using restaurante.Views;
using restaurante;
using System;
using System.Windows;

namespace restaurante
{
    /// <summary>
    /// Punto de entrada de la aplicación (Application_Startup).
    /// - Pregunta al usuario si cargar configuración persistida de mesas/menú o usar datos de prueba.
    /// - Carga Restaurante.Instancia con los datos adecuados.
    /// - Finalmente instancia y muestra MainWindow.
    /// Referencias importantes:
    /// - Models\Restaurante.cs : TryLoadMesasFromFile, CargarDatosDePrueba, TryLoadMenuFromFile, CargarMenuDePrueba.
    /// </summary>
    public partial class App : Application
    {
        private void Application_Startup(object sender, StartupEventArgs e)
        {
            var baseDir = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
            var mesasPath = System.IO.Path.Combine(baseDir, "GestionRestaurante", "mesas.xml");
            var menuPath = System.IO.Path.Combine(baseDir, "GestionRestaurante", "menu.xml");

            MessageBoxResult mesasResult;
            if (System.IO.File.Exists(mesasPath))
            {
                mesasResult = MessageBox.Show("¿Desea cargar las mesas guardadas previamente?\nSí = cargar datos guardados\nNo = cargar datos de prueba\nCancelar = salir de la aplicación",
                                              "Seleccionar datos de inicio (mesas)", MessageBoxButton.YesNoCancel, MessageBoxImage.Question);
            }
            else
            {
                mesasResult = MessageBox.Show("No se encontraron mesas guardadas. ¿Cargar datos de prueba?", "Datos de inicio (mesas)", MessageBoxButton.YesNo, MessageBoxImage.Question);
                if (mesasResult == MessageBoxResult.No) mesasResult = MessageBoxResult.Cancel;
                else mesasResult = MessageBoxResult.No;
            }

            if (mesasResult == MessageBoxResult.Cancel)
            {
                Shutdown();
                return;
            }

            if (mesasResult == MessageBoxResult.Yes)
            {
                var ok = Restaurante.Instancia.TryLoadMesasFromFile();
                if (!ok)
                {
                    var fallback = MessageBox.Show("No se pudieron cargar las mesas guardadas. ¿Cargar datos de prueba en su lugar?", "Fallo carga", MessageBoxButton.YesNo, MessageBoxImage.Warning);
                    if (fallback == MessageBoxResult.Yes)
                    {
                        Restaurante.Instancia.CargarDatosDePrueba(persistir: false);
                    }
                    else
                    {
                        Shutdown();
                        return;
                    }
                }
            }
            else
            {
                Restaurante.Instancia.CargarDatosDePrueba(persistir: true);
            }

            // Manejo del menú (similar a las mesas)
            MessageBoxResult menuResult;
            if (System.IO.File.Exists(menuPath))
            {
                menuResult = MessageBox.Show("¿Desea cargar el menú guardado previamente?\nSí = cargar menú guardado\nNo = cargar menú de prueba\nCancelar = conservar menú actual y continuar",
                                             "Seleccionar datos de inicio (menú)", MessageBoxButton.YesNoCancel, MessageBoxImage.Question);
            }
            else
            {
                menuResult = MessageBox.Show("No se encontró menú guardado. ¿Cargar menú de prueba?", "Datos de inicio (menú)", MessageBoxButton.YesNo, MessageBoxImage.Question);
                if (menuResult == MessageBoxResult.No) menuResult = MessageBoxResult.Cancel;
                else menuResult = MessageBoxResult.No;
            }

            if (menuResult == MessageBoxResult.Cancel)
            {
            }
              
            else if (menuResult == MessageBoxResult.Yes)
            {
                var ok = Restaurante.Instancia.TryLoadMenuFromFile();
                if (!ok)
                {
                    var fallback = MessageBox.Show("No se pudo cargar el menú guardado. ¿Cargar menú de prueba en su lugar?", "Fallo carga menú", MessageBoxButton.YesNo, MessageBoxImage.Warning);
                    if (fallback == MessageBoxResult.Yes)
                    {
                        Restaurante.Instancia.CargarMenuDePrueba(persistir: false);
                    }
                }
            }
            else
            {
                Restaurante.Instancia.CargarMenuDePrueba(persistir: true);
            }

            var main = new MainWindow();
            main.Show();
        }
    }
}
