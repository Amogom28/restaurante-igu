using restaurante.Models;
using System;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;

namespace restaurante.Views
{
    /// <summary>
    /// Ventana para editar el menú del restaurante.
    /// - Mantiene una colección temporal de Plato en _platos.
    /// - Aplica cambios mediante Restaurante.ApplyMenu.
    /// - Soporta carga desde archivo %AppData%\GestionRestaurante\menu.xml.
    /// </summary>
    public partial class VentanaConfiguracionMenu : Window
    {
        private ObservableCollection<Plato> _platos;
        private readonly string _filePath;

        public VentanaConfiguracionMenu()
        {
            InitializeComponent();
            _platos = new ObservableCollection<Plato>();
            var baseDir = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
            _filePath = Path.Combine(baseDir, "GestionRestaurante", "menu.xml");

            Loaded += VentanaConfiguracionMenu_Loaded;
            _platos.CollectionChanged += Platos_CollectionChanged;
        }

        private void VentanaConfiguracionMenu_Loaded(object sender, RoutedEventArgs e)
        {
            dataGridMenu.ItemsSource = _platos;
            var comboCol = dataGridMenu.Columns
                .OfType<DataGridComboBoxColumn>()
                .FirstOrDefault();
            if (comboCol != null)
            {
                comboCol.ItemsSource = Enum.GetValues(typeof(CategoriaPlato));
            }

            LoadPlatosFromFile();
            if (_platos.Count == 0) LoadPlatosFromRestaurante();

            foreach (var p in _platos) p.PropertyChanged += Plato_PropertyChanged;
        }

        private void Platos_CollectionChanged(object sender, NotifyCollectionChangedEventArgs e)
        {
            if (e.NewItems != null)
            {
                foreach (Plato p in e.NewItems) p.PropertyChanged += Plato_PropertyChanged;
            }
            if (e.OldItems != null)
            {
                foreach (Plato p in e.OldItems) p.PropertyChanged -= Plato_PropertyChanged;
            }
        }

        private void Plato_PropertyChanged(object sender, PropertyChangedEventArgs e)
        {
            if (sender is Plato dto)
            {
                Restaurante.Instancia.ApplyMenu(_platos);
            }
        }

        private void LoadPlatosFromRestaurante()
        {
            _platos.Clear();
            foreach (var p in Restaurante.Instancia.MenuCompleto)
            {
                _platos.Add(new Plato { Nombre = p.Nombre, Categoria = p.Categoria });
            }
        }

        private void LoadPlatosFromFile()
        {
            if (!File.Exists(_filePath)) return;

            try
            {
                var serializer = new System.Xml.Serialization.XmlSerializer(typeof(System.Collections.Generic.List<Plato>));
                using (var fs = File.OpenRead(_filePath))
                {
                    var list = (System.Collections.Generic.List<Plato>)serializer.Deserialize(fs);
                    _platos.Clear();
                    foreach (var p in list) _platos.Add(p);
                }
            }
            catch
            {
                // Ignorar y permitir carga desde Restaurante
            }
        }

        private void AgregarPlato_Click(object sender, RoutedEventArgs e)
        {
            var nuevo = new Plato
            {
                Nombre = "Nuevo plato",
                Categoria = CategoriaPlato.PrimerPlato
            };
            _platos.Add(nuevo);
            dataGridMenu.SelectedItem = nuevo;
            dataGridMenu.ScrollIntoView(nuevo);
        }

        private void EliminarPlato_Click(object sender, RoutedEventArgs e)
        {
            if (dataGridMenu.SelectedItem is Plato dto)
            {
                if (MessageBox.Show($"¿Eliminar el plato \"{dto.Nombre}\"?", "Confirmar", MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.Yes)
                {
                    _platos.Remove(dto);
                }
            }
        }

        private void Aceptar_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                Restaurante.Instancia.ApplyMenu(_platos);
                DialogResult = true;
            }
            catch (Exception ex)
            {
                MessageBox.Show($"No se pudieron aplicar los cambios del menú: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
                DialogResult = false;
            }
            Close();
        }

        private void Cancelar_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
            Close();
        }
    }
}

