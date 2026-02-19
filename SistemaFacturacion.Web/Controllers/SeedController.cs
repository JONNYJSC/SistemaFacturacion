using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SistemaFacturacion.Web.Data;
using SistemaFacturacion.Web.Models.Entidades;

namespace SistemaFacturacion.Web.Controllers;

public class SeedController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly ILogger<SeedController> _logger;

    public SeedController(ApplicationDbContext context, ILogger<SeedController> logger)
    {
        _context = context;
        _logger = logger;
    }

    public async Task<IActionResult> Index()
    {
        try
        {
            // Verificar si ya hay datos
            var hayClientes = await _context.Clientes.AnyAsync();
            var haySucursales = await _context.Sucursales.AnyAsync();
            var hayProductos = await _context.Productos.AnyAsync();

            if (hayClientes || haySucursales || hayProductos)
            {
                ViewBag.Message = "La base de datos ya contiene datos";
                ViewBag.HasData = true;
            }
            else
            {
                ViewBag.HasData = false;
            }

            return View();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al verificar datos existentes");
            TempData["Error"] = "Error al verificar la base de datos";
            return View();
        }
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Inicializar()
    {
        try
        {
            // Verificar si ya hay datos
            if (await _context.Clientes.AnyAsync() ||
                await _context.Sucursales.AnyAsync() ||
                await _context.Productos.AnyAsync())
            {
                TempData["Error"] = "La base de datos ya contiene datos. No se puede inicializar nuevamente.";
                return RedirectToAction(nameof(Index));
            }

            // Agregar clientes
            var clientes = new List<Cliente>
            {
                new Cliente {
                    Nombre = "Juan",
                    Apellido = "Pérez",
                    Documento = "12345678",
                    Email = "juan.perez@email.com",
                    Telefono = "5555-1234",
                    Direccion = "Av. Central #123, Ciudad",
                    Activo = true,
                    FechaRegistro = DateTime.Now
                },
                new Cliente {
                    Nombre = "María",
                    Apellido = "González",
                    Documento = "87654321",
                    Email = "maria.gonzalez@email.com",
                    Telefono = "5555-5678",
                    Direccion = "Calle Norte #456, Ciudad",
                    Activo = true,
                    FechaRegistro = DateTime.Now
                },
                new Cliente {
                    Nombre = "Carlos",
                    Apellido = "López",
                    Documento = "45678912",
                    Email = "carlos.lopez@email.com",
                    Telefono = "5555-9012",
                    Direccion = "Av. Sur #789, Ciudad",
                    Activo = true,
                    FechaRegistro = DateTime.Now
                },
                new Cliente {
                    Nombre = "Ana",
                    Apellido = "Martínez",
                    Documento = "98765432",
                    Email = "ana.martinez@email.com",
                    Telefono = "5555-3456",
                    Direccion = "Calle Este #321, Ciudad",
                    Activo = true,
                    FechaRegistro = DateTime.Now
                }
            };
            await _context.Clientes.AddRangeAsync(clientes);

            // Agregar sucursales
            var sucursales = new List<Sucursal>
            {
                new Sucursal {
                    Nombre = "Sucursal Centro",
                    Direccion = "Av. Central #789, Ciudad",
                    Telefono = "5555-9012",
                    Activo = true
                },
                new Sucursal {
                    Nombre = "Sucursal Norte",
                    Direccion = "Av. Norte #321, Ciudad",
                    Telefono = "5555-3456",
                    Activo = true
                },
                new Sucursal {
                    Nombre = "Sucursal Sur",
                    Direccion = "Av. Sur #654, Ciudad",
                    Telefono = "5555-7890",
                    Activo = true
                }
            };
            await _context.Sucursales.AddRangeAsync(sucursales);

            // Agregar productos
            var productos = new List<Producto>
            {
                new Producto {
                    Codigo = "CAF001",
                    Nombre = "Café Molido Matagalpa 1lb",
                    Descripcion = "Café puro de altura, tueste medio, origen Matagalpa",
                    PrecioUnitario = 120.00m,
                    StockActual = 50,
                    Activo = true
                },
                new Producto {
                    Codigo = "RON001",
                    Nombre = "Ron Flor de Caña 7 Años 750ml",
                    Descripcion = "Ron premium nicaragüense, añejado 7 años",
                    PrecioUnitario = 450.00m,
                    StockActual = 24,
                    Activo = true
                },
                new Producto {
                    Codigo = "ARR001",
                    Nombre = "Arroz Faisán 80/20 5lb",
                    Descripcion = "Arroz blanco de primera calidad",
                    PrecioUnitario = 85.00m,
                    StockActual = 100,
                    Activo = true
                },
                new Producto {
                    Codigo = "FRI001",
                    Nombre = "Frijoles Rojos 5lb",
                    Descripcion = "Frijoles rojos nacionales seleccionados",
                    PrecioUnitario = 110.00m,
                    StockActual = 80,
                    Activo = true
                },
                new Producto {
                    Codigo = "ACE001",
                    Nombre = "Aceite Vegetal El Cocinero 1L",
                    Descripcion = "Aceite vegetal multiuso",
                    PrecioUnitario = 65.00m,
                    StockActual = 40,
                    Activo = true
                },
                new Producto {
                    Codigo = "AZU001",
                    Nombre = "Azúcar Sulfo 2lb",
                    Descripcion = "Azúcar blanca refinada nacional",
                    PrecioUnitario = 28.50m,
                    StockActual = 60,
                    Activo = true
                },
                new Producto {
                    Codigo = "CER001",
                    Nombre = "Cerveza Toña 12 Pack",
                    Descripcion = "Cerveza nacional de Nicaragua",
                    PrecioUnitario = 320.00m,
                    StockActual = 30,
                    Activo = true
                },
                new Producto {
                    Codigo = "LECH01",
                    Nombre = "Leche Eskimo Entera 1L",
                    Descripcion = "Leche entera de vaca, pasteurizada",
                    PrecioUnitario = 35.00m,
                    StockActual = 25,
                    Activo = true
                },
                new Producto {
                    Codigo = "PAN001",
                    Nombre = "Pan de Molde Bimbo Grande",
                    Descripcion = "Pan blanco de molde artesanal",
                    PrecioUnitario = 55.00m,
                    StockActual = 20,
                    Activo = true
                },
                new Producto {
                    Codigo = "QUES01",
                    Nombre = "Queso Seco Tradicional 1lb",
                    Descripcion = "Queso seco artesanal de Chontales",
                    PrecioUnitario = 95.00m,
                    StockActual = 15,
                    Activo = true
                }
            };
            await _context.Productos.AddRangeAsync(productos);

            await _context.SaveChangesAsync();

            TempData["Success"] = "¡Datos de prueba inicializados exitosamente!";
            return RedirectToAction(nameof(Index));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al inicializar datos de prueba");
            TempData["Error"] = $"Error al inicializar datos: {ex.Message}";
            return RedirectToAction(nameof(Index));
        }
    }
}