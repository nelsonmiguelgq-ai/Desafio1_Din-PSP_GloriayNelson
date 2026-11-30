using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Desafio_DI_PSP_NelsonG_GloriaC.Models
{
    internal class PresupuestoParaClienteHijo
    {
        public int IdPresupuesto { get; set; }
        public string Codigo { get; set; }
        public decimal TotalGeneral { get; set; }
        public string NotaPersonalizada { get; set; }
        public DateTime FechaExportacion { get; set; }
    }
}
