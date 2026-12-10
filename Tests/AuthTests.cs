using System.Net;
using System.Net.Http.Json;
using Application.Dtos.Login;

namespace Schedule.Tests;

public class AuthTests : IDisposable
{
    private readonly ScheduleApiFactory _api = new();

    public void Dispose() => _api.Dispose();

    private static object Registro(string email) => new
    {
        Nombres = "Ana",
        Apellidos = "Perez",
        Email = email,
        ScheduleApiFactory.Password
    };

    [Fact]
    public async Task Un_usuario_registrado_puede_loguearse_y_recibe_un_token()
    {
        var client = _api.CreateClient();

        var registro = await client.PostAsJsonAsync("/api/Auth/Register", Registro("ana@test.com"));
        var login = await client.PostAsJsonAsync("/api/Auth/login", new { Email = "ana@test.com", ScheduleApiFactory.Password });

        Assert.Equal(HttpStatusCode.OK, registro.StatusCode);
        Assert.Equal(HttpStatusCode.OK, login.StatusCode);
        var body = await login.Content.ReadFromJsonAsync<LoginUserResponseDto>();
        Assert.False(string.IsNullOrEmpty(body!.Token));
    }

    [Fact]
    public async Task No_se_puede_registrar_dos_veces_el_mismo_email()
    {
        var client = _api.CreateClient();
        await client.PostAsJsonAsync("/api/Auth/Register", Registro("ana@test.com"));

        var segundo = await client.PostAsJsonAsync("/api/Auth/Register", Registro("ana@test.com"));

        Assert.Equal(HttpStatusCode.BadRequest, segundo.StatusCode);
    }

    [Fact]
    public async Task El_login_falla_con_una_password_incorrecta()
    {
        var client = await _api.CreateClientAsync("ana@test.com");

        var login = await client.PostAsJsonAsync("/api/Auth/login", new { Email = "ana@test.com", Password = "Otra.123" });

        Assert.Equal(HttpStatusCode.BadRequest, login.StatusCode);
    }
}
