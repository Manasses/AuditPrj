using OpenQA.Selenium;
using RM.Adp.RPA.Contratos;
using RM.Adp.RPA.Modelos;
using System;
using System.Collections.Generic;
using System.Threading;

namespace RM.Adp.RPA.Servicos
{
  public class RaspDadosSelenium : IRaspDados
  {
    private readonly IWebDriver _driver;
    private readonly IRegras _regras;

    public RaspDadosSelenium(IWebDriver driver, IRegras regras)
    {
      _driver = driver;
      _regras = regras;
    }

    public List<TabelaIRRFPagina> ExtractTableHtml(string url)
    {
      NavigateTo(url);
      var tables = _driver.FindElements(By.TagName("table"));

      var todasAsTabelas = new List<TabelaIRRFPagina>();

      foreach (var table in tables)
      {
        // Verifica se o título anterior contém "Mensal"
        string tituloTabela = ExtraiTituloTabela(table);

        if (_regras.TabReverenteAIncidenciaAnual(tituloTabela))
          break; // não precisa processar as anuais, pois a folha de pagamento só pega as mensais

        // Captura vigência
        string vigencia = ExtraiVigenciaDaTabelaIRRF(table);

        // Captura faixas da tabela
        List<FaixaIRRFPagina> faixas = ExtraiAsFaixas(table);

        string ano = ExtraiAno(url);

        todasAsTabelas.Add(new TabelaIRRFPagina
        {
          Ano = ano,
          Vigencia = vigencia,
          Faixas = faixas
        });

      }

      return todasAsTabelas;

    }

    private static string ExtraiAno(string url)
    {
      string[] partes = url.Split('/');
      string ano = partes[partes.Length - 1]; // Pega o último elemento
      return ano;
    }

    private static List<FaixaIRRFPagina> ExtraiAsFaixas(IWebElement table)
    {
      var rows = table.FindElements(By.TagName("tr"));
      var faixas = new List<FaixaIRRFPagina>();

      foreach (var row in rows)
      {
        var cols = row.FindElements(By.TagName("td"));

        string baseCalculo = cols.Count > 0 ? cols[0].Text.Trim() : string.Empty;
        if (string.IsNullOrEmpty(baseCalculo))
          continue;
        string aliquota = cols.Count > 1 ? cols[1].Text.Trim() : string.Empty;
        string deducao = cols.Count > 2 ? cols[2].Text.Trim() : string.Empty;

        faixas.Add(new FaixaIRRFPagina
        {
          BaseCalculo = baseCalculo,
          Aliquota = aliquota,
          Deducao = deducao
        });

      }

      return faixas;
    }

    private static string ExtraiVigenciaDaTabelaIRRF(IWebElement table)
    {
      string vigencia = "";
      try
      {
        // Pode estar no parágrafo imediatamente anterior
        var vigenciaNode = table.FindElement(By.XPath("preceding-sibling::p[contains(text(), 'De') or contains(text(), 'A partir de')][1]"));
        vigencia = vigenciaNode.Text.Trim();
      }
      catch
      {
        // Se não achou, tenta o próximo
        try
        {
          var vigenciaNode = table.FindElement(By.XPath("following-sibling::p[contains(text(), 'De') or contains(text(), 'A partir de')][1]"));
          vigencia = vigenciaNode.Text.Trim();
        }
        catch { }
      }

      // retira o ponto no final da vigencia com em De janeiro a março de 2011.
      if (vigencia != string.Empty)
        vigencia.Replace(".", "");

      return vigencia;
    }

    private static string ExtraiTituloTabela(IWebElement table)
    {
      string tituloTabela = "";
      try
      {
        var titulo = table.FindElement(By.XPath("preceding-sibling::h2[1]"));
        tituloTabela = titulo.Text;
      }
      catch
      {
        // sem título imediatamente anterior
      }

      return tituloTabela;
    }

    public IEnumerable<LinkDosAnos> GetCards(string url)
    {
      NavigateTo(url);

      var cards = new List<LinkDosAnos>();
      var elements = _driver.FindElements(By.CssSelector(".govbr-card-content"));

      foreach (var card in elements)
      {
        try
        {
          var tituloElement = card.FindElement(By.CssSelector("span.titulo"));
          string titulo = tituloElement.Text;

          //if (titulo.Contains("Tributação") || titulo.Contains("Anos anteriores"))
          if (titulo.Contains("Tributação") )
          {
            string href = card.GetAttribute("href");
            cards.Add(new LinkDosAnos
            {
              Title = titulo,
              Link = href
            });
          }
        }
        catch (NoSuchElementException) { }
        
      }

      return cards;
    }

    public IEnumerable<string> GetLinksByTitleContains(string keyword)
    {
      throw new NotImplementedException();
    }

    public void NavigateTo(string url)
    {
      _driver.Navigate().GoToUrl(url);
      Thread.Sleep(1000);
    }
  }
}
