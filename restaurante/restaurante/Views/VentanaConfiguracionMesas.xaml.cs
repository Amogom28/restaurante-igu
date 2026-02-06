using restaurante.Models;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Annotations;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;
using System.Xml.Serialization;

namespace restaurante.Views
{
    /// <summary>
    /// Ventana para editar la configuración de mesas.
    /// </summary>
    public partial class VentanaConfiguracionMesas : Window
    {
        private ObservableCollection<Mesa> _mesas;
        private readonly string _filePath;

        public event EventHandler<IEnumerable<Mesa>> MesasPreviewChanged;

        private bool _suspendOverlapAdjustment = false;

        private const double RestaurantAreaWidth = 1200.0;
        private const double RestaurantAreaHeight = 900.0;

        private double _previewScale = 1.0;

        public VentanaConfiguracionMesas()
        {
            InitializeComponent();
            _mesas = new ObservableCollection<Mesa>();
            _filePath = System.IO.Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                "GestionRestaurante",
                "mesas.xml");

            Loaded += VentanaConfiguracionMesas_Loaded;
            _mesas.CollectionChanged += Mesas_CollectionChanged;
        }

        private void VentanaConfiguracionMesas_Loaded(object sender, RoutedEventArgs e)
        {
            cmbForma.ItemsSource = Enum.GetValues(typeof(TipoForma));
            if (cmbForma.Items.Count > 0) cmbForma.SelectedIndex = 0;

            var comboCol = dataGridMesas.Columns
                .OfType<DataGridComboBoxColumn>()
                .FirstOrDefault(c => string.Equals(c.Header?.ToString(), "Forma", StringComparison.OrdinalIgnoreCase));
            if (comboCol != null)
            {
                comboCol.ItemsSource = Enum.GetValues(typeof(TipoForma));
            }

            LoadMesasFromFile();
            if (_mesas.Count == 0) LoadMesasFromRestaurante();

            dataGridMesas.ItemsSource = _mesas;
            dataGridMesas.Items.Refresh();

            foreach (var dto in _mesas) dto.PropertyChanged += Mesa_PropertyChanged;

            if (canvasPreview != null)
            {
                canvasPreview.Width = RestaurantAreaWidth;
                canvasPreview.Height = RestaurantAreaHeight;

                if (scrollPreview != null) scrollPreview.SizeChanged += (s, ev) => AjustarEscalaPreview();
                canvasPreview.SizeChanged += CanvasPreview_SizeChanged;

                AjustarEscalaPreview();
            }

            DibujarPreview();
        }

        private void Mesas_CollectionChanged(object sender, NotifyCollectionChangedEventArgs e)
        {
            if (e.NewItems != null)
            {
                foreach (Mesa m in e.NewItems) m.PropertyChanged += Mesa_PropertyChanged;
            }
            if (e.OldItems != null)
            {
                foreach (Mesa m in e.OldItems) m.PropertyChanged -= Mesa_PropertyChanged;
            }

            DibujarPreview();
        }


        private void Mesa_PropertyChanged(object sender, PropertyChangedEventArgs e)
        {
            if (sender is Mesa dto)
            {
                var existing = Restaurante.Instancia.Mesas.FirstOrDefault(x => x.Id == dto.Id);
                if (existing != null)
                {
                    existing.MaxComensales = dto.MaxComensales;
                    existing.PosicionX = dto.PosicionX;
                    existing.PosicionY = dto.PosicionY;
                    existing.Ancho = dto.Ancho;
                    existing.Alto = dto.Alto;
                    existing.TipoForma = dto.TipoForma;
                }
            }

            if (!_suspendOverlapAdjustment &&
                (e.PropertyName == nameof(Mesa.PosicionX) ||
                 e.PropertyName == nameof(Mesa.PosicionY) ||
                 e.PropertyName == nameof(Mesa.Ancho) ||
                 e.PropertyName == nameof(Mesa.Alto)))
            {
                try
                {
                    _suspendOverlapAdjustment = true;
                
                    EnsureNoOverlapOnCollection(_mesas.ToList());
                    dataGridMesas.Items.Refresh();
                    DibujarPreview();
                }
                finally
                {
                    _suspendOverlapAdjustment = false;
                }
            }
            else
            {
                DibujarPreview();
            }
        }

        private void LoadMesasFromRestaurante()
        {
            _mesas.Clear();
            foreach (var m in Restaurante.Instancia.Mesas)
            {
                _mesas.Add(new Mesa
                {
                    Id = m.Id,
                    MaxComensales = m.MaxComensales,
                    PosicionX = m.PosicionX,
                    PosicionY = m.PosicionY,
                    Ancho = m.Ancho,
                    Alto = m.Alto,
                    TipoForma = m.TipoForma
                });
            }

            DibujarPreview();
        }

        private int GetNextLocalMesaId()
        {
            int maxLocal = (_mesas != null && _mesas.Count > 0) ? _mesas.Max(m => m.Id) : 0;
            int maxRest = (Restaurante.Instancia?.Mesas != null && Restaurante.Instancia.Mesas.Count > 0) ? Restaurante.Instancia.Mesas.Max(m => m.Id) : 0;
            return Math.Max(maxLocal, maxRest) + 1;
        }


        private void AgregarMesa_Click(object sender, RoutedEventArgs e)
        {
            if (!int.TryParse(txtCapacidad.Text, out int capacidad)) capacidad = 4;
            if (!double.TryParse(txtX.Text, out double x)) x = 100;
            if (!double.TryParse(txtY.Text, out double y)) y = 100;
            if (!double.TryParse(txtAncho.Text, out double ancho)) ancho = 80;
            if (!double.TryParse(txtAlto.Text, out double alto)) alto = 80;
            var forma = (cmbForma.SelectedItem is TipoForma tf) ? tf : TipoForma.Rectangulo;

            int nuevoId = GetNextLocalMesaId();

            x = Math.Max(0, Math.Min(x, RestaurantAreaWidth - ancho));
            y = Math.Max(0, Math.Min(y, RestaurantAreaHeight - alto));

            var dto = new Mesa
            {
                Id = nuevoId,
                MaxComensales = capacidad,
                PosicionX = x,
                PosicionY = y,
                Ancho = ancho,
                Alto = alto,
                TipoForma = forma
            };

            EnsureNoOverlapForNewMesa(dto, _mesas);

            _mesas.Add(dto);
            dataGridMesas.Items.Refresh();
            dataGridMesas.SelectedItem = dto;
            dataGridMesas.ScrollIntoView(dto);

            DibujarPreview();
        }

        private void EliminarMesa_Click(object sender, RoutedEventArgs e)
        {
            if (sender is FrameworkElement fe && fe.DataContext is Mesa dto)
            {
                if (MessageBox.Show($"¿Eliminar la mesa {dto.Id}?", "Confirmar", MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.Yes)
                {
                    _mesas.Remove(dto);
                    dataGridMesas.Items.Refresh();

                    DibujarPreview();
                }
            }
        }

   
        private void Aceptar_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                Restaurante.Instancia.ApplyMesas(_mesas);
                DialogResult = true;
            }
            catch (Exception ex)
            {
                MessageBox.Show($"No se pudieron aplicar las mesas: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
                DialogResult = false;
            }
            Close();
        }

        private void Cancelar_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
            Close();
        }

        private void LoadMesasFromFile()
        {
            if (!File.Exists(_filePath)) return;

            try
            {
                var serializer = new XmlSerializer(typeof(List<Mesa>));
                using (var fs = File.OpenRead(_filePath))
                {
                    var list = (List<Mesa>)serializer.Deserialize(fs);
                    _mesas.Clear();
                    foreach (var m in list) _mesas.Add(m);
                }

                DibujarPreview();
            }
            catch
            {
            }
        }

        private void SaveMesasToFile()
        {
            var dir = System.IO.Path.GetDirectoryName(_filePath);
            if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);

            var list = _mesas.ToList();
            var serializer = new XmlSerializer(typeof(List<Mesa>));
            using (var fs = File.Create(_filePath))
            {
                serializer.Serialize(fs, list);
            }
        }


        private void DibujarPreview()
        {
            if (canvasPreview == null) return;

            canvasPreview.Width = RestaurantAreaWidth;
            canvasPreview.Height = RestaurantAreaHeight;
            AjustarEscalaPreview();

            canvasPreview.Children.Clear();

            if (_mesas == null || _mesas.Count == 0)
            {
                var help = new TextBlock
                {
                    Text = "Añade o edita mesas para ver vista previa",
                    FontSize = 12,
                    Foreground = Brushes.Gray
                };
                Canvas.SetLeft(help, 10);
                Canvas.SetTop(help, 10);
                canvasPreview.Children.Add(help);

                MesasPreviewChanged?.Invoke(this, _mesas);
                return;
            }

            EnsureNoOverlapOnCollection(_mesas.ToList());

            foreach (var mesa in _mesas)
            {
                Shape shape;
                switch (mesa.TipoForma)
                {
                    case TipoForma.Elipse:
                        shape = new Ellipse();
                        break;
                    default:
                        shape = new Rectangle();
                        break;
                }

                shape.Width = mesa.Ancho;
                shape.Height = mesa.Alto;
                shape.Fill = Brushes.Transparent;
                shape.Stroke = Brushes.Black;
                shape.StrokeThickness = 2;
                shape.DataContext = mesa;

                shape.ToolTip = $"Mesa {mesa.Id}\nCapacidad: {mesa.MaxComensales}\nPosición: ({mesa.PosicionX}, {mesa.PosicionY})";

                Canvas.SetLeft(shape, mesa.PosicionX);
                Canvas.SetTop(shape, mesa.PosicionY);
                canvasPreview.Children.Add(shape);

                var number = new TextBlock
                {
                    Text = mesa.Id.ToString(),
                    FontSize = 12,
                    FontWeight = FontWeights.Bold,
                    Foreground = Brushes.Black,
                    Background = Brushes.Transparent,
                    IsHitTestVisible = false 
                };

                double textLeft = mesa.PosicionX + (mesa.Ancho / 2.0) - 8;
                double textTop = mesa.PosicionY + (mesa.Alto / 2.0) - 8;
                Canvas.SetLeft(number, textLeft);
                Canvas.SetTop(number, textTop);
                Canvas.SetZIndex(number, 1);
                canvasPreview.Children.Add(number);

                shape.MouseLeftButtonDown += (s, e) =>
                {
                    if (s is Shape sh && sh.DataContext is Mesa movingMesa)
                    {
                        DragDrop.DoDragDrop(sh, movingMesa, DragDropEffects.Move);
                    }
                };
            }

            MesasPreviewChanged?.Invoke(this, _mesas);
        }

     
        private void AjustarEscalaPreview()
        {
            if (canvasPreview == null) return;

            double availableW = 0, availableH = 0;
            if (scrollPreview != null && scrollPreview.ViewportWidth > 0 && scrollPreview.ViewportHeight > 0)
            {
                availableW = scrollPreview.ViewportWidth;
                availableH = scrollPreview.ViewportHeight;
            }
            else
            {
                var contenedor = canvasPreview.Parent as FrameworkElement;
                availableW = (contenedor?.ActualWidth ?? this.ActualWidth) - 10;
                availableH = (contenedor?.ActualHeight ?? this.ActualHeight) - 40;
            }

            if (availableW <= 0 || availableH <= 0) return;

            double scaleX = availableW / RestaurantAreaWidth;
            double scaleY = availableH / RestaurantAreaHeight;
            double scale = Math.Min(scaleX, scaleY);

            if (double.IsInfinity(scale) || double.IsNaN(scale)) scale = 1.0;

            _previewScale = scale;

            canvasPreview.LayoutTransform = new ScaleTransform(scale, scale);
        }

        private void CanvasPreview_SizeChanged(object sender, SizeChangedEventArgs e)
        {
            AjustarEscalaPreview();
        }

        private void canvasPreview_Drop(object sender, DragEventArgs e)
        {
            if (!e.Data.GetDataPresent(typeof(Mesa)))
            {
                e.Effects = DragDropEffects.None;
                return;
            }

            e.Effects = DragDropEffects.Move;

            var mesa = e.Data.GetData(typeof(Mesa)) as Mesa;
            if (mesa == null) return;

            var pos = e.GetPosition(canvasPreview);
            double logicalX = pos.X / (_previewScale <= 0 ? 1.0 : _previewScale) - (mesa.Ancho / 2.0);
            double logicalY = pos.Y / (_previewScale <= 0 ? 1.0 : _previewScale) - (mesa.Alto / 2.0);

            mesa.PosicionX = Math.Max(0, Math.Min(logicalX, RestaurantAreaWidth - mesa.Ancho));
            mesa.PosicionY = Math.Max(0, Math.Min(logicalY, RestaurantAreaHeight - mesa.Alto));

            EnsureNoOverlapOnCollection(_mesas.ToList());
            dataGridMesas.Items.Refresh();
            DibujarPreview();
        }

        private void EnsureNoOverlapOnCollection(List<Mesa> mesas)
        {
            const double padding = 5.0;
            for (int i = 0; i < mesas.Count; i++)
            {
                var mesaA = mesas[i];
                for (int j = 0; j < mesas.Count; j++)
                {
                    if (i == j) continue;
                    var mesaB = mesas[j];

                    bool overlap =
                        mesaA.PosicionX < mesaB.PosicionX + mesaB.Ancho &&
                        mesaA.PosicionX + mesaA.Ancho > mesaB.PosicionX &&
                        mesaA.PosicionY < mesaB.PosicionY + mesaB.Alto &&
                        mesaA.PosicionY + mesaA.Alto > mesaB.PosicionY;

                    if (overlap)
                    {
                        mesaA.PosicionX = mesaB.PosicionX + mesaB.Ancho + padding;
                        mesaA.PosicionY = mesaB.PosicionY + mesaB.Alto + padding;

                        mesaA.PosicionX = Math.Max(0, Math.Min(mesaA.PosicionX, RestaurantAreaWidth - mesaA.Ancho));
                        mesaA.PosicionY = Math.Max(0, Math.Min(mesaA.PosicionY, RestaurantAreaHeight - mesaA.Alto));
                    }
                }
            }
        }

     
        private void EnsureNoOverlapForNewMesa(Mesa nuevaMesa, IEnumerable<Mesa> existentes)
        {
            const double padding = 5.0;
            bool overlap;
            do
            {
                overlap = false;
                foreach (var mesa in existentes)
                {
                    bool isOverlapping =
                        nuevaMesa.PosicionX < mesa.PosicionX + mesa.Ancho &&
                        nuevaMesa.PosicionX + nuevaMesa.Ancho > mesa.PosicionX &&
                        nuevaMesa.PosicionY < mesa.PosicionY + mesa.Alto &&
                        nuevaMesa.PosicionY + nuevaMesa.Alto > mesa.PosicionY;

                    if (isOverlapping)
                    {
                        nuevaMesa.PosicionX = mesa.PosicionX + mesa.Ancho + padding;
                        nuevaMesa.PosicionY = mesa.PosicionY + mesa.Alto + padding;
                        overlap = true;
                        break;
                    }
                }

                nuevaMesa.PosicionX = Math.Max(0, Math.Min(nuevaMesa.PosicionX, RestaurantAreaWidth - nuevaMesa.Ancho));
                nuevaMesa.PosicionY = Math.Max(0, Math.Min(nuevaMesa.PosicionY, RestaurantAreaHeight - nuevaMesa.Alto));
            } while (overlap);
        }
    }
}
