using InoaChallenge;

try{
    if (args.Length != 3){
        List<string> erroQuantidade = new List<string>();
        erroQuantidade.Add($"Eram esperados 3 argumentos, mas vieram {args.Length}.");
        return ShowErrors(erroQuantidade);
    }

    string ativo = args[0];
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

    if (erros.Count > 0){
        return ShowErrors(erros);
    }

    // validar o ativo pelo QuoteClient e iniciar o monitoramento
    Console.WriteLine($"Ativo: {ativo}");
    Console.WriteLine($"Venda: {precoVenda}");
    Console.WriteLine($"Compra: {precoCompra}");
    return 0;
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
