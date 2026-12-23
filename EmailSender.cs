using System.Globalization;
using System.Net;
using System.Net.Mail;
using System.Security.Authentication;

namespace InoaChallenge;

// enviar os alertas por SMTP
public class EmailSender{
    private readonly string _destino;
    private readonly SmtpConfig _smtp;
    private readonly CultureInfo _brasil = new CultureInfo("pt-BR");

    public EmailSender(string destino, SmtpConfig smtp){
        _destino = destino;
        _smtp = smtp;
    }

    public async Task SendAlertAsync(string ativo, PriceSituation situacao, Quote cotacao, decimal precoVenda, decimal precoCompra){
        try{
            string assunto = CreateSubject(ativo, situacao, cotacao);
            string texto = CreateBody(ativo, situacao, cotacao, precoVenda, precoCompra);

            using MailMessage mensagem = new MailMessage(_smtp.From!, _destino, assunto, texto);
            using SmtpClient clienteSmtp = new SmtpClient(_smtp.Host, _smtp.Port);
            clienteSmtp.EnableSsl = true;
            clienteSmtp.Credentials = new NetworkCredential(_smtp.Username, _smtp.Password);

            // O Timeout do SmtpClient não vale para o envio assíncrono
            using CancellationTokenSource limite = new CancellationTokenSource(TimeSpan.FromSeconds(30));
            await clienteSmtp.SendMailAsync(mensagem, limite.Token);
        }
        catch (OperationCanceledException){
            throw new EmailNotSentException("Não foi possível enviar o e-mail: o servidor SMTP demorou demais para responder.");
        }
        catch (Exception ex) when (ex is SmtpException || ex is AuthenticationException || ex is IOException){
            // GetBaseException pega a causa original, pois a mensagem do SmtpClient é genérica
            throw new EmailNotSentException($"Não foi possível enviar o e-mail. Verifique sua conexão e os dados de SMTP no appsettings.json. Detalhe: {ex.GetBaseException().Message}");
        }
    }

    private string CreateSubject(string ativo, PriceSituation situacao, Quote cotacao){
        string preco = cotacao.Preco.ToString("C", _brasil);

        if (situacao == PriceSituation.Venda){
            return $"{ativo}: hora de vender, a {preco}";
        }else if (situacao == PriceSituation.Compra){
            return $"{ativo}: hora de comprar, a {preco}";
        }else if (situacao == PriceSituation.PertoVenda){
            return $"{ativo}: perto do preço de venda, a {preco}";
        }else{
            return $"{ativo}: perto do preço de compra, a {preco}";
        }
    }

    private string CreateBody(string ativo, PriceSituation situacao, Quote cotacao, decimal precoVenda, decimal precoCompra){
        string preco = cotacao.Preco.ToString("C", _brasil);
        string venda = precoVenda.ToString("C", _brasil);
        string compra = precoCompra.ToString("C", _brasil);
        string conselho;

        if (situacao == PriceSituation.Venda){
            conselho = $"{ativo} está a {preco}, acima do seu preço de venda ({venda}).\nAconselhamos a venda.";
        }else if (situacao == PriceSituation.Compra){
            conselho = $"{ativo} está a {preco}, abaixo do seu preço de compra ({compra}).\nAconselhamos a compra.";
        }else if (situacao == PriceSituation.PertoVenda){
            conselho = $"{ativo} está a {preco}, perto do seu preço de venda ({venda}).\nAinda não é hora de vender, mas fique atento.";
        }else{
            conselho = $"{ativo} está a {preco}, perto do seu preço de compra ({compra}).\nAinda não é hora de comprar, mas fique atento.";
        }

        TimeZoneInfo fusoBrasilia = TimeZoneInfo.FindSystemTimeZoneById("America/Sao_Paulo");
        DateTimeOffset horario = TimeZoneInfo.ConvertTime(cotacao.Horario, fusoBrasilia);
        double atraso = Math.Round((DateTimeOffset.UtcNow - cotacao.Horario).TotalMinutes);
        string aviso;

        // Com a bolsa aberta, o atraso normal do Yahoo é de cerca de 15 minutos
        if (atraso > 30){
            aviso = $"Atenção: a bolsa parece estar fechada. Este é o preço do último negócio, de {horario:dd/MM/yyyy} às {horario:HH:mm} (horário de Brasília).";
        }else{
            aviso = $"Atenção: este preço é de {horario:dd/MM/yyyy} às {horario:HH:mm} (horário de Brasília), {atraso} min antes do envio deste e-mail. O preço atual pode ser diferente.";
        }

        return conselho + "\n\n"
            + aviso + "\n\n"
            + "Seus preços de referência:\n"
            + $"Venda: {venda}\n"
            + $"Compra: {compra}\n";
    }
}


public class EmailNotSentException : Exception{
    public EmailNotSentException(string mensagem) : base(mensagem){
    }
}// aqui o e-mail não foi enviado, "não posso riscar a tarefa sem que ela ainda esteja concluida" 
