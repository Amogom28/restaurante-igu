using restaurante.Models;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;

namespace restaurante.Views
{
    /// <summary>
    /// Ventana que permite cambiar el estado de una mesa y ajustar el número de comensales.
    /// - Valida el número de comensales respecto a MaxComensales.
    /// - Si se finaliza una comanda, usa Restaurante.FinalizarComanda para conservar el historial.
    /// </summary>
    public partial class VentanaCambioEstado : Window
    {
        private Mesa mesa;
        private Dictionary<string, EstadoMesa> estadosValidos;

        public VentanaCambioEstado(Mesa mesaSeleccionada)
        {
            InitializeComponent();
            mesa = mesaSeleccionada;

            txtInfo.Text = $"Mesa {mesa.Id}\nEstado actual: {mesa.EstadoTexto}\nCapacidad: {mesa.MaxComensales} comensales";

            if (mesa.Estado != EstadoMesa.Libre)
            {
                txtInfo.Text += $"\nComensales actuales: {mesa.ComensalesActuales}";
            }

            txtMaxComensales.Text = $"(Máximo: {mesa.MaxComensales})";
            txtComensales.Text = mesa.ComensalesActuales.ToString();

            CargarEstadosValidos();
        }

        private void CargarEstadosValidos()
        {
            estadosValidos = new Dictionary<string, EstadoMesa>();

            switch (mesa.Estado)
            {
                case EstadoMesa.Libre:
                    estadosValidos["Reservada"] = EstadoMesa.Reservada;
                    estadosValidos["Ocupada sin comanda"] = EstadoMesa.OcupadaSinComanda;
                    break;

                case EstadoMesa.Reservada:
                    estadosValidos["Libre"] = EstadoMesa.Libre;
                    estadosValidos["Ocupada sin comanda"] = EstadoMesa.OcupadaSinComanda;
                    break;

                case EstadoMesa.OcupadaSinComanda:
                    estadosValidos["Libre"] = EstadoMesa.Libre;
                    estadosValidos["Ocupada con comanda"] = EstadoMesa.OcupadaConComanda;
                    break;

                case EstadoMesa.OcupadaConComanda:
                    estadosValidos["Libre"] = EstadoMesa.Libre;
                    break;
            }

            cmbEstado.ItemsSource = estadosValidos.Keys;
        }

        private void CmbEstado_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (cmbEstado.SelectedItem == null) return;

            string seleccion = cmbEstado.SelectedItem.ToString();
            EstadoMesa nuevoEstado = estadosValidos[seleccion];

            if (nuevoEstado == EstadoMesa.OcupadaSinComanda ||
                nuevoEstado == EstadoMesa.Reservada)
            {
                grpComensales.Visibility = Visibility.Visible;
            }
            else
            {
                grpComensales.Visibility = Visibility.Collapsed;
            }

            if (mesa.Estado == EstadoMesa.OcupadaConComanda && nuevoEstado == EstadoMesa.Libre)
            {
                txtAdvertencia.Text = "ATENCIÓN: La comanda actual se guardará en el historial.";
                txtAdvertencia.Visibility = Visibility.Visible;
            }
            else
            {
                txtAdvertencia.Visibility = Visibility.Collapsed;
            }
        }

        private void Aceptar_Click(object sender, RoutedEventArgs e)
        {
            if (cmbEstado.SelectedItem == null)
            {
                MessageBox.Show("Debe seleccionar un estado", "Error", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            string seleccion = cmbEstado.SelectedItem.ToString();
            EstadoMesa nuevoEstado = estadosValidos[seleccion];

            if (nuevoEstado == EstadoMesa.OcupadaSinComanda ||
                nuevoEstado == EstadoMesa.Reservada)
            {
                if (!int.TryParse(txtComensales.Text, out int comensales) ||
                    comensales < 1 ||
                    comensales > mesa.MaxComensales)
                {
                    MessageBox.Show(
                        $"El número de comensales debe estar entre 1 y {mesa.MaxComensales}",
                        "Error",
                        MessageBoxButton.OK,
                        MessageBoxImage.Warning);
                    return;
                }

                mesa.ComensalesActuales = comensales;
            }

            if (mesa.Estado == EstadoMesa.OcupadaConComanda && nuevoEstado == EstadoMesa.Libre)
            {
                Restaurante.Instancia.FinalizarComanda(mesa);
                DialogResult = true;
                Close();
                return;
            }

            if (mesa.CambiarEstado(nuevoEstado))
            {
                if (nuevoEstado == EstadoMesa.OcupadaSinComanda && mesa.ComandaActual == null)
                {
                    mesa.ComandaActual = new Comanda(mesa.Id);
                }

                if (nuevoEstado == EstadoMesa.OcupadaConComanda && mesa.ComandaActual == null)
                {
                    mesa.ComandaActual = new Comanda(mesa.Id);
                }

                DialogResult = true;
                Close();
            }
            else
            {
                MessageBox.Show("No se pudo cambiar el estado", "Error",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void Cancelar_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
            Close();
        }
    }
}
