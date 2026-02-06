using restaurante.Models;
using restaurante.Views;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;

namespace restaurante.Views
{
    /// <summary>
    /// Ventana que muestra el historial de comandas y las comandas actuales.
    /// - Mantiene una colección de view models (ComandaViewModel) que representa comandas del historial
    ///   y las comandas actuales de las mesas.
    /// - Permite filtrar por mesa y abrir gestión de la comanda correspondiente.
    /// Referencias:
    /// - Se suscribe a Restaurante.HistorialComandas y a cambios en Restaurante.Mesas.
    /// - Abre VentanaGestionComanda para manejar la comanda de una mesa concreta.
    /// </summary>
    public partial class VentanaHistorialComandas : Window
    {
        private Restaurante restaurante;
        private ObservableCollection<ComandaViewModel> all;
        private ICollectionView allView;
        private bool inicializando = true;

        private readonly Dictionary<int, ComandaViewModel> actualByMesa = new Dictionary<int, ComandaViewModel>();

        public VentanaHistorialComandas()
        {
            InitializeComponent();
            restaurante = Restaurante.Instancia;

            ConfigureListViewColumns();

            restaurante.MesaSeleccionadaCambiada += Restaurante_MesaSeleccionadaCambiada;

            CargarComandas();
            CargarFiltroMesas();

            if (restaurante.HistorialComandas != null)
                restaurante.HistorialComandas.CollectionChanged += HistorialComandas_CollectionChanged;

            foreach (var mesa in restaurante.Mesas)
                mesa.PropertyChanged += Mesa_PropertyChanged;

            restaurante.Mesas.CollectionChanged += Mesas_CollectionChanged;

            inicializando = false;
        }

        private void Mesas_CollectionChanged(object sender, NotifyCollectionChangedEventArgs e)
        {
            if (e.NewItems != null)
            {
                foreach (Mesa m in e.NewItems)
                    m.PropertyChanged += Mesa_PropertyChanged;
            }

            if (e.OldItems != null)
            {
                foreach (Mesa m in e.OldItems)
                    m.PropertyChanged -= Mesa_PropertyChanged;
            }

            CargarFiltroMesas();
        }

        private void Mesa_PropertyChanged(object sender, PropertyChangedEventArgs e)
        {
            if (e.PropertyName != nameof(Mesa.ComandaActual)) return;

            var mesa = sender as Mesa;
            if (mesa == null) return;

            Dispatcher.Invoke(() =>
            {
                var actual = mesa.ComandaActual;
                if (actual != null)
                {
                    if (!actualByMesa.ContainsKey(mesa.Id))
                    {
                        var vm = new ComandaViewModel(actual);
                        all.Add(vm);
                        actualByMesa[mesa.Id] = vm;
                        allView?.Refresh();
                    }
                }
                else
                {
                    if (actualByMesa.TryGetValue(mesa.Id, out var vm))
                    {
                        all.Remove(vm);
                        actualByMesa.Remove(mesa.Id);
                        allView?.Refresh();
                    }
                }
            });
        }

        private void HistorialComandas_CollectionChanged(object sender, NotifyCollectionChangedEventArgs e)
        {
            if (e.NewItems != null)
            {
                foreach (Comanda c in e.NewItems)
                {
                    Dispatcher.Invoke(() =>
                    {
                        if (!all.Any(x => x.Source == c))
                        {
                            all.Add(new ComandaViewModel(c));
                        }
                    });
                }
            }

            if (e.OldItems != null)
            {
                foreach (Comanda c in e.OldItems)
                {
                    Dispatcher.Invoke(() =>
                    {
                        var existing = all.FirstOrDefault(x => x.Source == c);
                        if (existing != null) all.Remove(existing);
                    });
                }
            }

            allView?.Refresh();
        }

        private void ConfigureListViewColumns()
        {
            if (lvComandas.View is GridView) return;

            var grid = new GridView();
            grid.Columns.Add(new GridViewColumn
            {
                Header = "Mesa",
                DisplayMemberBinding = new Binding(nameof(ComandaViewModel.MesaDisplay))
            });
            grid.Columns.Add(new GridViewColumn
            {
                Header = "Fecha/Hora",
                DisplayMemberBinding = new Binding(nameof(ComandaViewModel.FechaHora))
            });
            grid.Columns.Add(new GridViewColumn
            {
                Header = "Platos",
                DisplayMemberBinding = new Binding(nameof(ComandaViewModel.TotalPlatos))
            });

            lvComandas.View = grid;
        }

        private void Restaurante_MesaSeleccionadaCambiada(object sender, MesaEventArgs e)
        {
            if (inicializando) return;

            var mesa = e?.Mesa;

            Dispatcher.Invoke(() =>
            {
                inicializando = true;

                if (mesa == null)
                {
                    cmbFiltroMesa.SelectedIndex = 0;
                }
                else
                {
                    var itemText = $"Mesa {mesa.Id}";
                    bool found = false;
                    for (int i = 0; i < cmbFiltroMesa.Items.Count; i++)
                    {
                        var item = cmbFiltroMesa.Items[i];
                        string text = item as string ?? (item as ComboBoxItem)?.Content?.ToString() ?? cmbFiltroMesa.Text;
                        if (string.Equals(text?.Trim(), itemText, StringComparison.OrdinalIgnoreCase))
                        {
                            cmbFiltroMesa.SelectedIndex = i;
                            found = true;
                            break;
                        }
                    }

                    if (!found)
                    {
                        cmbFiltroMesa.Items.Add(itemText);
                        cmbFiltroMesa.SelectedItem = itemText;
                    }
                }

                AplicarFiltro();
                inicializando = false;
            });
        }

        private void CargarFiltroMesas()
        {
            cmbFiltroMesa.Items.Clear();
            cmbFiltroMesa.Items.Add("Todas");
            foreach (var m in restaurante.Mesas)
                cmbFiltroMesa.Items.Add($"Mesa {m.Id}");
            cmbFiltroMesa.SelectedIndex = 0;
        }

        private void CargarComandas()
        {
            var historial = restaurante.HistorialComandas ?? new ObservableCollection<Comanda>();

            var lista = historial
                .Select(c => new ComandaViewModel(c))
                .ToList();

            foreach (var mesa in restaurante.Mesas)
            {
                var actual = mesa?.ComandaActual;
                if (actual == null) continue;

                if (!lista.Any(vm => ReferenceEquals(vm.Source, actual)))
                {
                    var vm = new ComandaViewModel(actual);
                    lista.Add(vm);
                    actualByMesa[mesa.Id] = vm;
                }
            }

            all = new ObservableCollection<ComandaViewModel>(lista);
            allView = CollectionViewSource.GetDefaultView(all);

            allView.SortDescriptions.Clear();
            allView.SortDescriptions.Add(new SortDescription(nameof(ComandaViewModel.FechaHora), ListSortDirection.Descending));

            allView.Filter = FilterPredicate;

            lvComandas.ItemsSource = allView;
        }

        private bool FilterPredicate(object obj)
        {
            if (!(obj is ComandaViewModel vm)) return false;

            string sel = null;
            if (cmbFiltroMesa.SelectedItem is string s) sel = s;
            else if (cmbFiltroMesa.SelectedItem is ComboBoxItem cbi) sel = cbi.Content?.ToString();
            else sel = cmbFiltroMesa.Text;

            sel = (sel ?? string.Empty).Trim();

            if (string.IsNullOrEmpty(sel) || sel.Equals("Todas", StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }

            if (sel.StartsWith("Mesa", StringComparison.OrdinalIgnoreCase))
            {
                var parts = sel.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
                if (parts.Length >= 2 && int.TryParse(parts[1], out int id))
                {
                    return vm.IdMesa == id;
                }
            }

            return true;
        }

        private void AplicarFiltro()
        {
            if (allView == null) return;

            allView.Refresh();

            string sel = null;
            if (cmbFiltroMesa.SelectedItem is string s) sel = s;
            else if (cmbFiltroMesa.SelectedItem is ComboBoxItem cbi) sel = cbi.Content?.ToString();
            else sel = cmbFiltroMesa.Text;

            sel = (sel ?? string.Empty).Trim();

            if (string.IsNullOrEmpty(sel) || sel.Equals("Todas", StringComparison.OrdinalIgnoreCase))
            {
                if (!inicializando && restaurante.MesaSeleccionada != null)
                    restaurante.MesaSeleccionada = null;
                return;
            }

            if (sel.StartsWith("Mesa", StringComparison.OrdinalIgnoreCase))
            {
                var parts = sel.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
                if (parts.Length >= 2 && int.TryParse(parts[1], out int id))
                {
                    if (!inicializando)
                    {
                        var mesa = restaurante.Mesas.FirstOrDefault(m => m.Id == id);
                        if (mesa != null && !ReferenceEquals(restaurante.MesaSeleccionada, mesa))
                        {
                            restaurante.MesaSeleccionada = mesa;
                        }
                    }
                }
            }
        }

        private void CmbFiltroMesa_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (inicializando) return;
            AplicarFiltro();
        }

        private void LvComandas_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            lbItemsComanda.ItemsSource = null;
            if (lvComandas.SelectedItem is ComandaViewModel vm)
            {
                lbItemsComanda.ItemsSource = vm.Items.Select(i => new { Display = $"{i.Plato.Nombre} × {i.Cantidad}" }).ToList();
            }
        }

        private void GestionarComanda_Click(object sender, RoutedEventArgs e)
        {
            int? idMesa = null;

            if (lvComandas.SelectedItem is ComandaViewModel selVm)
            {
                idMesa = selVm.IdMesa;
            }
            else
            {
                string sel = null;
                if (cmbFiltroMesa.SelectedItem is string s) sel = s;
                else if (cmbFiltroMesa.SelectedItem is ComboBoxItem cbi) sel = cbi.Content?.ToString();
                else sel = cmbFiltroMesa.Text;

                sel = (sel ?? string.Empty).Trim();
                if (sel.StartsWith("Mesa", StringComparison.OrdinalIgnoreCase))
                {
                    var parts = sel.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
                    if (parts.Length >= 2 && int.TryParse(parts[1], out int id))
                        idMesa = id;
                }
            }

            if (!idMesa.HasValue)
            {
                MessageBox.Show(this, "Selecciona una mesa (en la lista o en el filtro) para gestionar su comanda.", "Aviso", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            var ventana = new VentanaGestionComanda(idMesa.Value)
            {
                Owner = this
            };
            ventana.ShowDialog();
        }

        protected override void OnClosed(EventArgs e)
        {
            base.OnClosed(e);
            if (restaurante != null)
            {
                restaurante.MesaSeleccionadaCambiada -= Restaurante_MesaSeleccionadaCambiada;
                if (restaurante.HistorialComandas != null)
                    restaurante.HistorialComandas.CollectionChanged -= HistorialComandas_CollectionChanged;
                restaurante.Mesas.CollectionChanged -= Mesas_CollectionChanged;
                foreach (var mesa in restaurante.Mesas)
                    mesa.PropertyChanged -= Mesa_PropertyChanged;
            }
        }

        private void Cerrar_Click(object sender, RoutedEventArgs e) => Close();

        private class ComandaViewModel
        {
            public Comanda Source { get; }
            public DateTime FechaHora => Source.FechaHora;
            public int IdMesa => Source.IdMesa;
            public int TotalPlatos => Source.TotalPlatos();
            public System.Collections.Generic.List<ItemComanda> Items => Source.Items;

            public string MesaDisplay => $"Mesa {IdMesa}";

            public ComandaViewModel(Comanda c) => Source = c;
        }
    }
}
