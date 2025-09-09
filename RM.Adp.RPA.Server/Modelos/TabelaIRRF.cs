using System;
using System.Collections.Generic;

namespace RM.Adp.RPA.Modelos
{
  /// <summary>
  /// TabelaIRRF
  /// </summary>
  public class TabelaCalculo
  {
    /// <summary>
    /// InicioDaVigencia
    /// </summary>
    public DateTime InicioDaVigencia { get; set; }
    /// <summary>
    /// FimDaVigencia
    /// </summary>
    public DateTime? FimDaVigencia { get; set; }
    /// <summary>
    /// Faixas
    /// </summary>
    public List<FaixaCalculo> Faixas { get; set; }

    /// <summary>
    /// TabelaIRRF
    /// </summary>
    public TabelaCalculo()
    {
      Faixas = new List<FaixaCalculo>();
    }
  }
}
