//==============================================================================  
/// MIT License  
///  
/// Copyright (c) 2023 Rockwell Automation, Inc.  
///  
/// Permission is hereby granted, free of charge, to any person obtaining a copy  
/// of this software and associated documentation files (the "Software"), to deal  
/// in the Software without restriction, including without limitation the rights  
/// to use, copy, modify, merge, publish, distribute, sublicense, and/or sell  
/// copies of the Software, and to permit persons to whom the Software is  
/// furnished to do so, subject to the following conditions:  
///  
/// The above copyright notice and this permission notice shall be included in all  
/// copies or substantial portions of the Software.  
///  
/// THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR  
/// IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY,  
/// FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT. IN NO EVENT SHALL THE  
/// AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER  
/// LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM,  
/// OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN THE  
/// SOFTWARE.  
///  
//==============================================================================

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.ComponentModel;
using Microsoft.AspNetCore.Authentication;
using PackageFeedServer.Authentication;
using System.Security.Claims;
using Microsoft.Extensions.Options;

namespace PackageFeedServer.Packages {

    [Route("[controller]/api/v1")]
    [ApiController]
    [Authorize]
    public class PackageFeedController : ControllerBase {
        private IPackageFeedService PackageFeed { get; }
        private readonly IAuthService? _authService;
        private readonly AuthenticationSettings _authSettings;

        public PackageFeedController(
            IPackageFeedService packageManager,
            IOptions<AuthenticationSettings> authSettings,
            IAuthService? authService = null) {
            PackageFeed = packageManager;
            _authSettings = authSettings.Value;
            _authService = authService;
        }

#region Authorisation
        [EndpointDescription("Get the URL to navigate to for authentication.")]
        [ProducesResponseType<string>(StatusCodes.Status200OK, "text/plain")]
        [HttpGet($"{nameof(GetAuthUrl)}")]
        [AllowAnonymous]
        public ActionResult<string> GetAuthUrl([Description("The OAuth provider to use (google or microsoft).")] string? provider = "google") {
            if (_authSettings.Mode.ToLower() == "basic") {
                var loginPageUrl = $"{Request.Scheme}://{Request.Host}/{nameof(PackageFeed)}/api/v1/LoginPage";
                return Content(loginPageUrl, "text/plain");
            }
            
            var providerLower = provider?.ToLower() ?? "google";
            
            if (providerLower != "google" && providerLower != "microsoft") {
                return BadRequest("Provider must be 'google' or 'microsoft'");
            }

            var authUrl = $"{Request.Scheme}://{Request.Host}/{nameof(PackageFeed)}/api/v1/Login?provider={providerLower}";
            
            return Content(authUrl, "text/plain");
        }

        [EndpointDescription("Initiate OAuth login.")]
        [HttpGet($"{nameof(Login)}")]
        [AllowAnonymous]
        public IActionResult Login([Description("The OAuth provider to use (google or microsoft).")] string? provider = "google") {
            var providerLower = provider?.ToLower() ?? "google";
            var scheme = providerLower == "google" ? "Google" : "MicrosoftAccount";
            
            var redirectUrl = $"{Request.Scheme}://{Request.Host}/{nameof(PackageFeed)}/api/v1/LoginCallback";
            var properties = new AuthenticationProperties { RedirectUri = redirectUrl };
            
            return Challenge(properties, scheme);
        }

        [EndpointDescription("OAuth login callback.")]
        [HttpGet($"{nameof(LoginCallback)}")]
        [AllowAnonymous]
        public IActionResult LoginCallback() {
            return Content("Login successful! You can close this window.", "text/plain");
        }

        [EndpointDescription("Get the login page for basic authentication.")]
        [HttpGet($"{nameof(LoginPage)}")]
        [AllowAnonymous]
        public async Task<IActionResult> LoginPage() {
            if (_authSettings.Mode.ToLower() != "basic") {
                return BadRequest("Basic authentication is not enabled.");
            }
            
            var filePath = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "login.html");
            
            if (!System.IO.File.Exists(filePath)) {
                return NotFound("Login page not found.");
            }
            
            var html = await System.IO.File.ReadAllTextAsync(filePath);
            return Content(html, "text/html");
        }

        [EndpointDescription("Basic authentication login.")]
        [HttpPost($"{nameof(BasicLogin)}")]
        [AllowAnonymous]
        public async Task<IActionResult> BasicLogin([FromBody] UserRequest request) {
            if (_authSettings.Mode.ToLower() != "basic") {
                return BadRequest("Basic authentication is not enabled.");
            }
            
            if (_authService == null) {
                return StatusCode(StatusCodes.Status500InternalServerError, "Authentication service not configured.");
            }
            
            if (string.IsNullOrWhiteSpace(request.Username) || string.IsNullOrWhiteSpace(request.Password)) {
                return BadRequest("Username and password are required.");
            }
            
            var isValid = await _authService.ValidateCredentialsAsync(request.Username, request.Password);
            
            if (!isValid) {
                return Unauthorized("Invalid username or password.");
            }
            
            var claims = new List<Claim> {
                new Claim(ClaimTypes.Name, request.Username),
                new Claim(ClaimTypes.NameIdentifier, request.Username)
            };
            
            var claimsIdentity = new ClaimsIdentity(claims, Microsoft.AspNetCore.Authentication.Cookies.CookieAuthenticationDefaults.AuthenticationScheme);
            var authProperties = new AuthenticationProperties {
                IsPersistent = true,
                ExpiresUtc = DateTimeOffset.UtcNow.AddDays(7)
            };
            
            await HttpContext.SignInAsync(
                Microsoft.AspNetCore.Authentication.Cookies.CookieAuthenticationDefaults.AuthenticationScheme,
                new ClaimsPrincipal(claimsIdentity),
                authProperties);
            
            var callbackUrl = $"{Request.Scheme}://{Request.Host}/{nameof(PackageFeed)}/api/v1/LoginCallback";
            return Redirect(callbackUrl);
        }

        [EndpointDescription("Create a new user for basic authentication.")]
        [HttpPost($"{nameof(CreateUser)}")]
        public async Task<IActionResult> CreateUser([FromBody] UserRequest request) {
            if (_authSettings.Mode.ToLower() != "basic") {
                return BadRequest("Basic authentication is not enabled.");
            }
            
            if (_authService == null) {
                return StatusCode(StatusCodes.Status500InternalServerError, "Authentication service not configured.");
            }
            
            if (string.IsNullOrWhiteSpace(request.Username) || string.IsNullOrWhiteSpace(request.Password)) {
                return BadRequest("Username and password are required.");
            }
            
            var success = await _authService.CreateUserAsync(request.Username, request.Password);
            
            if (!success) {
                return Conflict("User already exists.");
            }
            
            return Ok("User created successfully.");
        }

        [EndpointDescription("Check if the request is authorised.")]
        [HttpGet($"{nameof(CheckAuthorisation)}")]
        public IActionResult CheckAuthorisation() {
            return Ok();
        }
#endregion

        [EndpointDescription("Get all versions of all packages.")]
        [HttpGet($"{nameof(GetAll)}")]
        public IEnumerable<PackageVersion> GetAll() {
            return PackageFeed.GetAllVersions();
        }

        [EndpointDescription("Get all versions of a package.")]
        [ProducesResponseType<PackageVersion[]>(StatusCodes.Status200OK, "application/json")]
        [HttpGet($"{nameof(GetVersions)}")]
        public ActionResult<IEnumerable<PackageVersion>> GetVersions([Description("The name of the package.")] string? name) {
            if (name == null) {
                return BadRequest();
            }

            var package = PackageFeed.FindPackage(name);
            return Ok(package?.Versions ?? []);
        }

        [EndpointDescription("Get a resource from a package. If a resource isn't specified then get the entire package.")]
        [ProducesResponseType<byte[]>(StatusCodes.Status200OK, "application/json")]
        [HttpGet($"{nameof(Get)}")]
        public async Task<ActionResult<byte[]>> Get(
            [Description("The name of the package.")] string? name,
            [Description("The version of the package.")] string? version,
            [Description("The name of the resource within the package.")] string? resource) {
            if (name == null || version == null) {
                return NotFound();
            }

            if (!Version.TryParse(version, out var v)) {
                return NotFound();
            }

            //If resource is not specified, return the pkg
            resource ??= "content.pkg";
            var result = await PackageFeed.GetResourceBytesAsync(name, v, resource);

            if (result == null) {
                return NotFound();
            }
            return File(result, "application/octet-stream");
        }

        [EndpointDescription("Get the url of a resource. If resource is not specified then get the url of the documentation.")]
        [ProducesResponseType<string>(StatusCodes.Status200OK, "text/plain")]
        [HttpGet($"{nameof(GetResourceUri)}")]
        public ActionResult<string> GetResourceUri(
            [Description("The name of the package.")] string? name,
            [Description("The version of the package.")] string? version,
            [Description("The name of the resource within the package.")] string? resource) {
            if (name == null || version == null) {
                return NotFound();
            }

            if (!Version.TryParse(version, out var v)) {
                return NotFound();
            }

            var result = PackageFeed.GetResourceUri(name, v, resource);
            if (result == null) {
                return NotFound();
            }

            var url = $"{Request.Scheme}://{Request.Host}/{result}";
            return Content(url, "text/plain");
        }

        [EndpointDescription("Uploaded a package to the feed.")]
        [HttpPost($"{nameof(Upload)}")]
        public async Task<ActionResult> Upload([FromBody] PackageUpload? packageUpload) {
            if (packageUpload == null || packageUpload.Name == null) {
                return BadRequest();
            }
            try {
                await PackageFeed.UploadPackageAsync(packageUpload);
            }
            catch {
                //TODO - Handle different exceptions differently
                return BadRequest();
            }
            return Ok();
        }
    }
}
