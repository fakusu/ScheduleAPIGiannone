using System.Net;
using System.Net.Http.Json;
using Application.Dtos.Identity.Roles;

namespace Schedule.Tests;

public class RolesTests : IDisposable
{
    private readonly ScheduleApiFactory _api = new();

    public void Dispose() => _api.Dispose();

    [Fact]
    public async Task Un_usuario_comun_no_puede_crear_roles()
    {
        var comun = await _api.CreateClientAsync("comun@test.com");

        var response = await comun.PostAsJsonAsync("/api/Roles/Create", new { Name = "Administrador" });

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Un_usuario_comun_no_puede_hacerse_administrador()
    {
        await _api.CreateClientAsync("admin@test.com", "Administrador");
        var comun = await _api.CreateClientAsync("comun@test.com");
        var userId = await _api.BuscarUsuarioIdAsync("comun@test.com");
        var rolId = await _api.BuscarRolIdAsync("Administrador");

        var response = await comun.PostAsync($"/api/Users/AddRoleToUser?userId={userId}&roleId={rolId}", null);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.False(await _api.TieneRolAsync("comun@test.com", "Administrador"));
    }

    [Fact]
    public async Task Un_administrador_puede_crear_un_rol_y_asignarlo()
    {
        var admin = await _api.CreateClientAsync("admin@test.com", "Administrador");
        await _api.CreateClientAsync("comun@test.com");
        var userId = await _api.BuscarUsuarioIdAsync("comun@test.com");

        var crear = await admin.PostAsJsonAsync("/api/Roles/Create", new { Name = "Cliente" });
        var rolId = await crear.Content.ReadFromJsonAsync<Guid>();
        var asignar = await admin.PostAsync($"/api/Users/AddRoleToUser?userId={userId}&roleId={rolId}", null);

        Assert.Equal(HttpStatusCode.OK, asignar.StatusCode);
        Assert.True(await _api.TieneRolAsync("comun@test.com", "Cliente"));
    }

    [Fact]
    public async Task Buscar_un_rol_por_id_devuelve_ese_rol()
    {
        var admin = await _api.CreateClientAsync("admin@test.com", "Administrador");
        var rolId = await _api.BuscarRolIdAsync("Administrador");

        var response = await admin.GetAsync($"/api/Roles/GetById?id={rolId}");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var rol = await response.Content.ReadFromJsonAsync<RoleResponseDto>();
        Assert.Equal("Administrador", rol!.Name);
    }

    [Fact]
    public async Task Buscar_un_rol_que_no_existe_responde_404()
    {
        var admin = await _api.CreateClientAsync("admin@test.com", "Administrador");

        var response = await admin.GetAsync($"/api/Roles/GetById?id={Guid.NewGuid()}");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }
}
