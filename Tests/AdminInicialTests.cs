using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Hosting;

namespace Schedule.Tests;

public class AdminInicialTests : IDisposable
{
    private const string Email = "jefe@test.com";
    private readonly ScheduleApiFactory _api = new();

    public void Dispose() => _api.Dispose();

    /// <summary>Arranca la API, sobre la misma base, con un administrador inicial configurado.</summary>
    private HttpClient ArrancarConAdminInicial(string password) =>
        _api.WithWebHostBuilder(builder => builder
            .UseSetting("AdminInicial:Email", Email)
            .UseSetting("AdminInicial:Password", password)).CreateClient();

    [Fact]
    public async Task Al_arrancar_se_crea_el_administrador_configurado()
    {
        var client = ArrancarConAdminInicial(ScheduleApiFactory.Password);

        var login = await client.PostAsJsonAsync("/api/Auth/login", new { Email, ScheduleApiFactory.Password });

        Assert.Equal(HttpStatusCode.OK, login.StatusCode);
        Assert.True(await _api.TieneRolAsync(Email, "Administrador"));
    }

    [Fact]
    public async Task Una_cuenta_ajena_con_el_mismo_email_no_se_vuelve_administradora()
    {
        // Alguien se registro antes con el email del administrador, pero con otra password.
        await _api.CreateClientAsync(Email);

        ArrancarConAdminInicial("Distinta.456");

        Assert.False(await _api.TieneRolAsync(Email, "Administrador"));
    }
}
