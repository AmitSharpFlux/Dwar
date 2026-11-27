using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Dwar.Identity.Api.Infrastructure.Persistence;
using Dwar.Identity.Api.Modules.Auth.Dtos;
using Dwar.Identity.Api.Modules.Auth.Entities;
using Dwar.Identity.Api.Modules.Auth.Repositories;
using Dwar.Identity.Api.Modules.Auth.Services;
using Dwar.Identity.Api.Modules.Roles.Repositories;
using Dwar.Identity.Api.Modules.Roles.Services;
using Dwar.Identity.Api.Modules.Users.Repositories;
using Dwar.Identity.Api.Modules.Users.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Configuration;
using NSubstitute;

namespace Dwar.MasterData.Api.Tests.Identity;

public sealed class AuthAndIdentityServiceTests
{
    [Fact]
    public async Task Login_NormalizesEmailAndReturnsJwtForValidActiveUser()
    {
        var user = new User { Email = "admin@dwar.local", PasswordHash = "hash" };
        var repository = Substitute.For<IAuthRepository>();
        repository.GetByEmailAsync("admin@dwar.local", Arg.Any<CancellationToken>()).Returns(user);
        var hasher = Substitute.For<IPasswordHasher<User>>();
        hasher.VerifyHashedPassword(user, "hash", "secret").Returns(PasswordVerificationResult.Success);
        var jwt = Substitute.For<IJwtTokenService>();
        jwt.CreateToken(user).Returns(("token", DateTimeOffset.UtcNow.AddHours(1)));
        var service = new AuthService(repository, Substitute.For<IUnitOfWork>(), hasher, jwt);

        var result = await service.LoginAsync(
            new LoginRequestDto { Email = " ADMIN@DWAR.LOCAL ", Password = "secret" },
            CancellationToken.None
        );

        Assert.Equal("token", result?.Token);
    }

    [Theory]
    [InlineData(false, PasswordVerificationResult.Failed)]
    [InlineData(true, PasswordVerificationResult.Failed)]
    public async Task Login_RejectsInactiveOrInvalidPassword(bool active, PasswordVerificationResult passwordResult)
    {
        var user = new User
        {
            Email = "user@dwar.local",
            PasswordHash = "hash",
            IsActive = active,
        };
        var repository = Substitute.For<IAuthRepository>();
        repository.GetByEmailAsync(user.Email, Arg.Any<CancellationToken>()).Returns(user);
        var hasher = Substitute.For<IPasswordHasher<User>>();
        hasher.VerifyHashedPassword(user, user.PasswordHash, "bad").Returns(passwordResult);
        var service = new AuthService(repository, Substitute.For<IUnitOfWork>(), hasher, Substitute.For<IJwtTokenService>());

        Assert.Null(await service.LoginAsync(new LoginRequestDto { Email = user.Email, Password = "bad" }, CancellationToken.None));
    }

    [Fact]
    public void Jwt_ContainsOnlyActiveRolesAndPermissions()
    {
        var activePermission = new Permission { Code = "DEPARTMENTS_VIEW", Name = "View" };
        var inactivePermission = new Permission
        {
            Code = "DEPARTMENTS_UPDATE",
            Name = "Update",
            IsActive = false,
        };
        var role = new Role
        {
            Name = "Reader",
            RolePermissions =
            [
                new RolePermission { Permission = activePermission },
                new RolePermission { Permission = inactivePermission },
            ],
        };
        var user = new User
        {
            Id = Guid.NewGuid(),
            Email = "reader@dwar.local",
            UserRoles = [new UserRole { Role = role }],
        };
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(
                new Dictionary<string, string?>
                {
                    ["Jwt:Issuer"] = "test-issuer",
                    ["Jwt:Audience"] = "test-audience",
                    ["Jwt:SigningKey"] = "a-test-signing-key-that-is-at-least-32-bytes-long",
                }
            )
            .Build();

        var token = new JwtSecurityTokenHandler().ReadJwtToken(new JwtTokenService(configuration).CreateToken(user).Token);

        Assert.Contains(token.Claims, claim => claim.Type == ClaimTypes.Role && claim.Value == "Reader");
        Assert.Contains(token.Claims, claim => claim.Type == "permission" && claim.Value == "DEPARTMENTS_VIEW");
        Assert.DoesNotContain(token.Claims, claim => claim.Value == "DEPARTMENTS_UPDATE");
    }

    [Fact]
    public async Task UserRoleAssignment_CreatesAndSoftRemovesLink()
    {
        var userId = Guid.NewGuid();
        var roleId = Guid.NewGuid();
        var repository = Substitute.For<IUserRepository>();
        repository.GetByIdAsync(userId, true, Arg.Any<CancellationToken>()).Returns(new User());
        repository.GetActiveRoleAsync(roleId, Arg.Any<CancellationToken>()).Returns(new Role());
        var unitOfWork = Substitute.For<IUnitOfWork>();
        var service = new UserService(repository, unitOfWork);

        Assert.True(await service.AssignRoleAsync(userId, roleId, null, CancellationToken.None));
        repository.Received(1).AddUserRole(Arg.Is<UserRole>(link => link.UserId == userId && link.RoleId == roleId));

        var link = new UserRole { UserId = userId, RoleId = roleId };
        repository.GetUserRoleAsync(userId, roleId, Arg.Any<CancellationToken>()).Returns(link);
        Assert.True(await service.RemoveRoleAsync(userId, roleId, null, CancellationToken.None));
        Assert.False(link.IsActive);
    }

    [Fact]
    public async Task RolePermissionAssignment_ReactivatesAndSoftRemovesLink()
    {
        var roleId = Guid.NewGuid();
        var permissionId = Guid.NewGuid();
        var link = new RolePermission
        {
            RoleId = roleId,
            PermissionId = permissionId,
            IsActive = false,
        };
        var repository = Substitute.For<IRoleRepository>();
        repository.GetByIdAsync(roleId, Arg.Any<CancellationToken>()).Returns(new Role());
        repository.GetActivePermissionAsync(permissionId, Arg.Any<CancellationToken>()).Returns(new Permission());
        repository.GetRolePermissionAsync(roleId, permissionId, Arg.Any<CancellationToken>()).Returns(link);
        var service = new RoleService(repository, Substitute.For<IUnitOfWork>());

        Assert.True(await service.AssignPermissionAsync(roleId, permissionId, null, CancellationToken.None));
        Assert.True(link.IsActive);
        Assert.True(await service.RemovePermissionAsync(roleId, permissionId, null, CancellationToken.None));
        Assert.False(link.IsActive);
    }
}
