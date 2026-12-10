
using Hermenos.ViewModels.Painel;

namespace Hermenos.Tests.ViewModels.Painel;

public class PainelGeralViewModelTests
{
	private static PainelGeralViewModel CriarPainel(
		int documentosIdentificados = 10,
		int documentosSemDivergencias = 7,
		IReadOnlyList<CategoriaViewModel>? categorias = null,
		IReadOnlyList<SituacaoDocumentoViewModel>? situacoes = null)
	{
		return new PainelGeralViewModel
		{
			Competencia = "2026-10",
			AtualizadoEm = DateTime.Now,
			EmpresasCadastradas = 2,
			EmpresasComPendencias = 1,
			DocumentosIdentificados = documentosIdentificados,
			DocumentosSemDivergencias = documentosSemDivergencias,
			DivergenciasPendentes = 3,
			FalhasImportacao = 1,
			ValorXmlComparavel = 1000m,
			ValorErpComparavel = 950m,
			DiferencaAbsolutaComparavel = 50m,
			DocumentosComValoresComparaveis = 5,
			EmpresaOpcoes = [],
			Empresas = [],
			Categorias = categorias ?? [],
			PendenciasRecentes = [],
			SituacoesDocumentos = situacoes ?? [],
			EvolucaoConciliacao = [],
			EmpresasComDivergencias = [],
			DocumentosPorEmpresa = [],
			SituacaoFiltro = null,
			EmpresaFiltro = null
		};
	}

	[Fact]
	public void MaiorCategoria_DeveRetornarMaiorQuantidade()
	{
		var painel = CriarPainel(categorias:
		[
			new("Diferença de valor", 5, "c1"),
			new("Documento ausente", 12, "c2"),
			new("Duplicidade", 3, "c3")
		]);

		Assert.Equal(12, painel.MaiorCategoria);
	}

	[Fact]
	public void MaiorCategoria_DeveRetornarUmQuandoNaoExistiremCategorias()
	{
		var painel = CriarPainel();

		Assert.Equal(1, painel.MaiorCategoria);
	}

	[Fact]
	public void PercentualSemDivergencias_DeveCalcularPercentualCorretamente()
	{
		var painel = CriarPainel(
			documentosIdentificados: 10,
			documentosSemDivergencias: 7);

		Assert.Equal(70, painel.PercentualSemDivergencias);
	}

	[Fact]
	public void PercentualSemDivergencias_DeveRetornarZeroQuandoNaoHouverDocumentos()
	{
		var painel = CriarPainel(
			documentosIdentificados: 0,
			documentosSemDivergencias: 0);

		Assert.Equal(0, painel.PercentualSemDivergencias);
	}

	[Fact]
	public void DocumentosConciliados_DeveUtilizarSituacaoQuandoExistir()
	{
		var painel = CriarPainel(situacoes:
		[
			new("Conciliados", 8, "#16a34a")
		]);

		Assert.Equal(8, painel.DocumentosConciliados);
	}

	[Fact]
	public void DocumentosConciliados_DeveUtilizarValorAlternativoQuandoSituacaoNaoExistir()
	{
		var painel = CriarPainel(documentosSemDivergencias: 6);

		Assert.Equal(6, painel.DocumentosConciliados);
	}

	[Fact]
	public void DocumentosPendentes_DeveRetornarQuantidadeCorreta()
	{
		var painel = CriarPainel(situacoes:
		[
			new("Pendentes", 4, "#3b82f6")
		]);

		Assert.Equal(4, painel.DocumentosPendentes);
	}

	[Fact]
	public void DocumentosPendentes_DeveRetornarZeroQuandoSituacaoNaoExistir()
	{
		var painel = CriarPainel();

		Assert.Equal(0, painel.DocumentosPendentes);
	}

	[Fact]
	public void DocumentosDivergentes_DeveSomarDivergentesEAusentes()
	{
		var painel = CriarPainel(situacoes:
		[
			new("Divergentes", 3, "#f59e0b"),
			new("Ausentes", 2, "#ef4444")
		]);

		Assert.Equal(5, painel.DocumentosDivergentes);
	}

	[Fact]
	public void PercentualPendentes_DeveCalcularPercentualCorretamente()
	{
		var painel = CriarPainel(situacoes:
		[
			new("Conciliados", 5, "#16a34a"),
			new("Pendentes", 3, "#3b82f6"),
			new("Divergentes", 2, "#f59e0b")
		]);

		Assert.Equal(30, painel.PercentualPendentes);
	}

	[Fact]
	public void PercentualPendentes_DeveRetornarZeroQuandoNaoHouverSituacoes()
	{
		var painel = CriarPainel();

		Assert.Equal(0, painel.PercentualPendentes);
	}
}
