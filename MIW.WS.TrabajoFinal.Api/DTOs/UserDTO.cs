namespace MIW.WS.TrabajoFinal.Api.DTOs
{
    public record UserDTO(long Id, string Name, string Email, string Role);

    public record FavouriteGasStationDTO(GasStationDTO GasStation, DateTime AddedAt);
}
