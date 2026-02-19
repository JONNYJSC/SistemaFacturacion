namespace SistemaFacturacion.Web.Models.Entidades
{
    public class Factura
    {
        public int Id { get; set; }
        public string NumeroFactura { get; set; }
        public int ClienteId { get; set; }
        public int SucursalId { get; set; }
        public DateTime FechaEmision { get; set; }
        public decimal Subtotal { get; set; }
        public decimal Iva { get; set; }
        public decimal Total { get; set; }
        public string Estado { get; set; } // Pendiente, Pagada, Anulada

        // Relaciones
        public virtual Cliente Cliente { get; set; }
        public virtual Sucursal Sucursal { get; set; }
        public virtual ICollection<FacturaDetalle> Detalles { get; set; }
    }
}