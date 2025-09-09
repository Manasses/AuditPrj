using RM.Adp.RPA.Contratos;
using RM.Adp.RPA.Modelos;
using RM.Adp.RPA.Servicos;
using System;
using System.Collections.Generic;

namespace RM.Adp.RPA.IRRF
{
  /// <summary>
  /// IRRFRaspDados
  /// </summary>
  public class IRRFRaspDados
  {
    private readonly IRobotsTxtAnalise _robotsTxtAnalise;
    private readonly IProcessaTabela _processor;
    private readonly IRaspDados _scraper;

    /// <summary>
    /// IRRFRaspDados
    /// </summary>
    /// <param name="robotsTxtAnalise">RobotsTxtAnalise</param>
    /// <param name="processor"></param>
    /// <param name="scraper"></param>
    public IRRFRaspDados(IRobotsTxtAnalise robotsTxtAnalise, IProcessaTabela processor, IRaspDados scraper)
    {
      _robotsTxtAnalise = robotsTxtAnalise;
      _processor = processor;
      _scraper = scraper;
    }
    /// <summary>
    /// Execute
    /// </summary>
    public List<TabelaCalculo> ExecutaRaspagemGovBr()
    {
      VerificaSePodeRaspar();
      string urlBase = "https://www.gov.br/receitafederal/pt-br/assuntos/meu-imposto-de-renda/tabelas";

      List<TabelaCalculo> tabelas = ObtemTabIRRFUrl(urlBase);

      return tabelas;
    }

    private List<TabelaCalculo> ObtemTabIRRFUrl(string urlBase)
    {
      // 1. Obter cards
      var cards = _scraper.GetCards(urlBase);

      // 2. Filtrar os de interesse
      //var filteredCards = cards.Where(c => c.Title.Contains(cardFilter, StringComparison.OrdinalIgnoreCase));
      List<TabelaCalculo> tabelasIRRF = new List<TabelaCalculo>();
      List<TabelaIRRFPagina> tablesDosAnos = new List<TabelaIRRFPagina>();

      foreach (var card in cards)
      {
        // 4. Extrair tabelas
        var tables = _scraper.ExtractTableHtml(card.Link);
        tablesDosAnos.AddRange(tables);
      }

      //StringBuilder sb = new StringBuilder();
      //foreach (var table in tablesDosAnos) { sb.AppendLine(table.Ano+" *-* "+table.Vigencia); }
      //string s = sb.ToString();
      tabelasIRRF = _processor.GetTableParse(tablesDosAnos);

      tabelasIRRF = _processor.RetiraInicioVigenciaDuplicados(tabelasIRRF);

      tabelasIRRF = _processor.AtualizarFimVigencias(tabelasIRRF);

      return tabelasIRRF;

    }

    private void VerificaSePodeRaspar()
    {
      string baseUrl = "https://www.gov.br";
      string pathToCheck = "/receitafederal/pt-br/assuntos/meu-imposto-de-renda/tabelas";

      var task = _robotsTxtAnalise.LoadAsync(baseUrl);
      task.Wait();

      bool allowed = _robotsTxtAnalise.IsPathAllowed("*", pathToCheck);
      if (!allowed)
        throw new Exception(string.Format("Não é permitido raspagem de dados para path: {0} para url: {1}",
                                          pathToCheck, baseUrl));
    }
  }
}
