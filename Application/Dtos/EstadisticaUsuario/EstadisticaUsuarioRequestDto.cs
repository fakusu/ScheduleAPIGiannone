using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations.Schema;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Application.Dtos.EstadisticaUsuario
{
    public class EstadisticaUsuarioRequestDto
    {
        public int Id { get; set; }


        public Guid IdUsuario { get; set; }     
        public int TotalTareasCompletadas { get; set; }
        public int TotalHabitosBuenos { get; set; }
        public int TotalHabitosMalos { get; set; }
        public DateTime UltimaConexion { get; set; }
        public int Nivel { get; set; }
        public int ExperienciaTotal { get; set; }
    }
}
