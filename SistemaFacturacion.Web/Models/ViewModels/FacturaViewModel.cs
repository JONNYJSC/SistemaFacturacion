using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace SistemaFacturacion.Web.Models.ViewModels
{
    public class FacturaListaViewModel
    {
        public int Id { get; set; }
        public string? NumeroFactura { get; set; }
        public string? ClienteNombre { get; set; }
        public string? SucursalNombre { get; set; }
        public DateTime FechaEmision { get; set; }
        public decimal Subtotal { get; set; }
        public decimal Iva { get; set; }
        public decimal Total { get; set; }
        public string? Estado { get; set; }
    }

    public class FacturaCreacionViewModel
    {
        [Required(ErrorMessage = "El cliente es requerido")]
        [Display(Name = "Cliente")]
        public int ClienteId { get; set; }

        [Required(ErrorMessage = "La sucursal es requerida")]
        [Display(Name = "Sucursal")]
        public int SucursalId { get; set; }

        public List<DetalleFacturaViewModel> Detalles { get; set; } = new();

        public List<SelectListItem>? Clientes { get; set; }
        public List<SelectListItem>? Sucursales { get; set; }
    }

    public class DetalleFacturaViewModel
    {
        public int ProductoId { get; set; }
        public string? ProductoNombre { get; set; }
        public int Cantidad { get; set; }
        public decimal PrecioUnitario { get; set; }
        public decimal Subtotal => Cantidad * PrecioUnitario;
        public decimal Iva => Subtotal * 0.19m;
        public decimal Total => Subtotal + Iva;
    }
}