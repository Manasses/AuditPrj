using OpenQA.Selenium;
using OpenQA.Selenium.Chrome;
using RM.Adp.RPA.Contratos;
using RM.Adp.RPA.Intf;
using RM.Adp.RPA.IRRF;
using RM.Adp.RPA.Modelos;
using RM.Adp.RPA.Servicos;
using RM.Fop.Lib;
using RM.Lib;
using System;
using System.Collections.Generic;
using System.Data;
using System.Text;

namespace RM.Adp.RPA.Server
{
  /// <summary>
  /// AdpRPATabCalcProcess
  /// </summary>
  [RMSServerInfo(typeof(Properties.Resources), "SAdpRPATabelasCalculos", CodSistema.Fop)]
  [RMSServerSecurityInfo(typeof(Properties.Resources), "SFopSecurityInfoAttr", CodSistema.Fop, 812000065)]

  public class AdpRPATabCalcProcess : RM.Lib.Server.RMSProcess
  {
    string LogExecucao = "Execução";
    string LogAvisos = "Avisos";
    string LogErros = "Erros";
    string LogDebug = "Debug";
    int totalErros = 0;
    int totalAvisos = 0;

    IAdpTabCalcMod tabCalcMod;

    /// <summary>
    /// Método chamado para fazer a leitura dos parâmetros de execução do processo
    /// </summary>
    /// <param name="paramsProc">Classe de parâmetros de execução do processo</param>
    /// <param name="ownerData">Parâmetros do usuário</param>
    protected override void DoReadParams(out RMSParamsProc paramsProc, object ownerData)
    {
      paramsProc = new AdpTabCalcParams();
    }

    /// <summary>
    /// Método chamado para fazer a execução do processo
    /// </summary>
    /// <param name="Params">Parâmetros de execução do processo</param>
    protected override void DoExecute(RMSParamsProc Params)
    {
      DateTime inicio;
      inicio = DateTime.Now;
      tabCalcMod = CreateModule<IAdpTabCalcMod>("AdpTabCalcMod");

      var paramsProc = (AdpTabCalcParams)Params;
      totalErros = 0;
      OpenLogs();
      Status = RMSProcessStatus.Success;

      ServerLog.Write(LogDebug, string.Format("Validando se o tipo da tabela de calculo está programado para raspagem de dados: {0}",
        paramsProc.Tipo));

      if (!tabCalcMod.ValidaTipoTabCalculoWebScraping(paramsProc.Tipo))
      {
        string msgError = string.Format("O Tipo informado: {0} não é valido para a automação do cadastro das tabelas de cálculos. Os tipos validos são INSS e IRRF.",
                         paramsProc.Tipo);
        ServerLog.Write(LogErros, msgError);
        totalErros++;
        return;
      }

      ServerLog.Write(LogDebug, string.Format("O tipo da tabela de calculo {0} está programado para raspagem de dados: {0}",
        paramsProc.Tipo));
      ServerLog.Write(LogDebug, string.Format("Fazendo a raspagem de dados para o tipo : {0}",
        paramsProc.Tipo));

      List<TabelaCalculo> tabelasCalculo = new List<TabelaCalculo>();
      if (paramsProc.Tipo.Equals("IRRF"))
        tabelasCalculo = ProcessaIRRF();

      try
      {

        bool ehINSS_REFORMA = false;
        string nome = string.Empty;
        int finalidade = 0;

        var lastContext = FopRMSContext.GetLast();

        ServerLog.Write(LogDebug, string.Format("Obtendo as coligadas que o usuário {0} tem acesso",
                          lastContext.CodUsuario));

        var tblColigadas = tabCalcMod.DataTableColig(lastContext.CodSistema,
                                                     lastContext.CodUsuario,
                                                     false,
                                                     base.DBS.GetTableExtSecurityExpression("GCOLIGADA"));

        if (tabCalcMod.NaoHaColigadaParaUsuario(tblColigadas))
        {
          string msgError = string.Format("Não há coligadas que atenda ao sistema {0} para usuário: {1}",
                 "P", RMSContextManager.Principal.Identity.Name);
          ServerLog.Write(LogErros, msgError);
          ServerLog.Write(LogDebug, "Erro: "+msgError);
          totalErros++;
          return;
        }

        ServerLog.Write(LogDebug, string.Format("O Usuário {0} tem acesso a {1} Coligadas.",
                  lastContext.CodUsuario, tblColigadas.Rows.Count));

        foreach (var tabCalcWebScraping in tabelasCalculo)
        {
          ServerLog.Write(LogDebug, " ");
          ServerLog.Write(LogDebug, string.Format("Definindo finalidade para o tipo {0} na vigência {1}",
                    paramsProc.Tipo, tabCalcWebScraping.InicioDaVigencia.ToString("dd/MM/yyyy")));

          tabCalcMod.DefiniFinalidade(paramsProc.Tipo, tabCalcWebScraping.InicioDaVigencia, ref ehINSS_REFORMA,
            ref nome, ref finalidade);

          ServerLog.Write(LogDebug, string.Format("Finalidade definida {0} nome da tabela: {1}",
                                                  finalidade, nome ));

          //ServerLog.Write(LogDebug, "Gravando as tabelas obtidas para raspagem de dados");

          foreach (DataRow rowColigada in tblColigadas.Rows)
          {
            int codColigada = RMSConvert.ToInt32(rowColigada["CODCOLIGADA"]);
            lastContext.CodColigada = codColigada;

            ServerLog.Write(LogDebug, " ");
            ServerLog.Write(LogDebug, string.Format("   Processando Coligada: {0} ", lastContext.CodColigada));

            try
            {
              DBS.BeginTransaction();
              //ServerLog.Write(LogDebug, string.Format("   Processando Tabela: {0} ", nome));

              bool gravou = GravaTabelaCalculo(paramsProc, tabCalcWebScraping, nome, finalidade, lastContext);
              if (!gravou)
                continue;

              GravaFaixa(paramsProc, tabCalcWebScraping, lastContext);

              DBS.Commit();
            }
            catch (Exception)
            {
              DBS.Rollback();
            }

            ServerLog.Write(LogExecucao, " ");

          }

        }

      }
      finally
      {
        AtualizaStatusProcesso();
        EscreveResumo(inicio);
        CloseLogs();
        tabCalcMod.Dispose();
      }


    }


    private List<TabelaCalculo> ProcessaIRRF()
    {
      //var options = new ChromeOptions();
      //options.AddArgument("--headless"); 
      //options.AddArgument("--disable-gpu");
      IWebDriver driver = null; // = new ChromeDriver(options);
      IRegras regras; // = new Regras();
      IRaspDados scraper; // = new RaspDadosSelenium(driver, regras);

      IProcessaTabela processor; // = new ProcessaTabelas();

      IRobotsTxtAnalise robotsTxtAnalise; // = new RobotsTxtAnalise();

      IRRFRaspDados irrf;// = new IRRFRaspDados(robotsTxtAnalise, processor, scraper);

      List<TabelaCalculo> tabelasCalculoIRRF = null; // = new List<TabelaCalculo>();
      try
      {
        var options = new ChromeOptions();
        options.AddArgument("--headless");
        options.AddArgument("--disable-gpu");
        driver = new ChromeDriver(options);
        regras = new Regras();
        scraper = new RaspDadosSelenium(driver, regras);

        processor = new ProcessaTabelas();

        robotsTxtAnalise = new RobotsTxtAnalise();

        irrf = new IRRFRaspDados(robotsTxtAnalise, processor, scraper);

        tabelasCalculoIRRF = new List<TabelaCalculo>();

        tabelasCalculoIRRF = irrf.ExecutaRaspagemGovBr();
        ServerLog.Write(LogDebug, string.Format("raspagem de dados obteve {0} tabelas de calculo",
                                  tabelasCalculoIRRF.Count));

      }
      catch (Exception e)
      {
        string msgerro = RetonaMsgExcecao(e);
        ServerLog.Write(LogErros, msgerro);
        ServerLog.Write(LogDebug, "Erro: "+msgerro);
        totalErros++;
      }
      finally
      {
        driver.Quit();
      }

      return tabelasCalculoIRRF;

    }

    private void OpenLogs()
    {
      ServerLog.Open(LogExecucao);
      ServerLog.Open(LogAvisos);
      ServerLog.Open(LogErros);
      ServerLog.Open(LogDebug);
    }

    private void CloseLogs()
    {
      ServerLog.Close(LogExecucao);
      ServerLog.Close(LogAvisos);
      ServerLog.Close(LogErros);
      ServerLog.Close(LogDebug);
    }

    private string RetonaMsgExcecao(Exception e)
    {
      StringBuilder sb = new StringBuilder();
      if (!string.IsNullOrEmpty(e.Message))
        sb.AppendLine(e.Message);
      if (!string.IsNullOrEmpty(e.StackTrace))
        sb.AppendLine(e.StackTrace);
      if (e.InnerException != null && !string.IsNullOrEmpty(e.InnerException.Message))
        sb.AppendLine(e.InnerException.Message);
      return sb.ToString();
    }

    private void AtualizaStatusProcesso()
    {
      if (totalErros > 0)
        Status = RMSProcessStatus.Error;
      else if (totalAvisos > 0)
        Status = RMSProcessStatus.Warning;

    }

    private void EscreveResumo(DateTime inicio)
    {
      DateTime fim = DateTime.Now;
      TimeSpan tempoDecorrido = fim - inicio;
      ServerLog.Write(LogExecucao, " ");
      ServerLog.Write(LogExecucao, "Resumo");
      ServerLog.Write(LogExecucao, string.Format("Início         : {0}", inicio.ToString("dd/MM/yyyy HH:mm:ss:fff")));
      ServerLog.Write(LogExecucao, string.Format("Fim            : {0}", fim.ToString("dd/MM/yyyy HH:mm:ss:fff")));
      ServerLog.Write(LogExecucao, string.Format("Tempo Decorrido: {0}", tempoDecorrido.ToString(@"hh\:mm\:ss\.fff")));
      ServerLog.Write(LogExecucao, string.Format("Total de erros : {0}", totalErros));
      ServerLog.Write(LogExecucao, string.Format("Total de avisos: {0}", 0));
    }

    private void GravaFaixa(AdpTabCalcParams paramsProc, TabelaCalculo tabCalcWebScraping, FopRMSContext lastContext)
    {
      using (var dataServerValores = CreateServer<IRMSDataServer>("FopCalcVlrData"))
      {
        int nrofaixa = 1;
        foreach (var faixa in tabCalcWebScraping.Faixas)
        {
          decimal limiteSuperior = (faixa.BaseCalculoFim <= 0 ? faixa.BaseCalculoInicio : faixa.BaseCalculoFim);

          if(limiteSuperior <= 0)
          {
            ServerLog.Write(LogDebug, string.Format("      Faixa não processada Limite superior zerado Coligada:{0} - Código:{1} - Inicio: {2} - NroFaixa: {3} - Percentual: {4} - Limite inferior: {5} - Limite superior: {6} - Deduzir: {7} - Acrescentar: {8}",
                                                    lastContext.CodColigada,
                                                    paramsProc.Codigo,
                                                    tabCalcWebScraping.InicioDaVigencia.ToString("dd/MM/yyyy"),
                                                    nrofaixa,
                                                    faixa.Aliquota,
                                                    faixa.BaseCalculoInicio,
                                                    faixa.BaseCalculoFim,
                                                    faixa.Deducao,
                                                    faixa.Acrescentar));

            ServerLog.Write(LogAvisos, string.Format("Faixa não processada Limite superior zerado Coligada:{0}; Código:{1}; Inicio: {2}; NroFaixa: {3}; Percentual: {4}; Limite inferior: {5}; Limite superior: {6}; Deduzir: {7}; Acrescentar: {8}",
                                                    lastContext.CodColigada,
                                                    paramsProc.Codigo,
                                                    tabCalcWebScraping.InicioDaVigencia.ToString("dd/MM/yyyy"),
                                                    nrofaixa,
                                                    faixa.Aliquota,
                                                    faixa.BaseCalculoInicio,
                                                    faixa.BaseCalculoFim,
                                                    faixa.Deducao,
                                                    faixa.Acrescentar));
            totalAvisos++;
            continue;
          }

          try
          {
            var pkValor = new object[] { lastContext.CodColigada, paramsProc.Codigo, tabCalcWebScraping.InicioDaVigencia, nrofaixa };
            var dataSetValor = dataServerValores.ReadRecord(lastContext, pkValor, null);

            var tableValor = dataSetValor.Tables["PCalcVlr"];
            DataRow novaLinhaValor = tableValor.NewRow();
            novaLinhaValor["CODCOLIGADA"] = lastContext.CodColigada;
            novaLinhaValor["CODTABCALC"] = paramsProc.Codigo;
            novaLinhaValor["INICIOVIGENCIA"] = tabCalcWebScraping.InicioDaVigencia;
            novaLinhaValor["NROFAIXA"] = nrofaixa;
            novaLinhaValor["PERCENTUAL"] = faixa.Aliquota;
            novaLinhaValor["PERCENTUAL2"] = faixa.Aliquota;
            novaLinhaValor["LIMITESUPERIOR"] = limiteSuperior;
            novaLinhaValor["VALDEDUZIR"] = faixa.Deducao;
            novaLinhaValor["VALACRESCENTAR"] = faixa.Acrescentar;
            tableValor.Rows.Add(novaLinhaValor);

            ServerLog.Write(LogDebug, string.Format("      Gravando Faixa Coligada:{0}; Código:{1}; Inicio: {2}; NroFaixa: {3}; Percentual: {4}; Percentual2: {5}; Limite superior: {6}; Deduzir: {7}; Acrescentar: {8}",
                                                    lastContext.CodColigada,
                                                    paramsProc.Codigo,
                                                    tabCalcWebScraping.InicioDaVigencia.ToString("dd/MM/yyyy"),
                                                    nrofaixa,
                                                    faixa.Aliquota,
                                                    faixa.Aliquota,
                                                    limiteSuperior,
                                                    faixa.Deducao,
                                                    faixa.Acrescentar));

            dataServerValores.SaveRecord(lastContext, ref dataSetValor, null);
            string msg = string.Format("Valores Faixa: {0} Limete superior: {1} Percentual {2} Deduzir: {3} Acrescentar: {4}",
                                 nrofaixa, limiteSuperior, faixa.Aliquota, faixa.Deducao, faixa.Acrescentar);
            ServerLog.Write(LogExecucao, msg);
            //ServerLog.Write(LogDebug, "      Incluido: " + msg);
            nrofaixa++;

          }
          catch (Exception e)
          {
            string msgerro = RetonaMsgExcecao(e);
            ServerLog.Write(LogErros, msgerro);
            ServerLog.Write(LogDebug, "      Erro: " + msgerro);
            totalErros++;
          }
        }
      }
    }

    private bool GravaTabelaCalculo(AdpTabCalcParams paramsProc,
                                    TabelaCalculo tabCalcWebScraping,
                                    string nome,
                                    int finalidade,
                                    FopRMSContext lastContext)
    {
      try
      {

        using (var dataServer = CreateServer<IRMSDataServer>("FopTabCalcData"))
        {
          dataServer.GetDataSet(out var dataSet);

          var pk = new object[] { lastContext.CodColigada, paramsProc.Codigo, tabCalcWebScraping.InicioDaVigencia };
          dataSet = dataServer.ReadRecord(lastContext, pk, null);

          if (tabCalcMod.TabelaCalculoJaExiste(dataSet))
          {
            string msgError = string.Format("   Tabela de calculo já existe para Coligada: {0} Código: {1} Vigência: {2}",
                                       lastContext.CodColigada,
                                       paramsProc.Codigo,
                                       tabCalcWebScraping.InicioDaVigencia.ToString("dd/MM/yyyy"));
            ServerLog.Write(LogErros, msgError);
            ServerLog.Write(LogDebug, "   Erro: "+ msgError);

            totalErros++;
            return false;
          }

          var table = dataSet.Tables["PTabCalc"];
          DataRow novaLinha = table.NewRow();
          novaLinha["CODCOLIGADA"] = lastContext.CodColigada;
          novaLinha["CODIGO"] = paramsProc.Codigo;
          novaLinha["INICIOVIGENCIA"] = tabCalcWebScraping.InicioDaVigencia;
          if (tabCalcWebScraping.FimDaVigencia.Value != DateTime.MaxValue)
            novaLinha["FINALVIGENCIA"] = tabCalcWebScraping.FimDaVigencia.Value;
          novaLinha["NOME"] = nome;
          novaLinha["FINALIDADE"] = finalidade;
          table.Rows.Add(novaLinha);

          dataServer.SaveRecord(lastContext, ref dataSet, null);
          string msg = string.Format("Tabela de calculo incluída para Coligada: {0} Código: {1} Vigência: {2}",
                                     lastContext.CodColigada,
                                     paramsProc.Codigo,
                                     tabCalcWebScraping.InicioDaVigencia);
          ServerLog.Write(LogExecucao, msg);
          ServerLog.Write(LogDebug, string.Format("   Gravando Tabela de Cálculo Coligada:{0}; Código:{1}; Inicio: {2}; Fim: {3}; Nome: {4}; Finalidade: {5}",
                                                  lastContext.CodColigada,
                                                  paramsProc.Codigo,
                                                  tabCalcWebScraping.InicioDaVigencia.ToString("dd/MM/yyyy"),
                                                  tabCalcWebScraping.FimDaVigencia.Value.ToString("dd/MM/yyyy"),
                                                  nome,
                                                  finalidade));
        }
      }
      catch (Exception e)
      {
        string msgerro = RetonaMsgExcecao(e);
        ServerLog.Write(LogErros, msgerro);
        ServerLog.Write(LogDebug, "Erro: "+msgerro);
        totalErros++;
        return false;
      }
      return true;
    }




  }
}
