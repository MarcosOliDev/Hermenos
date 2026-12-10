
using Hermenos.Controllers;
using Hermenos.DTOs.DocumentoFiscal;
using Hermenos.Services.Interfaces;
using Hermenos.ViewModels.Divergencia;
using Microsoft.AspNetCore.Mvc;
using Moq;

namespace Hermenos.Tests.Controllers;

public class ConciliacaoControllerTests
{
	private readonly Mock<IConciliacaoService> _service;
	private readonly ConciliacaoController _controller;

	public ConciliacaoControllerTests()
	{
		_service = new Mock<IConciliacaoService>();
		_controller = new ConciliacaoController(_service.Object);
	}

	[Fact]
	public void Index_SemEmpresa_DeveRetornarViewComDocumentos()
	{
		var documentos = new List<DocumentoFiscalDTO>();

		_service.Setup(s => s.ObterDocumentos(null, null, null))
			.Returns(documentos);

		var resultado = _controller.Index(null, null, null);

		var view = Assert.IsType<ViewResult>(resultado);
		Assert.Same(documentos, view.Model);
		Assert.Null(_controller.ViewBag.EmpresaId);
		Assert.Null(_controller.ViewBag.NomeEmpresa);
	}

	[Fact]
	public void Index_ComEmpresaInexistente_DeveRetornarBadRequest()
	{
		_service.Setup(s => s.EmpresaExiste(99))
			.Returns(false);

		var resultado = _controller.Index(99, null, null);

		Assert.IsType<BadRequestResult>(resultado);
		_service.Verify(s => s.ObterDocumentos(
			It.IsAny<int?>(), It.IsAny<string?>(), It.IsAny<string?>()),
			Times.Never);
	}

	[Fact]
	public void Index_ComEmpresaValida_DeveRetornarNomeDaEmpresa()
	{
		_service.Setup(s => s.EmpresaExiste(1)).Returns(true);
		_service.Setup(s => s.ObterNomeEmpresa(1)).Returns("Empresa Teste");
		_service.Setup(s => s.ObterDocumentos(1, "123", "Conciliado"))
			.Returns(new List<DocumentoFiscalDTO>());

		var resultado = _controller.Index(1, "123", "Conciliado");

		var view = Assert.IsType<ViewResult>(resultado);

		Assert.Equal(1, _controller.ViewBag.EmpresaId);
		Assert.Equal("123", _controller.ViewBag.Busca);
		Assert.Equal("Conciliado", _controller.ViewBag.Situacao);
		Assert.Equal("Empresa Teste", _controller.ViewBag.NomeEmpresa);
	}

	[Fact]
	public void Divergencias_DeveRetornarViewComLinhas()
	{
		var linhas = new List<DivergenciaLinhaViewModel>();

		_service.Setup(s => s.ObterLinhasDivergencias(
			null, null, null, null))
			.Returns(linhas);

		var resultado = _controller.Divergencias(
			null, null, null, null);

		var view = Assert.IsType<ViewResult>(resultado);

		Assert.Equal("~/Views/Divergencias/Index.cshtml", view.ViewName);
		Assert.Same(linhas, view.Model);
	}

	[Fact]
	public void Divergencias_ComEmpresaInexistente_DeveRetornarBadRequest()
	{
		_service.Setup(s => s.EmpresaExiste(99)).Returns(false);

		var resultado = _controller.Divergencias(
			99, null, null, null);

		Assert.IsType<BadRequestResult>(resultado);
	}

	[Fact]
	public void Importacoes_DeveRetornarViewComLotesEEmpresas()
	{
		var lotes = new List<Hermenos.DTOs.Importacao.LoteImportacaoDTO>();
		var empresas = new List<Hermenos.DTOs.Empresa.EmpresaResumoDTO>();

		_service.Setup(s => s.ObterLotes(null)).Returns(lotes);
		_service.Setup(s => s.ObterEmpresas()).Returns(empresas);

		var resultado = _controller.Importacoes(null);

		var view = Assert.IsType<ViewResult>(resultado);

		Assert.Equal("~/Views/Importacoes/Index.cshtml", view.ViewName);
		Assert.Same(lotes, view.Model);
		Assert.Same(empresas, _controller.ViewBag.Empresas);
	}

	[Fact]
	public void Importacoes_ComEmpresaInexistente_DeveRetornarBadRequest()
	{
		_service.Setup(s => s.EmpresaExiste(99)).Returns(false);

		var resultado = _controller.Importacoes(99);

		Assert.IsType<BadRequestResult>(resultado);

		_service.Verify(s => s.ObterLotes(It.IsAny<int?>()),
			Times.Never);
	}

	[Fact]
	public void Importacoes_ComEmpresaValida_DeveRetornarNomeDaEmpresa()
	{
		_service.Setup(s => s.EmpresaExiste(1)).Returns(true);
		_service.Setup(s => s.ObterNomeEmpresa(1)).Returns("Empresa Teste");
		_service.Setup(s => s.ObterLotes(1))
			.Returns(new List<Hermenos.DTOs.Importacao.LoteImportacaoDTO>());
		_service.Setup(s => s.ObterEmpresas())
			.Returns(new List<Hermenos.DTOs.Empresa.EmpresaResumoDTO>());

		var resultado = _controller.Importacoes(1);

		Assert.IsType<ViewResult>(resultado);
		Assert.Equal("Empresa Teste", _controller.ViewBag.NomeEmpresa);
	}
}
