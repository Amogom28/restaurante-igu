using restaurante.Models;
using System;
using System.ComponentModel;

namespace restaurante.Models
{
    /// <summary>
    /// Representa una mesa del restaurante y notifica cambios a la UI.
    /// Contiene datos visuales (PosicionX/PosicionY/Ancho/Alto/TipoForma),
    /// estado, comensales y la comanda actual.
    /// </summary>
    public class Mesa : INotifyPropertyChanged
    {
        private int _id;
        private int _maxComensales;
        private int _comensalesActuales;
        private EstadoMesa _estado;
        private Comanda _comandaActual;

        public int Id { get => _id; set { _id = value; OnPropertyChanged(nameof(Id)); } }
        public int MaxComensales { get => _maxComensales; set { _maxComensales = value; OnPropertyChanged(nameof(MaxComensales)); } }
        public int ComensalesActuales { get => _comensalesActuales; set { _comensalesActuales = value; OnPropertyChanged(nameof(ComensalesActuales)); } }

        public EstadoMesa Estado
        {
            get => _estado;
            set
            {
                _estado = value;
                OnPropertyChanged(nameof(Estado));
                OnPropertyChanged(nameof(EstadoTexto));
            }
        }

        public string EstadoTexto
        {
            get
            {
                switch (Estado)
                {
                    case EstadoMesa.Libre: return "Libre";
                    case EstadoMesa.Reservada: return "Reservada";
                    case EstadoMesa.OcupadaSinComanda: return "Ocupada sin comanda";
                    case EstadoMesa.OcupadaConComanda: return "Ocupada con comanda";
                    default: return "Desconocido";
                }
            }
        }

        public Comanda ComandaActual
        {
            get => _comandaActual;
            set
            {
                _comandaActual = value;
                OnPropertyChanged(nameof(ComandaActual));
                OnPropertyChanged(nameof(NumeroPlatos));
            }
        }

        public int NumeroPlatos => ComandaActual?.TotalPlatos() ?? 0;

 
        public double PosicionX { get; set; }
        public double PosicionY { get; set; }
        public double Ancho { get; set; }
        public double Alto { get; set; }
        public TipoForma TipoForma { get; set; }

        
        public Mesa()
        {
            Id = 0;
            MaxComensales = 4;
            ComensalesActuales = 0;
            Estado = EstadoMesa.Libre;
            PosicionX = 0;
            PosicionY = 0;
            Ancho = 80;
            Alto = 80;
            TipoForma = TipoForma.Rectangulo;
            ComandaActual = null;
        }

        public Mesa(int id, int maxComensales, double x, double y, double ancho, double alto, TipoForma tipo)
        {
            Id = id;
            MaxComensales = maxComensales;
            ComensalesActuales = 0;
            Estado = EstadoMesa.Libre;
            PosicionX = x;
            PosicionY = y;
            Ancho = ancho;
            Alto = alto;
            TipoForma = tipo;
            ComandaActual = null;
        }
        public bool CambiarEstado(EstadoMesa nuevoEstado)
        {
            switch (Estado)
            {
                case EstadoMesa.Libre:
                    if (nuevoEstado == EstadoMesa.Reservada || nuevoEstado == EstadoMesa.OcupadaSinComanda)
                        break;
                    return false;
                case EstadoMesa.Reservada:
                    if (nuevoEstado == EstadoMesa.OcupadaSinComanda || nuevoEstado == EstadoMesa.Libre)
                        break;
                    return false;
                case EstadoMesa.OcupadaSinComanda:
                    if (nuevoEstado == EstadoMesa.OcupadaConComanda || nuevoEstado == EstadoMesa.Libre)
                        break;
                    return false;
                case EstadoMesa.OcupadaConComanda:
                    if (nuevoEstado == EstadoMesa.Libre) break;
                    return false;
                default:
                    return false;
            }

            Estado = nuevoEstado;

            if (nuevoEstado == EstadoMesa.Libre)
            {
                ComensalesActuales = 0;
                ComandaActual = null;
            }

            return true;
        }

        public event PropertyChangedEventHandler PropertyChanged;
        protected virtual void OnPropertyChanged(string propertyName) => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }
}