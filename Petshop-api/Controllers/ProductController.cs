using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Petshop_api.Data;
using Petshop_api.Entity;

namespace Petshop_api.Controllers
{
    [Route("api/products")]
    [ApiController]
    public class ProductsController : ControllerBase
    {
        private readonly AppDbContext _context;
        private readonly IWebHostEnvironment _env;

        public ProductsController(AppDbContext context, IWebHostEnvironment env)
        {
            _context = context;
            _env = env;
        }

        // GET: api/products (paginado + filtros)
        [HttpGet]
        public async Task<ActionResult<object>> GetProducts(
            [FromQuery] int page = 1,
            [FromQuery] int pageSize = 10,
            [FromQuery] string? searchTerm = null,
            [FromQuery] int? categoryId = null,
            [FromQuery] decimal? minPrice = null,
            [FromQuery] decimal? maxPrice = null)
        {
            page = page < 1 ? 1 : page;
            pageSize = Math.Clamp(pageSize, 1, 100);

            var query = _context.Products.AsNoTracking().AsQueryable();

            // Filtros
            if (!string.IsNullOrWhiteSpace(searchTerm))
            {
                var term = $"%{searchTerm}%";
                query = query.Where(p =>
                    EF.Functions.Like(p.Name, term) ||
                    EF.Functions.Like(p.Description ?? string.Empty, term));
            }

            if (categoryId.HasValue)
                query = query.Where(p => p.CategoryId == categoryId.Value);

            if (minPrice.HasValue)
                query = query.Where(p => p.Price >= (int)minPrice.Value);

            if (maxPrice.HasValue)
                query = query.Where(p => p.Price <= (int)maxPrice.Value);

            var totalCount = await query.CountAsync();

            var products = await query
                .OrderBy(p => p.Name)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .Select(p => new
                {
                    p.Id,
                    p.Name,
                    p.Description,
                    p.Price,
                    p.StockQuantity,
                    p.CategoryId,
                    CategoryName = _context.Categories
                        .Where(c => c.Id == p.CategoryId)
                        .Select(c => c.Name)
                        .FirstOrDefault(),
                    p.ImageUrl
                })
                .ToListAsync();

            return Ok(new
            {
                Items = products,
                TotalCount = totalCount,
                Page = page,
                PageSize = pageSize,
                TotalPages = (int)Math.Ceiling((double)totalCount / pageSize)
            });
        }

        // ✅ NUEVO: destacados/aleatorios
        // GET: api/products/featured?take=6&onlyInStock=true
        [HttpGet("featured")]
        public async Task<ActionResult<IEnumerable<object>>> GetFeatured(
            [FromQuery] int take = 6,
            [FromQuery] bool onlyInStock = true)
        {
            take = Math.Clamp(take, 1, 24);

            var q = _context.Products.AsNoTracking().AsQueryable();

            if (onlyInStock)
                q = q.Where(p => p.StockQuantity > 0);

            // SQL Server: ORDER BY NEWID()  (EF: OrderBy(Guid.NewGuid()))
            var products = await q
                .OrderBy(p => Guid.NewGuid())
                .Take(take)
                .Select(p => new
                {
                    p.Id,
                    p.Name,
                    p.Description,
                    p.Price,
                    p.StockQuantity,
                    p.CategoryId,
                    CategoryName = _context.Categories
                        .Where(c => c.Id == p.CategoryId)
                        .Select(c => c.Name)
                        .FirstOrDefault(),
                    p.ImageUrl
                })
                .ToListAsync();

            return Ok(products);
        }

        // GET: api/products/{id}
        [HttpGet("{id:guid}")]
        public async Task<ActionResult<object>> GetProduct(Guid id)
        {
            var product = await _context.Products.AsNoTracking()
                .Where(p => p.Id == id)
                .Select(p => new
                {
                    p.Id,
                    p.Name,
                    p.Description,
                    p.Price,
                    p.StockQuantity,
                    p.CategoryId,
                    CategoryName = _context.Categories
                        .Where(c => c.Id == p.CategoryId)
                        .Select(c => c.Name)
                        .FirstOrDefault(),
                    p.ImageUrl
                })
                .FirstOrDefaultAsync();

            if (product is null)
                return NotFound();

            return Ok(product);
        }

        // GET: api/products/category/{categoryId}
        [HttpGet("category/{categoryId:int}")]
        public async Task<ActionResult<IEnumerable<object>>> GetProductsByCategory(int categoryId)
        {
            var products = await _context.Products.AsNoTracking()
                .Where(p => p.CategoryId == categoryId)
                .Select(p => new
                {
                    p.Id,
                    p.Name,
                    p.Description,
                    p.Price,
                    p.StockQuantity,
                    p.CategoryId,
                    CategoryName = _context.Categories
                        .Where(c => c.Id == p.CategoryId)
                        .Select(c => c.Name)
                        .FirstOrDefault(),
                    p.ImageUrl
                })
                .ToListAsync();

            return Ok(products);
        }

        // POST: api/products
        [HttpPost]
        public async Task<ActionResult<Product>> PostProduct(ProductCreateDto productDto)
        {
            var categoryExists = await _context.Categories
                .AnyAsync(c => c.Id == productDto.CategoryId);

            if (!categoryExists)
                return BadRequest("La categoría especificada no existe.");

            var product = new Product
            {
                Name = productDto.Name,
                Description = productDto.Description,
                Price = productDto.Price,
                StockQuantity = productDto.StockQuantity,
                CategoryId = productDto.CategoryId
            };

            _context.Products.Add(product);
            await _context.SaveChangesAsync();

            return CreatedAtAction(nameof(GetProduct), new { id = product.Id }, product);
        }

        // POST: api/products/form  (multipart/form-data con archivo opcional)
        [HttpPost("form")]
        [Consumes("multipart/form-data")]
        public async Task<ActionResult<Product>> PostProductForm([FromForm] ProductCreateForm form)
        {
            var categoryExists = await _context.Categories
                .AnyAsync(c => c.Id == form.CategoryId);
            if (!categoryExists)
                return BadRequest("La categoría especificada no existe.");

            string? imageUrl = null;

            if (form.ImageFile is { Length: > 0 })
            {
                var allowed = new[] { ".jpg", ".jpeg", ".png", ".webp" };
                var ext = Path.GetExtension(form.ImageFile.FileName).ToLowerInvariant();
                if (!allowed.Contains(ext))
                    return BadRequest("Formato no permitido. Use JPG, PNG o WEBP.");

                var webRoot = _env.WebRootPath ?? Path.Combine(Directory.GetCurrentDirectory(), "wwwroot");
                var uploads = Path.Combine(webRoot, "images", "products");
                Directory.CreateDirectory(uploads);

                var fileName = $"{Guid.NewGuid()}{ext}";
                var fullPath = Path.Combine(uploads, fileName);

                using (var stream = System.IO.File.Create(fullPath))
                {
                    await form.ImageFile.CopyToAsync(stream);
                }

                imageUrl = $"/images/products/{fileName}";
            }

            var product = new Product
            {
                Id = Guid.NewGuid(),
                Name = form.Name,
                Description = form.Description,
                Price = form.Price,
                StockQuantity = form.StockQuantity,
                CategoryId = form.CategoryId,
                ImageUrl = imageUrl
            };

            _context.Products.Add(product);
            await _context.SaveChangesAsync();

            return CreatedAtAction(nameof(GetProduct), new { id = product.Id }, product);
        }

        // PUT: api/products/{id}
        [HttpPut("{id:guid}")]
        public async Task<IActionResult> PutProduct(Guid id, ProductUpdateDto productDto)
        {
            var product = await _context.Products.FindAsync(id);
            if (product is null)
                return NotFound();

            if (productDto.CategoryId != product.CategoryId)
            {
                var categoryExists = await _context.Categories
                    .AnyAsync(c => c.Id == productDto.CategoryId);
                if (!categoryExists)
                    return BadRequest("La categoría especificada no existe.");
            }

            product.Name = productDto.Name;
            product.Description = productDto.Description;
            product.Price = productDto.Price;
            product.StockQuantity = productDto.StockQuantity;
            product.CategoryId = productDto.CategoryId;

            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateConcurrencyException)
            {
                if (!ProductExists(id)) return NotFound();
                throw;
            }

            return NoContent();
        }

        // DELETE: api/products/{id}
        [HttpDelete("{id:guid}")]
        public async Task<IActionResult> DeleteProduct(Guid id)
        {
            var product = await _context.Products.FindAsync(id);
            if (product is null)
                return NotFound();

            _context.Products.Remove(product);
            await _context.SaveChangesAsync();

            return NoContent();
        }

        // POST /api/products/{id}/image
        [HttpPost("{id:guid}/image")]
        [Consumes("multipart/form-data")]
        public async Task<IActionResult> UploadImage([FromRoute] Guid id, [FromForm] UploadProductImageRequest form)
        {
            var product = await _context.Products.FirstOrDefaultAsync(p => p.Id == id);
            if (product is null)
                return NotFound("Producto no encontrado.");

            if (form.File is null || form.File.Length == 0)
                return BadRequest("No se recibió un archivo.");

            var allowed = new[] { ".jpg", ".jpeg", ".png", ".webp" };
            var ext = Path.GetExtension(form.File.FileName).ToLowerInvariant();
            if (!allowed.Contains(ext))
                return BadRequest("Formato no permitido. Use JPG, PNG o WEBP.");

            var webRoot = _env.WebRootPath ?? Path.Combine(Directory.GetCurrentDirectory(), "wwwroot");
            var uploads = Path.Combine(webRoot, "images", "products");
            Directory.CreateDirectory(uploads);

            var fileName = $"{id}{ext}";
            var fullPath = Path.Combine(uploads, fileName);

            using (var stream = new FileStream(fullPath, FileMode.Create))
            {
                await form.File.CopyToAsync(stream);
            }

            var publicUrl = $"/images/products/{fileName}";
            product.ImageUrl = publicUrl;
            await _context.SaveChangesAsync();

            return Ok(new { message = "Imagen subida", imageUrl = publicUrl });
        }

        private bool ProductExists(Guid id) =>
            _context.Products.Any(e => e.Id == id);
    }

    // ===== DTOs =====
    public class ProductCreateDto
    {
        public string Name { get; set; } = string.Empty;
        public string? Description { get; set; }
        public int Price { get; set; }
        public int StockQuantity { get; set; }
        public int CategoryId { get; set; }
    }

    public class ProductUpdateDto
    {
        public string Name { get; set; } = string.Empty;
        public string? Description { get; set; }
        public int Price { get; set; }
        public int StockQuantity { get; set; }
        public int CategoryId { get; set; }
        public string? ImageUrl { get; set; }
    }

    // ====== DTO para multipart/form-data ======
    public class UploadProductImageRequest
    {
        [Required]
        public IFormFile File { get; set; } = default!;
    }

    public class ProductCreateForm
    {
        [Required]
        public string Name { get; set; } = default!;
        public string? Description { get; set; }
        [Required]
        public int Price { get; set; }
        [Required]
        public int StockQuantity { get; set; }
        [Required]
        public int CategoryId { get; set; }
        public IFormFile? ImageFile { get; set; }
    }
}
