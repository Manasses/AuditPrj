using RM.Adp.RPA.Contratos;

namespace RM.Adp.RPA.Servicos
{
  public class Regras : IRegras
  {
    public bool TabReverenteAIncidenciaAnual(string tipoIncidencia)
    {
      return tipoIncidencia.ToLower().Contains("incidência anual");
    }
  }
}
