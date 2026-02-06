using System;

namespace restaurante.Models
{
    public class MesaEventArgs : EventArgs
    {
        public Mesa Mesa { get; set; }
        public MesaEventArgs(Mesa mesa)
        {
            Mesa = mesa;
        }
    }
}