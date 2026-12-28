using ArtGallery.Domain.DTO;
using ArtGallery.Domain.Enums;
using ArtGallery.Domain.Identity;
using ArtGallery.Domain.Models;
using ArtGallery.Service.Interface;
using ArtGallery.UnitTests.Helpers;
using ArtGallery.Web.Auth;
using ArtGallery.Web.Controllers.Api;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using static ArtGallery.UnitTests.Helpers.ControllerTestHelper;
using IdentitySignInResult = Microsoft.AspNetCore.Identity.SignInResult;

namespace ArtGallery.UnitTests.Web.Api
{
    public class AuthApiControllerTests
    {
        private readonly Mock<UserManager<ApplicationUser>> _userManager = IdentityMocks.UserManager();
        private readonly Mock<SignInManager<ApplicationUser>> _signInManager;
        private readonly Mock<ITokenService> _tokenService = new();
        private readonly Mock<IUserService> _userService = new();
        private readonly Mock<IArtistService> _artistService = new();
        private readonly AuthApiController _controller;

        public AuthApiControllerTests()
        {
            _signInManager = IdentityMocks.SignInManager(_userManager);
            _controller = new AuthApiController(
                _userManager.Object, _signInManager.Object, _tokenService.Object, _userService.Object,
                _artistService.Object);
            Setup(_controller);

            _tokenService.Setup(t => t.CreateTokenAsync(It.IsAny<ApplicationUser>()))
                .ReturnsAsync(("test-token", DateTime.UtcNow.AddHours(2)));
        }

        private static RegisterDto ValidRegister(Role type) => new()
        {
            Email = "new@gmail.com",
            Password = "Password1*",
            AccountType = type,
            Name = "Jane",
            Surname = "Doe",
            Biography = "Painter"
        };

        [Fact]
        public async Task Login_UnknownEmail_Returns401()
        {
            var result = await _controller.Login(new LoginDto { Email = "nobody@gmail.com", Password = "Password1*" });

            Assert.Equal(401, StatusOf(result));
        }

        [Fact]
        public async Task Login_WrongPassword_Returns401()
        {
            var user = new ApplicationUser { Email = "user@gmail.com", UserName = "user@gmail.com" };
            _userManager.Setup(m => m.FindByEmailAsync(user.Email)).ReturnsAsync(user);
            _signInManager.Setup(m => m.CheckPasswordSignInAsync(user, "wrong", false))
                .ReturnsAsync(IdentitySignInResult.Failed);

            var result = await _controller.Login(new LoginDto { Email = user.Email, Password = "wrong" });

            Assert.Equal(401, StatusOf(result));
        }

        [Fact]
        public async Task Login_LockedOut_Returns423()
        {
            var user = new ApplicationUser { Email = "user@gmail.com", UserName = "user@gmail.com" };
            _userManager.Setup(m => m.FindByEmailAsync(user.Email)).ReturnsAsync(user);
            _signInManager.Setup(m => m.CheckPasswordSignInAsync(user, It.IsAny<string>(), false))
                .ReturnsAsync(IdentitySignInResult.LockedOut);

            var result = await _controller.Login(new LoginDto { Email = user.Email, Password = "Password1*" });

            Assert.Equal(423, StatusOf(result));
        }

        [Fact]
        public async Task Login_CorrectPassword_ReturnsTokenAndRoles()
        {
            var user = new ApplicationUser { Email = "user@gmail.com", UserName = "user@gmail.com" };
            var profile = TestData.User(user.Email);
            _userManager.Setup(m => m.FindByEmailAsync(user.Email)).ReturnsAsync(user);
            _userManager.Setup(m => m.GetRolesAsync(user)).ReturnsAsync(new List<string> { "User" });
            _signInManager.Setup(m => m.CheckPasswordSignInAsync(user, "Password1*", false))
                .ReturnsAsync(IdentitySignInResult.Success);
            _userService.Setup(s => s.GetByEmail(user.Email)).Returns(profile);

            var result = await _controller.Login(new LoginDto { Email = user.Email, Password = "Password1*" });

            Assert.Equal("test-token", result.Value.Token);
            Assert.Contains("User", result.Value.Roles);
            Assert.Equal(profile.Id, result.Value.ProfileId);
        }

        [Fact]
        public async Task Register_AsAdmin_Returns400()
        {
            var result = await _controller.Register(ValidRegister(Role.Admin));

            Assert.Equal(400, StatusOf(result));
            _userManager.Verify(m => m.CreateAsync(It.IsAny<ApplicationUser>(), It.IsAny<string>()), Times.Never);
        }

        [Fact]
        public async Task Register_ArtistWithoutBiography_Returns400()
        {
            var dto = ValidRegister(Role.Artist);
            dto.Biography = "";

            Assert.Equal(400, StatusOf(await _controller.Register(dto)));
        }

        [Fact]
        public async Task Register_ExistingEmail_Returns409()
        {
            _userManager.Setup(m => m.FindByEmailAsync("new@gmail.com")).ReturnsAsync(new ApplicationUser());

            Assert.Equal(409, StatusOf(await _controller.Register(ValidRegister(Role.User))));
        }

        [Fact]
        public async Task Register_Artist_CreatesLoginProfileAndRole()
        {
            _userManager.Setup(m => m.CreateAsync(It.IsAny<ApplicationUser>(), "Password1*"))
                .ReturnsAsync(IdentityResult.Success);
            _userManager.Setup(m => m.AddToRoleAsync(It.IsAny<ApplicationUser>(), "Artist"))
                .ReturnsAsync(IdentityResult.Success);
            _userManager.Setup(m => m.GetRolesAsync(It.IsAny<ApplicationUser>()))
                .ReturnsAsync(new List<string> { "Artist" });

            var result = await _controller.Register(ValidRegister(Role.Artist));

            var created = Assert.IsType<CreatedAtActionResult>(result.Result);
            Assert.Equal("test-token", Assert.IsType<AuthResponseDto>(created.Value).Token);
            _artistService.Verify(
                s => s.Create(It.Is<Artist>(a => a.Email == "new@gmail.com" && a.Biography == "Painter")), Times.Once);
            _userService.Verify(s => s.Create(It.IsAny<User>()), Times.Never);
            _userManager.Verify(m => m.AddToRoleAsync(It.IsAny<ApplicationUser>(), "Artist"), Times.Once);
        }

        [Fact]
        public async Task Register_WeakPassword_Returns400WithIdentityErrors()
        {
            _userManager.Setup(m => m.CreateAsync(It.IsAny<ApplicationUser>(), It.IsAny<string>()))
                .ReturnsAsync(IdentityResult.Failed(new IdentityError
                    { Code = "PasswordTooShort", Description = "Too short" }));

            var result = await _controller.Register(ValidRegister(Role.User));

            Assert.Equal(400, StatusOf(result));
            _userService.Verify(s => s.Create(It.IsAny<User>()), Times.Never);
        }
    }
}