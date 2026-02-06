using restaurante.Models;
using restaurante.Views;
using System;
using System.ComponentModel;
using System.Linq;
using System.Windows;
using System.Windows.Controls;

namespace restaurante.Views
{
    /// <summary>
    /// Ventana secundaria que muestra lista de mesas y comanda actual.
    /// - Sincroniza la selección con MainWindow mediante Restaurante.MesaSeleccionadaCambiada.
    /// - Escucha cambios en las propiedades de Mesa para refrescar la UI.
    /// </summary>
    public partial class VentanaSecundaria : Window
    {
        private Restaurante restaurante;
        private bool actualizandoSeleccion = false;

        public VentanaSecundaria()
        {
            InitializeComponent();
            restaurante = Restaurante.Instancia;

            restaurante.MesaSeleccionadaCambiada += Restaurante_MesaSeleccionadaCambiada;

            foreach (var mesa in restaurante.Mesas)
            {
                mesa.PropertyChanged += Mesa_PropertyChanged;
            }
        }

        private void Window_Loaded(object sender, RoutedEventArgs e)
        {
            CargarDatos();
        }

        private void CargarDatos()
        {
            dataGridMesas.ItemsSource = restaurante.Mesas;
            ActualizarComanda();
        }

        private void Mesa_PropertyChanged(object sender, PropertyChangedEventArgs e)
        {
            Dispatcher.Invoke(() =>
            {
                dataGridMesas.Items.Refresh();
                if (sender == restaurante.MesaSeleccionada)
                {
                    ActualizarComanda();
                }
            });
        }

        private void DataGridMesas_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (actualizandoSeleccion) return;

            if (dataGridMesas.SelectedItem is Mesa mesa)
            {
                actualizandoSeleccion = true;
                restaurante.MesaSeleccionada = mesa;
                actualizandoSeleccion = false;

                ActualizarComanda();
            }
        }

        private void Restaurante_MesaSeleccionadaCambiada(object sender, MesaEventArgs e)
        {
            if (actualizandoSeleccion) return;

            var mesa = e?.Mesa;

            Dispatcher.Invoke(() =>
            {
                actualizandoSeleccion = true;

                if (mesa != null)
                {
                    dataGridMesas.SelectedItem = mesa;
                    dataGridMesas.ScrollIntoView(mesa);
                }
                else
                {
                    dataGridMesas.SelectedItem = null;
                }

                ActualizarComanda();
                actualizandoSeleccion = false;
            });
        }

        private void ActualizarComanda()
        {
            if (restaurante.MesaSeleccionada != null &&
                restaurante.MesaSeleccionada.Estado == EstadoMesa.OcupadaConComanda &&
                restaurante.MesaSeleccionada.ComandaActual != null)
            {
                dataGridComanda.ItemsSource = restaurante.MesaSeleccionada.ComandaActual.Items;
                dataGridComanda.Visibility = Visibility.Visible;
                txtSinComanda.Visibility = Visibility.Collapsed;
            }
            else
            {
                dataGridComanda.ItemsSource = null;
                dataGridComanda.Visibility = Visibility.Collapsed;
                txtSinComanda.Visibility = Visibility.Visible;
            }
        }

        protected override void OnClosing(CancelEventArgs e)
        {
            // Desuscribirse para evitar fugas de memoria
            restaurante.MesaSeleccionadaCambiada -= Restaurante_MesaSeleccionadaCambiada;
            foreach (var mesa in restaurante.Mesas)
            {
                mesa.PropertyChanged -= Mesa_PropertyChanged;
            }
            base.OnClosing(e);
        }
    }
}
