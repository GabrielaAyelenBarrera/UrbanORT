using Microsoft.AspNetCore.Identity;
using System.Threading.Tasks;

namespace Carrito_A.Models
{
    public static class Roles
    {
        public const string Cliente = "Cliente";
        public const string Empleado = "Empleado";

        // Cuentas precargadas y empleados dados de alta por otro empleado (la define el sistema)
        public const string PasswordPorDefecto = "Password1!";

        // Crea el rol si todavía no existe (así no depende de haber corrido la precarga)
        public static async Task AsegurarRolAsync(RoleManager<IdentityRole<int>> roleManager, string nombre)
        {
            if (!await roleManager.RoleExistsAsync(nombre))
            {
                await roleManager.CreateAsync(new IdentityRole<int>(nombre));
            }
        }
    }
}