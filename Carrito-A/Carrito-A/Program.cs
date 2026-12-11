
using Carrito_A.Data;
using Carrito_A.Models;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using System;

namespace Carrito_A
{
    public class Program
    {
        public static void Main(string[] args)
        {
            var builder = WebApplication.CreateBuilder(args);

            // =====================================
            // CONEXION A SQL SERVER
            // =====================================

            var connectionString =
                builder.Configuration.GetConnectionString("MiDbContext")
                ?? throw new InvalidOperationException(
                    "No se encontró la conexión MiDbContext.");

            builder.Services.AddDbContext<MiDbContext>(
                options => options.UseSqlServer(connectionString)
            );

            // =====================================
            // IDENTITY
            // =====================================

            builder.Services
                .AddIdentity<Persona, IdentityRole<int>>(options =>
                {
                    options.User.RequireUniqueEmail = true;
                })
                .AddEntityFrameworkStores<MiDbContext>();

            // Si alguien sin sesión entra a una página protegida, va a nuestro login
            builder.Services
                .ConfigureApplicationCookie(options =>
                {
                    options.LoginPath = "/Account/IniciarSesion";

                    // Si alguien con sesion entra a una pagina que su rol no permite
                    // (por ejemplo un cliente en Gestion de productos), va a nuestra pantalla de acceso denegado
                    // la accion es AccessDenied de AccountController y la vista esta en castellano
                    options.AccessDeniedPath = "/Account/AccessDenied";
                });

            // =====================================
            // SERVICIOS MVC
            // =====================================

            builder.Services.AddControllersWithViews();
            var app = builder.Build();


            // =====================================
            // BASE DE DATOS: MIGRACIONES AL INICIAR
            // =====================================

            // al arrancar la aplicacion se aplican las migraciones que falten:
            // si la base no existe la crea, y si ya esta al dia no hace nada
            // asi nadie tiene que acordarse de correr Update-Database despues de un pull
            // se crea un scope (o alcance) porque MiDbContext se pide por cada request
            // y aca todavia no hay ningun request
            // el nombre scope viene del método CreateScope() de ASP.NET
            // Los servicios que se piden por inyección de dependencias (como MiDbContext en el constructor de un controller) se registran con una duración.
            // Con AddDbContext, en Program.cs, el contexto queda registrado como Scoped, que quiere decir uno por cada request: llega un pedido del navegador de x metodo del controller y abre un scope. Dentro de ese scope se crea un MiDbContext, que es el que recibe tu controller.
            // Termina el pedido y se cierra el scope: el contexto se descarta y se libera la conexion para la base. El prox pedido abre otro scope, con un MiDbContext nuevo
            using (var scope = app.Services.CreateScope())
            {
                var context = scope.ServiceProvider.GetRequiredService<MiDbContext>();
                context.Database.Migrate();
            }


            // =====================================
            // CONFIGURACION HTTP
            // =====================================

            if (!app.Environment.IsDevelopment())
            {
                app.UseExceptionHandler("/Home/Error");
                app.UseHsts();
            }

            app.UseHttpsRedirection();
            app.UseRouting();

            // =====================================
            // CONFIGURACION DE AUTENTICACION Y AUTORIZACION
            // =====================================

            app.UseAuthentication();

            app.UseAuthorization();

            app.MapStaticAssets();

            app.MapControllerRoute(
                name: "default",
                pattern: "{controller=Home}/{action=Index}/{id?}")
                .WithStaticAssets();

            app.Run();
        }
    }
}