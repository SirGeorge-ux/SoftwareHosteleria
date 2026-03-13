namespace SoftwareHosteleria.Api.Dtos
{
    public record AbrirMesaRequest(
        int NumeroMesa, 
        int Comensales, 
        string Franja, 
        string CodigoComando);
}