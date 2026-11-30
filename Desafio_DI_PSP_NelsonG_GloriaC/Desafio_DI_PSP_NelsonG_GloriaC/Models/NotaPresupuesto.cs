using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Desafio_DI_PSP_NelsonG_GloriaC.Models
{

        public class NotaPresupuesto
        {
            public int IdPresupuesto { get; set; }     // Para vincularla al presupuesto activo
            public string CodigoPresupuesto { get; set; } = null!;
            public string Titulo { get; set; } = null!;
            public string Contenido { get; set; } = null!;
            public DateTime FechaCreacion { get; set; } = DateTime.Now;
        }
    }

