using System.ComponentModel.DataAnnotations;

namespace MIW.WS.TrabajoFinal.Web.Models
{
    public class ErrorViewModel
    {
        public int StatusCode { get; set; } = 500;
        public string Title { get; set; } = "Algo ha salido mal";
        public string Description { get; set; } = "Se ha producido un error inesperado. Inténtalo de nuevo más tarde.";
    }

    public class LogInModel
    {
        [Required(ErrorMessage = "Introduce tu correo electrónico.")]
        [EmailAddress(ErrorMessage = "El correo electrónico no es válido.")]
        public string Email { get; set; } = string.Empty;

        [Required(ErrorMessage = "Introduce tu contraseña.")]
        public string Password { get; set; } = string.Empty;

        public string? ReturnUrl { get; set; }
    }

    public class SignUpModel
    {
        [Required(ErrorMessage = "Introduce tu nombre.")]
        [StringLength(50, MinimumLength = 2, ErrorMessage = "El nombre debe tener entre 2 y 50 caracteres.")]
        public string Name { get; set; } = string.Empty;

        [Required(ErrorMessage = "Introduce tu correo electrónico.")]
        [EmailAddress(ErrorMessage = "El correo electrónico no es válido.")]
        public string Email { get; set; } = string.Empty;

        [Required(ErrorMessage = "Introduce una contraseña.")]
        [StringLength(128, MinimumLength = 8, ErrorMessage = "La contraseña debe tener al menos 8 caracteres.")]
        public string Password { get; set; } = string.Empty;

        [Required(ErrorMessage = "Repite la contraseña.")]
        [Compare(nameof(Password), ErrorMessage = "Las contraseñas no coinciden.")]
        public string ConfirmPassword { get; set; } = string.Empty;
    }

    /// <summary>Filtros del listado (llegan por query string, igual que en el Api).</summary>
    public class GasStationsFilter
    {
        public string? Search { get; set; }
        public int? MunicipalityId { get; set; }
        public int? FuelId { get; set; }
        public string Sort { get; set; } = "name-asc";
        public int Page { get; set; } = 1;
    }

    public class GasStationsViewModel
    {
        public GasStationsFilter Filter { get; set; } = new();
        public PagedResult<GasStation> Result { get; set; } = new([], 1, 20, 0, 0);
        public List<Municipality> Municipalities { get; set; } = [];
        public List<Fuel> Fuels { get; set; } = [];
        public HashSet<int> FavouriteIds { get; set; } = [];
        public string? Error { get; set; }
    }

    public class HomeViewModel
    {
        /// <summary>Combustible → sus estaciones más baratas.</summary>
        public List<(Fuel Fuel, List<GasStation> Stations)> Cheapest { get; set; } = [];
        public HashSet<int> FavouriteIds { get; set; } = [];
        public int TotalStations { get; set; }
        public int TotalMunicipalities { get; set; }
    }

    public class GasStationDetailViewModel
    {
        public GasStationDetail Station { get; set; } = null!;
        public bool IsFavourite { get; set; }
    }

    public class FavouritesViewModel
    {
        public PagedResult<FavouriteGasStation> Result { get; set; } = new([], 1, 20, 0, 0);
        public string Sort { get; set; } = "name-asc";
    }

    public class FuelPriceInput
    {
        public int FuelId { get; set; }
        public string FuelName { get; set; } = string.Empty;
        [Range(0.001, 99.999, ErrorMessage = "Precio no válido.")]
        public decimal? Price { get; set; }
    }

    /// <summary>Alta y edición de estaciones (admin).</summary>
    public class GasStationFormModel
    {
        public int? Id { get; set; }

        [Required(ErrorMessage = "El rótulo es obligatorio."), StringLength(100)]
        public string Name { get; set; } = string.Empty;

        [Required(ErrorMessage = "La dirección es obligatoria."), StringLength(250)]
        public string Address { get; set; } = string.Empty;

        [Required(ErrorMessage = "La localidad es obligatoria."), StringLength(100)]
        public string Locality { get; set; } = string.Empty;

        [Required(ErrorMessage = "El código postal es obligatorio.")]
        [RegularExpression(@"^\d{5}$", ErrorMessage = "El código postal debe tener 5 dígitos.")]
        public string PostalCode { get; set; } = string.Empty;

        [Range(1, int.MaxValue, ErrorMessage = "Selecciona un municipio.")]
        public int MunicipalityId { get; set; }

        [Range(-90, 90, ErrorMessage = "Latitud no válida.")]
        public double Latitude { get; set; } = 43.36;

        [Range(-180, 180, ErrorMessage = "Longitud no válida.")]
        public double Longitude { get; set; } = -5.85;

        [Required(ErrorMessage = "El horario es obligatorio."), StringLength(250)]
        public string Schedule { get; set; } = "L-D: 24H";

        public string Margin { get; set; } = "N";
        public string Remission { get; set; } = "dm";
        public string SaleType { get; set; } = "P";

        public List<FuelPriceInput> Prices { get; set; } = [];
    }

    // ---------- Administración ----------

    public record AdminUser(long Id, string Name, string Email, string Role, DateTime CreatedAt);

    public class AdminUsersViewModel
    {
        public PagedResult<AdminUser> Result { get; set; } = new([], 1, 20, 0, 0);
        public string? Search { get; set; }
        public string? Role { get; set; }
    }

    public class AdminMunicipalitiesViewModel
    {
        public PagedResult<Municipality> Result { get; set; } = new([], 1, 20, 0, 0);
        public string? Search { get; set; }
    }
}

namespace MIW.WS.TrabajoFinal.Web.Models
{
    /// <summary>Datos del parcial de tarjeta de estación.</summary>
    public record StationCardModel(GasStation Station, bool IsFavourite, string? FuelName = null);

    public record PaginationModel(int Page, int TotalPages);
}
