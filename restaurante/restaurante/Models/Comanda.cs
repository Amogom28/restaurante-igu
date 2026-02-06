using System;
using System.Collections.Generic;
using System.Linq;

namespace restaurante.Models
{
    /// <summary>
    /// Representa una comanda de una mesa: lista de ItemComanda, id de mesa y fecha/hora.
    /// </summary>
    public class Comanda
    {
        public List<ItemComanda> Items { get; set; }
        public int IdMesa { get; set; }
        public DateTime FechaHora { get; set; }

        public Comanda(int idMesa)
        {
            Items = new List<ItemComanda>();
            IdMesa = idMesa;
            FechaHora = DateTime.Now;
        }

        public void AgregarPlato(Plato plato, int cantidad)
        {
            var itemExistente = Items.FirstOrDefault(i => i.Plato.Equals(plato));
            if (itemExistente != null) itemExistente.Cantidad += cantidad;
            else Items.Add(new ItemComanda(plato, cantidad));
        }

        public void EliminarPlato(Plato plato)
        {
            var item = Items.FirstOrDefault(i => i.Plato.Equals(plato));
            if (item == null) return;

            if (item.Cantidad > 1)
            {
                item.Cantidad -= 1;
            }
            else
            {
                Items.Remove(item);
            }
        }

        public int TotalPlatos() => Items.Sum(i => i.Cantidad);


        public Comanda Clonar()
        {
            var clon = new Comanda(IdMesa) { FechaHora = this.FechaHora };
            foreach (var item in Items) clon.Items.Add(new ItemComanda(item.Plato, item.Cantidad));
            return clon;
        }
    }
}

