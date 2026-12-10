using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace Schedule.Tests;

/// <summary>El mismo test corre una vez por cada controlador que permite editar.</summary>
public class EditarTests : IDisposable
{
    private readonly ScheduleApiFactory _api = new();

    public void Dispose() => _api.Dispose();

    [Theory]
    [InlineData("TiposTareas", "nombre")]
    [InlineData("Tareas", "titulo")]
    [InlineData("Recordatorios", "mensaje")]
    [InlineData("Recompensas", "nombre")]
    [InlineData("EstadisticasUsuarios", "totalTareasCompletadas")]
    [InlineData("HistorialesTareas", "valorGanadoXP")]
    [InlineData("MetasUsuarios", "descripcion")]
    public async Task Editar_modifica_el_registro_de_la_url_y_no_crea_otro(string recurso, string campo)
    {
        var admin = await _api.CreateClientAsync("admin@test.com", "Administrador");
        var usuarioId = await _api.BuscarUsuarioIdAsync("admin@test.com");
        var tipoId = _api.CrearTipoTarea();
        var tareaId = await CrearAsync(admin, "Tareas", Datos("Tareas", 1, tipoId, 0, usuarioId));
        var id = await CrearAsync(admin, recurso, Datos(recurso, 1, tipoId, tareaId, usuarioId));
        var cantidadAntes = await ContarAsync(admin, recurso);

        // El Id va solo en la URL, no en el cuerpo.
        var editar = await admin.PutAsJsonAsync($"/api/{recurso}?Id={id}", Datos(recurso, 2, tipoId, tareaId, usuarioId));

        Assert.Equal(HttpStatusCode.OK, editar.StatusCode);
        Assert.Equal(cantidadAntes, await ContarAsync(admin, recurso));
        var guardado = await admin.GetFromJsonAsync<JsonElement>($"/api/{recurso}/ById?Id={id}");
        Assert.Equal("2", guardado.GetProperty(campo).ToString());
    }

    /// <summary>Datos validos para cada recurso; "valor" es lo que cambia al editar.</summary>
    private static object Datos(string recurso, int valor, int tipoId, int tareaId, Guid usuarioId)
    {
        var texto = valor.ToString();
        var fecha = new DateTime(2026, 1, 1);
        return recurso switch
        {
            "TiposTareas" => new { Nombre = texto },
            "Tareas" => new { Titulo = texto, Descripcion = "x", FechaCreacion = fecha, FechaVencimiento = fecha, TipoTareaId = tipoId },
            "Recordatorios" => new { Mensaje = texto, TareaId = tareaId, FechaRecordatorio = fecha },
            "Recompensas" => new { Nombre = texto, Descripcion = "x" },
            "EstadisticasUsuarios" => new { IdUsuario = usuarioId, TotalTareasCompletadas = valor, UltimaConexion = fecha },
            "HistorialesTareas" => new { IdTarea = tareaId, FechaCompletada = fecha, ValorGanadoXP = valor },
            "MetasUsuarios" => new { UsuarioId = usuarioId, Descripcion = texto, FechaInicio = fecha, FechaFin = fecha, CantidadObjetivo = 5 },
            _ => throw new ArgumentException(recurso)
        };
    }

    private static async Task<int> CrearAsync(HttpClient client, string recurso, object datos)
    {
        var response = await client.PostAsJsonAsync($"/api/{recurso}", datos);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return await response.Content.ReadFromJsonAsync<int>();
    }

    private static async Task<int> ContarAsync(HttpClient client, string recurso) =>
        (await client.GetFromJsonAsync<JsonElement>($"/api/{recurso}/All")).GetArrayLength();
}
