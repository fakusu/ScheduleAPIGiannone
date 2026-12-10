using System.Net;
using System.Net.Http.Json;
using Application.Dtos.MetaUsuario;

namespace Schedule.Tests;

/// <summary>Cada cliente trabaja solo con sus metas; el administrador, con todas.</summary>
public class MetasTests : IDisposable
{
    private readonly ScheduleApiFactory _api = new();

    public void Dispose() => _api.Dispose();

    private static MetaUsuarioRequestDto Meta(Guid usuarioId, string descripcion, int id = 0) => new()
    {
        Id = id,
        UsuarioId = usuarioId,
        Descripcion = descripcion,
        FechaInicio = new DateTime(2026, 1, 1),
        FechaFin = new DateTime(2026, 12, 31),
        CantidadObjetivo = 5
    };

    /// <summary>Ana y Beto son clientes; Ana tiene una meta.</summary>
    private async Task<(HttpClient Ana, HttpClient Beto, Guid AnaId, Guid BetoId, int MetaDeAna)> PrepararAsync()
    {
        var ana = await _api.CreateClientAsync("ana@test.com", "Cliente");
        var beto = await _api.CreateClientAsync("beto@test.com", "Cliente");
        var anaId = await _api.BuscarUsuarioIdAsync("ana@test.com");
        var betoId = await _api.BuscarUsuarioIdAsync("beto@test.com");
        var crear = await ana.PostAsJsonAsync("/api/MetasUsuarios", Meta(anaId, "Meta de Ana"));
        crear.EnsureSuccessStatusCode();
        return (ana, beto, anaId, betoId, await crear.Content.ReadFromJsonAsync<int>());
    }

    private static Task<MetaUsuarioResponseDto?> LeerAsync(HttpClient client, int id) =>
        client.GetFromJsonAsync<MetaUsuarioResponseDto>($"/api/MetasUsuarios/ById?Id={id}");

    private static Task<List<MetaUsuarioResponseDto>?> ListarAsync(HttpClient client) =>
        client.GetFromJsonAsync<List<MetaUsuarioResponseDto>>("/api/MetasUsuarios/All");

    [Fact]
    public async Task Un_cliente_ve_solo_sus_metas()
    {
        var (ana, beto, _, _, metaDeAna) = await PrepararAsync();

        var buscar = await beto.GetAsync($"/api/MetasUsuarios/ById?Id={metaDeAna}");

        Assert.Single((await ListarAsync(ana))!);
        Assert.Empty((await ListarAsync(beto))!);
        Assert.Equal(HttpStatusCode.NotFound, buscar.StatusCode);
    }

    [Fact]
    public async Task Un_cliente_no_puede_editar_una_meta_ajena()
    {
        var (ana, beto, _, betoId, metaDeAna) = await PrepararAsync();

        var editar = await beto.PutAsJsonAsync($"/api/MetasUsuarios?Id={metaDeAna}", Meta(betoId, "Cambiada por Beto"));

        Assert.Equal(HttpStatusCode.NotFound, editar.StatusCode);
        Assert.Equal("Meta de Ana", (await LeerAsync(ana, metaDeAna))!.Descripcion);
    }

    [Fact]
    public async Task Un_cliente_no_puede_borrar_una_meta_ajena()
    {
        var (ana, beto, _, _, metaDeAna) = await PrepararAsync();

        var borrar = await beto.DeleteAsync($"/api/MetasUsuarios?Id={metaDeAna}");

        Assert.Equal(HttpStatusCode.NotFound, borrar.StatusCode);
        Assert.Single((await ListarAsync(ana))!);
    }

    [Fact]
    public async Task Crear_con_el_id_de_una_meta_ajena_no_la_sobrescribe()
    {
        var (ana, beto, _, betoId, metaDeAna) = await PrepararAsync();

        var crear = await beto.PostAsJsonAsync("/api/MetasUsuarios", Meta(betoId, "Meta de Beto", id: metaDeAna));

        Assert.Equal(HttpStatusCode.OK, crear.StatusCode);
        Assert.NotEqual(metaDeAna, await crear.Content.ReadFromJsonAsync<int>());
        Assert.Equal("Meta de Ana", (await LeerAsync(ana, metaDeAna))!.Descripcion);
    }

    [Fact]
    public async Task Un_cliente_no_puede_crear_metas_a_nombre_de_otro()
    {
        var (ana, beto, anaId, betoId, _) = await PrepararAsync();

        // Beto manda el Id de Ana: la meta queda igual a nombre de Beto.
        await beto.PostAsJsonAsync("/api/MetasUsuarios", Meta(anaId, "Creada por Beto"));

        Assert.Single((await ListarAsync(ana))!);
        Assert.Equal(betoId, Assert.Single((await ListarAsync(beto))!).UsuarioId);
    }

    [Fact]
    public async Task Un_cliente_puede_editar_y_borrar_su_meta()
    {
        var (ana, _, anaId, _, metaDeAna) = await PrepararAsync();

        var editar = await ana.PutAsJsonAsync($"/api/MetasUsuarios?Id={metaDeAna}", Meta(anaId, "Editada"));
        Assert.Equal(HttpStatusCode.OK, editar.StatusCode);
        Assert.Equal("Editada", (await LeerAsync(ana, metaDeAna))!.Descripcion);

        var borrar = await ana.DeleteAsync($"/api/MetasUsuarios?Id={metaDeAna}");
        Assert.Equal(HttpStatusCode.OK, borrar.StatusCode);
        Assert.Empty((await ListarAsync(ana))!);
    }

    [Fact]
    public async Task Un_administrador_puede_ver_y_editar_las_metas_de_todos()
    {
        var (ana, _, anaId, _, metaDeAna) = await PrepararAsync();
        var admin = await _api.CreateClientAsync("admin@test.com", "Administrador");

        var editar = await admin.PutAsJsonAsync($"/api/MetasUsuarios?Id={metaDeAna}", Meta(anaId, "Corregida"));

        Assert.Equal(HttpStatusCode.OK, editar.StatusCode);
        Assert.Single((await ListarAsync(admin))!);
        Assert.Equal("Corregida", (await LeerAsync(ana, metaDeAna))!.Descripcion);
    }
}
