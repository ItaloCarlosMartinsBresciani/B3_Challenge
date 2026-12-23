using InoaChallenge;

try{
    if (args.Length != 3){
        List<string> erroQuantidade = new List<string>();
        erroQuantidade.Add($"Eram esperados 3 argumentos, mas vieram {args.Length}.");
        return ShowErrors(erroQuantidade);
    }

    string ativo = args[0].ToUpperInvariant();
    string? erroVenda = Validator.ValidatePrice(args[1], "venda", out decimal precoVenda);
    string? erroCompra = Validator.ValidatePrice(args[2], "compra", out decimal precoCompra);

    List<string> erros = new List<string>();
    if (erroVenda != null){
        erros.Add(erroVenda);
    }
    if (erroCompra != null){
        erros.Add(erroCompra);
    }

    // Só dá para comparar os preços se os dois forem válidos
    if (erros.Count == 0){
        string? erroComparacao = Validator.ValidateSellAboveBuy(precoVenda, precoCompra);
        if (erroComparacao != null){
            erros.Add(erroComparacao);
        }
    }

    using HttpClient clienteHttp = new HttpClient();
    clienteHttp.Timeout = TimeSpan.FromSeconds(10);
    QuoteClient clienteCotacao = new QuoteClient(clienteHttp);

    // O ativo é consultado mesmo com preços inválidos, para mostrar todos os erros juntos
    try{
        await clienteCotacao.GetQuoteAsync(ativo);
    }
    catch (TickerNotFoundException ex){
        erros.Add(ex.Message);
    }
    catch (QuoteUnavailableException ex){
        Console.Error.WriteLine($"Erro: {ex.Message}");

        // Sem erro de digitação, não faz sentido mostrar o exemplo de uso
        if (erros.Count == 0){
            return 1;
        }
    }

    if (erros.Count > 0){
        return ShowErrors(erros);
    }

    AppConfig configuracao = AppConfig.Load();
    EmailSender enviador = new EmailSender(configuracao.AlertEmail!, configuracao.Smtp!);
    PriceMonitor monitor = new PriceMonitor(precoVenda, precoCompra);

    TimeSpan intervalo = TimeSpan.FromSeconds(20);
    Console.WriteLine($"Monitorando {ativo} a cada {intervalo.TotalSeconds} segundos. Aperte Ctrl+C para parar.");

    while (true){
        try{
            Quote cotacao = await clienteCotacao.GetQuoteAsync(ativo);
            PriceSituation situacao = monitor.GetSituation(cotacao.Preco);
            Console.WriteLine($"{DateTime.Now:HH:mm:ss} {ativo}: {cotacao.Preco} ({situacao})");

            if (monitor.ShouldAlert(cotacao.Preco)){
                await enviador.SendAlertAsync(ativo, situacao, cotacao, precoVenda, precoCompra);
                Console.WriteLine($"{DateTime.Now:HH:mm:ss} E-mail enviado.");
            }

            // Só chega aqui se o envio não falhou
            monitor.UpdateSituation(cotacao.Preco);
        }// o ativo já foi validado no início, então aqui é uma falha do Yahoo
        catch (Exception ex) when (ex is QuoteUnavailableException || ex is TickerNotFoundException || ex is EmailNotSentException){
            Console.Error.WriteLine($"{DateTime.Now:HH:mm:ss} Aviso: {ex.Message} Nova tentativa em {intervalo.TotalSeconds} segundos.");
        }

        await Task.Delay(intervalo);
    }
}
catch (ConfigException ex){
    Console.Error.WriteLine($"Erro: {ex.Message}");
    return 1;
}
catch (Exception ex){
    Console.Error.WriteLine($"Erro inesperado: {ex.Message}");
    return 1;
}

static int ShowErrors(List<string> erros){
    foreach (string erro in erros){
        Console.Error.WriteLine($"Erro: {erro}");
    }

    Console.Error.WriteLine();
    Console.Error.WriteLine("Uso:     stock-quote-alert.exe <ativo> <preço de venda> <preço de compra>");
    Console.Error.WriteLine("Exemplo: stock-quote-alert.exe PETR4 22.67 22.59");
    return 1;
}
