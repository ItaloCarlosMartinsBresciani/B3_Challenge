using System.Net;
using System.Text.Json;

namespace InoaChallenge;

// buscar a cotação atual de um ativo na API
public class QuoteClient{
    private readonly HttpClient _clienteHttp;

    public QuoteClient(HttpClient clienteHttp){
        _clienteHttp = clienteHttp;
    }

    public async Task<Quote> GetQuoteAsync(string ativo){
        try{
            // O .SA e de um ativo da B3
            string endereco = $"https://query1.finance.yahoo.com/v8/finance/chart/{Uri.EscapeDataString(ativo)}.SA";

            using HttpRequestMessage pedido = new HttpRequestMessage(HttpMethod.Get, endereco);
            // Sem o user-Agent, o Yahoo dá código 429
            pedido.Headers.Add("User-Agent", "Mozilla/5.0");

            using HttpResponseMessage resposta = await _clienteHttp.SendAsync(pedido);

            if (resposta.StatusCode == HttpStatusCode.NotFound){
                throw new TickerNotFoundException($"Ativo '{ativo}' não encontrado.");
            }

            if (!resposta.IsSuccessStatusCode){
                throw new QuoteUnavailableException($"Não foi possível consultar a cotação: o Yahoo respondeu com o código {(int)resposta.StatusCode}.");
            }

            string texto = await resposta.Content.ReadAsStringAsync();
            using JsonDocument documento = JsonDocument.Parse(texto);
            JsonElement dados = documento.RootElement.GetProperty("chart").GetProperty("result")[0].GetProperty("meta");

            decimal preco = dados.GetProperty("regularMarketPrice").GetDecimal();
            long segundos = dados.GetProperty("regularMarketTime").GetInt64();

            return new Quote(preco, DateTimeOffset.FromUnixTimeSeconds(segundos));
        }
        catch (HttpRequestException){
            throw new QuoteUnavailableException("Não foi possível consultar a cotação. Verifique sua conexão com a internet.");
        }
        catch (TaskCanceledException){
            throw new QuoteUnavailableException("Não foi possível consultar a cotação: o Yahoo demorou demais para responder.");
        }
        catch (Exception ex) when (ex is JsonException || ex is KeyNotFoundException || ex is InvalidOperationException || ex is IndexOutOfRangeException || ex is FormatException){
            throw new QuoteUnavailableException("Não foi possível consultar a cotação: o Yahoo devolveu uma resposta inesperada.");
        }
    }
}

// O ativo não existe na API
public class TickerNotFoundException : Exception{
    public TickerNotFoundException(string mensagem) : base(mensagem){
    }
}

// Não foi possível consultar a cotação, então não se sabe se o ativo existe
public class QuoteUnavailableException : Exception{
    public QuoteUnavailableException(string mensagem) : base(mensagem){
    }
}
