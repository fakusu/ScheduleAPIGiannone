using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Application.Dtos.Recordatorio
{
    public class RecordatorioRequestDto
    {
        public int Id { get; set; }
        [StringLength(30)]
        public string Mensaje { get; set; }
        [ForeignKey(nameof(Tarea))]
        public int TareaId { get; set; }
        [Required]
        public DateTime? FechaRecordatorio { get; set; }
    }
}
