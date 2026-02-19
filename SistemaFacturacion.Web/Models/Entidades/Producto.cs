namespace SistemaFacturacion.Web.Models.Entidades
{
    public class Producto
    {
        public int Id { get; set; }
        public string Codigo { get; set; }
        public string Nombre { get; set; }
        public string Descripcion { get; set; }
        public decimal PrecioUnitario { get; set; }
        public int StockActual { get; set; }
        public bool Activo { get; set; }
    }
}