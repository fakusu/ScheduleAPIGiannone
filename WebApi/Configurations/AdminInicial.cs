using Entities.MicrosoftIdentity;
using Microsoft.AspNetCore.Identity;

namespace WebApi.Configurations
{
    /// <summary>
    /// Crea el primer administrador al arrancar, a partir de AdminInicial:Email y AdminInicial:Password.
    /// Si no estan configurados, o si ya existe un administrador, no hace nada.
    /// </summary>
    public static class AdminInicial
    {
        private const string Rol = "Administrador";

        public static async Task CrearAdminInicialAsync(this WebApplication app)
        {
            var email = app.Configuration["AdminInicial:Email"];
            var password = app.Configuration["AdminInicial:Password"];
            if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
            {
                return;
            }

            using var scope = app.Services.CreateScope();
            var users = scope.ServiceProvider.GetRequiredService<UserManager<User>>();
            var roles = scope.ServiceProvider.GetRequiredService<RoleManager<Role>>();

            if (!await roles.RoleExistsAsync(Rol))
            {
                Verificar(await roles.CreateAsync(new Role { Id = Guid.NewGuid(), Name = Rol }));
            }
            if ((await users.GetUsersInRoleAsync(Rol)).Any())
            {
                return;
            }

            var user = await users.FindByEmailAsync(email);
            if (user is null)
            {
                user = new User { Email = email, UserName = email, Nombres = "Administrador", Apellidos = "Inicial" };
                Verificar(await users.CreateAsync(user, password));
            }
            else if (!await users.CheckPasswordAsync(user, password))
            {
                // El registro es abierto: otra persona pudo haber usado ese email antes.
                app.Logger.LogError("No se creo el administrador inicial: el email ya esta registrado con otra password.");
                return;
            }

            Verificar(await users.AddToRoleAsync(user, Rol));
        }

        private static void Verificar(IdentityResult result)
        {
            if (!result.Succeeded)
            {
                throw new InvalidOperationException("No se pudo crear el administrador inicial: "
                    + string.Join(" ", result.Errors.Select(e => e.Description)));
            }
        }
    }
}
