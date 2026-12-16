using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;

namespace Solution.Security;
public class JWT
{
    private static readonly JwtSecurityTokenHandler SharedHandler = new();
    private static readonly string[] AllowedHmacAlgorithms =
    [
        SecurityAlgorithms.HmacSha256,
        SecurityAlgorithms.HmacSha384,
        SecurityAlgorithms.HmacSha512
    ];

    private static int GetMinimumKeyBytes(string algorithm) => algorithm switch
    {
        SecurityAlgorithms.HmacSha256 => 32,
        SecurityAlgorithms.HmacSha384 => 48,
        SecurityAlgorithms.HmacSha512 => 64,
        _ => throw new ArgumentException($"Unsupported or unsafe JWT signing algorithm '{algorithm}'. Allowed: HS256, HS384, HS512.", nameof(algorithm))
    };

    /// <summary>
    /// Legge e valida un token JWT (validazione base per retrocompatibilità).
    /// Per una validazione completa usare ReadSecure().
    /// </summary>
    [Obsolete("Use JWT.ReadSecure() to also validate issuer, audience, and key strength.")]
    public static Claim[] Read(string Key, string sToken)
    {
        if (string.IsNullOrEmpty(Key))
            throw new ArgumentNullException(nameof(Key));
        if (string.IsNullOrEmpty(sToken))
            throw new ArgumentNullException(nameof(sToken));

        var validationParameters = new TokenValidationParameters
        {
            ValidateIssuer = false,
            ValidateAudience = false,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(Key)),
            ValidateIssuerSigningKey = true,
            ValidateLifetime = true,
            ValidAlgorithms = AllowedHmacAlgorithms,
            ClockSkew = TimeSpan.Zero
        };
        SharedHandler.ValidateToken(sToken, validationParameters, out SecurityToken validatedToken);

        var jwtToken = (JwtSecurityToken)validatedToken;
        return jwtToken.Claims.ToArray();
    }

    public static Claim[] Read(string Key, string sToken, TokenValidationParameters validationParameters)
    {
        if (validationParameters == null)
            throw new ArgumentNullException(nameof(validationParameters));

        var effectiveParameters = validationParameters.Clone();
        if (effectiveParameters.IssuerSigningKey == null && !string.IsNullOrEmpty(Key))
        {
            effectiveParameters.IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(Key));
        }
        if (effectiveParameters.ValidAlgorithms == null)
        {
            effectiveParameters.ValidAlgorithms = AllowedHmacAlgorithms;
        }

        SharedHandler.ValidateToken(sToken, effectiveParameters, out SecurityToken validatedToken);
        var jwtToken = (JwtSecurityToken)validatedToken;
        return jwtToken.Claims.ToArray();
    }

    /// <summary>
    /// Legge e valida un token JWT con validazione completa (RACCOMANDATO).
    /// </summary>
    /// <param name="key">Chiave segreta per validare la firma</param>
    /// <param name="token">Token JWT da validare</param>
    /// <param name="validIssuer">Issuer atteso (opzionale)</param>
    /// <param name="validAudience">Audience atteso (opzionale)</param>
    /// <returns>Claims contenuti nel token</returns>
    /// <exception cref="SecurityTokenException">Token non valido</exception>
    public static Claim[] ReadSecure(string key, string token, string? validIssuer = null, string? validAudience = null)
    {
        if (string.IsNullOrEmpty(key))
            throw new ArgumentNullException(nameof(key));
        if (string.IsNullOrEmpty(token))
            throw new ArgumentNullException(nameof(token));

        byte[] keyBytes = Encoding.UTF8.GetBytes(key);
        if (keyBytes.Length < 32)
            throw new ArgumentException("Key must be at least 32 bytes (UTF-8) for security", nameof(key));

        var validationParameters = new TokenValidationParameters
        {
            ValidateIssuer = !string.IsNullOrEmpty(validIssuer),
            ValidIssuer = validIssuer,
            ValidateAudience = !string.IsNullOrEmpty(validAudience),
            ValidAudience = validAudience,
            IssuerSigningKey = new SymmetricSecurityKey(keyBytes),
            ValidateIssuerSigningKey = true,  // SEMPRE validare la firma
            ValidateLifetime = true,
            ValidAlgorithms = AllowedHmacAlgorithms,
            ClockSkew = TimeSpan.FromMinutes(1) // Tolleranza minima per clock skew
        };

        SharedHandler.ValidateToken(token, validationParameters, out SecurityToken validatedToken);
        var jwtToken = (JwtSecurityToken)validatedToken;
        return jwtToken.Claims.ToArray();
    }

    public static string Create(string Key, int expiderMinutes, Claim[]? addClaims, string Algorithm = SecurityAlgorithms.HmacSha256)
    {
        if (string.IsNullOrEmpty(Key))
            throw new ArgumentNullException(nameof(Key));
        if (expiderMinutes <= 0)
            throw new ArgumentException("Expiration must be positive", nameof(expiderMinutes));
        _ = GetMinimumKeyBytes(Algorithm);

        List<Claim> claims =
        [
            new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString()),
            new Claim(JwtRegisteredClaimNames.Iat, DateTimeOffset.UtcNow.ToUnixTimeSeconds().ToString(), ClaimValueTypes.Integer64),
            new Claim(JwtRegisteredClaimNames.Exp, DateTimeOffset.UtcNow.AddMinutes(expiderMinutes).ToUnixTimeSeconds().ToString(), ClaimValueTypes.Integer64),
        ];
        if (addClaims != null)
            claims.AddRange(addClaims.Where(c => c != null));

        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(Key));
        var signIn = new SigningCredentials(key, Algorithm);
        var token = new JwtSecurityToken(null, null,
            claims,
            signingCredentials: signIn);

        return SharedHandler.WriteToken(token);
    }

    /// <summary>
    /// Crea un token JWT con issuer e audience (RACCOMANDATO).
    /// </summary>
    /// <param name="key">Chiave segreta (minimo 32/48/64 byte UTF-8 in base all'algoritmo)</param>
    /// <param name="expirationMinutes">Minuti di validità del token</param>
    /// <param name="claims">Claims da includere nel token</param>
    /// <param name="issuer">Issuer del token</param>
    /// <param name="audience">Audience del token</param>
    /// <param name="algorithm">Algoritmo di firma (default: HmacSha256)</param>
    /// <returns>Token JWT firmato</returns>
    public static string CreateSecure(string key, int expirationMinutes, Claim[]? claims,
        string issuer, string audience, string algorithm = SecurityAlgorithms.HmacSha256)
    {
        if (string.IsNullOrEmpty(key))
            throw new ArgumentNullException(nameof(key));
        int minBytes = GetMinimumKeyBytes(algorithm);
        byte[] keyBytes = Encoding.UTF8.GetBytes(key);
        if (keyBytes.Length < minBytes)
            throw new ArgumentException($"Key must be at least {minBytes} bytes (UTF-8) for {algorithm}", nameof(key));
        if (expirationMinutes <= 0)
            throw new ArgumentException("Expiration must be positive", nameof(expirationMinutes));
        if (string.IsNullOrEmpty(issuer))
            throw new ArgumentNullException(nameof(issuer));
        if (string.IsNullOrEmpty(audience))
            throw new ArgumentNullException(nameof(audience));

        var allClaims = new List<Claim>
        {
            new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString()),
            new Claim(JwtRegisteredClaimNames.Iat, DateTimeOffset.UtcNow.ToUnixTimeSeconds().ToString(), ClaimValueTypes.Integer64),
        };

        if (claims != null)
            allClaims.AddRange(claims.Where(c => c != null));

        var securityKey = new SymmetricSecurityKey(keyBytes);
        var credentials = new SigningCredentials(securityKey, algorithm);

        var token = new JwtSecurityToken(
            issuer: issuer,
            audience: audience,
            claims: allClaims,
            notBefore: DateTime.UtcNow,
            expires: DateTime.UtcNow.AddMinutes(expirationMinutes),
            signingCredentials: credentials);

        return SharedHandler.WriteToken(token);
    }
}
