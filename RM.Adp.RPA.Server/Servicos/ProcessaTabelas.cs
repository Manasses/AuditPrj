using RM.Adp.RPA.Contratos;
using RM.Adp.RPA.Modelos;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

namespace RM.Adp.RPA.Servicos
{
  public class ProcessaTabelas : IProcessaTabela
  {
    private static readonly CultureInfo PtBr = new CultureInfo("pt-BR");

    public List<TabelaCalculo> GetTableParse(List<TabelaIRRFPagina> tabelas)
    {
      List<TabelaCalculo> tabelaIRRF = new List<TabelaCalculo>();

      foreach (var tabela in tabelas)
      {
        DateTime inicio;
        DateTime? fim;
        ParseDefinirVigencia(tabela.Vigencia, out inicio, out fim, tabela.Ano);
        List<FaixaCalculo> faixasIRRF = new List<FaixaCalculo>();

        foreach (var faixa in tabela.Faixas)
        {
          decimal aliquotaD = 0;
          decimal deducaoD = 0;
          decimal inicioDaFaixa = 0;
          decimal fimDaFaixa = 0;

          ParseBaseCalculo(faixa.BaseCalculo, ref inicioDaFaixa, ref fimDaFaixa);

          aliquotaD = ConverterStringMonetariaParaDecimal(faixa.Aliquota);
          deducaoD = ConverterStringMonetariaParaDecimal(faixa.Deducao);

          faixasIRRF.Add(new FaixaCalculo
          {
            BaseCalculoInicio = inicioDaFaixa,
            BaseCalculoFim = fimDaFaixa,
            Aliquota = aliquotaD,
            Deducao = deducaoD
          });

        }

        tabelaIRRF.Add(new TabelaCalculo
        {
          InicioDaVigencia = inicio,
          FimDaVigencia = fim.Value,
          Faixas = faixasIRRF
        });


      }

      return tabelaIRRF;
    }

    public void ParseDefinirVigencia(string vigencia, out DateTime inicio, out DateTime? fim, string ano)
    {
      {
        inicio = DateTime.MinValue;
        fim = DateTime.MaxValue;

        if (string.IsNullOrWhiteSpace(vigencia))
        {
          ParseDefinirVigenciaDoAno(out inicio, out fim, ano);
          return;
        }

        vigencia = vigencia.Trim();

        // Caso: "A partir de fevereiro de 2024"
        if (vigencia.StartsWith("A partir de", StringComparison.OrdinalIgnoreCase))
        {
          var partes = vigencia.Replace("A partir de", "").Trim();
          string data = "01 de " + char.ToUpper(partes[0]) + partes.Substring(1).TrimEnd('.');
          inicio = DateTime.ParseExact(data, "dd 'de' MMMM 'de' yyyy", PtBr);
          return;
        }

        ParseDefinirVigenciaDe_a(vigencia, out inicio, out fim);

      }

    }


    public void ParseDefinirVigenciaDe_a(string vigencia, out DateTime inicio, out DateTime? fim)
    {
      inicio = DateTime.MinValue;
      fim = DateTime.MinValue;

      if (string.IsNullOrWhiteSpace(vigencia))
        return;

      var s = vigencia.Trim().TrimEnd('.', ' ').Replace("  ", " ");

      // 1) De <mês> de <ano> a <mês> de <ano>
      var m = Regex.Match(s,
          @"^De\s+(?<mes1>[A-Za-zÀ-ÿ]+)\s+de\s+(?<ano1>\d{4})\s+a\s+(?<mes2>[A-Za-zÀ-ÿ]+)\s+de\s+(?<ano2>\d{4})$",
          RegexOptions.IgnoreCase);
      if (m.Success)
      {
        int mes1 = MonthToNumber(m.Groups["mes1"].Value);
        int ano1 = int.Parse(m.Groups["ano1"].Value);
        int mes2 = MonthToNumber(m.Groups["mes2"].Value);
        int ano2 = int.Parse(m.Groups["ano2"].Value);

        inicio = new DateTime(ano1, mes1, 1);
        fim = new DateTime(ano2, mes2, DateTime.DaysInMonth(ano2, mes2));
        return;
      }

      // 2) De <mês> a <mês> de <ano>  (ex.: De janeiro a abril de 2023.)
      m = Regex.Match(s,
          @"^De\s+(?<mes1>[A-Za-zÀ-ÿ]+)\s+a\s+(?<mes2>[A-Za-zÀ-ÿ]+)\s+de\s+(?<ano2>\d{4})$",
          RegexOptions.IgnoreCase);
      if (m.Success)
      {
        int mes1 = MonthToNumber(m.Groups["mes1"].Value);
        int mes2 = MonthToNumber(m.Groups["mes2"].Value);
        int ano2 = int.Parse(m.Groups["ano2"].Value);

        // Se o intervalo “vira o ano” (ex.: De novembro a fevereiro de 2024),
        // assume que o início é no ano anterior.
        int ano1 = mes1 > mes2 ? ano2 - 1 : ano2;

        inicio = new DateTime(ano1, mes1, 1);
        fim = new DateTime(ano2, mes2, DateTime.DaysInMonth(ano2, mes2));
        return;
      }

      // 3) De <ano> a <mês> de <ano>
      m = Regex.Match(s,
          @"^De\s+(?<ano1>\d{4})\s+a\s+(?<mes2>[A-Za-zÀ-ÿ]+)\s+de\s+(?<ano2>\d{4})$",
          RegexOptions.IgnoreCase);
      if (m.Success)
      {
        int ano1 = int.Parse(m.Groups["ano1"].Value);
        int mes2 = MonthToNumber(m.Groups["mes2"].Value);
        int ano2 = int.Parse(m.Groups["ano2"].Value);

        inicio = new DateTime(ano1, 1, 1);
        fim = new DateTime(ano2, mes2, DateTime.DaysInMonth(ano2, mes2));
        return;
      }

      // 4) De <mês> de <ano> a <ano>
      m = Regex.Match(s,
          @"^De\s+(?<mes1>[A-Za-zÀ-ÿ]+)\s+de\s+(?<ano1>\d{4})\s+a\s+(?<ano2>\d{4})$",
          RegexOptions.IgnoreCase);
      if (m.Success)
      {
        int mes1 = MonthToNumber(m.Groups["mes1"].Value);
        int ano1 = int.Parse(m.Groups["ano1"].Value);
        int ano2 = int.Parse(m.Groups["ano2"].Value);

        inicio = new DateTime(ano1, mes1, 1);
        fim = new DateTime(ano2, 12, 31);
        return;
      }

      // 5) De <ano> a <ano>
      m = Regex.Match(s,
          @"^De\s+(?<ano1>\d{4})\s+a\s+(?<ano2>\d{4})$",
          RegexOptions.IgnoreCase);
      if (m.Success)
      {
        int ano1 = int.Parse(m.Groups["ano1"].Value);
        int ano2 = int.Parse(m.Groups["ano2"].Value);

        inicio = new DateTime(ano1, 1, 1);
        fim = new DateTime(ano2, 12, 31);
        return;
      }

      return;
    }

    private static int MonthToNumber(string monthName)
    {
      if (string.IsNullOrWhiteSpace(monthName))
        throw new ArgumentException("Mês inválido.", nameof(monthName));

      var key = RemoveDiacritics(monthName).ToLowerInvariant().Trim();

      switch (key)
      {
        case "janeiro": return 1;
        case "fevereiro": return 2;
        case "marco": return 3;   // "março"
        case "março": return 3;   // por segurança
        case "abril": return 4;
        case "maio": return 5;
        case "junho": return 6;
        case "julho": return 7;
        case "agosto": return 8;
        case "setembro": return 9;
        case "outubro": return 10;
        case "novembro": return 11;
        case "dezembro": return 12;
        default:
          throw new ArgumentException("Nome de mês desconhecido: " + monthName);
      }
    }

    private static string RemoveDiacritics(string text)
    {
      var normalized = text.Normalize(NormalizationForm.FormD);
      var sb = new StringBuilder(normalized.Length);
      for (int i = 0; i < normalized.Length; i++)
      {
        var c = normalized[i];
        var uc = CharUnicodeInfo.GetUnicodeCategory(c);
        if (uc != UnicodeCategory.NonSpacingMark)
          sb.Append(c);
      }
      return sb.ToString().Normalize(NormalizationForm.FormC);
    }

    public void ParseDefinirVigenciaDoAno(out DateTime inicio, out DateTime? fim, string ano)
    {
      inicio = DateTime.MinValue;
      fim = DateTime.MaxValue;

      var regex = new Regex(@"([0-9]+)");
      var matches = regex.Matches(ano);
      if (matches.Count <= 0)
        return;

      int anoVigencia = int.Parse(matches[0].Value);

      inicio = new DateTime(anoVigencia, 1, 1);
      fim = new DateTime(anoVigencia, 12, 31);

    }

    public List<TabelaCalculo> AtualizarFimVigencias(List<TabelaCalculo> tabelas)
    {
      if (tabelas == null || tabelas.Count == 0)
        return tabelas;

      // Ordena do maior início para o menor
      var ordenada = tabelas
          .OrderByDescending(t => t.InicioDaVigencia)
          .ToList();

      for (int i = 0; i < ordenada.Count - 1; i++)
      {
        var atual = ordenada[i];
        var proxima = ordenada[i + 1];

        // fim da atual = início da próxima - 1 dia
        proxima.FimDaVigencia = atual.InicioDaVigencia.AddDays(-1);
      }

      // O último da lista mantém o FimVigencia como está (ou null se não definido)
      return ordenada;
    }

    private void ParseBaseCalculo(string baseCalculo, ref decimal inicioDaFaixa, ref decimal fimDaFaixa)
    {
      inicioDaFaixa = 0;
      fimDaFaixa = 0;

      // Esta regex captura todas as sequências de dígitos, pontos e vírgulas.
      var regex = new Regex(@"([0-9,.]+)");
      var matches = regex.Matches(baseCalculo);

      // Usa um array para armazenar os valores convertidos.
      decimal[] valores = new decimal[matches.Count];

      if (matches.Count > 0)
      {
        for (int i = 0; i < matches.Count; i++)
          valores[i] = ConverterStringMonetariaParaDecimal(matches[i].Value);
        // Determina os valores de início e fim da faixa com base na quantidade de correspondências.
        if (valores.Length == 1)
        {
          if (baseCalculo.ToLower(CultureInfo.InvariantCulture).Contains("acima de"))
            fimDaFaixa = 99999999.00M;
          else
            fimDaFaixa = valores[0];
        }
        else if (valores.Length >= 2)
        {
          inicioDaFaixa = valores[0];
          fimDaFaixa = valores[1];
        }
      }

    }

    private decimal ConverterStringMonetariaParaDecimal(string valorMonetario)
    {
      // 1. Remove os pontos que servem como separadores de milhar.
      // 2. Substitui a vírgula (separador decimal) por um ponto.
      // 3. Usa CultureInfo.InvariantCulture para um parse seguro e genérico.
      string valorLimpo = valorMonetario.Replace("R$", "").Replace("%", "").Replace("-", "").Replace(".", "").Replace(',', '.').Trim();

      if(string.IsNullOrWhiteSpace(valorLimpo)) { return 0; }

      if (decimal.TryParse(valorLimpo, NumberStyles.Any, CultureInfo.InvariantCulture, out decimal resultado))
        return resultado;

      throw new FormatException($"Não foi possível converter '{valorMonetario}' para decimal.");
    }

    public List<TabelaCalculo> RetiraInicioVigenciaDuplicados(List<TabelaCalculo> tabelasIRRF)
    {
      var listaSemDuplicatas = tabelasIRRF
                  .GroupBy(x => x.InicioDaVigencia) // Agrupa os objetos pela data de início
                  .Select(g => g.First())           // Seleciona o primeiro objeto de cada grupo
                  .ToList();                        // Converte o resultado de volta para uma lista
      return listaSemDuplicatas;
    }
  }
}
