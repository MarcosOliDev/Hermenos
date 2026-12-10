
using System.Text;
using Hermenos.Services.Importacao;
using Xunit;

namespace Hermenos.Tests.Services.Importacao;

public sealed class LeitorNFeXmlTests
{
	private static ResultadoLeituraXml LerXml(string xml)
	{
		using var stream = new MemoryStream(Encoding.UTF8.GetBytes(xml));
		return LeitorNFeXml.Ler(stream);
	}

	private static string CriarNota(
		string chave,
		string numero = "123",
		string modelo = "55",
		string data = "2026-10-15T10:30:00-03:00",
		string valor = "150.50")
	{
		return $"""
        <infNFe Id="NFe{chave}">
            <ide>
                <nNF>{numero}</nNF>
                <mod>{modelo}</mod>
                <dhEmi>{data}</dhEmi>
            </ide>
            <emit>
                <CNPJ>12345678000190</CNPJ>
                <xNome>Fornecedor Teste</xNome>
            </emit>
            <dest>
                <CNPJ>98765432000110</CNPJ>
                <xNome>Empresa Teste</xNome>
            </dest>
            <det nItem="1"><prod><cProd>001</cProd></prod></det>
            <det nItem="2"><prod><cProd>002</cProd></prod></det>
            <total>
                <ICMSTot>
                    <vNF>{valor}</vNF>
                </ICMSTot>
            </total>
        </infNFe>
        """;
	}

	private const string ChaveValida = "12345678901234567890123456789012345678901234";

	[Fact]
	public void Ler_DeveExtrairDadosDeUmaNFeValida()
	{
		var resultado = LerXml($"<nfeProc>{CriarNota(ChaveValida)}</nfeProc>");

		var nota = Assert.Single(resultado.Notas);

		Assert.Equal(ChaveValida, nota.Chave);
		Assert.Equal("123", nota.Numero);
		Assert.Equal("NF-e", nota.Tipo);
		Assert.Equal(150.50m, nota.Valor);
		Assert.Equal(2, nota.QuantidadeItens);
		Assert.Equal("12345678000190", nota.EmitenteCnpj);
		Assert.Equal("Fornecedor Teste", nota.EmitenteNome);
		Assert.Equal("98765432000110", nota.DestinatarioCnpj);
		Assert.Equal("Empresa Teste", nota.DestinatarioNome);
		Assert.False(nota.Cancelada);
		Assert.Empty(resultado.Erros);
	}

	[Fact]
	public void Ler_DeveIdentificarNFCePeloModelo65()
	{
		var resultado = LerXml($"<nfeProc>{CriarNota(ChaveValida, modelo: "65")}</nfeProc>");

		var nota = Assert.Single(resultado.Notas);

		Assert.Equal("NFC-e", nota.Tipo);
	}

	[Fact]
	public void Ler_DeveLerXmlComNamespace()
	{
		var xml = $"""
        <nfeProc xmlns="http://www.portalfiscal.inf.br/nfe">
            {CriarNota(ChaveValida)}
        </nfeProc>
        """;

		var resultado = LerXml(xml);

		Assert.Single(resultado.Notas);
		Assert.Empty(resultado.Erros);
	}

	[Fact]
	public void Ler_DeveInformarErroQuandoChaveForInvalida()
	{
		var resultado = LerXml("<nfeProc><infNFe Id=\"NFe123\"><ide /></infNFe></nfeProc>");

		Assert.Empty(resultado.Notas);
		Assert.Contains(resultado.Erros,
			erro => erro.Contains("chave de acesso válida"));
	}

	[Fact]
	public void Ler_DeveInformarErroQuandoNumeroEstiverAusente()
	{
		var resultado = LerXml(
			$"<nfeProc>{CriarNota(ChaveValida, numero: "")}</nfeProc>");

		Assert.Empty(resultado.Notas);
		Assert.Contains(resultado.Erros,
			erro => erro.Contains("número da nota ausente"));
	}

	[Fact]
	public void Ler_DeveInformarErroQuandoDataForInvalida()
	{
		var resultado = LerXml(
			$"<nfeProc>{CriarNota(ChaveValida, data: "data-invalida")}</nfeProc>");

		Assert.Empty(resultado.Notas);
		Assert.Contains(resultado.Erros,
			erro => erro.Contains("data de emissão inválida"));
	}

	[Fact]
	public void Ler_DeveInformarErroQuandoValorForInvalido()
	{
		var resultado = LerXml(
			$"<nfeProc>{CriarNota(ChaveValida, valor: "valor-invalido")}</nfeProc>");

		Assert.Empty(resultado.Notas);
		Assert.Contains(resultado.Erros,
			erro => erro.Contains("valor total inválido"));
	}

	[Fact]
	public void Ler_DeveIdentificarCancelamentoPorProtocolo()
	{
		var xml = $"""
        <nfeProc>
            <protNFe>
                <infProt>
                    <chNFe>{ChaveValida}</chNFe>
                    <cStat>101</cStat>
                </infProt>
            </protNFe>
            {CriarNota(ChaveValida)}
        </nfeProc>
        """;

		var resultado = LerXml(xml);

		var nota = Assert.Single(resultado.Notas);

		Assert.True(nota.Cancelada);
		Assert.Contains(ChaveValida, resultado.ChavesCanceladas);
	}

	[Fact]
	public void Ler_DeveIdentificarCancelamentoPorEvento()
	{
		var xml = $"""
        <nfeProc>
            <evento>
                <infEvento>
                    <chNFe>{ChaveValida}</chNFe>
                    <tpEvento>110111</tpEvento>
                </infEvento>
            </evento>
            {CriarNota(ChaveValida)}
        </nfeProc>
        """;

		var resultado = LerXml(xml);

		var nota = Assert.Single(resultado.Notas);

		Assert.True(nota.Cancelada);
		Assert.Contains(ChaveValida, resultado.ChavesCanceladas);
	}

	[Fact]
	public void Ler_DeveRetornarErroQuandoXmlForMalformado()
	{
		var resultado = LerXml("<nfeProc><infNFe>");

		Assert.Empty(resultado.Notas);
		Assert.Single(resultado.Erros);
		Assert.Contains("XML inválido", resultado.Erros[0]);
	}

	[Fact]
	public void Ler_DeveInformarQuandoNenhumaNFeForEncontrada()
	{
		var resultado = LerXml("<arquivo><dados>Sem notas</dados></arquivo>");

		Assert.Empty(resultado.Notas);
		Assert.Contains(resultado.Erros,
			erro => erro.Contains("Nenhuma NF-e encontrada"));
	}
}
