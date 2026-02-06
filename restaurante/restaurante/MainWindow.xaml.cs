using restaurante.Models;
using restaurante.Views;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using System.Windows.Shapes;

namespace restaurante
{
    /// <summary>
    /// Ventana principal de la aplicación.
    /// Responsable de dibujar la sala (mesas), mostrar detalles de la mesa seleccionada
    /// y coordinar apertura de ventanas auxiliares:
    /// - VentanaOpcionesInicio (Views\VentanaOpcionesInicio.xaml.cs) para opciones previas al inicio de sesión.
    /// - VentanaConfiguracionMesas (Views\VentanaConfiguracionMesas.xaml.cs) para editar mesas.
    /// - VentanaConfiguracionMenu (Views\VentanaConfiguracionMenu.xaml.cs) para editar el menú.
    /// - VentanaComanda, VentanaCambioEstado, VentanaSecundaria para interacciones concretas.
    /// </summary>
    public partial class MainWindow : Window
    {
        private Restaurante restaurante;
        private VentanaSecundaria ventanaSecundaria;

        private double _mainScale = 1.0;

        private ScrollViewer scrollMainPrivado;

        public MainWindow()
        {
            InitializeComponent(); 
           
            scrollMainPrivado = this.FindName("scrollMain") as ScrollViewer;

     
            restaurante = Restaurante.Instancia;
            restaurante.MesaSeleccionadaCambiada += Restaurante_MesaSeleccionadaCambiada;

            this.SizeChanged += MainWindow_SizeChanged;
        }

        private void MainWindow_SizeChanged(object sender, SizeChangedEventArgs e)
        {
            ActualizarGraficos();
            AjustarEscalaPrincipal();
        }

        private void Window_Loaded(object sender, RoutedEventArgs e)
        {
            DibujarMesas();
            FillComboMesasGrafico();
            if (canvasGraficoGeneral != null) canvasGraficoGeneral.SizeChanged += CanvasGraficoGeneral_SizeChanged;
            if (canvasGraficoPorMesa != null) canvasGraficoPorMesa.SizeChanged += CanvasGraficoPorMesa_SizeChanged;

            ActualizarGraficos();
            AjustarEscalaPrincipal(); 
        }

        private void CanvasGraficoGeneral_SizeChanged(object sender, SizeChangedEventArgs e)
        {
            DibujarGraficoGeneral();
        }

        private void CanvasGraficoPorMesa_SizeChanged(object sender, SizeChangedEventArgs e)
        {
            DibujarGraficoPorMesa();
        }

        protected override void OnClosed(EventArgs e)
        {
            base.OnClosed(e);
            try
            {
                if (canvasGraficoGeneral != null) canvasGraficoGeneral.SizeChanged -= CanvasGraficoGeneral_SizeChanged;
                if (canvasGraficoPorMesa != null) canvasGraficoPorMesa.SizeChanged -= CanvasGraficoPorMesa_SizeChanged;
                if (restaurante != null) restaurante.MesaSeleccionadaCambiada -= Restaurante_MesaSeleccionadaCambiada;
            }
            catch { }
        }

        
        private void DibujarMesas()
        {
            if (canvasRestaurante == null) return; 

            
            if (canvasRestaurante.Background == null)
            {
                canvasRestaurante.Background = Brushes.Transparent;
            }

            canvasRestaurante.Children.Clear();

            foreach (var mesa in restaurante.Mesas)
            {
                Shape forma = mesa.TipoForma == TipoForma.Elipse
                    ? (Shape)new Ellipse { Width = mesa.Ancho, Height = mesa.Alto }
                    : new Rectangle { Width = mesa.Ancho, Height = mesa.Alto };

                forma.Fill = ObtenerColorMesa(mesa.Estado);
                forma.Stroke = Brushes.Black;
                forma.StrokeThickness = 2;
                forma.Tag = mesa;

                forma.IsHitTestVisible = true;
                forma.Cursor = Cursors.Hand;
                Canvas.SetZIndex(forma, 10);

                Canvas.SetLeft(forma, mesa.PosicionX);
                Canvas.SetTop(forma, mesa.PosicionY);

                forma.MouseLeftButtonDown += Forma_MouseDown;

                canvasRestaurante.Children.Add(forma);

                Brush textoForeground = Brushes.White;
                if (mesa.Estado == EstadoMesa.Reservada)
                {
                    textoForeground = Brushes.Black;
                }

                var texto = new TextBlock
                {
                    Text = mesa.Id.ToString(),
                    FontSize = 20,
                    FontWeight = FontWeights.Bold,
                    Foreground = textoForeground,
                    IsHitTestVisible = false,
                    Width = mesa.Ancho,
                    TextAlignment = TextAlignment.Center
                };

                Canvas.SetLeft(texto, mesa.PosicionX);
                Canvas.SetTop(texto, mesa.PosicionY + mesa.Alto / 2 - 15);
                Canvas.SetZIndex(texto, 11); 

                canvasRestaurante.Children.Add(texto);
            }
        }

        private Brush ObtenerColorMesa(EstadoMesa estado)
        {
            switch (estado)
            {
                case EstadoMesa.Libre:
                    return Brushes.LightGreen;

                case EstadoMesa.Reservada:
                    return Brushes.Yellow;

                case EstadoMesa.OcupadaSinComanda:
                    return Brushes.Orange;

                case EstadoMesa.OcupadaConComanda:
                    return Brushes.Tomato;

                default:
                    return Brushes.Gray;
            }
        }

        private void Forma_MouseDown(object sender, MouseButtonEventArgs e)
        {
            if (sender is Shape forma && forma.Tag is Mesa mesa)
            {
                restaurante.MesaSeleccionada = mesa;
                e.Handled = true;
            }
        }

        private void CanvasSala_MouseDown(object sender, MouseButtonEventArgs e)
        {
            restaurante.MesaSeleccionada = null;
        }

        private void Restaurante_MesaSeleccionadaCambiada(object sender, MesaEventArgs e)
        {
            ActualizarInfoMesaSeleccionada();
            ResaltarMesaSeleccionada();
            ActualizarGraficos();
        }

        private void ActualizarInfoMesaSeleccionada()
        {
            if (restaurante.MesaSeleccionada == null)
            {
                txtMesaSeleccionada.Text = "No hay mesa seleccionada";
                panelDetallesMesa.Visibility = Visibility.Collapsed;
            }
            else
            {
                var mesa = restaurante.MesaSeleccionada;
                txtMesaSeleccionada.Text = $"Mesa {mesa.Id} seleccionada";
                panelDetallesMesa.Visibility = Visibility.Visible;

                string detalles = $"Estado: {mesa.EstadoTexto}\n" +
                                  $"Capacidad: {mesa.MaxComensales}\n";

                if (mesa.Estado != EstadoMesa.Libre)
                {
                    detalles += $"Comensales actuales: {mesa.ComensalesActuales}\n";
                }

                if (mesa.Estado == EstadoMesa.OcupadaConComanda && mesa.ComandaActual != null)
                {
                    detalles += $"Platos en comanda: {mesa.NumeroPlatos}";
                    btnGestionarComanda.IsEnabled = true;
                }
                else if (mesa.Estado == EstadoMesa.OcupadaSinComanda)
                {
                    btnGestionarComanda.IsEnabled = true;
                }
                else
                {
                    btnGestionarComanda.IsEnabled = false;
                }

                txtDetallesMesa.Text = detalles;
            }
        }

        private void ResaltarMesaSeleccionada()
        {
            if (canvasRestaurante == null) return;

            foreach (var child in canvasRestaurante.Children.OfType<Shape>())
            {
                if (child.Tag is Mesa mesa)
                {
                    if (mesa == restaurante.MesaSeleccionada)
                    {
                        child.StrokeThickness = 4;
                        child.Stroke = Brushes.Blue;
                    }
                    else
                    {
                        child.StrokeThickness = 2;
                        child.Stroke = Brushes.Black;
                        child.Fill = ObtenerColorMesa(mesa.Estado);
                    }
                }
            }
        }

   
        private void IniciarNuevaSesion_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                var confirmado = MessageBox.Show(
                    this,
                    "¿Está seguro de que desea iniciar una nueva sesión? Se perderán todos los datos actuales (comandas, historial).",
                    "Confirmar",
                    MessageBoxButton.YesNo,
                    MessageBoxImage.Question);

                if (confirmado != MessageBoxResult.Yes) return;

                var opciones = new restaurante.Views.VentanaOpcionesInicio
                {
                    Owner = this
                };

                var opcionesResult = opciones.ShowDialog();
                if (opcionesResult != true) return;

                if (opciones.ConfigurarMesas)
                {
                    var ventanaConfigMesas = new VentanaConfiguracionMesas { Owner = this };

                    EventHandler<System.Collections.Generic.IEnumerable<Mesa>> previewHandler = (s, preview) =>
                    {
                        Dispatcher.Invoke(() => DibujarMesasPreview(preview));
                    };

                    ventanaConfigMesas.MesasPreviewChanged += previewHandler;

                    var dialogResultMesas = ventanaConfigMesas.ShowDialog();

                    ventanaConfigMesas.MesasPreviewChanged -= previewHandler;
                    DibujarMesas(); 

                    if (dialogResultMesas != true)
                    {
                        var continuar = MessageBox.Show(
                            this,
                            "No se guardaron cambios en la configuración de mesas. ¿Desea continuar y empezar la sesión sin cambios?",
                            "Continuar",
                            MessageBoxButton.YesNo,
                            MessageBoxImage.Question);
                        if (continuar != MessageBoxResult.Yes) return;
                    }
                }
                {
                    var ventanaConfigMenu = new VentanaConfiguracionMenu { Owner = this };
                    var dialogResultMenu = ventanaConfigMenu.ShowDialog();
                    if (dialogResultMenu == true)
                    {
                        txtBarraEstado.Text = "Menú actualizado";
                    }
                    else
                    {
                        var continuarMenu = MessageBox.Show(
                            this,
                            "No se guardaron cambios en la configuración del menú. ¿Desea continuar y empezar la sesión sin cambios?",
                            "Continuar",
                            MessageBoxButton.YesNo,
                            MessageBoxImage.Question);
                        if (continuarMenu != MessageBoxResult.Yes) return;
                    }
                }

                Restaurante.Instancia.IniciarNuevaSesion();
                DibujarMesas();
                FillComboMesasGrafico();
                ActualizarGraficos();
                txtBarraEstado.Text = "Nueva sesión iniciada";
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, $"Excepción al abrir VentanaOpcionesInicio:\n{ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void CambiarEstado_Click(object sender, RoutedEventArgs e)
        {
            if (restaurante.MesaSeleccionada != null)
            {
                var ventana = new VentanaCambioEstado(restaurante.MesaSeleccionada);
                if (ventana.ShowDialog() == true)
                {
                    DibujarMesas();
                    FillComboMesasGrafico();
                    ActualizarInfoMesaSeleccionada();
                    ActualizarGraficos();
                }
            }
        }

        private void GestionarComanda_Click(object sender, RoutedEventArgs e)
        {
            if (restaurante.MesaSeleccionada != null)
            {
                var ventana = new VentanaComanda(restaurante.MesaSeleccionada);
                if (ventana.ShowDialog() == true)
                {
                    ActualizarInfoMesaSeleccionada();
                    ActualizarGraficos();
                }
            }
        }

        private void AbrirVentanaSecundaria_Click(object sender, RoutedEventArgs e)
        {
            if (ventanaSecundaria == null || !ventanaSecundaria.IsLoaded)
            {
                ventanaSecundaria = new VentanaSecundaria();
                ventanaSecundaria.Show();
            }
            else
            {
                ventanaSecundaria.Activate();
            }
        }

        private void AbrirConfiguracionMenu_Click(object sender, RoutedEventArgs e)
        {
            var ventana = new VentanaConfiguracionMenu
            {
                Owner = this
            };

            var result = ventana.ShowDialog();
            if (result == true)
            {
                txtBarraEstado.Text = "Menú actualizado";
            }
        }

        private void TabControl_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            ActualizarGraficos();
        }

        private void ActualizarGraficos()
        {
            if (tabControl.SelectedIndex == 1)
            {
                DibujarGraficoGeneral();
            }
            else if (tabControl.SelectedIndex == 2)
            {
                DibujarGraficoPorMesa();
            }
        }

        private void DibujarGraficoGeneral()
        {
            canvasGraficoGeneral.Children.Clear();

            double canvasWidth = canvasGraficoGeneral.ActualWidth;
            double canvasHeight = canvasGraficoGeneral.ActualHeight;

            if (canvasWidth <= 0) canvasWidth = 700; 
            if (canvasHeight <= 0) canvasHeight = 480; 

            double margenIzq = 60;
            double margenTop = 60; 
            double anchoGrafico = Math.Max(canvasWidth - margenIzq - 40, 100);
            double altoGrafico = Math.Max(canvasHeight - margenTop - 80, 100);

            var titulo = new TextBlock
            {
                Text = "Total de Platos Servidos por Mesa",
                FontSize = 18,
                FontWeight = FontWeights.Bold
            };
            Canvas.SetLeft(titulo, margenIzq + anchoGrafico / 2 - 150);
            Canvas.SetTop(titulo, 10);
            Canvas.SetZIndex(titulo, 100); 
            canvasGraficoGeneral.Children.Add(titulo);

            var ejeX = new Line
            {
                X1 = margenIzq,
                Y1 = margenTop + altoGrafico,
                X2 = margenIzq + anchoGrafico,
                Y2 = margenTop + altoGrafico,
                Stroke = Brushes.Black,
                StrokeThickness = 2
            };
            Canvas.SetZIndex(ejeX, 10);
            canvasGraficoGeneral.Children.Add(ejeX);

            var ejeY = new Line
            {
                X1 = margenIzq,
                Y1 = margenTop,
                X2 = margenIzq,
                Y2 = margenTop + altoGrafico,
                Stroke = Brushes.Black,
                StrokeThickness = 2
            };
            Canvas.SetZIndex(ejeY, 10);
            canvasGraficoGeneral.Children.Add(ejeY);

            int numMesas = restaurante.Mesas.Count;
            if (numMesas == 0) return;

            double anchoBarra = (anchoGrafico / numMesas) * 0.7;
            double espaciado = anchoGrafico / numMesas;

            int maxPlatos = 1;
            foreach (var mesa in restaurante.Mesas)
            {
                int total = restaurante.ObtenerTotalPlatosPorMesa(mesa.Id);
                if (total > maxPlatos) maxPlatos = total;
            }

            for (int i = 0; i < numMesas; i++)
            {
                var mesa = restaurante.Mesas[i];
                int totalPlatos = restaurante.ObtenerTotalPlatosPorMesa(mesa.Id);

                double alturaBarra = maxPlatos > 0 ? (totalPlatos * altoGrafico / maxPlatos) : 0;
                double x = margenIzq + i * espaciado + (espaciado - anchoBarra) / 2;
                double y = margenTop + altoGrafico - alturaBarra;

                var barra = new Rectangle
                {
                    Width = anchoBarra,
                    Height = alturaBarra,
                    Fill = new SolidColorBrush(Color.FromRgb(52, 152, 219))
                };
                Canvas.SetLeft(barra, x);
                Canvas.SetTop(barra, y);
                Canvas.SetZIndex(barra, 20); 
                canvasGraficoGeneral.Children.Add(barra);

                
                string textoNum = totalPlatos.ToString();
                var medidaTexto = new TextBlock
                {
                    Text = textoNum,
                    FontSize = 12,
                    FontWeight = FontWeights.Bold
                };
                medidaTexto.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
                double textWidth = medidaTexto.DesiredSize.Width;
                double textHeight = medidaTexto.DesiredSize.Height;

                var etiqueta = new TextBlock
                {
                    Text = textoNum,
                    FontSize = 12,
                    FontWeight = FontWeights.Bold,
                    TextAlignment = TextAlignment.Center,
                    Width = textWidth
                };

                if (alturaBarra >= textHeight + 4) 
                {
                    etiqueta.Foreground = Brushes.White;
                    double left = x + (anchoBarra - textWidth) / 2;
                    double top = y + (alturaBarra - textHeight) / 2;
                    Canvas.SetLeft(etiqueta, left);
                    Canvas.SetTop(etiqueta, top);
                }
                else 
                {
                    etiqueta.Foreground = Brushes.Black;
                    double etiquetaTop = Math.Max(y - 20, margenTop - 10);
                    Canvas.SetLeft(etiqueta, x + anchoBarra / 2 - textWidth / 2);
                    Canvas.SetTop(etiqueta, etiquetaTop);
                }

                Canvas.SetZIndex(etiqueta, 30);
                canvasGraficoGeneral.Children.Add(etiqueta);

                var etiquetaMesa = new TextBlock
                {
                    Text = $"Mesa {mesa.Id}",
                    FontSize = 11
                };
                Canvas.SetLeft(etiquetaMesa, x + anchoBarra / 2 - 20);
                Canvas.SetTop(etiquetaMesa, margenTop + altoGrafico + 10);
                Canvas.SetZIndex(etiquetaMesa, 30);
                canvasGraficoGeneral.Children.Add(etiquetaMesa);
            }

            var etiquetaY = new TextBlock
            {
                Text = "Platos",
                FontSize = 12,
                RenderTransform = new RotateTransform(-90)
            };
            Canvas.SetLeft(etiquetaY, 20);
            Canvas.SetTop(etiquetaY, margenTop + altoGrafico / 2);
            Canvas.SetZIndex(etiquetaY, 50);
            canvasGraficoGeneral.Children.Add(etiquetaY);
        }
        private void DibujarGraficoPorMesa()
        {
            canvasGraficoPorMesa.Children.Clear();

            if (restaurante.MesaSeleccionada == null)
            {
                var aviso = new TextBlock
                {
                    Text = "Seleccione una mesa para ver las estadísticas",
                    FontSize = 16,
                    Foreground = Brushes.Gray
                };
                Canvas.SetLeft(aviso, 200);
                Canvas.SetTop(aviso, 200);
                canvasGraficoPorMesa.Children.Add(aviso);
                return;
            }

            var mesa = restaurante.MesaSeleccionada;
            var conteoPlatos = restaurante.ObtenerConteoPlatosPorMesa(mesa.Id);

            if (conteoPlatos.Count == 0)
            {
                var aviso = new TextBlock
                {
                    Text = $"No hay datos de comandas para la Mesa {mesa.Id}",
                    FontSize = 16,
                    Foreground = Brushes.Gray
                };
                Canvas.SetLeft(aviso, 200);
                Canvas.SetTop(aviso, 200);
                canvasGraficoPorMesa.Children.Add(aviso);
                return;
            }

            double canvasWidth = canvasGraficoPorMesa.ActualWidth;
            double canvasHeight = canvasGraficoPorMesa.ActualHeight;
            if (canvasWidth <= 0) canvasWidth = 800;
            if (canvasHeight <= 0) canvasHeight = 450;

            var titulo = new TextBlock
            {
                Text = $"Distribución de Platos porCategoría - Mesa {mesa.Id}",
                FontSize = 18,
                FontWeight = FontWeights.Bold
            };
            Canvas.SetLeft(titulo, Math.Max(20, canvasWidth / 2 - 200));
            Canvas.SetTop(titulo, 10);
            canvasGraficoPorMesa.Children.Add(titulo);

            var primeros = conteoPlatos.Where(p => p.Key.Categoria == CategoriaPlato.PrimerPlato).ToList();
            var segundos = conteoPlatos.Where(p => p.Key.Categoria == CategoriaPlato.SegundoPlato).ToList();
            var postres = conteoPlatos.Where(p => p.Key.Categoria == CategoriaPlato.Postre).ToList();

            double margenIzq = 80;
            double margenTop = 80;
            double altoGrafico = Math.Max(canvasHeight - margenTop - 60, 80);

            double desiredLegendWidth = 220;
            double rightPadding = 20;
            double spaceForGraphAndLegend = canvasWidth - margenIzq - rightPadding;
            double graphWidth, legendX, legendY;

            if (spaceForGraphAndLegend > desiredLegendWidth + 200) 
            {
                graphWidth = spaceForGraphAndLegend - desiredLegendWidth - 10; 
                legendX = margenIzq + graphWidth + 10;
                legendY = margenIzq;
            }
            else
            {
                graphWidth = Math.Max(canvasWidth - margenIzq - rightPadding, 200);
                legendX = margenIzq;
                legendY = margenTop + altoGrafico + 20;
            }

            double availableWidth = graphWidth;
            double espaciado = availableWidth / 3.0;
            double anchoColumna = Math.Max(Math.Min(120, espaciado * 0.75), 60);

            const double altoPorPlatoBase = 16.0;

            int totalPrimeros = primeros.Sum(p => p.Value);
            int totalSegundos = segundos.Sum(p => p.Value);
            int totalPostres = postres.Sum(p => p.Value);
            int maxUnidades = Math.Max(totalPrimeros, Math.Max(totalSegundos, totalPostres));

            double adjustedAltoPorPlato = altoPorPlatoBase;
            if (maxUnidades > 0)
            {
                double neededHeight = maxUnidades * altoPorPlatoBase;
                if (neededHeight > altoGrafico)
                {
                    double scale = altoGrafico / neededHeight;
                    adjustedAltoPorPlato = Math.Max(0.5, altoPorPlatoBase * scale);
                }
            }

            var coloresPredefinidos = new[]
            {
                Color.FromRgb(231, 76, 60),
                Color.FromRgb(52, 152, 219),
                Color.FromRgb(46, 204, 113),
                Color.FromRgb(241, 196, 15),
                Color.FromRgb(155, 89, 182),
                Color.FromRgb(230, 126, 34),
                Color.FromRgb(26, 188, 156),
                Color.FromRgb(149, 165, 166)
            };

            var asignacionColores = new System.Collections.Generic.Dictionary<Plato, Color>();
            int indiceColor = 0;

            double baseX = margenIzq;
            DibujarColumnaCategoriaApilada(primeros, "Primeros", baseX, margenTop, anchoColumna, altoGrafico,
                coloresPredefinidos, ref indiceColor, asignacionColores, adjustedAltoPorPlato);

            DibujarColumnaCategoriaApilada(segundos, "Segundos", baseX + espaciado, margenTop, anchoColumna, altoGrafico,
                coloresPredefinidos, ref indiceColor, asignacionColores, adjustedAltoPorPlato);

            DibujarColumnaCategoriaApilada(postres, "Postres", baseX + espaciado * 2, margenTop, anchoColumna, altoGrafico,
                coloresPredefinidos, ref indiceColor, asignacionColores, adjustedAltoPorPlato);

            DibujarLeyenda(asignacionColores, legendX, legendY);
        }

        private void DibujarColumnaCategoriaApilada(
            System.Collections.Generic.List<System.Collections.Generic.KeyValuePair<Plato, int>> platos,
            string titulo,
            double x,
            double y,
            double ancho,
            double alto,
            Color[] colores,
            ref int indiceColor,
            System.Collections.Generic.Dictionary<Plato, Color> asignacionColores,
            double altoPorPlato)
        {
            var txtTitulo = new TextBlock
            {
                Text = titulo,
                FontSize = 14,
                FontWeight = FontWeights.Bold
            };
            Canvas.SetLeft(txtTitulo, x);
            Canvas.SetTop(txtTitulo, y - 30);
            canvasGraficoPorMesa.Children.Add(txtTitulo);

            if (platos.Count == 0)
            {
                var txtVacio = new TextBlock
                {
                    Text = "Sin datos",
                    FontSize = 11,
                    Foreground = Brushes.Gray
                };
                Canvas.SetLeft(txtVacio, x + 10);
                Canvas.SetTop(txtVacio, y + alto / 2);
                canvasGraficoPorMesa.Children.Add(txtVacio);
                return;
            }

            double yBase = y + alto;
            const double baseFontSize = 12.0;
            const double minFontSize = 4.0; 

            foreach (var item in platos)
            {
                if (!asignacionColores.ContainsKey(item.Key))
                {
                    asignacionColores[item.Key] = colores[indiceColor % colores.Length];
                    indiceColor++;
                }

                double alturaBloque = item.Value * altoPorPlato;
                yBase -= alturaBloque;
                double top = yBase;

                var bloque = new Rectangle
                {
                    Width = ancho,
                    Height = Math.Max(2.0, alturaBloque),
                    Fill = new SolidColorBrush(asignacionColores[item.Key]),
                    Stroke = Brushes.White,
                    StrokeThickness = 1
                };
                Canvas.SetLeft(bloque, x);
                Canvas.SetTop(bloque, top);
                bloque.ToolTip = $"{item.Key.Nombre}: {item.Value} unidades";
                Canvas.SetZIndex(bloque, 100); 
                canvasGraficoPorMesa.Children.Add(bloque);

                var txtCantidad = new TextBlock
                {
                    Text = item.Value.ToString(),
                    FontSize = baseFontSize,
                    FontWeight = FontWeights.Bold,
                    TextAlignment = TextAlignment.Center
                };

                double availableWidth = Math.Max(2, ancho - 6);
                double availableHeight = Math.Max(2, alturaBloque - 6);

                txtCantidad.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
                double chosenFont = baseFontSize;
                txtCantidad.FontSize = chosenFont;
                txtCantidad.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));

                while ((txtCantidad.DesiredSize.Width > availableWidth || txtCantidad.DesiredSize.Height > availableHeight)
                       && chosenFont > minFontSize)
                {
                    chosenFont -= 0.5;
                    txtCantidad.FontSize = chosenFont;
                    txtCantidad.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
                }

                if (txtCantidad.DesiredSize.Width > availableWidth || txtCantidad.DesiredSize.Height > availableHeight)
                {
                    txtCantidad.FontSize = minFontSize;
                    txtCantidad.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
                }

                double textWidth = Math.Min(txtCantidad.DesiredSize.Width, availableWidth);
                double textHeight = Math.Min(txtCantidad.DesiredSize.Height, availableHeight);
                txtCantidad.Foreground = Brushes.White;
                double left = x + (ancho - textWidth) / 2;
                double topText = top + (alturaBloque - textHeight) / 2;

                Canvas.SetLeft(txtCantidad, left);
                Canvas.SetTop(txtCantidad, topText);
                Canvas.SetZIndex(txtCantidad, 1000); 
                canvasGraficoPorMesa.Children.Add(txtCantidad);
            }

            var borde = new Rectangle
            {
                Width = ancho,
                Height = alto,
                Stroke = Brushes.Black,
                StrokeThickness = 2,
                Fill = Brushes.Transparent
            };
            Canvas.SetLeft(borde, x);
            Canvas.SetTop(borde, y);
            Canvas.SetZIndex(borde, 50);
            canvasGraficoPorMesa.Children.Add(borde);
        }

        private void DibujarLeyenda(System.Collections.Generic.Dictionary<Plato, Color> colores, double x, double y)
        {
            var txtLeyenda = new TextBlock
            {
                Text = "Leyenda:",
                FontSize = 14,
                FontWeight = FontWeights.Bold
            };
            Canvas.SetLeft(txtLeyenda, x);
            Canvas.SetTop(txtLeyenda, y);
            canvasGraficoPorMesa.Children.Add(txtLeyenda);

            double yActual = y + 28;
            double legendItemHeight = 20;
            double legendMaxWidth = 200;

            foreach (var item in colores)
            {
                var cuadrado = new Rectangle
                {
                    Width = 15,
                    Height = 15,
                    Fill = new SolidColorBrush(item.Value),
                    Stroke = Brushes.Black,
                    StrokeThickness = 1
                };
                Canvas.SetLeft(cuadrado, x);
                Canvas.SetTop(cuadrado, yActual);
                canvasGraficoPorMesa.Children.Add(cuadrado);

                var texto = new TextBlock
                {
                    Text = item.Key.Nombre,
                    FontSize = 11,
                    TextWrapping = TextWrapping.Wrap,
                    Width = legendMaxWidth
                };
                texto.Measure(new Size(legendMaxWidth, double.PositiveInfinity));
                Canvas.SetLeft(texto, x + 20);
                Canvas.SetTop(texto, yActual);
                canvasGraficoPorMesa.Children.Add(texto);

                yActual += Math.Max(legendItemHeight, texto.DesiredSize.Height + 6);
            }
        }

        private void Salir_Click(object sender, RoutedEventArgs e)
        {
            Close();
        }

        private void FillComboMesasGrafico()
        {
            if (cmbMesasGrafico == null) return;
            cmbMesasGrafico.ItemsSource = null;
            cmbMesasGrafico.ItemsSource = restaurante.Mesas;
            cmbMesasGrafico.SelectedItem = restaurante.MesaSeleccionada;
        }

        private void CmbMesasGrafico_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (cmbMesasGrafico.SelectedItem is Mesa mesa)
            {
                restaurante.MesaSeleccionada = mesa;
                DibujarGraficoPorMesa();
            }
        }

        private void VerHistorial_Click(object sender, RoutedEventArgs e)
        {
            var ventana = new VentanaHistorialComandas
            {
                Owner = this
            };
            ventana.ShowDialog();
        }

        private void DibujarMesasPreview(System.Collections.Generic.IEnumerable<Mesa> previewMesas)
        {
            if (canvasRestaurante == null) return;

            if (canvasRestaurante.Background == null) canvasRestaurante.Background = Brushes.Transparent;
            canvasRestaurante.Children.Clear();

            foreach (var mesa in previewMesas)
            {
                Shape forma = mesa.TipoForma == TipoForma.Elipse
                    ? (Shape)new Ellipse { Width = mesa.Ancho, Height = mesa.Alto }
                    : new Rectangle { Width = mesa.Ancho, Height = mesa.Alto };

                forma.Fill = ObtenerColorMesa(mesa.Estado); 
                forma.Stroke = Brushes.Gray;
                forma.StrokeThickness = 1.0;
                forma.IsHitTestVisible = false;
                Canvas.SetZIndex(forma, 5);
                Canvas.SetLeft(forma, mesa.PosicionX);
                Canvas.SetTop(forma, mesa.PosicionY);
                canvasRestaurante.Children.Add(forma);

                var texto = new TextBlock
                {
                    Text = mesa.Id.ToString(),
                    FontSize = 14,
                    FontWeight = FontWeights.Bold,
                    Foreground = Brushes.White,
                    IsHitTestVisible = false,
                    Width = mesa.Ancho,
                    TextAlignment = TextAlignment.Center
                };
                Canvas.SetLeft(texto, mesa.PosicionX);
                Canvas.SetTop(texto, mesa.PosicionY + mesa.Alto / 2 - 10);
                Canvas.SetZIndex(texto, 6);
                canvasRestaurante.Children.Add(texto);
            }
        }

        private void AjustarEscalaPrincipal()
        {
            if (canvasRestaurante == null) return;

            double availableW = (scrollMainPrivado != null && scrollMainPrivado.ViewportWidth > 0) ? scrollMainPrivado.ViewportWidth : this.ActualWidth;
            double availableH = (scrollMainPrivado != null && scrollMainPrivado.ViewportHeight > 0) ? scrollMainPrivado.ViewportHeight : this.ActualHeight;

            if (availableW <= 0 || availableH <= 0) return;

            double logicalW = Restaurante.Instancia.AnchoSala;
            double logicalH = Restaurante.Instancia.AltoSala;

            double scaleX = availableW / logicalW;
            double scaleY = availableH / logicalH;
            double scale = Math.Min(scaleX, scaleY);

            _mainScale = scale;
            canvasRestaurante.LayoutTransform = new ScaleTransform(scale, scale);
        }

    }
}
