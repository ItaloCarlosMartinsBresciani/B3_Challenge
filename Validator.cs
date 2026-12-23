using System.Globalization;
using System.Net.Mail;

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

    // voltar os erros da config
    public static List<string> ValidateConfig(AppConfig configuracao){
        List<string> erros = new List<string>();

        if (!MailAddress.TryCreate(configuracao.AlertEmail, out _)){
            erros.Add("AlertEmail deve ser um e-mail válido.");
        }

        if (configuracao.Smtp == null){
            erros.Add("Falta a seção Smtp.");
            return erros;
        }

        if (string.IsNullOrWhiteSpace(configuracao.Smtp.Host)){
            erros.Add("Smtp.Host não pode ficar vazio.");
        }

        // O SmtpClient não funciona com a porta 465
        if (configuracao.Smtp.Port == 465){
            erros.Add("Smtp.Port 465 não é suportada. Use a 587.");
        }else if (configuracao.Smtp.Port < 1 || configuracao.Smtp.Port > 65535){
            erros.Add("Smtp.Port deve ser um número de 1 a 65535");
        }//não tem fora desse intervalo

        if (string.IsNullOrWhiteSpace(configuracao.Smtp.Username)){
            erros.Add("Smtp.Username não pode ficar vazio.");
        }

        if (string.IsNullOrWhiteSpace(configuracao.Smtp.Password)){
            erros.Add("Smtp.Password não pode ficar vazio.");
        }

        if (!MailAddress.TryCreate(configuracao.Smtp.From, out _)){
            erros.Add("Smtp.From deve ser um e-mail válido.");
        }

        return erros;
    }
}
