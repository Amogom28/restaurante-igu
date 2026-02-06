using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace restaurante.Models
{
    public enum EstadoMesa
    {
        Libre,
        Reservada,
        OcupadaSinComanda,
        OcupadaConComanda,
    }

    public enum CategoriaPlato
    {
        PrimerPlato,
        SegundoPlato,
        Postre,
    }

    public enum TipoForma
    {
        Rectangulo,
        Elipse,
    }
}
