using restaurante.Models;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Xml.Serialization;

namespace restaurante.Models
{
    /// <summary>
    /// Singleton que gestiona el estado global del restaurante:
    /// - colección de mesas (Mesas)
    /// - menú (MenuCompleto)
    /// - historial de comandas (HistorialComandas)
    /// Provee métodos para carga/guardado, inicialización de datos de prueba
    /// y utilidades relacionadas con operaciones de las vistas.
    /// </summary>
    public partial class Restaurante
    {
        private static Restaurante _instancia;
        private readonly string _filePath;
        private readonly string _menuFilePath;

        public static Restaurante Instancia
        {
            get
            {
                if (_instancia == null)
                {
                    _instancia = new Restaurante();
                }
                return _instancia;
            }
        }

        public ObservableCollection<Mesa> Mesas { get; set; }
        public ObservableCollection<Plato> MenuCompleto { get; set; }
        public ObservableCollection<Comanda> HistorialComandas { get; set; }

   
        public double AnchoSala { get; set; }
        public double AltoSala { get; set; }

        public event EventHandler<MesaEventArgs> MesaSeleccionadaCambiada;

        private Mesa _mesaSeleccionada;
        public Mesa MesaSeleccionada
        {
            get => _mesaSeleccionada;
            set
            {
                _mesaSeleccionada = value;
                MesaSeleccionadaCambiada?.Invoke(this, new MesaEventArgs(value));
            }
        }

        private Restaurante()
        {
            _filePath = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                "GestionRestaurante",
                "mesas.xml");

            _menuFilePath = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                "GestionRestaurante",
                "menu.xml");

            Mesas = new ObservableCollection<Mesa>();
            MenuCompleto = new ObservableCollection<Plato>();
            HistorialComandas = new ObservableCollection<Comanda>();

            AnchoSala = 1000.0;
            AltoSala = 700.0;

        
            InicializarMenuPorDefecto();
            TryLoadMesasFromFile();
        }

        public class SerializableMesa
        {
            public int Id { get; set; }
            public int MaxComensales { get; set; }
            public double PosicionX { get; set; }
            public double PosicionY { get; set; }
            public double Ancho { get; set; }
            public double Alto { get; set; }
            public TipoForma TipoForma { get; set; }
        }

        private void InicializarMenuPorDefecto()
        {
            MenuCompleto.Clear();

            MenuCompleto.Add(new Plato("Ensalada César", CategoriaPlato.PrimerPlato));
            MenuCompleto.Add(new Plato("Sopa de cebolla", CategoriaPlato.PrimerPlato));
            MenuCompleto.Add(new Plato("Gazpacho", CategoriaPlato.PrimerPlato));
            MenuCompleto.Add(new Plato("Crema de verduras", CategoriaPlato.PrimerPlato));

            MenuCompleto.Add(new Plato("Solomillo al horno", CategoriaPlato.SegundoPlato));
            MenuCompleto.Add(new Plato("Merluza a la plancha", CategoriaPlato.SegundoPlato));
            MenuCompleto.Add(new Plato("Pollo al ajillo", CategoriaPlato.SegundoPlato));
            MenuCompleto.Add(new Plato("Lasaña de carne", CategoriaPlato.SegundoPlato));

            MenuCompleto.Add(new Plato("Tarta de queso", CategoriaPlato.Postre));
            MenuCompleto.Add(new Plato("Helado de vainilla", CategoriaPlato.Postre));
            MenuCompleto.Add(new Plato("Flan casero", CategoriaPlato.Postre));
            MenuCompleto.Add(new Plato("Brownie con helado", CategoriaPlato.Postre));
        }

        public bool TryLoadMesasFromFile()
        {
            try
            {
                if (!File.Exists(_filePath)) return false;

                var serializer = new XmlSerializer(typeof(List<SerializableMesa>));
                using (var fs = File.OpenRead(_filePath))
                {
                    var list = (List<SerializableMesa>)serializer.Deserialize(fs);
                    if (list == null || list.Count == 0) return false;
                    Mesas.Clear();
                    foreach (var d in list)
                    {
                        var mesa = new Mesa
                        {
                            Id = d.Id,
                            MaxComensales = d.MaxComensales,
                            PosicionX = d.PosicionX,
                            PosicionY = d.PosicionY,
                            Ancho = d.Ancho,
                            Alto = d.Alto,
                            TipoForma = d.TipoForma,
                            Estado = EstadoMesa.Libre,
                            ComensalesActuales = 0,
                            ComandaActual = null
                        };
                        Mesas.Add(mesa);
                    }
                }
                return true;
            }
            catch
            {
                return false;
            }
        }

        public bool IsMesaIdAvailable(int id) => !Mesas.Any(m => m.Id == id);
        public int GetNextAvailableMesaId() => Mesas.Any() ? Mesas.Max(m => m.Id) + 1 : 1;
        public void CargarDatosDePrueba(bool persistir = false)
        {
            Mesas.Clear();
            HistorialComandas.Clear();

            InicializarDatosPrueba();

            if (persistir)
            {
                try { SaveMesasToFile(); } catch { }
            }
        }

        private void InicializarDatosPrueba()
        {
            Mesas.Add(new Mesa(1, 2, 50, 50, 80, 80, TipoForma.Elipse));
            Mesas.Add(new Mesa(2, 4, 200, 50, 100, 80, TipoForma.Rectangulo));
            Mesas.Add(new Mesa(3, 6, 350, 50, 120, 80, TipoForma.Rectangulo));
            Mesas.Add(new Mesa(4, 4, 50, 200, 100, 80, TipoForma.Rectangulo));
            Mesas.Add(new Mesa(5, 8, 200, 200, 140, 100, TipoForma.Rectangulo));

            IniciarSesionConDatosPrueba();
        }

        private void IniciarSesionConDatosPrueba()
        {
            var mesa1 = Mesas[0];
            mesa1.ComensalesActuales = 2;
            mesa1.Estado = EstadoMesa.OcupadaConComanda;
            mesa1.ComandaActual = new Comanda(mesa1.Id);
            mesa1.ComandaActual.AgregarPlato(MenuCompleto[0], 2);
            mesa1.ComandaActual.AgregarPlato(MenuCompleto[4], 2);
            mesa1.ComandaActual.AgregarPlato(MenuCompleto[8], 1);
            mesa1.ComandaActual.AgregarPlato(MenuCompleto[9], 1);

            var mesa2 = Mesas[1];
            mesa2.ComensalesActuales = 4;
            mesa2.Estado = EstadoMesa.OcupadaConComanda;
            mesa2.ComandaActual = new Comanda(mesa2.Id);
            mesa2.ComandaActual.AgregarPlato(MenuCompleto[1], 2);
            mesa2.ComandaActual.AgregarPlato(MenuCompleto[2], 2);
            mesa2.ComandaActual.AgregarPlato(MenuCompleto[5], 3);
            mesa2.ComandaActual.AgregarPlato(MenuCompleto[6], 1);
            mesa2.ComandaActual.AgregarPlato(MenuCompleto[10], 4);

            var mesa3 = Mesas[2];
            mesa3.ComensalesActuales = 5;
            mesa3.Estado = EstadoMesa.OcupadaConComanda;
            mesa3.ComandaActual = new Comanda(mesa3.Id);
            mesa3.ComandaActual.AgregarPlato(MenuCompleto[3], 5);
            mesa3.ComandaActual.AgregarPlato(MenuCompleto[7], 5);
            mesa3.ComandaActual.AgregarPlato(MenuCompleto[11], 3);
            mesa3.ComandaActual.AgregarPlato(MenuCompleto[8], 2);

            var comandaAnteriorMesa1 = new Comanda(1);
            comandaAnteriorMesa1.AgregarPlato(MenuCompleto[2], 1);
            comandaAnteriorMesa1.AgregarPlato(MenuCompleto[6], 1);
            comandaAnteriorMesa1.AgregarPlato(MenuCompleto[9], 1);
            HistorialComandas.Add(comandaAnteriorMesa1);
        }
        public void IniciarNuevaSesion()
        {
            foreach (var mesa in Mesas)
            {
                mesa.Estado = EstadoMesa.Libre;
                mesa.ComensalesActuales = 0;
                mesa.ComandaActual = null;
            }
            HistorialComandas.Clear();
            MesaSeleccionada = null;
        }

        public void FinalizarComanda(Mesa mesa)
        {
            if (mesa?.ComandaActual != null && mesa.ComandaActual.Items.Count > 0)
            {
                HistorialComandas.Add(mesa.ComandaActual.Clonar());
                mesa.CambiarEstado(EstadoMesa.Libre);
            }
        }
        public int ObtenerTotalPlatosPorMesa(int idMesa)
        {
            int totalHist = HistorialComandas
                .Where(c => c.IdMesa == idMesa)
                .Sum(c => c.TotalPlatos());

            var mesa = Mesas.FirstOrDefault(m => m.Id == idMesa);
            int totalActual = mesa?.ComandaActual?.TotalPlatos() ?? 0;

            return totalHist + totalActual;
        }

        public Dictionary<Plato, int> ObtenerConteoPlatosPorMesa(int idMesa)
        {
            var resultado = new Dictionary<Plato, int>();

            foreach (var comanda in HistorialComandas.Where(c => c.IdMesa == idMesa))
            {
                foreach (var item in comanda.Items)
                {
                    if (resultado.ContainsKey(item.Plato)) resultado[item.Plato] += item.Cantidad;
                    else resultado[item.Plato] = item.Cantidad;
                }
            }

            var mesa = Mesas.FirstOrDefault(m => m.Id == idMesa);
            if (mesa?.ComandaActual != null)
            {
                foreach (var item in mesa.ComandaActual.Items)
                {
                    if (resultado.ContainsKey(item.Plato)) resultado[item.Plato] += item.Cantidad;
                    else resultado[item.Plato] = item.Cantidad;
                }
            }

            return resultado;
        }

        public void CargarMesasDesdeArchivo()
        {
            try
            {
                var filePath = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                    "GestionRestaurante",
                    "mesas.xml");

                if (!File.Exists(filePath)) return;

                var serializer = new XmlSerializer(typeof(List<SerializableMesa>));
                List<SerializableMesa> list;
                using (var fs = File.OpenRead(filePath))
                {
                    list = (List<SerializableMesa>)serializer.Deserialize(fs);
                }

                Mesas.Clear();
                foreach (var m in list)
                {
                    var mesa = new Mesa
                    {
                        Id = m.Id,
                        MaxComensales = m.MaxComensales,
                        PosicionX = m.PosicionX,
                        PosicionY = m.PosicionY,
                        Ancho = m.Ancho,
                        Alto = m.Alto,
                        TipoForma = m.TipoForma,
                        Estado = EstadoMesa.Libre,
                        ComensalesActuales = 0,
                        ComandaActual = null
                    };

                    Mesas.Add(mesa);
                }
            }
            catch { }
            
        }

    
        public void ApplyMesas(IEnumerable<Mesa> mesas)
        {
            var dtoList = mesas.ToList();
            var dtoIds = new HashSet<int>(dtoList.Select(d => d.Id));

            foreach (var dto in dtoList)
            {
                var existing = Mesas.FirstOrDefault(m => m.Id == dto.Id);
                if (existing != null)
                {
                    existing.MaxComensales = dto.MaxComensales;
                    existing.PosicionX = dto.PosicionX;
                    existing.PosicionY = dto.PosicionY;
                    existing.Ancho = dto.Ancho;
                    existing.Alto = dto.Alto;
                    existing.TipoForma = dto.TipoForma;

                    EnsureNoOverlap(existing);
                }
                else
                {
                    if (!IsMesaIdAvailable(dto.Id))
                    {
                        dto.Id = GetNextAvailableMesaId();
                    }

                    var nueva = new Mesa(dto.Id, dto.MaxComensales, dto.PosicionX, dto.PosicionY, dto.Ancho, dto.Alto, dto.TipoForma)
                    {
                        Estado = EstadoMesa.Libre,
                        ComensalesActuales = 0,
                        ComandaActual = null
                    };
                    EnsureNoOverlap(nueva);
                    Mesas.Add(nueva);
                }
            }

            var toRemove = Mesas.Where(m => !dtoIds.Contains(m.Id)).ToList();
            foreach (var r in toRemove) Mesas.Remove(r);

            SaveMesasToFile();
        }
        public bool TryLoadMenuFromFile()
        {
            try
            {
                if (!File.Exists(_menuFilePath)) return false;

                var serializer = new XmlSerializer(typeof(List<Plato>));
                using (var fs = File.OpenRead(_menuFilePath))
                {
                    var list = (List<Plato>)serializer.Deserialize(fs);
                    if (list == null || list.Count == 0) return false;
                    MenuCompleto.Clear();
                    foreach (var p in list) MenuCompleto.Add(new Plato(p.Nombre, p.Categoria));
                }
                return true;
            }
            catch
            {
                return false;
            }
        }
        public void SaveMenuToFile()
        {
            try
            {
                var dir = Path.GetDirectoryName(_menuFilePath);
                if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);

                var list = MenuCompleto.Select(p => new Plato(p.Nombre, p.Categoria)).ToList();
                var serializer = new XmlSerializer(typeof(List<Plato>));
                using (var fs = File.Create(_menuFilePath)) serializer.Serialize(fs, list);
            }
            catch { }
        }

  
        public void ApplyMenu(IEnumerable<Plato> platos)
        {
            var dtoList = platos.ToList();
            MenuCompleto.Clear();
            foreach (var d in dtoList) MenuCompleto.Add(new Plato(d.Nombre, d.Categoria));
            SaveMenuToFile();
        }
        public void CargarMenuDePrueba(bool persistir = false)
        {
            MenuCompleto.Clear();
            InicializarMenuPorDefecto();
            if (persistir)
            {
                try { SaveMenuToFile(); } catch { }
            }
        }

        private void EnsureNoOverlap(Mesa mesa)
        {
            const double step = 10.0;
            int attempts = 0;
            while (true)
            {
                var overlap = Mesas.FirstOrDefault(m => m != mesa && RectanglesOverlap(m, mesa));
                if (overlap == null) break;

                mesa.PosicionX = overlap.PosicionX + overlap.Ancho + step;
                attempts++;
                if (attempts > 50)
                {
                    mesa.PosicionY = overlap.PosicionY + overlap.Alto + step;
                    attempts = 0;
                }
            }
        }

        private static bool RectanglesOverlap(Mesa a, Mesa b)
        {
            return a.PosicionX < b.PosicionX + b.Ancho &&
                   a.PosicionX + a.Ancho > b.PosicionX &&
                   a.PosicionY < b.PosicionY + b.Alto &&
                   a.PosicionY + a.Alto > b.PosicionY;
        }

        private void SaveMesasToFile()
        {
            try
            {
                var dir = Path.GetDirectoryName(_filePath);
                if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);

                var list = Mesas.Select(m => new SerializableMesa
                {
                    Id = m.Id,
                    MaxComensales = m.MaxComensales,
                    PosicionX = m.PosicionX,
                    PosicionY = m.PosicionY,
                    Ancho = m.Ancho,
                    Alto = m.Alto,
                    TipoForma = m.TipoForma
                }).ToList();

                var serializer = new XmlSerializer(typeof(List<SerializableMesa>));
                using (var fs = File.Create(_filePath)) serializer.Serialize(fs, list);
            }
            catch{ }
        }
    }

    public partial class Restaurante
    {
        public ObservableCollection<Plato> ObtenerPlatosPorCategoria(CategoriaPlato categoria)
        {
            var platosPorCategoria = MenuCompleto
                .Where(p => p.Categoria == categoria)
                .ToList();

            return new ObservableCollection<Plato>(platosPorCategoria);
        }
    }
}
