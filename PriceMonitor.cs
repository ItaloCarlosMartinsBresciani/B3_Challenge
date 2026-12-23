namespace InoaChallenge;

// loop de monitoramento e decisão de quando alertar compra/venda
public class PriceMonitor{
    private readonly decimal Compra;
    private readonly decimal Venda;
    private readonly decimal Limiar;
    private PriceSituation UltimaSituacao = PriceSituation.Neutro;

    public PriceMonitor(decimal venda, decimal compra){
        Compra = compra;
        Venda = venda;
        Limiar = (venda - compra)*0.15m;
    }

    public PriceSituation GetSituation(decimal preco){
        if (preco < Compra){
            return PriceSituation.Compra;
        }else if (preco > Venda){
            return PriceSituation.Venda;
        }

        // só sai de Venda ou Compra quando o preço se afasta da linha
        if (UltimaSituacao == PriceSituation.Venda && preco >= Venda-Limiar){
            return PriceSituation.Venda;
        }else if (UltimaSituacao == PriceSituation.Compra && preco <= Compra+Limiar){
            return PriceSituation.Compra;
        }

        if (preco <= Limiar+Compra){
            return PriceSituation.PertoCompra;
        }else if(preco >= Venda-Limiar){
            return PriceSituation.PertoVenda;
        }

        // só volta ao Neutro quando o preço se afasta da zona de perto
        bool estavaNaVenda = UltimaSituacao == PriceSituation.Venda || UltimaSituacao == PriceSituation.PertoVenda;
        bool estavaNaCompra = UltimaSituacao == PriceSituation.Compra || UltimaSituacao == PriceSituation.PertoCompra;

        if (estavaNaVenda && preco >= Venda-2*Limiar){
            return PriceSituation.PertoVenda;
        }else if (estavaNaCompra && preco <= Compra+2*Limiar){
            return PriceSituation.PertoCompra;
        }

        return PriceSituation.Neutro;
    }

    // Avisa só quando o preço entra em uma nova situação
    public bool ShouldAlert(decimal preco){
        PriceSituation situacaoNova = GetSituation(preco);

        if (situacaoNova == UltimaSituacao){
            return false;
        }

        if (situacaoNova == PriceSituation.Neutro){
            return false;
        }

        // No recuo o alerta principal já foi enviado

        if (UltimaSituacao == PriceSituation.Venda && situacaoNova == PriceSituation.PertoVenda){
            return false;
        }// a linha do gráfico veio de cima não de baixo (já estava para vender)

        if (UltimaSituacao == PriceSituation.Compra && situacaoNova == PriceSituation.PertoCompra){
            return false;
        }// veio de baixo e não de cima (já estava pra comprar)

        return true;
    }

    // Chamar só depois de enviar o e-mail ou quando não há o que avisar
    // Se o envio falha não chama, assim a próxima consulta tenta avisar de novo
    public void UpdateSituation(decimal preco){
        UltimaSituacao = GetSituation(preco);
    }
}
