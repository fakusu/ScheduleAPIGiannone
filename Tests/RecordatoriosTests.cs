using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace Schedule.Tests;

public class RecordatoriosTests : IDisposable
{
    private readonly ScheduleApiFactory _api = new();

    public void Dispose() => _api.Dispose();

    [Fact]
    public async Task Un_administrador_puede_crear_un_recordatorio_con_fecha()
    {
        // Preparar
        var tareaId = _api.CrearTarea();
        var admin = await _api.CreateClientAsync("admin@test.com", "Administrador");
        var fecha = new DateTime(2026, 12, 20, 9, 0, 0);

        // Ejecutar
        var crear = await admin.PostAsJsonAsync("/api/Recordatorios",
            new { Mensaje = "Rendir el final", TareaId = tareaId, FechaRecordatorio = fecha });

        // Comprobar
        Assert.Equal(HttpStatusCode.OK, crear.StatusCode);
        var id = await crear.Content.ReadFromJsonAsync<int>();
        var guardado = await admin.GetFromJsonAsync<JsonElement>($"/api/Recordatorios/ById?Id={id}");
        Assert.Equal("Rendir el final", guardado.GetProperty("mensaje").GetString());
        Assert.Equal(tareaId, guardado.GetProperty("tareaId").GetInt32());
        Assert.Equal(fecha, guardado.GetProperty("fechaRecordatorio").GetDateTime());
    }

    [Fact]
    public async Task Un_recordatorio_sin_fecha_responde_400()
    {
        var tareaId = _api.CrearTarea();
        var admin = await _api.CreateClientAsync("admin@test.com", "Administrador");

        var crear = await admin.PostAsJsonAsync("/api/Recordatorios", new { Mensaje = "Sin fecha", TareaId = tareaId });

        Assert.Equal(HttpStatusCode.BadRequest, crear.StatusCode);
    }
}
