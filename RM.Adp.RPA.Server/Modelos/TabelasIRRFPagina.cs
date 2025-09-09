using System.Collections.Generic;

namespace RM.Adp.RPA.Modelos
{

  public class FaixaIRRFPagina
  {
    public string BaseCalculo { get; set; }
    public string Aliquota { get; set; }
    public string Deducao { get; set; }
  }

  public class TabelaIRRFPagina
  {
    public string Ano { get; set; }
    public string Vigencia { get; set; }
    public int TabelaIndex { get; set; }
    public List<FaixaIRRFPagina> Faixas { get; set; }

    public TabelaIRRFPagina()
    {
      Faixas = new List<FaixaIRRFPagina>();
    }
  }


}
