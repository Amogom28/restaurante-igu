using System;
using System.Windows;
using System.Windows.Controls;

namespace restaurante.Views
{
    /// <summary>
    /// Ventana modal simple que permite al usuario indicar
    /// si desea abrir la configuración de mesas y/o del menú antes de iniciar una sesión.
    /// - Propiedades expuestas:
    ///     ConfigurarMesas  -> true si el usuario marcó la casilla de mesas.
    ///     ConfigurarMenu   -> true si el usuario marcó la casilla de menú.
    /// - Referenciada desde: MainWindow.IniciarNuevaSesion_Click (GestionRestaurante\MainWindow.xaml.cs)
    /// </summary>
    public partial class VentanaOpcionesInicio : Window
    {
        public bool ConfigurarMesas => chkConfigurarMesas.IsChecked == true;
        public bool ConfigurarMenu => chkConfigurarMenu.IsChecked == true;

        public VentanaOpcionesInicio()
        {
            InitializeComponent();
        }

        private void Aceptar_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = true;
            Close();
        }

        private void Cancelar_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
            Close();
        }
    }
}
