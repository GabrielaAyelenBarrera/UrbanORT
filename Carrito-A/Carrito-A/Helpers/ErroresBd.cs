using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.Data.SqlClient;
using System;

namespace Carrito_A.Helpers
{
    // Ayuda a reconocer los errores de campos únicos que lanza SQL Server
    // (índices únicos) para mostrarlos como un mensaje de validación
    // en lugar de dejar que la aplicación falle.
    public static class ErroresBd
    {
        // 2601: clave duplicada en un índice único
        // 2627: clave duplicada en una restricción UNIQUE / PRIMARY KEY
        private const int ClaveDuplicadaIndice = 2601;
        private const int ClaveDuplicadaRestriccion = 2627;

        // Indica si la excepción (o alguna de sus InnerException)
        // es un error de clave duplicada de SQL Server
        public static bool EsClaveDuplicada(Exception ex)
        {
            return BuscarErrorSql(ex) != null;
        }

        // Devuelve el campo que se repitió ("Legajo", "IdentificacionUnica",
        // "DNI", "UserName" o "Email"), o una cadena vacía si no se pudo saber
        public static string CampoDuplicado(Exception ex)
        {
            var error = BuscarErrorSql(ex);

            if (error == null)
            {
                return string.Empty;
            }

            // El mensaje de SQL incluye el nombre del índice,
            // por ejemplo: "...with unique index 'IX_Personas_DNI'..."
            string texto = error.Message ?? string.Empty;

            if (texto.Contains("IdentificacionUnica")) return "IdentificacionUnica";
            if (texto.Contains("Legajo")) return "Legajo";
            if (texto.Contains("DNI")) return "DNI";
            if (texto.Contains("UserName")) return "UserName";
            if (texto.Contains("Email")) return "Email";

            return string.Empty;
        }

        // Agrega al ModelState un mensaje en español según el campo repetido
        public static void AgregarErrorDuplicado(
            ModelStateDictionary modelState,
            Exception ex)
        {
            switch (CampoDuplicado(ex))
            {
                case "IdentificacionUnica":
                    modelState.AddModelError(
                        "IdentificacionUnica",
                        "Ya existe un cliente con ese CUIT/CUIL.");
                    break;

                case "DNI":
                    modelState.AddModelError(
                        "DNI",
                        "Ya existe una persona con ese DNI.");
                    break;

                case "UserName":
                    modelState.AddModelError(
                        "UserName",
                        "Ya existe una persona con ese usuario.");
                    break;

                case "Email":
                    modelState.AddModelError(
                        "Email",
                        "Ya existe una persona con ese correo electrónico.");
                    break;

                case "Legajo":
                    // El legajo no es un campo del formulario:
                    // se muestra en el resumen de errores
                    modelState.AddModelError(
                        string.Empty,
                        "No se pudo asignar un legajo único. Intentá de nuevo.");
                    break;

                default:
                    modelState.AddModelError(
                        string.Empty,
                        "Ya existe un registro con esos datos.");
                    break;
            }
        }

        // Recorre la excepción y sus InnerException buscando el SqlException
        // de clave duplicada
        private static SqlException BuscarErrorSql(Exception ex)
        {
            while (ex != null)
            {
                if (ex is SqlException sql &&
                    (sql.Number == ClaveDuplicadaIndice ||
                     sql.Number == ClaveDuplicadaRestriccion))
                {
                    return sql;
                }

                ex = ex.InnerException;
            }

            return null;
        }
    }
}