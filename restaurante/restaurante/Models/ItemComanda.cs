using System;

namespace restaurante.Models
{
    /// <summary>
    /// Representa un elemento de comanda: un Plato y su Cantidad.
    /// </summary>
    public class ItemComanda
    {
        public Plato Plato { get; set; }
        public int Cantidad { get; set; }

        public ItemComanda(Plato plato, int cantidad)
        {
            Plato = plato;
            Cantidad = cantidad;
        }

        public override string ToString() => $"{Plato.Nombre} x{Cantidad}";
    }
}
