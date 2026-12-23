namespace InoaChallenge;

// Preço de um ativo e o horário em que ele foi negociado
public class Quote{
    public decimal Preco { get; }
    public DateTimeOffset Horario { get; }

    public Quote(decimal preco, DateTimeOffset horario){
        Preco = preco;
        Horario = horario;
    }
}
