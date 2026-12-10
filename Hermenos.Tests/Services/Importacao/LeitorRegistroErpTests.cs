
using System.Text;
using Hermenos.Services.Importacao;
using Xunit;

namespace Hermenos.Tests.Services.Importacao;

public sealed class LeitorRegistroErpTests
{
	private static ResultadoLeituraErp Ler(string conteudo, string formato)
	{
		using var stream = new MemoryStream(Encoding.UTF8.GetBytes(conteudo));
		return LeitorRegistroErp.Ler(stream, formato);
	}

	private const string ChaveValida = "12345678901234567890123456789012345678901234";

	[Fact]
	public void Ler_DeveExtrairDadosDeUmCsvValido()
	{
		var csv = """
        numero;chave;fornecedor;emissao;valor;quantidade;situacao
        123;12345678901234567890123456789012345678901234;Fornecedor Teste;2026-10-15;150.50;3;Ativo
        """;

		var resultado = Ler(csv, "CSV");

		var linha = Assert.Single(resultado.Linhas);

		Assert.Equal("123", linha.Numero);
		Assert.Equal(ChaveValida, linha.Chave);
		Assert.Equal("Fornecedor Teste", linha.Fornecedor);
		Assert.Equal(150.50m, linha.Valor);
		Assert.Equal(3m, linha.Quantidade);
		Assert.False(linha.Cancelado);
		Assert.NotNull(linha.Emissao);
		Assert.Empty(resultado.Erros);
	}

	[Fact]
	public void Ler_DeveReconhecerSinonimosNosCabecalhosCsv()
	{
		var csv = """
        NumeroDocumento;NomeFornecedor;DataEmissao;ValorTotal;QuantidadeItens
        456;Fornecedor ABC;2026-10-20;250.00;5
        """;

		var resultado = Ler(csv, "CSV");

		var linha = Assert.Single(resultado.Linhas);

		Assert.Equal("456", linha.Numero);
		Assert.Equal("Fornecedor ABC", linha.Fornecedor);
		Assert.Equal(250m, linha.Valor);
		Assert.Equal(5m, linha.Quantidade);
	}

	[Fact]
	public void Ler_DeveReconhecerCsvComVirgula()
	{
		var csv = """
        numero,fornecedor,valor
        123,Fornecedor Teste,150.50
        """;

		var resultado = Ler(csv, "CSV");

		var linha = Assert.Single(resultado.Linhas);

		Assert.Equal("123", linha.Numero);
		Assert.Equal("Fornecedor Teste", linha.Fornecedor);
		Assert.Equal(150.50m, linha.Valor);
	}

	[Fact]
	public void Ler_DevePreservarSeparadorDentroDeCampoEntreAspas()
	{
		var csv = """
        numero;fornecedor;valor
        123;"Fornecedor; Teste";150.50
        """;

		var resultado = Ler(csv, "CSV");

		var linha = Assert.Single(resultado.Linhas);

		Assert.Equal("Fornecedor; Teste", linha.Fornecedor);
	}

	[Fact]
	public void Ler_DeveIdentificarRegistroCancelado()
	{
		var csv = """
        numero;situacao
        123;Cancelado
        """;

		var resultado = Ler(csv, "CSV");

		var linha = Assert.Single(resultado.Linhas);

		Assert.True(linha.Cancelado);
	}

	[Fact]
	public void Ler_DeveInformarErroQuandoCabecalhoNaoPossuirNumero()
	{
		var csv = """
        fornecedor;valor
        Fornecedor Teste;150.00
        """;

		var resultado = Ler(csv, "CSV");

		Assert.Empty(resultado.Linhas);
		Assert.Contains(resultado.Erros,
			erro => erro.Contains("Cabeçalho sem a coluna"));
	}

	[Fact]
	public void Ler_DeveInformarErroQuandoNumeroEstiverAusente()
	{
		var csv = """
        numero;valor
        ;150.00
        """;

		var resultado = Ler(csv, "CSV");

		Assert.Empty(resultado.Linhas);
		Assert.Contains(resultado.Erros,
			erro => erro.Contains("número do documento ausente"));
	}

	[Fact]
	public void Ler_DeveInformarErroQuandoValorForInvalido()
	{
		var csv = """
        numero;valor
        123;valor-invalido
        """;

		var resultado = Ler(csv, "CSV");

		Assert.Empty(resultado.Linhas);
		Assert.Contains(resultado.Erros,
			erro => erro.Contains("valor inválido"));
	}

	[Fact]
	public void Ler_DeveInformarErroQuandoDataForInvalida()
	{
		var csv = """
        numero;emissao
        123;data-invalida
        """;

		var resultado = Ler(csv, "CSV");

		Assert.Empty(resultado.Linhas);
		Assert.Contains(resultado.Erros,
			erro => erro.Contains("data de emissão inválida"));
	}

	[Fact]
	public void Ler_DeveInformarErroQuandoQuantidadeForInvalida()
	{
		var csv = """
        numero;quantidade
        123;quantidade-invalida
        """;

		var resultado = Ler(csv, "CSV");

		Assert.Empty(resultado.Linhas);
		Assert.Contains(resultado.Erros,
			erro => erro.Contains("quantidade inválida"));
	}

	[Fact]
	public void Ler_DeveLerJsonComListaNaRaiz()
	{
		var json = """
        [
            {
                "numero": "123",
                "chave": "12345678901234567890123456789012345678901234",
                "fornecedor": "Fornecedor Teste",
                "emissao": "2026-10-15",
                "valor": 150.50,
                "quantidade": 3,
                "situacao": "Ativo"
            }
        ]
        """;

		var resultado = Ler(json, "JSON");

		var linha = Assert.Single(resultado.Linhas);

		Assert.Equal("123", linha.Numero);
		Assert.Equal(ChaveValida, linha.Chave);
		Assert.Equal("Fornecedor Teste", linha.Fornecedor);
		Assert.Equal(150.50m, linha.Valor);
		Assert.Equal(3m, linha.Quantidade);
		Assert.False(linha.Cancelado);
		Assert.Empty(resultado.Erros);
	}

	[Fact]
	public void Ler_DeveLerJsonComListaDentroDeObjeto()
	{
		var json = """
        {
            "registros": [
                {
                    "numeroDocumento": "456",
                    "nomeFornecedor": "Fornecedor ABC",
                    "valorTotal": 250.00
                }
            ]
        }
        """;

		var resultado = Ler(json, "JSON");

		var linha = Assert.Single(resultado.Linhas);

		Assert.Equal("456", linha.Numero);
		Assert.Equal("Fornecedor ABC", linha.Fornecedor);
		Assert.Equal(250m, linha.Valor);
	}

	[Fact]
	public void Ler_DeveIdentificarCancelamentoNoJson()
	{
		var json = """
        [
            {
                "numero": "123",
                "status": "Cancelado"
            }
        ]
        """;

		var resultado = Ler(json, "JSON");

		var linha = Assert.Single(resultado.Linhas);

		Assert.True(linha.Cancelado);
	}

	[Fact]
	public void Ler_DeveIgnorarCamposDesconhecidosNoJson()
	{
		var json = """
        [
            {
                "numero": "123",
                "campoPersonalizado": "ignorado",
                "valor": 100
            }
        ]
        """;

		var resultado = Ler(json, "JSON");

		var linha = Assert.Single(resultado.Linhas);

		Assert.Equal("123", linha.Numero);
		Assert.Equal(100m, linha.Valor);
	}

	[Fact]
	public void Ler_DeveInformarErroQuandoJsonForInvalido()
	{
		var resultado = Ler("{ json inválido", "JSON");

		Assert.Empty(resultado.Linhas);
		Assert.Single(resultado.Erros);
	}

	[Fact]
	public void Ler_DeveInformarErroQuandoJsonNaoPossuirLista()
	{
		var resultado = Ler("""{"numero": "123"}""", "JSON");

		Assert.Empty(resultado.Linhas);
		Assert.Contains(resultado.Erros,
			erro => erro.Contains("lista de registros"));
	}

	[Fact]
	public void Ler_DeveInformarQuandoArquivoCsvEstiverVazio()
	{
		var resultado = Ler("", "CSV");

		Assert.Empty(resultado.Linhas);
		Assert.Contains("O arquivo está vazio.", resultado.Erros);
	}

	[Fact]
	public void Ler_DeveInformarQuandoNaoHouverRegistros()
	{
		var resultado = Ler("numero;valor", "CSV");

		Assert.Empty(resultado.Linhas);
		Assert.Contains("Nenhum registro encontrado no arquivo.", resultado.Erros);
	}

	[Fact]
	public void Ler_DeveIgnorarChaveDeAcessoComTamanhoInvalido()
	{
		var csv = """
        numero;chave
        123;123456
        """;

		var resultado = Ler(csv, "CSV");

		var linha = Assert.Single(resultado.Linhas);

		Assert.Null(linha.Chave);
	}
}
