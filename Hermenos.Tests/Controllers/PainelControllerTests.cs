
using Hermenos.Controllers;
using Hermenos.Services.Interfaces;
using Hermenos.ViewModels.Painel;
using Microsoft.AspNetCore.Mvc;
using Moq;
using Xunit;

namespace Hermenos.Tests.Controllers;

public class PainelControllerTests
{
	private readonly Mock<IPainelService> _service;
	private readonly PainelController _controller;

	public PainelControllerTests()
	{
		_service = new Mock<IPainelService>();
		_controller = new PainelController(_service.Object);
	}

	[Fact]
	public void Index_DeveRetornarViewComResumoGeral()
	{
		var resumo = CriarResumo();

		_service.Setup(s => s.ObterResumoGeral(null, null))
			.Returns(resumo);

		var resultado = _controller.Index(null, null);

		var view = Assert.IsType<ViewResult>(resultado);

		Assert.Same(resumo, view.Model);
		_service.Verify(s => s.ObterResumoGeral(null, null), Times.Once);
	}

	[Fact]
	public void Index_ComFiltros_DeveEncaminharParametrosAoService()
	{
		var resumo = CriarResumo();

		_service.Setup(s => s.ObterResumoGeral("Divergente", 5))
			.Returns(resumo);

		var resultado = _controller.Index("Divergente", 5);

		var view = Assert.IsType<ViewResult>(resultado);

		Assert.Same(resumo, view.Model);
		_service.Verify(
			s => s.ObterResumoGeral("Divergente", 5),
			Times.Once);
	}

	[Fact]
	public void Erro_DeveRetornarViewDeErro()
	{
		var resultado = _controller.Erro();

		var view = Assert.IsType<ViewResult>(resultado);

		Assert.Equal("~/Views/Shared/Error.cshtml", view.ViewName);
		Assert.Null(view.Model);
	}
	private static PainelGeralViewModel CriarResumo()
	{
		return new PainelGeralViewModel
		{
			Competencia = "11/2026",
			AtualizadoEm = DateTime.UtcNow,
			EmpresasCadastradas = 0,
			EmpresasComPendencias = 0,
			DocumentosIdentificados = 0,
			DocumentosSemDivergencias = 0,
			DivergenciasPendentes = 0,
			FalhasImportacao = 0,
			ValorXmlComparavel = 0m,
			ValorErpComparavel = 0m,
			DiferencaAbsolutaComparavel = 0m,
			DocumentosComValoresComparaveis = 0,
			EmpresaOpcoes = [],
			Empresas = [],
			Categorias = [],
			PendenciasRecentes = [],
			SituacoesDocumentos = [],
			EvolucaoConciliacao = [],
			EmpresasComDivergencias = [],
			DocumentosPorEmpresa = [],
			SituacaoFiltro = null,
			EmpresaFiltro = null
		};
	}
}
