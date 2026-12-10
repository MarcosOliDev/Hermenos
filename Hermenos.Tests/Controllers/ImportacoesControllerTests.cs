
using Hermenos.Controllers;
using Hermenos.DTOs.Importacao;
using Hermenos.Services.Importacao;
using Hermenos.Services.Interfaces;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.Extensions.Logging;
using Moq;
using Xunit;

namespace Hermenos.Tests.Controllers;

public class ImportacoesControllerTests
{
	private readonly Mock<IImportacaoService> _importacao;
	private readonly Mock<IConciliacaoService> _conciliacao;
	private readonly ImportacoesController _controller;

	public ImportacoesControllerTests()
	{
		_importacao = new Mock<IImportacaoService>();
		_conciliacao = new Mock<IConciliacaoService>();

		_controller = new ImportacoesController(
			_importacao.Object,
			_conciliacao.Object,
			Mock.Of<ILogger<ImportacoesController>>());

		var httpContext = new DefaultHttpContext();

		_controller.ControllerContext = new ControllerContext
		{
			HttpContext = httpContext
		};

		_controller.TempData = new TempDataDictionary(
			httpContext,
			Mock.Of<ITempDataProvider>());
	}

	[Fact]
	public async Task Enviar_ComEmpresaInexistente_DeveRedirecionarComErro()
	{
		_conciliacao.Setup(s => s.EmpresaExiste(99))
			.Returns(false);

		var resultado = await _controller.Enviar(
			99, "2026-11", new List<IFormFile>(), CancellationToken.None);

		var redirect = Assert.IsType<RedirectToActionResult>(resultado);

		Assert.Equal("Importacoes", redirect.ActionName);
		Assert.Equal("Conciliacao", redirect.ControllerName);
		Assert.Equal("Selecione uma empresa válida.",
			_controller.TempData["ImportacaoErro"]);

		_importacao.Verify(s => s.ImportarAsync(
			It.IsAny<int>(),
			It.IsAny<DateOnly>(),
			It.IsAny<string>(),
			It.IsAny<Stream>(),
			It.IsAny<CancellationToken>()), Times.Never);
	}

	[Fact]
	public async Task Enviar_ComCompetenciaInvalida_DeveRedirecionarComErro()
	{
		_conciliacao.Setup(s => s.EmpresaExiste(1))
			.Returns(true);

		var resultado = await _controller.Enviar(
			1, "11/2026", new List<IFormFile>(), CancellationToken.None);

		var redirect = Assert.IsType<RedirectToActionResult>(resultado);

		Assert.Equal("Importacoes", redirect.ActionName);
		Assert.Equal("Conciliacao", redirect.ControllerName);
		Assert.Equal(1, redirect.RouteValues!["empresaId"]);
		Assert.Equal("Informe a competência no formato mês/ano.",
			_controller.TempData["ImportacaoErro"]);
	}

	[Fact]
	public async Task Enviar_SemArquivosValidos_DeveRetornarErro()
	{
		_conciliacao.Setup(s => s.EmpresaExiste(1))
			.Returns(true);

		var arquivos = new List<IFormFile>
		{
			CriarArquivo("vazio.csv", Array.Empty<byte>())
		};

		var resultado = await _controller.Enviar(
			1, "2026-11", arquivos, CancellationToken.None);

		Assert.IsType<RedirectToActionResult>(resultado);

		Assert.Equal(
			"Selecione ao menos um arquivo com conteúdo.",
			_controller.TempData["ImportacaoErro"]);

		_importacao.Verify(s => s.ImportarAsync(
			It.IsAny<int>(),
			It.IsAny<DateOnly>(),
			It.IsAny<string>(),
			It.IsAny<Stream>(),
			It.IsAny<CancellationToken>()), Times.Never);
	}

	[Fact]
	public async Task Enviar_ComArquivoAcimaDoLimite_DeveRetornarErro()
	{
		_conciliacao.Setup(s => s.EmpresaExiste(1))
			.Returns(true);

		var arquivo = new FormFile(
			new MemoryStream(),
			0,
			ImportacaoService.TamanhoMaximoArquivoBytes + 1,
			"arquivos",
			"grande.csv");

		var resultado = await _controller.Enviar(
			1, "2026-11",
			new List<IFormFile> { arquivo },
			CancellationToken.None);

		Assert.IsType<RedirectToActionResult>(resultado);

		Assert.Contains(
			"grande.csv: o arquivo excede 10 MB.",
			_controller.TempData["ImportacaoErro"]!.ToString());

		_importacao.Verify(s => s.ImportarAsync(
			It.IsAny<int>(),
			It.IsAny<DateOnly>(),
			It.IsAny<string>(),
			It.IsAny<Stream>(),
			It.IsAny<CancellationToken>()), Times.Never);
	}

	[Fact]
	public async Task Enviar_ComImportacaoBemSucedida_DeveRegistrarSucesso()
	{
		_conciliacao.Setup(s => s.EmpresaExiste(1))
			.Returns(true);

		_importacao.Setup(s => s.ImportarAsync(
				1,
				new DateOnly(2026, 11, 1),
				"notas.csv",
				It.IsAny<Stream>(),
				It.IsAny<CancellationToken>()))
			.ReturnsAsync(new ResultadoImportacaoDTO(
				true, 10, "notas.csv", 20, 18, 1, 1,
				"Concluido", new List<string>()));

		var arquivo = CriarArquivo("notas.csv", [1, 2, 3]);

		var resultado = await _controller.Enviar(
			1, "2026-11",
			new List<IFormFile> { arquivo },
			CancellationToken.None);

		var redirect = Assert.IsType<RedirectToActionResult>(resultado);

		Assert.Equal("Importacoes", redirect.ActionName);
		Assert.Equal("Conciliacao", redirect.ControllerName);
		Assert.Equal(1, redirect.RouteValues!["empresaId"]);

		Assert.Contains("notas.csv: Concluido",
			_controller.TempData["ImportacaoSucesso"]!.ToString());

		Assert.Null(_controller.TempData["ImportacaoErro"]);
	}

	[Fact]
	public async Task Enviar_ComImportacaoRejeitada_DeveRegistrarErro()
	{
		_conciliacao.Setup(s => s.EmpresaExiste(1))
			.Returns(true);

		_importacao.Setup(s => s.ImportarAsync(
				It.IsAny<int>(),
				It.IsAny<DateOnly>(),
				It.IsAny<string>(),
				It.IsAny<Stream>(),
				It.IsAny<CancellationToken>()))
			.ReturnsAsync(new ResultadoImportacaoDTO(
				false, null, "notas.csv", 10, 0, 10, 0,
				"Falha", new List<string> { "Arquivo inválido." }));

		var arquivo = CriarArquivo("notas.csv", [1, 2, 3]);

		var resultado = await _controller.Enviar(
			1, "2026-11",
			new List<IFormFile> { arquivo },
			CancellationToken.None);

		Assert.IsType<RedirectToActionResult>(resultado);

		var mensagem = _controller.TempData["ImportacaoErro"]!.ToString();

		Assert.Contains("notas.csv: Falha", mensagem);
		Assert.Contains("Arquivo inválido.", mensagem);
		Assert.Null(_controller.TempData["ImportacaoSucesso"]);
	}

	private static IFormFile CriarArquivo(string nome, byte[] conteudo)
	{
		var stream = new MemoryStream(conteudo);

		return new FormFile(
			stream, 0, stream.Length, "arquivos", nome);
	}
}
