using MercadoPago.Client.Preference;
using MercadoPago.Resource.Preference;
using Microsoft.AspNetCore.Mvc;

[ApiController]
[Route("api/[controller]")]
public class CheckoutController : ControllerBase
{
    [HttpPost("session")]
    public async Task<IActionResult> CreateSession([FromBody] CheckoutRequest dto)
    {
        if (dto?.Items is null || dto.Items.Count == 0)
            return BadRequest(new { error = "Carrito vacío." });

        // ID de orden propio (para reconciliar pagos)
        var externalRef = dto.Metadata?.TryGetValue("orderId", out var v) == true ? v?.ToString() : Guid.NewGuid().ToString("N");

        var prefReq = new PreferenceRequest
        {
            Items = dto.Items.Select(i => new PreferenceItemRequest
            {
                Title = i.Name,
                Quantity = i.Quantity,
                CurrencyId = dto.Currency ?? "ARS",
                // FRONT envía en centavos → acá lo pasamos a pesos
                UnitPrice = i.UnitPrice / 100m
            }).ToList(),

            // URLs de retorno
            BackUrls = new PreferenceBackUrlsRequest
            {
                Success = dto.SuccessUrl ?? $"{Request.Scheme}://{Request.Host}/checkout/success",
                Failure = dto.CancelUrl  ?? $"{Request.Scheme}://{Request.Host}/checkout/cancel",
                Pending = dto.CancelUrl  ?? $"{Request.Scheme}://{Request.Host}/checkout/cancel"
            },
            AutoReturn = "approved",

            // Opcional: webhook para confirmaciones server-to-server
            NotificationUrl = dto.WebhookUrl, // p.ej. $"{Request.Scheme}://{Request.Host}/api/webhooks/mercadopago"

            // Opcional: muestra en resumen de tarjeta
            StatementDescriptor = "PETSHOP",

            // Para conciliar pagos en tu DB
            ExternalReference = externalRef,

            // (Opcional) forzar aprobación/rechazo inmediato (sin estado "pendiente")
            // BinaryMode = true,

            // (Opcional) límite de cuotas, exclusiones de medios de pago, etc.
            // PaymentMethods = new PreferencePaymentMethodsRequest { Installments = 1 }
        };

        // (Opcional) datos del comprador si los tenés
        if (!string.IsNullOrWhiteSpace(dto.Customer?.Email))
        {
            prefReq.Payer = new PreferencePayerRequest
            {
                Name  = dto.Customer.Name,
                Email = dto.Customer.Email
            };
        }

        var client = new PreferenceClient();
        var pref = await client.CreateAsync(prefReq);

        // En sandbox usá SandboxInitPoint; en prod, InitPoint
        var url = pref.SandboxInitPoint ?? pref.InitPoint;

        return Ok(new { id = pref.Id, url, externalRef });
    }
}

// Tus DTOs (adaptalos a lo que ya tenés)
public class CheckoutRequest
{
    public List<CheckoutItem> Items { get; set; } = new();
    public string? Currency { get; set; } = "ARS";
    public string? SuccessUrl { get; set; }
    public string? CancelUrl { get; set; }
    public string? WebhookUrl { get; set; }
    public CheckoutCustomer? Customer { get; set; }
    public Dictionary<string, object>? Metadata { get; set; }
}

public class CheckoutItem
{
    public string ProductId { get; set; } = default!;
    public string Name { get; set; } = default!;
    public int Quantity { get; set; }
    public int UnitPrice { get; set; } // EN CENTAVOS desde el front
    public string? ImageUrl { get; set; }
}

public class CheckoutCustomer
{
    public string? Name { get; set; }
    public string? Email { get; set; }
    public string? Phone { get; set; }
}
