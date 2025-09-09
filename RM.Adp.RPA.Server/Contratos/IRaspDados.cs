using RM.Adp.RPA.Modelos;
using System.Collections.Generic;

namespace RM.Adp.RPA.Contratos
{
  public interface IRaspDados
  {
    void NavigateTo(string url);
    IEnumerable<LinkDosAnos> GetCards(string url);
    IEnumerable<string> GetLinksByTitleContains(string keyword);
    List<TabelaIRRFPagina> ExtractTableHtml(string url);
  }
}
