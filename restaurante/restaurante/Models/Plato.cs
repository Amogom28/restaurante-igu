using restaurante.Models;
using System;
using System.ComponentModel;

namespace restaurante.Models
{
    /// <summary>
    /// Representa un plato del menú con nombre y categoría.
    /// </summary>
    public class Plato : INotifyPropertyChanged
    {
        private string _nombre;
        private CategoriaPlato _categoria;
        public Plato()
        {
            _nombre = string.Empty;
            _categoria = CategoriaPlato.PrimerPlato;
        }

        public Plato(string nombre, CategoriaPlato categoria)
        {
            _nombre = nombre;
            _categoria = categoria;
        }

        public string Nombre
        {
            get => _nombre;
            set { if (_nombre == value) return; _nombre = value; OnPropertyChanged(nameof(Nombre)); }
        }

        public CategoriaPlato Categoria
        {
            get => _categoria;
            set { if (_categoria == value) return; _categoria = value; OnPropertyChanged(nameof(Categoria)); }
        }

        public override string ToString() => Nombre;

        public override bool Equals(object obj) => obj is Plato otro && Nombre == otro.Nombre && Categoria == otro.Categoria;

        public override int GetHashCode() => (Nombre, Categoria).GetHashCode();

        public event PropertyChangedEventHandler PropertyChanged;
        protected virtual void OnPropertyChanged(string propertyName) => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }
}

