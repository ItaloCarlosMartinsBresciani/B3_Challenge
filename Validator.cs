using System.Globalization;

namespace InoaChallenge;

// Cada validador devolve a mensagem de erro ou null se tiver tudo certo
public static class Validator{
    public static string? ValidatePrice(string texto, string nome, out decimal preco){
        try{
            // AllowDecimalPoint recusa a vírgula, o padrão do Parse leria "22,67" como 2267
            preco = decimal.Parse(texto, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture);

            if (preco <= 0){
                return $"Preço de {nome} inválido: '{texto}'. Deve ser maior que zero.";
            }

            return null;
        }// cai aqui se o parse falha
        catch (Exception ex) when (ex is FormatException || ex is OverflowException){
            preco = 0;
            return $"Preço de {nome} inválido: '{texto}'. Use apenas números e ponto, como 22.67."; // Fica mais fácil de digitar do que incluir, para separar unidades de milhares
        }
    }

    public static string? ValidateSellAboveBuy(decimal precoVenda, decimal precoCompra){
        if (precoVenda <= precoCompra){
            return "O preço de venda deve ser maior que o preço de compra.";
        }

        return null;
    }
}
