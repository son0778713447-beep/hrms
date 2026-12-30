using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Hrms.Modules.Identity.Auth;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace Hrms.Identity.Tests;

public sealed class TokenServiceTests
{
    private const string Issuer = "hrms-api";
    private const string Audience = "hrms-web";
    private const int ExpiryMinutes = 60;

    // 40 ky tu: SymmetricSecurityKey doi toi thieu 32 byte cho HS256.
    private const string KeyA = "aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa";
    private const string KeyB = "bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb";

    private static readonly Guid UserId = Guid.Parse("11111111-1111-1111-1111-111111111111");
    private static readonly string[] Roles = ["Admin", "ProjectManager"];

    private static TokenService Service(string key = KeyA) => new(Options.Create(new JwtOptions
    {
        Issuer = Issuer,
        Audience = Audience,
        SigningKey = key,
        ExpiryMinutes = ExpiryMinutes,
    }));

    private static TokenValidationParameters Parameters(string key) => new()
    {
        ValidateIssuer = true,
        ValidIssuer = Issuer,
        ValidateAudience = true,
        ValidAudience = Audience,
        ValidateIssuerSigningKey = true,
        IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(key)),
        ValidateLifetime = true,
        ClockSkew = TimeSpan.FromSeconds(30),
    };

    [Fact]
    public void Create_TraTokenBaPhan()
    {
        var (token, _) = Service().Create(UserId, "Nguyen Truong Son", "admin@hrms.local", Roles);

        var parts = token.Split('.');
        Assert.Equal(3, parts.Length);
        Assert.All(parts, p => Assert.False(string.IsNullOrWhiteSpace(p)));
    }

    [Fact]
    public void Create_CoSubNameEmailVaLuoiRole()
    {
        var (token, _) = Service().Create(UserId, "Nguyen Truong Son", "admin@hrms.local", Roles);

        // ReadJwtToken doc payload tho, chua qua anh xa ten claim cua JwtBearer.
        var jwt = new JwtSecurityTokenHandler().ReadJwtToken(token);

        Assert.Equal(UserId.ToString(), jwt.Claims.Single(c => c.Type == "sub").Value);
        Assert.Equal("Nguyen Truong Son", jwt.Claims.Single(c => c.Type == "unique_name").Value);
        Assert.Equal("admin@hrms.local", jwt.Claims.Single(c => c.Type == "email").Value);
        Assert.Equal(new[] { "Admin", "ProjectManager" },
            jwt.Claims.Where(c => c.Type == "role").Select(c => c.Value).ToArray());
        Assert.Equal(Issuer, jwt.Issuer);
        Assert.Equal(Audience, jwt.Audiences.Single());
    }

    [Fact]
    public void Create_ExpHonNbfDungSoPhut()
    {
        var (token, expiresAt) = Service().Create(UserId, "Son", "a@b.c", Roles);

        var jwt = new JwtSecurityTokenHandler().ReadJwtToken(token);

        // TokenService dat notBefore = now, nen payload co nbf chu khong co iat.
        Assert.NotNull(jwt.Payload.Exp);
        Assert.NotNull(jwt.Payload.Nbf);
        Assert.Equal(ExpiryMinutes * 60, jwt.Payload.Exp!.Value - jwt.Payload.Nbf!.Value);

        var conLai = expiresAt - DateTimeOffset.UtcNow;
        Assert.InRange(conLai.TotalMinutes, ExpiryMinutes - 1, ExpiryMinutes + 1);
    }

    [Fact]
    public void Validate_HaiKhoaKhacNhauKhongDocDuocTokenCuaNhau()
    {
        var (token, _) = Service(KeyA).Create(UserId, "Son", "a@b.c", Roles);
        var handler = new JwtSecurityTokenHandler();

        var principal = handler.ValidateToken(token, Parameters(KeyA), out _);
        // Sau khi validate, sub da duoc map sang NameIdentifier.
        Assert.Equal(UserId.ToString(),
            principal.FindFirst(ClaimTypes.NameIdentifier)!.Value);

        Assert.ThrowsAny<SecurityTokenException>(
            () => handler.ValidateToken(token, Parameters(KeyB), out _));
    }

    [Fact]
    public void Validate_TimDuocMaNguoiDung()
    {
        var (token, _) = Service().Create(UserId, "Son", "a@b.c", Roles);

        var principal = new JwtSecurityTokenHandler().ValidateToken(token, Parameters(KeyA), out _);

        // JwtBearer map sub -> NameIdentifier. Day la claim /api/auth/me doc.
        var raw = principal.FindFirst(ClaimTypes.NameIdentifier)!.Value;
        Assert.True(Guid.TryParse(raw, out var id));
        Assert.Equal(UserId, id);
    }

    [Fact]
    public void Validate_VaiTroDocDungTen()
    {
        var (token, _) = Service().Create(UserId, "Son", "a@b.c", Roles);

        var principal = new JwtSecurityTokenHandler().ValidateToken(token, Parameters(KeyA), out _);

        // role -> ClaimTypes.Role. RequireRole va User.IsInRole dua vao day.
        var roles = principal.FindAll(ClaimTypes.Role).Select(c => c.Value).ToArray();

        Assert.Equal(new[] { "Admin", "ProjectManager" }, roles);
        Assert.True(principal.IsInRole("Admin"));
        Assert.False(principal.IsInRole("Employee"));
    }

    [Fact]
    public void Validate_TokenSuaMotKyTuThiNem()
    {
        var (token, _) = Service().Create(UserId, "Son", "a@b.c", Roles);

        // Doi ky tu DAU cua phan chu ky, giu nguyen do dai. Khong doi ky tu cuoi:
        // no chi mang 4 bit that, doi A thanh B thi chu ky giai ma ra y nguyen.
        var i = token.LastIndexOf('.') + 1;
        var broken = token[..i] + (token[i] == 'A' ? 'B' : 'A') + token[(i + 1)..];

        Assert.ThrowsAny<SecurityTokenException>(
            () => new JwtSecurityTokenHandler().ValidateToken(broken, Parameters(KeyA), out _));
    }

    [Fact]
    public void Create_CoEmpIdKhiTruyenVao()
    {
        var employeeId = Guid.Parse("22222222-2222-2222-2222-222222222203");

        var (token, _) = Service().Create(UserId, "Son", "a@b.c", Roles, employeeId);

        var jwt = new JwtSecurityTokenHandler().ReadJwtToken(token);
        Assert.Equal(employeeId.ToString(), jwt.Claims.Single(c => c.Type == "emp_id").Value);
    }

    [Fact]
    public void Create_KhongCoEmpIdKhiNull()
    {
        var (token, _) = Service().Create(UserId, "Son", "a@b.c", Roles, null);

        var jwt = new JwtSecurityTokenHandler().ReadJwtToken(token);
        Assert.DoesNotContain(jwt.Claims, c => c.Type == "emp_id");
    }
}
