using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Petshop_api.Data;
using Petshop_api.Entity;

namespace Petshop_api.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class UserController : ControllerBase
    {
        private readonly AppDbContext _db;
        private readonly ILogger<UserController> _logger;

        public UserController(AppDbContext db, ILogger<UserController> logger)
        {
            _db = db;
            _logger = logger;
        }

        // POST: api/user/register
        [HttpPost("register")]
        public async Task<IActionResult> Register([FromBody] UserRegisterDto dto)
        {
            Console.WriteLine($"[Register] HIT -> {dto?.Email}");

            if (string.IsNullOrWhiteSpace(dto?.Email) || string.IsNullOrWhiteSpace(dto?.Password))
                return BadRequest(new { error = "Email y Password son obligatorios" });

            var email = dto.Email.Trim().ToLowerInvariant();

            if (await _db.Users.AnyAsync(u => u.Email == email))
                return BadRequest(new { error = "El email ya está registrado." });

            var passwordHash = BCrypt.Net.BCrypt.HashPassword(dto.Password);

            var user = new User
            {
                Name = dto.Name?.Trim() ?? "",
                Email = email,
                PasswordHash = passwordHash,
                Role = dto.Role,
                IsActive = true
            };

            try
            {
                _db.Users.Add(user);
                var rows = await _db.SaveChangesAsync();
                return CreatedAtAction(nameof(GetById), new { id = user.Id }, new { user.Id, user.Name, user.Email });
            }
            catch (DbUpdateException ex)
            {
                _logger.LogError(ex, "Error guardando usuario");
                return BadRequest(new { error = ex.InnerException?.Message ?? ex.Message });
            }
        }

        // POST: api/user/login
        [HttpPost("login")]
        public async Task<ActionResult<UserResponseDto>> Login([FromBody] UserLoginDto dto)
        {
            var email = dto.Email?.Trim().ToLowerInvariant() ?? "";
            var user = await _db.Users.FirstOrDefaultAsync(u => u.Email == email);
            if (user == null || !BCrypt.Net.BCrypt.Verify(dto.Password, user.PasswordHash))
                return Unauthorized(new { message = "Credenciales inválidas." });

            return Ok(ToResponse(user));
        }

        // GET: api/user/{id}
        [HttpGet("{id:int}")]
        public async Task<ActionResult<UserResponseDto>> GetById([FromRoute] int id)
        {
            var user = await _db.Users.FindAsync(id);
            if (user == null) return NotFound();
            return Ok(ToResponse(user));
        }

        private static UserResponseDto ToResponse(User u) => new()
        {
            Id = u.Id,
            Name = u.Name,
            Email = u.Email,
            Role = u.Role.ToString(),
            IsActive = u.IsActive
        };
    }

    public class UserRegisterDto
    {
        public string Name { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string Password { get; set; } = string.Empty;
        public Role Role { get; set; } = Role.Cliente;
    }

    public class UserLoginDto
    {
        public string Email { get; set; } = string.Empty;
        public string Password { get; set; } = string.Empty;
    }

    public class UserResponseDto
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string Role { get; set; } = "Cliente";
        public bool IsActive { get; set; }
    }
}
