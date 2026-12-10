
using Hermenos.Data;
using Hermenos.Enums;
using Hermenos.Models;
using Hermenos.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Moq;

namespace Hermenos.Tests.Services;

public class PainelServiceTests
{
	private static (PainelService Servico, HermenosDbContext Contexto) CriarServico()
	{
		var options = new DbContextOptionsBuilder<HermenosDbContext>()
			.UseInMemoryDatabase(Guid.NewGuid().ToString())
			.Options;

		var contexto = new HermenosDbContext(options);

		contexto.Empresas.AddRange(
			new Empresa
			{
				IdEmpresa = 1,
				Nome = "Empresa Alpha",
				Cnpj = "11111111000111",
				Status = StatusEmpresa.Ativa
			},
			new Empresa
			{
				IdEmpresa = 2,
				Nome = "Empresa Beta",
				Cnpj = "22222222000122",
				Status = StatusEmpresa.Ativa
			}
		);

		contexto.DocumentosFiscais.AddRange(
			new DocumentoFiscal
			{
				Id = 1,
				EmpresaId = 1,
				Numero = "1001",
				Tipo = "NF-e",
				DataEmissao = new DateTime(2026, 10, 5),
				ValorDocumento = 100m,
				Status = StatusDocumento.Conciliado
			},
			new DocumentoFiscal
			{
				Id = 2,
				EmpresaId = 1,
				Numero = "1002",
				Tipo = "NF-e",
				DataEmissao = new DateTime(2026, 10, 10),
				ValorDocumento = 200m,
				Status = StatusDocumento.AguardandoConciliacao
			},
			new DocumentoFiscal
			{
				Id = 3,
				EmpresaId = 1,
				Numero = "1003",
				Tipo = "NF-e",
				DataEmissao = new DateTime(2026, 10, 15),
				ValorDocumento = 50m,
				Status = StatusDocumento.Divergente
			},
			new DocumentoFiscal
			{
				Id = 4,
				EmpresaId = 2,
				Numero = "1004",
				Tipo = DocumentoFiscal.TipoSomenteErp,
				DataEmissao = new DateTime(2026, 10, 20),
				ValorDocumento = null,
				Status = StatusDocumento.AguardandoConciliacao
			}
		);

		contexto.RegistrosERP.AddRange(
			new RegistroERP
			{
				RegERPId = 1,
				EmpresaId = 1,
				DocumentoFiscalId = 1,
				NumeroDocumento = "1001",
				Fornecedor = "Fornecedor A",
				ValorDocumento = 90m
			},
			new RegistroERP
			{
				RegERPId = 2,
				EmpresaId = 1,
				DocumentoFiscalId = 2,
				NumeroDocumento = "1002",
				Fornecedor = "Fornecedor B",
				ValorDocumento = 200m
			},
			new RegistroERP
			{
				RegERPId = 3,
				EmpresaId = 1,
				DocumentoFiscalId = 3,
				NumeroDocumento = "1003",
				Fornecedor = "Fornecedor C",
				ValorDocumento = 40m
			},
			new RegistroERP
			{
				RegERPId = 4,
				EmpresaId = 2,
				DocumentoFiscalId = 4,
				NumeroDocumento = "1004",
				Fornecedor = "Fornecedor D",
				ValorDocumento = 30m
			}
		);

		contexto.Divergencias.AddRange(
			new Divergencia
			{
				IdDivergencia = 1,
				IdEmpresa = 1,
				IdDocumentoFiscal = 2,
				Categoria = "Diferença de valor",
				CampoAfetado = "Valor",
				ValorFonteXml = "200",
				ValorFonteERP = "200",
				IdentificadaEm = new DateTime(2026, 10, 11),
				Status = StatusDivergencia.Pendente
			},
			new Divergencia
			{
				IdDivergencia = 2,
				IdEmpresa = 1,
				IdDocumentoFiscal = 3,
				Categoria = "Diferença de quantidade",
				CampoAfetado = "Quantidade",
				ValorFonteXml = "10",
				ValorFonteERP = "8",
				IdentificadaEm = new DateTime(2026, 10, 16),
				Status = StatusDivergencia.Tratada
			}
		);

		contexto.LotesImportacao.Add(
			new LoteImportacao
			{
				LoteImpId = 1,
				IdEmpresa = 2,
				Competencia = new DateOnly(2026, 10, 1),
				NomeArquivo = "importacao.xml",
				Formato = "XML",
				Origem = "Teste",
				RecebidoEm = new DateTimeOffset(2026, 10, 20, 10, 0, 0, TimeSpan.Zero),
				Status = StatusLoteImportacao.FalhaNoProcessamento
			}
		);

		contexto.SaveChanges();

		var dados = new DadosHermenos(contexto);
		var logger = Mock.Of<ILogger<PainelService>>();
		var servico = new PainelService(dados, logger);

		return (servico, contexto);
	}

	[Fact]
	public void ObterResumoGeral_DeveRetornarIndicadoresGerais()
	{
		var (servico, contexto) = CriarServico();
		using (contexto)
		{
			var resultado = servico.ObterResumoGeral(null, null);

			Assert.Equal(2, resultado.EmpresasCadastradas);
			Assert.Equal(2, resultado.EmpresasComPendencias);
			Assert.Equal(4, resultado.DocumentosIdentificados);
			Assert.Equal(1, resultado.DocumentosSemDivergencias);
			Assert.Equal(1, resultado.DivergenciasPendentes);
			Assert.Equal(1, resultado.FalhasImportacao);
		}
	}

	[Fact]
	public void ObterResumoGeral_DeveCalcularValoresComparaveis()
	{
		var (servico, contexto) = CriarServico();
		using (contexto)
		{
			var resultado = servico.ObterResumoGeral(null, null);

			Assert.Equal(350m, resultado.ValorXmlComparavel);
			Assert.Equal(330m, resultado.ValorErpComparavel);
			Assert.Equal(20m, resultado.DiferencaAbsolutaComparavel);
			Assert.Equal(3, resultado.DocumentosComValoresComparaveis);
		}
	}

	[Fact]
	public void ObterResumoGeral_DeveFiltrarEmpresasPorId()
	{
		var (servico, contexto) = CriarServico();
		using (contexto)
		{
			var resultado = servico.ObterResumoGeral(null, 1);

			var empresa = Assert.Single(resultado.Empresas);

			Assert.Equal(1, empresa.Id);
			Assert.Equal("Empresa Alpha", empresa.Nome);
			Assert.Equal(1, resultado.EmpresaFiltro);
		}
	}

	[Fact]
	public void ObterResumoGeral_DeveFiltrarEmpresasPorSituacao()
	{
		var (servico, contexto) = CriarServico();
		using (contexto)
		{
			var resultado = servico.ObterResumoGeral("Com pendências", null);

			Assert.Equal(2, resultado.Empresas.Count);
			Assert.All(resultado.Empresas,
				empresa => Assert.Equal("Com pendências", empresa.Situacao));
		}
	}

	[Fact]
	public void ObterResumoGeral_DeveClassificarSituacoesDosDocumentos()
	{
		var (servico, contexto) = CriarServico();
		using (contexto)
		{
			var resultado = servico.ObterResumoGeral(null, null);

			Assert.Equal(1, resultado.SituacoesDocumentos
				.Single(x => x.Nome == "Conciliados").Quantidade);

			Assert.Equal(1, resultado.SituacoesDocumentos
				.Single(x => x.Nome == "Pendentes").Quantidade);

			Assert.Equal(1, resultado.SituacoesDocumentos
				.Single(x => x.Nome == "Divergentes").Quantidade);

			Assert.Equal(1, resultado.SituacoesDocumentos
				.Single(x => x.Nome == "Ausentes").Quantidade);
		}
	}

	[Fact]
	public void ObterResumoGeral_DeveAgruparDocumentosPorEmpresa()
	{
		var (servico, contexto) = CriarServico();
		using (contexto)
		{
			var resultado = servico.ObterResumoGeral(null, null);

			Assert.Equal(2, resultado.DocumentosPorEmpresa.Count);

			var alpha = resultado.DocumentosPorEmpresa
				.Single(x => x.Nome == "Empresa Alpha");

			Assert.Equal(1, alpha.Conciliados);
			Assert.Equal(1, alpha.Pendentes);
			Assert.Equal(1, alpha.Divergentes);
		}
	}

	[Fact]
	public void ObterResumoGeral_DeveRetornarCategoriasDeDivergencias()
	{
		var (servico, contexto) = CriarServico();
		using (contexto)
		{
			var resultado = servico.ObterResumoGeral(null, null);

			Assert.Equal(5, resultado.Categorias.Count);

			Assert.Equal(1, resultado.Categorias
				.Single(x => x.Nome == "Diferença de valor").Quantidade);

			Assert.Equal(1, resultado.Categorias
				.Single(x => x.Nome == "Diferença de quantidade").Quantidade);
		}
	}

	[Fact]
	public void ObterResumoGeral_DeveRetornarPendenciasRecentes()
	{
		var (servico, contexto) = CriarServico();
		using (contexto)
		{
			var resultado = servico.ObterResumoGeral(null, null);

			var pendencia = Assert.Single(resultado.PendenciasRecentes);

			Assert.Equal(1, pendencia.Id);
			Assert.Equal("Empresa Alpha", pendencia.Empresa);
			Assert.Equal("1002", pendencia.Documento);
			Assert.Equal("Pendente", pendencia.Situacao);
		}
	}

	[Fact]
	public void ObterResumoGeral_DeveRetornarCompetenciaDoLote()
	{
		var (servico, contexto) = CriarServico();
		using (contexto)
		{
			var resultado = servico.ObterResumoGeral(null, null);

			Assert.Equal("2026-10", resultado.Competencia);
		}
	}

	[Fact]
	public void ObterResumoGeral_DeveManterIndicadoresGeraisAoFiltrarEmpresa()
	{
		var (servico, contexto) = CriarServico();
		using (contexto)
		{
			var resultado = servico.ObterResumoGeral(null, 1);

			Assert.Single(resultado.Empresas);

			Assert.Equal(2, resultado.EmpresasCadastradas);
			Assert.Equal(4, resultado.DocumentosIdentificados);
		}
	}

	[Fact]
	public void ObterResumoGeral_DeveAgruparEvolucaoPorSemana()
	{
		var (servico, contexto) = CriarServico();

		using (contexto)
		{
			var resultado = servico.ObterResumoGeral(null, null);

			Assert.Equal(3, resultado.EvolucaoConciliacao.Count);

			Assert.Equal("01–07/10", resultado.EvolucaoConciliacao[0].Periodo);
			Assert.Equal(1, resultado.EvolucaoConciliacao[0].Conciliados);

			Assert.Equal("08–14/10", resultado.EvolucaoConciliacao[1].Periodo);
			Assert.Equal(0, resultado.EvolucaoConciliacao[1].Conciliados);

			Assert.Equal("15–21/10", resultado.EvolucaoConciliacao[2].Periodo);
			Assert.Equal(1, resultado.EvolucaoConciliacao[2].Divergentes);
		}
	}

	[Fact]
	public void ObterResumoGeral_DeveOrdenarPendenciasRecentesPorData()
	{
		var (servico, contexto) = CriarServico();

		using (contexto)
		{
			contexto.DocumentosFiscais.Add(new DocumentoFiscal
			{
				Id = 5,
				EmpresaId = 1,
				Numero = "1005",
				Tipo = "NF-e",
				DataEmissao = new DateTime(2026, 10, 25),
				ValorDocumento = 150m
			});

			contexto.Divergencias.Add(new Divergencia
			{
				IdDivergencia = 3,
				IdEmpresa = 1,
				IdDocumentoFiscal = 5,
				Categoria = "Diferença de valor",
				CampoAfetado = "Valor",
				ValorFonteXml = "150",
				ValorFonteERP = "140",
				IdentificadaEm = new DateTime(2026, 10, 25),
				Status = StatusDivergencia.Pendente
			});

			contexto.SaveChanges();

			var resultado = servico.ObterResumoGeral(null, null);

			Assert.Equal(2, resultado.PendenciasRecentes.Count);
			Assert.Equal(3, resultado.PendenciasRecentes[0].Id);
			Assert.Equal(1, resultado.PendenciasRecentes[1].Id);
		}
	}

	[Fact]
	public void ObterResumoGeral_DeveLimitarRankingDeEmpresasComDivergenciasACinco()
	{
		var (servico, contexto) = CriarServico();

		using (contexto)
		{
			var idDivergencia = 10;
			var idDocumento = 100;

			for (var i = 1; i <= 6; i++)
			{
				var idEmpresa = i + 2;

				contexto.Empresas.Add(new Empresa
				{
					IdEmpresa = idEmpresa,
					Nome = $"Empresa {idEmpresa}",
					Cnpj = $"33333333000{idEmpresa:000}"
				});

				for (var j = 1; j <= i; j++)
				{
					contexto.DocumentosFiscais.Add(new DocumentoFiscal
					{
						Id = idDocumento,
						EmpresaId = idEmpresa,
						Numero = $"DOC{idDocumento}",
						Tipo = "NF-e",
						DataEmissao = new DateTime(2026, 10, 10),
						ValorDocumento = 100m
					});

					contexto.Divergencias.Add(new Divergencia
					{
						IdDivergencia = idDivergencia,
						IdEmpresa = idEmpresa,
						IdDocumentoFiscal = idDocumento,
						Categoria = "Diferença de valor",
						CampoAfetado = "Valor",
						ValorFonteXml = "100",
						ValorFonteERP = "90",
						IdentificadaEm = new DateTime(2026, 10, 10),
						Status = StatusDivergencia.Pendente
					});

					idDocumento++;
					idDivergencia++;
				}
			}

			contexto.SaveChanges();

			var resultado = servico.ObterResumoGeral(null, null);

			Assert.Equal(5, resultado.EmpresasComDivergencias.Count);

			Assert.Equal(
				new[] { 6, 5, 4, 3, 2 },
				resultado.EmpresasComDivergencias
					.Select(e => e.Quantidade)
					.ToArray());
		}
	}

	[Fact]
	public void ObterResumoGeral_DeveRespeitarFiltroDeEmpresaNasPendenciasRecentes()
	{
		var (servico, contexto) = CriarServico();

		using (contexto)
		{
			var resultado = servico.ObterResumoGeral(null, 2);

			Assert.Empty(resultado.PendenciasRecentes);
			Assert.Empty(resultado.EmpresasComDivergencias);
		}
	}

}
