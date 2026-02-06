using restaurante.Models;
using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;

namespace restaurante.Views
{
    /// <summary>
    /// Ventana para crear/editar la comanda de una mesa.
    /// - Asegura la existencia de ComandaActual en la mesa.
    /// - Proporciona UI para seleccionar categoría/plato y cantidad.
    /// - Guarda cambios y actualiza el estado de la mesa cuando procede.
    /// Referencias:
    /// - Actualiza Mesa.ComandaActual y llama a Mesa.CambiarEstado cuando es necesario.
    /// </summary>
    public partial class VentanaComanda : Window
    {
        private Mesa mesa;
        private Restaurante restaurante;
        private bool cambiosRealizados = false;

        public VentanaComanda(Mesa mesaSeleccionada)
        {
            InitializeComponent();
            mesa = mesaSeleccionada;
            restaurante = Restaurante.Instancia;

            txtInfoMesa.Text = $"Mesa {mesa.Id} - {mesa.ComensalesActuales} comensales";

            if (mesa.ComandaActual == null)
            {
                mesa.ComandaActual = new Comanda(mesa.Id);
            }

            CargarCategorias();
            ActualizarComanda();
        }

        private void CargarCategorias()
        {
            cmbCategoria.Items.Add("Primer Plato");
            cmbCategoria.Items.Add("Segundo Plato");
            cmbCategoria.Items.Add("Postre");
            cmbCategoria.SelectedIndex = 0;
        }

        private void CmbCategoria_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (cmbCategoria.SelectedItem == null) return;

            CategoriaPlato categoria;
            switch (cmbCategoria.SelectedIndex)
            {
                case 0: categoria = CategoriaPlato.PrimerPlato; break;
                case 1: categoria = CategoriaPlato.SegundoPlato; break;
                case 2: categoria = CategoriaPlato.Postre; break;
                default: categoria = CategoriaPlato.PrimerPlato; break;
            }

            var platos = restaurante.ObtenerPlatosPorCategoria(categoria);
            cmbPlato.ItemsSource = platos;
            cmbPlato.DisplayMemberPath = "Nombre";

            if (platos.Count > 0) cmbPlato.SelectedIndex = 0;
        }

        private void Anadir_Click(object sender, RoutedEventArgs e)
        {
            if (cmbPlato.SelectedItem == null)
            {
                MessageBox.Show("Debe seleccionar un plato", "Advertencia", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (!int.TryParse(txtCantidad.Text, out int cantidad) || cantidad < 1)
            {
                MessageBox.Show("La cantidad debe ser un número positivo", "Error", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            var plato = cmbPlato.SelectedItem as Plato;
            mesa.ComandaActual.AgregarPlato(plato, cantidad);

            cambiosRealizados = true;
            ActualizarComanda();
            txtCantidad.Text = "1";
        }

        private void Eliminar_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button btn && btn.Tag is ItemComanda item)
            {
                var resultado = MessageBox.Show(
                    $"¿Eliminar {item.Plato.Nombre} de la comanda?",
                    "Confirmar",
                    MessageBoxButton.YesNo,
                    MessageBoxImage.Question);

                if (resultado == MessageBoxResult.Yes)
                {
                    mesa.ComandaActual.EliminarPlato(item.Plato);
                    cambiosRealizados = true;
                    ActualizarComanda();
                }
            }
        }

        private void ActualizarComanda()
        {
            dataGridComanda.ItemsSource = null;
            dataGridComanda.ItemsSource = mesa.ComandaActual.Items;

            int total = mesa.ComandaActual.TotalPlatos();
            txtTotalPlatos.Text = $"Total de platos: {total}";
        }

        private void Guardar_Click(object sender, RoutedEventArgs e)
        {
            if (mesa.ComandaActual.Items.Count == 0)
            {
                MessageBox.Show("La comanda está vacía. Debe añadir al menos un plato.", "Advertencia", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (mesa.Estado == EstadoMesa.OcupadaSinComanda)
            {
                mesa.CambiarEstado(EstadoMesa.OcupadaConComanda);
            }

            DialogResult = true;
            Close();
        }

        private void Cancelar_Click(object sender, RoutedEventArgs e)
        {
            if (cambiosRealizados)
            {
                var resultado = MessageBox.Show(
                    "Hay cambios sin guardar. ¿Desea salir sin guardar?",
                    "Confirmar",
                    MessageBoxButton.YesNo,
                    MessageBoxImage.Question);

                if (resultado == MessageBoxResult.No) return;
            }

            DialogResult = false;
            Close();
        }
    }
}