
using Hermenos.Services.Importacao;
using Xunit;

namespace Hermenos.Tests.Services.Importacao;

public sealed class TextoUtilTests
{
	[Theory]
	[InlineData("12.345.678/0001-90", "12345678000190")]
	[InlineData("ABC123DEF456", "123456")]
	[InlineData(null, "")]
	[InlineData("", "")]
	public void Digitos_DeveManterSomenteNumeros(string? entrada, string esperado)
	{
		var resultado = TextoUtil.Digitos(entrada);

		Assert.Equal(esperado, resultado);
	}

	[Theory]
	[InlineData("  João da Silva  ", "joaodasilva")]
	[InlineData("AÇÃO & COMÉRCIO", "acaocomercio")]
	[InlineData("Fornecedor-123 / Teste", "fornecedor123teste")]
	[InlineData(null, "")]
	[InlineData("", "")]
	[InlineData("   ", "")]
	public void Normalizar_DeveRemoverAcentosEspacosESimbolos(
		string? entrada, string esperado)
	{
		var resultado = TextoUtil.Normalizar(entrada);

		Assert.Equal(esperado, resultado);
	}

	[Theory]
	[InlineData("000123", "123")]
	[InlineData("000000", "0")]
	[InlineData("123", "123")]
	[InlineData("  00123  ", "123")]
	[InlineData(null, "")]
	[InlineData("", "")]
	public void NormalizarNumero_DeveRemoverZerosIniciais(
		string? entrada, string esperado)
	{
		var resultado = TextoUtil.NormalizarNumero(entrada);

		Assert.Equal(esperado, resultado);
	}

	[Theory]
	[InlineData("12345678000190", "12.345.678/0001-90")]
	[InlineData("12345678901", "12345678901")]
	[InlineData("", "")]
	public void FormatarCnpj_DeveFormatarQuandoPossuir14Digitos(
		string entrada, string esperado)
	{
		var resultado = TextoUtil.FormatarCnpj(entrada);

		Assert.Equal(esperado, resultado);
	}

	[Theory]
	[InlineData("HERMENOS", 5, "HERME")]
	[InlineData("HERMENOS", 8, "HERMENOS")]
	[InlineData("HERMENOS", 0, "")]
	[InlineData(null, 10, "")]
	[InlineData("", 10, "")]
	public void Limitar_DeveRespeitarTamanhoMaximo(
		string? entrada, int maximo, string esperado)
	{
		var resultado = TextoUtil.Limitar(entrada, maximo);

		Assert.Equal(esperado, resultado);
	}

	[Theory]
	[InlineData("150,50", 150.50)]
	[InlineData("1.500,75", 1500.75)]
	[InlineData("1,500.75", 1500.75)]
	[InlineData("1500.75", 1500.75)]
	[InlineData("R$ 1.500,75", 1500.75)]
	[InlineData("-150,50", -150.50)]
	[InlineData("1.234.567", 1234567)]
	public void ParseDecimal_DeveConverterValoresValidos(
		string entrada, decimal esperado)
	{
		var resultado = TextoUtil.ParseDecimal(entrada);

		Assert.Equal(esperado, resultado);
	}

	[Theory]
	[InlineData(null)]
	[InlineData("")]
	[InlineData("   ")]
	[InlineData("valor inválido")]
	[InlineData("R$ abc")]
	public void ParseDecimal_DeveRetornarNuloParaValoresInvalidos(
		string? entrada)
	{
		var resultado = TextoUtil.ParseDecimal(entrada);

		Assert.Null(resultado);
	}

	[Theory]
	[InlineData("15/10/2026", 2026, 10, 15)]
	[InlineData("5/1/2026", 2026, 1, 5)]
	[InlineData("2026-10-15", 2026, 10, 15)]
	[InlineData("15-10-2026", 2026, 10, 15)]
	[InlineData("2026-10-15T10:30:00", 2026, 10, 15)]
	[InlineData("2026-10-15 10:30:00", 2026, 10, 15)]
	public void ParseData_DeveConverterFormatosValidos(
		string entrada, int ano, int mes, int dia)
	{
		var resultado = TextoUtil.ParseData(entrada);

		Assert.Equal(new DateTime(ano, mes, dia), resultado);
	}

	[Theory]
	[InlineData(null)]
	[InlineData("")]
	[InlineData("   ")]
	[InlineData("2026/10/15")]
	[InlineData("31/02/2026")]
	[InlineData("data inválida")]
	public void ParseData_DeveRetornarNuloParaDatasInvalidas(
		string? entrada)
	{
		var resultado = TextoUtil.ParseData(entrada);

		Assert.Null(resultado);
	}

	[Fact]
	public void ComoUtc_DeveDefinirKindUtcERemoverHorario()
	{
		var entrada = new DateTime(
			2026, 10, 15, 18, 45, 30, DateTimeKind.Local);

		var resultado = TextoUtil.ComoUtc(entrada);

		Assert.Equal(new DateTime(2026, 10, 15), resultado);
		Assert.Equal(DateTimeKind.Utc, resultado.Kind);
	}
}
