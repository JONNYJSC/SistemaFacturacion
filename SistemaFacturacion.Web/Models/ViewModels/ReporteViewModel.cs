using Microsoft.AspNetCore.Mvc.Rendering;

namespace SistemaFacturacion.Web.Models.ViewModels
{
    public class ReporteFiltroViewModel
    {
        public DateTime? FechaInicio { get; set; }
        public DateTime? FechaFin { get; set; }
        public int? SucursalId { get; set; }
        public List<SelectListItem> Sucursales { get; set; }
    }

    public class ReporteResultadoViewModel
    {
        public DateTime FechaInicio { get; set; }
        public DateTime FechaFin { get; set; }
        public decimal TotalGeneral { get; set; }
        public int TotalFacturas { get; set; }
        public List<ReporteSucursalViewModel> VentasPorSucursal { get; set; }
    }

    public class ReporteSucursalViewModel
    {
        public string SucursalNombre { get; set; }
        public int TotalFacturas { get; set; }
        public decimal TotalVentas { get; set; }
        public decimal TotalIva { get; set; }
        public decimal PromedioPorFactura { get; set; }
        public List<VentaDiariaViewModel> VentasPorDia { get; set; }
    }

    public class VentaDiariaViewModel
    {
        public DateTime Fecha { get; set; }
        public int CantidadFacturas { get; set; }
        public decimal TotalVentas { get; set; }
    }
}