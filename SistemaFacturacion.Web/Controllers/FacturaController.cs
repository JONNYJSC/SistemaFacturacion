using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using SistemaFacturacion.Web.Data;
using SistemaFacturacion.Web.Models.Entidades;
using SistemaFacturacion.Web.Models.ViewModels;

namespace SistemaFacturacion.Web.Controllers;

public class FacturaController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly ILogger<FacturaController> _logger;

    public FacturaController(ApplicationDbContext context, ILogger<FacturaController> logger)
    {
        _context = context;
        _logger = logger;
    }

    public async Task<IActionResult> Index()
    {
        try
        {
            _logger.LogInformation("Iniciando carga de listado de facturas");

            var facturas = await _context.Facturas
                .Include(f => f.Cliente)
                .Include(f => f.Sucursal)
                .OrderByDescending(f => f.FechaEmision)
                .ToListAsync();

            _logger.LogInformation($"Se encontraron {facturas.Count} facturas");

            var facturasVM = facturas.Select(f => new FacturaListaViewModel
            {
                Id = f.Id,
                NumeroFactura = f.NumeroFactura ?? "Sin número",
                ClienteNombre = f.Cliente != null
                    ? $"{f.Cliente.Nombre} {f.Cliente.Apellido}"
                    : "Cliente no encontrado",
                SucursalNombre = f.Sucursal?.Nombre ?? "Sucursal no encontrada",
                FechaEmision = f.FechaEmision,
                Subtotal = f.Subtotal,
                Iva = f.Iva,
                Total = f.Total,
                Estado = f.Estado ?? "Pendiente"
            }).ToList();

            if (!facturasVM.Any())
            {
                TempData["Info"] = "No hay facturas registradas. Puede crear una nueva factura.";
            }

            return View(facturasVM);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al obtener listado de facturas");
            TempData["Error"] = $"Error al cargar las facturas: {ex.Message}";
            return View(new List<FacturaListaViewModel>());
        }
    }

    public async Task<IActionResult> Create()
    {
        try
        {
            var viewModel = new FacturaCreacionViewModel
            {
                Clientes = await _context.Clientes
                    .Where(c => c.Activo)
                    .Select(c => new SelectListItem
                    {
                        Value = c.Id.ToString(),
                        Text = $"{c.Nombre} {c.Apellido} - {c.Documento}"
                    })
                    .ToListAsync(),

                Sucursales = await _context.Sucursales
                    .Where(s => s.Activo)
                    .Select(s => new SelectListItem
                    {
                        Value = s.Id.ToString(),
                        Text = s.Nombre
                    })
                    .ToListAsync()
            };

            return View(viewModel);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al cargar formulario de creación");
            TempData["Error"] = "Error al cargar el formulario";
            return RedirectToAction(nameof(Index));
        }
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(FacturaCreacionViewModel model)
    {
        try
        {
            _logger.LogInformation("Iniciando creación de factura");

            if (!ModelState.IsValid)
            {
                var errors = ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage).ToList();
                _logger.LogWarning("Modelo inválido. Errores: {Errors}", string.Join(", ", errors));

                if (Request.Headers["X-Requested-With"] == "XMLHttpRequest")
                {
                    return BadRequest(new { success = false, message = "Datos del formulario inválidos", errors });
                }

                await CargarListasDesplegables(model);
                return View(model);
            }

            if (model.Detalles == null || !model.Detalles.Any())
            {
                _logger.LogWarning("Intento de crear factura sin detalles");
                var message = "Debe agregar al menos un producto a la factura";
                ModelState.AddModelError("", message);

                if (Request.Headers["X-Requested-With"] == "XMLHttpRequest")
                {
                    return BadRequest(new { success = false, message });
                }

                await CargarListasDesplegables(model);
                return View(model);
            }

            _logger.LogInformation($"Procesando factura con {model.Detalles.Count} productos");

            using var transaction = await _context.Database.BeginTransactionAsync();
            try
            {
                var cliente = await _context.Clientes.FindAsync(model.ClienteId);
                if (cliente == null)
                {
                    throw new Exception($"Cliente ID {model.ClienteId} no encontrado");
                }

                var sucursal = await _context.Sucursales.FindAsync(model.SucursalId);
                if (sucursal == null)
                {
                    throw new Exception($"Sucursal ID {model.SucursalId} no encontrada");
                }

                var numeroFactura = await GenerarNumeroFactura(model.SucursalId);
                _logger.LogInformation($"Número de factura generado: {numeroFactura}");

                var factura = new Factura
                {
                    NumeroFactura = numeroFactura,
                    ClienteId = model.ClienteId,
                    SucursalId = model.SucursalId,
                    FechaEmision = DateTime.Now,
                    Estado = "Pendiente",
                    Detalles = new List<FacturaDetalle>()
                };

                decimal subtotal = 0;
                decimal iva = 0;

                foreach (var detalle in model.Detalles)
                {
                    var producto = await _context.Productos.FindAsync(detalle.ProductoId);
                    if (producto == null)
                    {
                        throw new Exception($"Producto ID {detalle.ProductoId} no encontrado");
                    }

                    if (producto.StockActual < detalle.Cantidad)
                    {
                        throw new Exception($"Stock insuficiente para {producto.Nombre}. Disponible: {producto.StockActual}");
                    }

                    var detalleSubtotal = detalle.Cantidad * producto.PrecioUnitario;
                    var detalleIva = detalleSubtotal * 0.15m;

                    factura.Detalles.Add(new FacturaDetalle
                    {
                        ProductoId = detalle.ProductoId,
                        Cantidad = detalle.Cantidad,
                        PrecioUnitario = producto.PrecioUnitario,
                        Subtotal = detalleSubtotal,
                        Iva = detalleIva,
                        Total = detalleSubtotal + detalleIva
                    });

                    subtotal += detalleSubtotal;
                    iva += detalleIva;

                    producto.StockActual -= detalle.Cantidad;
                    _context.Productos.Update(producto);
                }

                factura.Subtotal = subtotal;
                factura.Iva = iva;
                factura.Total = subtotal + iva;

                _context.Facturas.Add(factura);
                await _context.SaveChangesAsync();
                await transaction.CommitAsync();

                _logger.LogInformation($"Factura {numeroFactura} creada exitosamente con ID: {factura.Id}");

                if (Request.Headers["X-Requested-With"] == "XMLHttpRequest")
                {
                    return Ok(new { success = true, message = "Factura creada exitosamente", id = factura.Id, redirectUrl = Url.Action("Details", new { id = factura.Id }) });
                }

                TempData["Success"] = $"Factura {numeroFactura} creada exitosamente";
                return RedirectToAction(nameof(Details), new { id = factura.Id });
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();
                var fullMessage = ex.InnerException != null ? $"{ex.Message} -> {ex.InnerException.Message}" : ex.Message;
                _logger.LogError(ex, "Error en transacción al crear factura: {Message}", fullMessage);

                if (Request.Headers["X-Requested-With"] == "XMLHttpRequest")
                {
                    return BadRequest(new { success = false, message = "Error en base de datos", detail = fullMessage });
                }

                ModelState.AddModelError("", $"Error al crear la factura: {fullMessage}");
                await CargarListasDesplegables(model);
                return View(model);
            }
        }
        catch (Exception ex)
        {
            var fullMessage = ex.InnerException != null ? $"{ex.Message} -> {ex.InnerException.Message}" : ex.Message;
            _logger.LogError(ex, "Error general al crear factura: {Message}", fullMessage);

            if (Request.Headers["X-Requested-With"] == "XMLHttpRequest")
            {
                return BadRequest(new { success = false, message = "Error interno", detail = fullMessage });
            }

            TempData["Error"] = $"Error al procesar la solicitud: {fullMessage}";
            return RedirectToAction(nameof(Index));
        }
    }

    public async Task<IActionResult> Details(int id)
    {
        try
        {
            var factura = await _context.Facturas
                .Include(f => f.Cliente)
                .Include(f => f.Sucursal)
                .Include(f => f.Detalles)
                    .ThenInclude(d => d.Producto)
                .FirstOrDefaultAsync(f => f.Id == id);

            if (factura == null)
            {
                return NotFound();
            }

            return View(factura);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al obtener detalles de factura {Id}", id);
            TempData["Error"] = "Error al cargar los detalles";
            return RedirectToAction(nameof(Index));
        }
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Anular(int id)
    {
        try
        {
            _logger.LogInformation("Iniciando anulación de factura {Id}", id);

            var factura = await _context.Facturas
                .Include(f => f.Detalles)
                .FirstOrDefaultAsync(f => f.Id == id);

            if (factura == null)
            {
                var msg = "Factura no encontrada";
                _logger.LogWarning(msg);
                if (Request.Headers["X-Requested-With"] == "XMLHttpRequest")
                    return BadRequest(new { success = false, message = msg });
                
                return Json(new { success = false, message = msg });
            }

            if (factura.Estado != "Pendiente")
            {
                var msg = "Solo se pueden anular facturas pendientes";
                _logger.LogWarning(msg);
                if (Request.Headers["X-Requested-With"] == "XMLHttpRequest")
                    return BadRequest(new { success = false, message = msg });

                return Json(new { success = false, message = msg });
            }

            using var transaction = await _context.Database.BeginTransactionAsync();
            try
            {
                foreach (var detalle in factura.Detalles)
                {
                    var producto = await _context.Productos.FindAsync(detalle.ProductoId);
                    if (producto != null)
                    {
                        producto.StockActual += detalle.Cantidad;
                        _context.Productos.Update(producto);
                    }
                }

                factura.Estado = "Anulada";
                await _context.SaveChangesAsync();
                await transaction.CommitAsync();

                _logger.LogInformation("Factura {Id} anulada exitosamente", id);
                return Json(new { success = true, message = "Factura anulada exitosamente" });
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();
                var fullMessage = ex.InnerException != null ? $"{ex.Message} -> {ex.InnerException.Message}" : ex.Message;
                _logger.LogError(ex, "Error al anular factura {Id}: {Message}", id, fullMessage);
                
                if (Request.Headers["X-Requested-With"] == "XMLHttpRequest")
                    return BadRequest(new { success = false, message = "Error en base de datos", detail = fullMessage });

                return Json(new { success = false, message = "Error al anular la factura", detail = fullMessage });
            }
        }
        catch (Exception ex)
        {
            var fullMessage = ex.InnerException != null ? $"{ex.Message} -> {ex.InnerException.Message}" : ex.Message;
            _logger.LogError(ex, "Error al procesar solicitud de anulación {Id}: {Message}", id, fullMessage);
            
            if (Request.Headers["X-Requested-With"] == "XMLHttpRequest")
                return BadRequest(new { success = false, message = "Error interno", detail = fullMessage });

            return Json(new { success = false, message = "Error al procesar la solicitud", detail = fullMessage });
        }
    }

    [HttpGet]
    public async Task<IActionResult> BuscarProductos(string term)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(term) || term.Length < 2)
            {
                return Json(new List<object>());
            }

            var productos = await _context.Productos
                .Where(p => p.Activo && p.StockActual > 0)
                .Where(p => p.Nombre.Contains(term) || p.Codigo.Contains(term))
                .Select(p => new
                {
                    p.Id,
                    p.Codigo,
                    p.Nombre,
                    p.PrecioUnitario,
                    p.StockActual
                })
                .Take(10)
                .ToListAsync();

            return Json(productos);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al buscar productos con término {Term}", term);
            return Json(new List<object>());
        }
    }

    [HttpGet]
    public async Task<IActionResult> ObtenerProducto(int id)
    {
        try
        {
            var producto = await _context.Productos
                .Where(p => p.Activo && p.StockActual > 0)
                .Select(p => new
                {
                    p.Id,
                    p.Codigo,
                    p.Nombre,
                    p.PrecioUnitario,
                    p.StockActual
                })
                .FirstOrDefaultAsync(p => p.Id == id);

            if (producto == null)
            {
                return NotFound();
            }

            return Json(producto);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al obtener producto {Id}", id);
            return Json(new { error = "Error al obtener el producto" });
        }
    }

    private async Task<string> GenerarNumeroFactura(int sucursalId)
    {
        var fecha = DateTime.Now;
        var año = fecha.Year;
        var mes = fecha.Month.ToString("D2");

        var ultimaFactura = await _context.Facturas
            .Where(f => f.SucursalId == sucursalId &&
                       f.FechaEmision.Year == año &&
                       f.FechaEmision.Month == fecha.Month)
            .OrderByDescending(f => f.NumeroFactura)
            .FirstOrDefaultAsync();

        int correlativo = 1;
        if (ultimaFactura != null)
        {
            var partes = ultimaFactura.NumeroFactura.Split('-');
            if (partes.Length > 0)
            {
                var ultimoNumero = partes.Last();
                if (int.TryParse(ultimoNumero, out int num))
                {
                    correlativo = num + 1;
                }
            }
        }

        return $"F{sucursalId:D2}-{año}{mes}-{correlativo:D6}";
    }

    private async Task CargarListasDesplegables(FacturaCreacionViewModel model)
    {
        model.Clientes = await _context.Clientes
            .Where(c => c.Activo)
            .Select(c => new SelectListItem
            {
                Value = c.Id.ToString(),
                Text = $"{c.Nombre} {c.Apellido} - {c.Documento}"
            })
            .ToListAsync();

        model.Sucursales = await _context.Sucursales
            .Where(s => s.Activo)
            .Select(s => new SelectListItem
            {
                Value = s.Id.ToString(),
                Text = s.Nombre
            })
            .ToListAsync();
    }
}