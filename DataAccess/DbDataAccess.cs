using Entities;
using Entities.MicrosoftIdentity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DataAccess
{
    public class DbDataAccess:IdentityDbContext<User, Role, Guid, UserClaim, UserRole, UserLogin, RoleClaim, UserToken>
    {
        public virtual DbSet<User> Usuarios { get; set; }
        public virtual DbSet<Tarea> Tareas { get; set; }
        public virtual DbSet<TipoTarea> TipoTareas { get; set; }
        public virtual DbSet<HistorialTarea> HistorialTareas { get; set; }
        public virtual DbSet<UsuarioPorTarea> UsuariosPorTareas { get; set; }
        public virtual DbSet<EstadisticaUsuario> EstadisticasUsuarios { get; set; }
        public virtual DbSet<MetaUsuario> MetasUsuarios { get; set; }
        public virtual DbSet<Recordatorio> Recordatorios { get; set; }
        public virtual DbSet<Recompensa> Recompensas { get; set; }
        public DbDataAccess(DbContextOptions<DbDataAccess> options) : base(options) {        }
        protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)=>optionsBuilder.LogTo(Console.WriteLine).EnableDetailedErrors();
        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);
            modelBuilder.ApplyConfigurationsFromAssembly(GetType().Assembly);   
        }

    }
}
