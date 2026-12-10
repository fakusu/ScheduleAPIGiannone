using System.Net.Http.Headers;
using System.Net.Http.Json;
using Application.Dtos.Login;
using DataAccess;
using Entities;
using Entities.MicrosoftIdentity;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Schedule.Tests;

/// <summary>
/// Levanta la API real en memoria, cambiando SQL Server por una base SQLite
/// que existe solo mientras corre el test.
/// </summary>
public class ScheduleApiFactory : WebApplicationFactory<Program>
{
    public const string Password = "Prueba.123";

    private readonly SqliteConnection _connection = new("DataSource=:memory:");

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.UseSetting("JwtConfig:Secret", new string('x', 64));

        builder.ConfigureServices(services =>
        {
            services.RemoveAll<DbContextOptions<DbDataAccess>>();
            services.RemoveAll<IDbContextOptionsConfiguration<DbDataAccess>>();

            _connection.Open();
            services.AddDbContext<DbDataAccess>(options =>
                options.UseSqlite(_connection).UseLazyLoadingProxies());

            using var provider = services.BuildServiceProvider();
            using var scope = provider.CreateScope();
            scope.ServiceProvider.GetRequiredService<DbDataAccess>().Database.EnsureCreated();
        });
    }

    /// <summary>Crea un usuario, le asigna el rol (si hay) y devuelve un cliente ya logueado.</summary>
    public async Task<HttpClient> CreateClientAsync(string email, string? rol = null)
    {
        using (var scope = Services.CreateScope())
        {
            var users = scope.ServiceProvider.GetRequiredService<UserManager<User>>();
            var roles = scope.ServiceProvider.GetRequiredService<RoleManager<Role>>();

            var user = new User { Email = email, UserName = email.Split('@')[0], Nombres = "Test", Apellidos = "Test" };
            Assert.True((await users.CreateAsync(user, Password)).Succeeded);

            if (rol is not null)
            {
                if (!await roles.RoleExistsAsync(rol))
                {
                    Assert.True((await roles.CreateAsync(new Role { Id = Guid.NewGuid(), Name = rol })).Succeeded);
                }
                Assert.True((await users.AddToRoleAsync(user, rol)).Succeeded);
            }
        }

        var client = CreateClient();
        var response = await client.PostAsJsonAsync("/api/Auth/login", new { Email = email, Password });
        response.EnsureSuccessStatusCode();
        var login = await response.Content.ReadFromJsonAsync<LoginUserResponseDto>();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", login!.Token);
        return client;
    }

    public int CrearTipoTarea()
    {
        using var scope = Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<DbDataAccess>();
        var tipo = new TipoTarea { Nombre = "Estudio" };
        db.TipoTareas.Add(tipo);
        db.SaveChanges();
        return tipo.Id;
    }

    public int CrearTarea()
    {
        var tipoId = CrearTipoTarea();
        using var scope = Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<DbDataAccess>();
        var tarea = new Tarea { Titulo = "Estudiar", Descripcion = "Testing", TipoTareaId = tipoId };
        db.Tareas.Add(tarea);
        db.SaveChanges();
        return tarea.Id;
    }

    public async Task<Guid> BuscarUsuarioIdAsync(string email)
    {
        using var scope = Services.CreateScope();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<User>>();
        return (await users.FindByEmailAsync(email))!.Id;
    }

    public async Task<Guid> BuscarRolIdAsync(string nombre)
    {
        using var scope = Services.CreateScope();
        var roles = scope.ServiceProvider.GetRequiredService<RoleManager<Role>>();
        return (await roles.FindByNameAsync(nombre))!.Id;
    }

    public async Task<bool> TieneRolAsync(string email, string rol)
    {
        using var scope = Services.CreateScope();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<User>>();
        var user = await users.FindByEmailAsync(email);
        return user is not null && await users.IsInRoleAsync(user, rol);
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (disposing) _connection.Dispose();
    }
}
