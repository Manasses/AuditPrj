using RM.Adp.RPA.Modelos;
using System.Collections.Generic;

namespace RM.Adp.RPA.Contratos
{
  public interface IProcessaTabela
  {
    List<TabelaCalculo> GetTableParse(List<TabelaIRRFPagina> tabelas);
    List<TabelaCalculo> AtualizarFimVigencias(List<TabelaCalculo> tabelas);
    List<TabelaCalculo> RetiraInicioVigenciaDuplicados(List<TabelaCalculo> tabelasIRRF);
  }
}
