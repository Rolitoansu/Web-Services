using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using Carburo.Auth.Domain;
using Carburo.Auth.Infrastructure;
using Carburo.Auth.Security;
using Carburo.Auth.Soap;
using Carburo.Shared.Security;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace Carburo.Auth.Services;

/// <summary>Lógica de autenticación y gestión de usuarios, independiente de SOAP.</summary>
public sealed class AuthManager(
    AuthDbContext db,
    IPasswordHasher<Usuario> hasher,
    TokenService tokens,
    IOptions<AuthTokenOptions> options,
    TimeProvider tiempo,
    ILogger<AuthManager> logger)
{
    public const int MaxIntentosFallidos = 5;
    public static readonly TimeSpan DuracionBloqueo = TimeSpan.FromMinutes(15);
    private static readonly EmailAddressAttribute ValidadorEmail = new();

    // Hash de referencia para que un login con email inexistente tarde lo mismo que uno real.
    private static readonly string HashFicticio = new PasswordHasher<Usuario>().HashPassword(null!, "carburo-dummy-password");

    // ======================= Anónimo =======================

    public async Task<AuthResult> RegistrarAsync(RegisterRequest r, CancellationToken ct)
    {
        var email = (r.Email ?? "").Trim();
        var nombre = (r.Name ?? "").Trim();
        if (email.Length is 0 or > 256 || !ValidadorEmail.IsValid(email))
            throw AuthException.Validacion("El email no es válido.");
        if (nombre.Length is < 2 or > 50)
            throw AuthException.Validacion("El nombre debe tener entre 2 y 50 caracteres.");
        ValidarPassword(r.Password);

        var normalizado = email.ToUpperInvariant();
        if (await db.Usuarios.AnyAsync(u => u.EmailNormalizado == normalizado, ct))
            throw new AuthException("EMAIL_ALREADY_REGISTERED", "Ya existe una cuenta con ese email.");

        var usuario = new Usuario
        {
            Id = Guid.NewGuid(),
            Email = email,
            EmailNormalizado = normalizado,
            Nombre = nombre,
            RolId = Rol.UserId,
            CreadoEn = tiempo.GetUtcNow()
        };
        usuario.PasswordHash = hasher.HashPassword(usuario, r.Password);
        db.Usuarios.Add(usuario);
        await db.SaveChangesAsync(ct);

        logger.LogInformation("Usuario {UserId} registrado", usuario.Id);
        return await EmitirSesionAsync(usuario, CarburoRoles.User, ct);
    }

    public async Task<AuthResult> LoginAsync(LoginRequest r, CancellationToken ct)
    {
        var normalizado = (r.Email ?? "").Trim().ToUpperInvariant();
        var usuario = await db.Usuarios.Include(u => u.Rol).FirstOrDefaultAsync(u => u.EmailNormalizado == normalizado, ct);
        var ahora = tiempo.GetUtcNow();

        if (usuario is null)
        {
            hasher.VerifyHashedPassword(null!, HashFicticio, r.Password ?? "");
            logger.LogWarning("Login fallido: email no registrado");
            throw CredencialesInvalidas();
        }

        if (usuario.BloqueadoHasta > ahora)
            throw new AuthException("ACCOUNT_LOCKED", $"Cuenta bloqueada temporalmente por intentos fallidos. Inténtalo después de {usuario.BloqueadoHasta:HH:mm} UTC.");

        var verificacion = hasher.VerifyHashedPassword(usuario, usuario.PasswordHash, r.Password ?? "");
        if (verificacion == PasswordVerificationResult.Failed)
        {
            usuario.IntentosFallidos++;
            if (usuario.IntentosFallidos >= MaxIntentosFallidos)
            {
                usuario.BloqueadoHasta = ahora.Add(DuracionBloqueo);
                usuario.IntentosFallidos = 0;
                logger.LogWarning("Usuario {UserId} bloqueado {Minutos} min por intentos fallidos", usuario.Id, DuracionBloqueo.TotalMinutes);
            }
            await db.SaveChangesAsync(ct);
            logger.LogWarning("Login fallido para el usuario {UserId}", usuario.Id);
            throw CredencialesInvalidas();
        }

        if (!usuario.Activo) throw new AuthException("ACCOUNT_DISABLED", "La cuenta está desactivada.");

        if (verificacion == PasswordVerificationResult.SuccessRehashNeeded)
            usuario.PasswordHash = hasher.HashPassword(usuario, r.Password!);
        usuario.IntentosFallidos = 0;
        usuario.BloqueadoHasta = null;
        usuario.UltimoLogin = ahora;

        logger.LogInformation("Login correcto del usuario {UserId} ({Rol})", usuario.Id, usuario.Rol.Nombre);
        return await EmitirSesionAsync(usuario, usuario.Rol.Nombre, ct);
    }

    /// <summary>Rotación: el refresh token usado se revoca y se emite uno nuevo.</summary>
    public async Task<AuthResult> RefrescarAsync(string refreshToken, CancellationToken ct)
    {
        var token = await BuscarRefreshTokenAsync(refreshToken, ct);
        var ahora = tiempo.GetUtcNow();
        if (token is null || !token.EstaActivo(ahora) || !token.Usuario.Activo)
            throw new AuthException("INVALID_REFRESH_TOKEN", "El refresh token no es válido o ha caducado.");

        token.RevocadoEn = ahora;
        return await EmitirSesionAsync(token.Usuario, token.Usuario.Rol.Nombre, ct);
    }

    public async Task<TokenValidation> ValidarTokenAsync(string accessToken)
    {
        var identidad = await tokens.ValidarAsync(accessToken);
        if (identidad is null) return new TokenValidation { IsValid = false };

        var exp = identidad.FindFirst("exp")?.Value;
        return new TokenValidation
        {
            IsValid = true,
            UserId = Guid.TryParse(identidad.FindFirst(CarburoClaims.Subject)?.Value, out var id) ? id : null,
            Email = identidad.FindFirst(CarburoClaims.Email)?.Value,
            Role = identidad.FindFirst(CarburoClaims.Role)?.Value,
            ExpiresAt = long.TryParse(exp, out var s) ? DateTimeOffset.FromUnixTimeSeconds(s) : null
        };
    }

    // ======================= Autenticado =======================

    public async Task<UserProfile> PerfilAsync(ClaimsIdentity llamante, CancellationToken ct) =>
        APerfil(await UsuarioDeAsync(llamante, ct));

    public async Task CambiarPasswordAsync(ClaimsIdentity llamante, ChangePasswordRequest r, CancellationToken ct)
    {
        var usuario = await UsuarioDeAsync(llamante, ct);
        if (hasher.VerifyHashedPassword(usuario, usuario.PasswordHash, r.CurrentPassword ?? "") == PasswordVerificationResult.Failed)
            throw CredencialesInvalidas();
        ValidarPassword(r.NewPassword);

        usuario.PasswordHash = hasher.HashPassword(usuario, r.NewPassword);
        await RevocarSesionesAsync(usuario.Id, ct); // cierra las demás sesiones
        await db.SaveChangesAsync(ct);
        logger.LogInformation("Usuario {UserId} cambió su contraseña", usuario.Id);
    }

    public async Task LogoutAsync(ClaimsIdentity llamante, string refreshToken, CancellationToken ct)
    {
        var usuario = await UsuarioDeAsync(llamante, ct);
        var token = await BuscarRefreshTokenAsync(refreshToken, ct);
        if (token is not null && token.UsuarioId == usuario.Id && token.RevocadoEn is null)
        {
            token.RevocadoEn = tiempo.GetUtcNow();
            await db.SaveChangesAsync(ct);
        }
        logger.LogInformation("Logout del usuario {UserId}", usuario.Id);
    }

    // ======================= Admin =======================

    public async Task<UserPage> ListarUsuariosAsync(ListUsersRequest r, CancellationToken ct)
    {
        if (r.Page < 1) throw AuthException.Validacion("Page debe ser mayor o igual que 1.");
        if (r.PageSize is < 1 or > 100) throw AuthException.Validacion("PageSize debe estar entre 1 y 100.");

        var query = db.Usuarios.AsNoTracking().Include(u => u.Rol).AsQueryable();
        if (!string.IsNullOrWhiteSpace(r.Search))
        {
            var texto = r.Search.Trim();
            query = query.Where(u => u.Email.Contains(texto) || u.Nombre.Contains(texto));
        }
        if (!string.IsNullOrWhiteSpace(r.Role)) query = query.Where(u => u.Rol.Nombre == r.Role);

        var total = await query.LongCountAsync(ct);
        var usuarios = await query.OrderBy(u => u.Email)
            .Skip((r.Page - 1) * r.PageSize).Take(r.PageSize).ToListAsync(ct);

        return new UserPage
        {
            Items = usuarios.Select(APerfil).ToList(),
            Page = r.Page,
            PageSize = r.PageSize,
            TotalItems = total,
            TotalPages = (int)Math.Ceiling(total / (double)r.PageSize)
        };
    }

    public async Task<UserProfile> CambiarRolAsync(ClaimsIdentity admin, ChangeRoleRequest r, CancellationToken ct)
    {
        var rol = await db.Roles.FirstOrDefaultAsync(x => x.Nombre == r.Role, ct)
                  ?? throw AuthException.Validacion($"Rol no válido. Valores: {CarburoRoles.User}, {CarburoRoles.Admin}.");
        var usuario = await db.Usuarios.Include(u => u.Rol).FirstOrDefaultAsync(u => u.Id == r.UserId, ct)
                      ?? throw new AuthException("USER_NOT_FOUND", "El usuario no existe.");
        if (usuario.Id.ToString() == admin.FindFirst(CarburoClaims.Subject)?.Value && rol.Id != Rol.AdminId)
            throw AuthException.Validacion("Un administrador no puede quitarse a sí mismo el rol de admin.");

        usuario.RolId = rol.Id;
        usuario.Rol = rol;
        await RevocarSesionesAsync(usuario.Id, ct); // que el nuevo rol aplique al renovar el token
        await db.SaveChangesAsync(ct);
        logger.LogWarning("Rol del usuario {UserId} cambiado a {Rol} por el admin {AdminId}",
            usuario.Id, rol.Nombre, admin.FindFirst(CarburoClaims.Subject)?.Value);
        return APerfil(usuario);
    }

    public async Task<UserProfile> CambiarActivoAsync(ClaimsIdentity admin, SetUserActiveRequest r, CancellationToken ct)
    {
        var usuario = await db.Usuarios.Include(u => u.Rol).FirstOrDefaultAsync(u => u.Id == r.UserId, ct)
                      ?? throw new AuthException("USER_NOT_FOUND", "El usuario no existe.");
        if (usuario.Id.ToString() == admin.FindFirst(CarburoClaims.Subject)?.Value && !r.Active)
            throw AuthException.Validacion("Un administrador no puede desactivarse a sí mismo.");

        usuario.Activo = r.Active;
        if (!r.Active) await RevocarSesionesAsync(usuario.Id, ct);
        await db.SaveChangesAsync(ct);
        logger.LogWarning("Usuario {UserId} {Estado} por el admin {AdminId}", usuario.Id,
            r.Active ? "activado" : "desactivado", admin.FindFirst(CarburoClaims.Subject)?.Value);
        return APerfil(usuario);
    }

    /// <summary>Crea el administrador inicial si no hay ninguno (credenciales por configuración).</summary>
    public async Task SembrarAdminAsync(string? email, string? password, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password)) return;
        if (await db.Usuarios.AnyAsync(u => u.RolId == Rol.AdminId, ct)) return;

        var admin = new Usuario
        {
            Id = Guid.NewGuid(),
            Email = email.Trim(),
            EmailNormalizado = email.Trim().ToUpperInvariant(),
            Nombre = "Administrador",
            RolId = Rol.AdminId,
            CreadoEn = tiempo.GetUtcNow()
        };
        admin.PasswordHash = hasher.HashPassword(admin, password);
        db.Usuarios.Add(admin);
        await db.SaveChangesAsync(ct);
        logger.LogWarning("Administrador inicial creado ({UserId})", admin.Id);
    }

    // ======================= Helpers =======================

    private async Task<AuthResult> EmitirSesionAsync(Usuario usuario, string rol, CancellationToken ct)
    {
        var access = tokens.CrearAccessToken(usuario, rol);
        var refresh = TokenService.NuevoRefreshToken();
        var ahora = tiempo.GetUtcNow();
        var refreshExpira = ahora.AddDays(options.Value.RefreshTokenDays);

        db.RefreshTokens.Add(new RefreshToken
        {
            Id = Guid.NewGuid(),
            UsuarioId = usuario.Id,
            TokenHash = TokenService.Hash(refresh),
            CreadoEn = ahora,
            ExpiraEn = refreshExpira
        });
        await db.SaveChangesAsync(ct);

        var perfil = APerfil(usuario);
        perfil.Role = rol;
        return new AuthResult
        {
            AccessToken = access.AccessToken,
            AccessTokenExpiresAt = access.ExpiraEn,
            RefreshToken = refresh,
            RefreshTokenExpiresAt = refreshExpira,
            User = perfil
        };
    }

    private Task<RefreshToken?> BuscarRefreshTokenAsync(string? refreshToken, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(refreshToken)) return Task.FromResult<RefreshToken?>(null);
        var hash = TokenService.Hash(refreshToken);
        return db.RefreshTokens.Include(t => t.Usuario).ThenInclude(u => u.Rol)
            .FirstOrDefaultAsync(t => t.TokenHash == hash, ct);
    }

    private async Task RevocarSesionesAsync(Guid usuarioId, CancellationToken ct)
    {
        var ahora = tiempo.GetUtcNow();
        var activos = await db.RefreshTokens.Where(t => t.UsuarioId == usuarioId && t.RevocadoEn == null).ToListAsync(ct);
        foreach (var t in activos) t.RevocadoEn = ahora;
    }

    private async Task<Usuario> UsuarioDeAsync(ClaimsIdentity identidad, CancellationToken ct)
    {
        if (!Guid.TryParse(identidad.FindFirst(CarburoClaims.Subject)?.Value, out var id)) throw AuthException.NoAutenticado();
        var usuario = await db.Usuarios.Include(u => u.Rol).FirstOrDefaultAsync(u => u.Id == id, ct);
        if (usuario is null || !usuario.Activo) throw AuthException.NoAutenticado();
        return usuario;
    }

    private static void ValidarPassword(string? password)
    {
        if (password is null || password.Length is < 8 or > 128 || !password.Any(char.IsLetter) || !password.Any(char.IsDigit))
            throw AuthException.Validacion("La contraseña debe tener entre 8 y 128 caracteres e incluir letras y números.");
    }

    private static AuthException CredencialesInvalidas() => new("INVALID_CREDENTIALS", "Email o contraseña incorrectos.");

    private static UserProfile APerfil(Usuario u) => new()
    {
        Id = u.Id,
        Email = u.Email,
        Name = u.Nombre,
        Role = u.Rol?.Nombre ?? "",
        Active = u.Activo,
        CreatedAt = u.CreadoEn,
        LastLoginAt = u.UltimoLogin
    };
}
