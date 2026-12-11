using System.ComponentModel.DataAnnotations;

namespace Carrito_A.Helpers
{
    public class ErrMsgs
    {
        // OBLIGATORIOS
        public const string Requerido = "El campo {0} es obligatorio."; //[Required(ErrorMessage = ErrMsgs.Requerido)]

        //FORMATOS
        public const string CaracterObligatorio = "{0} solo puede contener letras y espacios."; //[RegularExpression(@"[a-zA-Z áéíóú]*", ErrorMessage = ErrMsgs.CaracterObligatorio)]
        public const string RangoString = "{0} debe tener entre {2} y {1} caracteres."; //[StringLength(50, MinimumLength = 2, ErrorMessage = ErrMsgs.RangoString)]
        public const string FormatoIdUnica = "El formato de {0} debe ser XX-XXXXXXXX-X."; //[RegularExpression(@"^\d{2}-\d{8}-\d{1}$", ErrorMessage = ErrMsgs.FormatoDNI)]
        public const string FormatoLegajo = "El formato de {0} debe ser EMP- seguido de 4 números, por ejemplo EMP-0001."; //[RegularExpression(@"^EMP-\d{4}$", ErrorMessage = ErrMsgs.FormatoLegajo)]
        public const string SoloNumeros = "{0} solo puede contener números."; //[RegularExpression(@"^\d+$", ErrorMessage = ErrMsgs.SoloNumeros)]
        public const string FormatoProducto = "{0} contiene caracteres no permitidos."; //[RegularExpression(@"^[a-zA-ZáéíóúÁÉÍÓÚñÑ0-9.,;:()\- ]+$", ErrorMessage = ErrMsgs.FormatoProducto)]
        public const string FormatoImagen = "{0} debe contener un nombre de archivo válido con su extensión."; //[RegularExpression(@"^[\w,\s-]+\.[A-Za-z]{3}$", ErrorMessage = ErrMsgs.FormatoImagen)]

        //RANGOS
        public const string RangoDNI = "{0} debe tener entre {2} y {1} caracteres."; //[StringLength(8, MinimumLength = 7, ErrorMessage = ErrMsgs.RangoDNI)]
        public const string RangoLegajo = "{0} no debe superar los {1} caracteres."; //[StringLength(11, ErrorMessage = ErrMsgs.RangoLegajo)]
        public const string RangoCarrito = "El {0} es invalido, debe ser mayor a 0."; //[Range(int.MinValue, int.MaxValue, ErrorMessage = ErrMsgs.RangoCarrito)]
        public const string RangoPrecio = "El {0} es invalido, debe ser mayor a 0."; //[Range(double.MinValue, double.MaxValue, ErrorMessage = ErrMsgs.RangoCarrito)]
        public const string RangoIdUnica = "El campo {0} es obligatorio y debe tener 11 dígitos."; //[StringLength(11, MinimumLength = 11, ErrorMessage = "{0} debe tener {1} dígitos.")]

        //NO VALIDOS O NO COINCIDEN
        public const string CarritoNoVacio = "La cantidad tiene que ser mayor a 0."; //[Required(ErrorMessage = ErrMsgs.Requerido)]
        public const string EmailNoValido = "{0} no es válido."; //[EmailAddress(ErrorMessage = ErrMsgs.NoValido)]
        public const string PasswordNoCoincide = "Las contraseñas no coinciden."; //[Compare("Password",ErrorMessage = ErrMsgs.PasswordMismatch)]

    }
}