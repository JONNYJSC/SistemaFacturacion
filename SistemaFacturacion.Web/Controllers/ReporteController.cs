using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using SistemaFacturacion.Web.Data;
using SistemaFacturacion.Web.Models.ViewModels;

namespace SistemaFacturacion.Web.Controllers;

public class ReporteController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly ILogger<ReporteController> _logger;

    public ReporteController(ApplicationDbContext context, ILogger<ReporteController> logger)
    {
        _context = context;
        _logger = logger;
    }

    // GET: Reporte
    public async Task<IActionResult> Index()
    {
        try
        {
            var model = new ReporteFiltroViewModel
            {
                FechaInicio = DateTime.Now.AddMonths(-1),
                FechaFin = DateTime.Now,
                Sucursales = await _context.Sucursales
                    .Where(s => s.Activo)
                    .Select(s => new SelectListItem
                    {
                        Value = s.Id.ToString(),
                        Text = s.Nombre
                    })
                    .ToListAsync()
            };

            model.Sucursales.Insert(0, new SelectListItem
            {
                Value = "",
                Text = "Todas las sucursales"
            });

            return View(model);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al cargar página de reportes");
            TempData["Error"] = "Error al cargar la página";
            return View(new ReporteFiltroViewModel());
        }
    }

    // POST: Reporte/Generar
    [HttpPost]
    public async Task<IActionResult> Generar([FromBody] ReporteFiltroViewModel filtro)
    {
        try
        {
            var fechaInicio = filtro.FechaInicio ?? DateTime.Now.AddMonths(-1);
            var fechaFin = filtro.FechaFin ?? DateTime.Now;

            // Asegurar que fechaFin incluya todo el día
            fechaFin = fechaFin.Date.AddDays(1).AddSeconds(-1);

            var query = _context.Facturas
                .Include(f => f.Sucursal)
                .Where(f => f.FechaEmision >= fechaInicio &&
                           f.FechaEmision <= fechaFin &&
                           f.Estado != "Anulada");

            if (filtro.SucursalId.HasValue && filtro.SucursalId > 0)
            {
                query = query.Where(f => f.SucursalId == filtro.SucursalId);
            }

            var facturas = await query.ToListAsync();

            var ventasPorSucursal = facturas
                .GroupBy(f => f.Sucursal.Nombre)
                .Select(g => new ReporteSucursalViewModel
                {
                    SucursalNombre = g.Key,
                    TotalFacturas = g.Count(),
                    TotalVentas = g.Sum(f => f.Total),
                    TotalIva = g.Sum(f => f.Iva),
                    PromedioPorFactura = g.Average(f => f.Total),
                    VentasPorDia = g.GroupBy(f => f.FechaEmision.Date)
                        .Select(d => new VentaDiariaViewModel
                        {
                            Fecha = d.Key,
                            CantidadFacturas = d.Count(),
                            TotalVentas = d.Sum(f => f.Total)
                        })
                        .OrderBy(d => d.Fecha)
                        .ToList()
                })
                .OrderByDescending(s => s.TotalVentas)
                .ToList();

            var resultado = new ReporteResultadoViewModel
            {
                FechaInicio = fechaInicio,
                FechaFin = fechaFin,
                TotalGeneral = ventasPorSucursal.Sum(s => s.TotalVentas),
                TotalFacturas = ventasPorSucursal.Sum(s => s.TotalFacturas),
                VentasPorSucursal = ventasPorSucursal
            };

            return Ok(resultado);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al generar reporte");
            return BadRequest(new { error = "Error al generar el reporte" });
        }
    }
}