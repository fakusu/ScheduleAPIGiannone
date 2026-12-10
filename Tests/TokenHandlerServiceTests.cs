using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Tokens;
using Services.AuthServices;
using WebApi.Configurations;

namespace Schedule.Tests;

/// <summary>Tests unitarios: prueban solo la creacion del token, sin API ni base de datos.</summary>
public class TokenHandlerServiceTests
{
    private static readonly string Secret = new('a', 64);

    private static string GenerarToken(params string[] roles)
    {
        var services = new ServiceCollection();
        services.Configure<JwtConfig>(c => c.Secret = Secret);
        services.AddSingleton<ITokenHandlerService, TokenHandlerService>();
        using var provider = services.BuildServiceProvider();

        return provider.GetRequiredService<ITokenHandlerService>().GenerateJwtTokens(new TokenParameters
        {
            Id = "123",
            UserName = "facundo",
            Email = "facundo@test.com",
            PasswordHash = "hash-secreto",
            Roles = roles
        });
    }

    private static ClaimsPrincipal Validar(string token, string secret) =>
        new JwtSecurityTokenHandler().ValidateToken(token, new TokenValidationParameters
        {
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.ASCII.GetBytes(secret)),
            ValidateIssuer = false,
            ValidateAudience = false
        }, out _);

    [Fact]
    public void El_token_incluye_el_id_y_los_roles_del_usuario()
    {
        var principal = Validar(GenerarToken("Administrador", "Cliente"), Secret);

        Assert.Equal("123", principal.FindFirst("Id")?.Value);
        Assert.True(principal.IsInRole("Administrador"));
        Assert.True(principal.IsInRole("Cliente"));
    }

    [Fact]
    public void Un_token_firmado_con_otra_clave_se_rechaza()
    {
        var token = GenerarToken("Administrador");

        Assert.ThrowsAny<SecurityTokenException>(() => Validar(token, new string('b', 64)));
    }

    [Fact]
    public void El_token_vence_a_las_cuatro_horas()
    {
        var token = new JwtSecurityTokenHandler().ReadJwtToken(GenerarToken());

        Assert.Equal(DateTime.UtcNow.AddHours(4), token.ValidTo, TimeSpan.FromMinutes(1));
    }

    [Fact]
    public void El_token_no_expone_el_hash_de_la_password()
    {
        var token = new JwtSecurityTokenHandler().ReadJwtToken(GenerarToken());

        Assert.DoesNotContain(token.Claims, c => c.Value == "hash-secreto");
    }
}
