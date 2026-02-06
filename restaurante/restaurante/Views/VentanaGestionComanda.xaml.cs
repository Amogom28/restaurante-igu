using restaurante.Models;
using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;

namespace restaurante.Views
{
    /// <summary>
    /// Ventana para operar directamente sobre la comanda de una mesa dada (añadir platos, finalizar).
    /// - Busca la mesa por id en Restaurante.Instancia.
    /// - Si no existe lanza ArgumentException.
    /// - Al cerrar, se puede finalizar la comanda mediante Restaurante.FinalizarComanda.
    /// </summary>
    public partial class VentanaGestionComanda : Window
    {
        private readonly Restaurante restaurante;
        private readonly Mesa mesa;

        public VentanaGestionComanda(int idMesa)
        {
            InitializeComponent();
            restaurante = Restaurante.Instancia;
            mesa = restaurante.Mesas.FirstOrDefault(m => m.Id == idMesa)
                   ?? throw new ArgumentException($"No existe la mesa {idMesa}", nameof(idMesa));

            tbMesa.Text = mesa.Id.ToString();
            LoadCategorias();
        }

        private void LoadCategorias()
        {
            cmbCategoria.ItemsSource = Enum.GetValues(typeof(CategoriaPlato)).Cast<CategoriaPlato>();
            cmbCategoria.SelectedIndex = 0;
        }

        private void CmbCategoria_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (cmbCategoria.SelectedItem is CategoriaPlato cat)
            {
                lbPlatos.ItemsSource = restaurante.ObtenerPlatosPorCategoria(cat);
            }
        }

        private void BtnAgregar_Click(object sender, RoutedEventArgs e)
        {
            var plato = lbPlatos.SelectedItem as Plato;
            if (plato == null)
            {
                MessageBox.Show(this, "Selecciona un plato.", "Aviso", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (!int.TryParse(tbCantidad.Text?.Trim(), out int cantidad) || cantidad <= 0)
            {
                MessageBox.Show(this, "Introduce una cantidad valida (>0).", "Aviso", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (mesa.ComandaActual == null)
            {
                mesa.ComandaActual = new Comanda(mesa.Id);
                mesa.CambiarEstado(EstadoMesa.OcupadaConComanda);
            }

            mesa.ComandaActual.AgregarPlato(plato, cantidad);
            mesa.ComandaActual = mesa.ComandaActual;

            MessageBox.Show(this, $"Añadido {cantidad} x {plato.Nombre} a la comanda de la mesa {mesa.Id}.",
                "Comanda actualizada", MessageBoxButton.OK, MessageBoxImage.Information);
        }

        private void Cerrar_Click(object sender, RoutedEventArgs e)
        {
            restaurante.FinalizarComanda(mesa);
            Close();
        }
    }
}
