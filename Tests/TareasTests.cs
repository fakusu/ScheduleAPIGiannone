using System.Net;
using System.Net.Http.Json;
using Application.Dtos.Tarea;

namespace Schedule.Tests;

public class TareasTests : IDisposable
{
    private readonly ScheduleApiFactory _api = new();

    public void Dispose() => _api.Dispose();

    private static TareaRequestDto NuevaTarea(int tipoTareaId, string titulo = "Estudiar testing") => new()
    {
        Titulo = titulo,
        Descripcion = "Practicar xUnit",
        FechaCreacion = new DateTime(2026, 1, 1),
        FechaVencimiento = new DateTime(2026, 1, 31),
        TipoTareaId = tipoTareaId,
        Valor = 10
    };

    [Fact]
    public async Task Sin_token_responde_401()
    {
        var response = await _api.CreateClient().GetAsync("/api/Tareas/All");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Un_cliente_puede_ver_tareas_pero_no_crearlas()
    {
        var tipoId = _api.CrearTipoTarea();
        var cliente = await _api.CreateClientAsync("cliente@test.com", "Cliente");

        var ver = await cliente.GetAsync("/api/Tareas/All");
        var crear = await cliente.PostAsJsonAsync("/api/Tareas", NuevaTarea(tipoId));

        Assert.Equal(HttpStatusCode.OK, ver.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, crear.StatusCode);
    }

    [Fact]
    public async Task Un_administrador_puede_crear_y_consultar_una_tarea()
    {
        var tipoId = _api.CrearTipoTarea();
        var admin = await _api.CreateClientAsync("admin@test.com", "Administrador");

        var crear = await admin.PostAsJsonAsync("/api/Tareas", NuevaTarea(tipoId));
        Assert.Equal(HttpStatusCode.OK, crear.StatusCode);
        var id = await crear.Content.ReadFromJsonAsync<int>();
        var tarea = await admin.GetFromJsonAsync<TareaResponseDto>($"/api/Tareas/ById?Id={id}");

        Assert.Equal("Estudiar testing", tarea!.Titulo);
        Assert.Equal(tipoId, tarea.TipoTareaId);
    }

    [Fact]
    public async Task Una_tarea_borrada_ya_no_se_encuentra()
    {
        var tipoId = _api.CrearTipoTarea();
        var admin = await _api.CreateClientAsync("admin@test.com", "Administrador");
        var crear = await admin.PostAsJsonAsync("/api/Tareas", NuevaTarea(tipoId));
        var id = await crear.Content.ReadFromJsonAsync<int>();

        var borrar = await admin.DeleteAsync($"/api/Tareas?Id={id}");
        var buscar = await admin.GetAsync($"/api/Tareas/ById?Id={id}");

        Assert.Equal(HttpStatusCode.OK, borrar.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, buscar.StatusCode);
    }

    [Fact]
    public async Task Un_titulo_de_mas_de_30_caracteres_responde_400()
    {
        var tipoId = _api.CrearTipoTarea();
        var admin = await _api.CreateClientAsync("admin@test.com", "Administrador");

        var crear = await admin.PostAsJsonAsync("/api/Tareas", NuevaTarea(tipoId, new string('a', 31)));

        Assert.Equal(HttpStatusCode.BadRequest, crear.StatusCode);
    }
}
