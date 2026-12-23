# stock-quote-alert

Aplicação de console em C# que consulta a cotação de um ativo da B3 a cada 20 segundos e avisa por e-mail quando o preço passa do nível de venda ou cai abaixo do nível de compra. Como [features extras](#features-extras), avisa também quando o preço está perto desses níveis e evita e-mails repetidos quando ele oscila em torno deles.

## Uso

Requer o [SDK do .NET 11](https://dotnet.microsoft.com/download).

**1. Configure o e-mail.** Copie o `appsettings.example.json` com o nome `appsettings.json`, na mesma pasta, e preencha:

| Campo | Conteúdo |
|---|---|
| `AlertEmail` | E-mail que recebe os alertas |
| `Smtp.Host` e `Smtp.Port` | Servidor SMTP. O exemplo já traz os valores do Gmail |
| `Smtp.Username` e `Smtp.Password` | Acesso ao servidor SMTP |
| `Smtp.From` | E-mail remetente. No Gmail, é igual ao `Username` |

No Gmail, `Password` é uma [senha de app](https://myaccount.google.com/apppasswords), e não a senha da conta. O servidor precisa aceitar STARTTLS; a porta 465 não é suportada. O `appsettings.json` está no `.gitignore` porque contém a senha.

**2. Execute,** informando o ativo, o preço de venda e o preço de compra, com ponto decimal:

```
dotnet run -- PETR4 22.67 22.59
```

Ou compile com `dotnet build` e use o executável, em `bin/Debug/net11.0`:

```
stock-quote-alert.exe PETR4 22.67 22.59
```

O programa consulta a cotação a cada 20 segundos, até ser encerrado com `Ctrl+C`.

## Decisões

### Organização do código

Cada classe tem um uso e o `Program.cs` pega todas:


- **Coloquei os validadores em uma classe estática,** porque não guardam estado. Eles devolvem mensagens em vez de lançar exceções, o que permite reunir todos os erros antes de mostrá-los.
- **As dependências chegam pelo construtor.** O `QuoteClient` recebe o `HttpClient` pronto, o que permite reutilizar a mesma instância em todas as consultas e trocá-la por uma simulada em testes.
- **As situações são um `enum`, e não textos,** pra que um nome errado seja um erro de compilação.
- **Decidir e registrar são métodos separados.** O `ShouldAlert` só responde se é preciso avisar, e o `UpdateSituation` guarda a situação. Assim, um e-mail que falhou não é dado como enviado.
- **As exceções ficam no arquivo da classe que as lança.** São mínimas, e quem abre o arquivo vê também como aquela classe pode falhar.
- **Não implementei interfaces,** porque existe uma única implementação de cada coisa.

### Validação dos argumentos

- O programa mostra **todos** os erros de uma vez e encerra, para que o usuário corrija tudo em uma única tentativa.
- Só o ponto decimal é aceito, como no enunciado. A vírgula poderia ser confundida com separador de milhar.
- Preço zero é recusado, e o preço de venda deve ser maior que o de compra.

### API de cotação: Yahoo Finance

O Yahoo Finance não exige chave, o que facilita executar o programa na avaliação. A alternativa era a brapi.dev, que é oficial e seria mais robusta em produção, mas sem chave só atende 4 ativos.

A brapi seria escolhida se tivesse atraso menor que 60 segundos. Em um teste com o pregão aberto, em 23/12/2026, as duas mostraram cerca de 15 minutos de atraso. A brapi informa um horário de 29 a 89 segundos antes da consulta, mas seus preços coincidiram com os que o Yahoo registrou 15 minutos antes. Por exemplo, PETR4 a 40,92, informado como sendo das 16:43, estava na faixa de 40,91 a 40,92 às 16:28.

**Limitações:** a API do Yahoo não é oficial e pode mudar sem aviso. O atraso motivou o [aviso prévio](#aviso-prévio), uma das features extras.

### Intervalo de consulta: 20 segundos

No teste com PETR4, o preço no Yahoo se renovou a cada 10 a 25 segundos, aproximadamente, e o intervalo acompanha esse ritmo. Uma variação que aconteça e se desfaça entre duas consultas pode não ser percebida.

### Envio de e-mail: SmtpClient

O `SmtpClient` já vem no .NET e dispensa pacotes externos. Para código novo, a Microsoft recomenda o MailKit, que também atende servidores com SSL direto na porta 465.

### Tratamento de falhas

- **Ao iniciar:** exceções diferentes separam "o ativo não existe" de "não foi possível consultar", para que uma queda de conexão não pareça um erro de digitação. Nos dois casos, o programa avisa e encerra.
- **Durante o monitoramento:** o programa avisa na tela e tenta de novo na próxima consulta.
- **No envio do e-mail:** o alerta só é marcado como enviado depois que o e-mail sai. Se o envio falhar, a próxima consulta tenta de novo. Se antes disso o preço voltar ao neutro, aquele alerta não é enviado.

### Quando enviar e-mail

O e-mail sai apenas quando o preço **entra** em uma situação, e não a cada consulta. Com venda em 30 e compra em 20:

| Situação | Entra | Sai |
|---|---|---|
| Vender | Acima de 30 | Abaixo de 28,50 |
| Comprar | Abaixo de 20 | Acima de 21,50 |

A diferença entre entrar e sair é a [folga](#folga-de-15-contra-e-mails-repetidos), uma das features extras.

### Features extras

O enunciado não pede estas duas funcionalidades. A folga evita e-mails repetidos, e o aviso prévio compensa parte do atraso da cotação.

#### Folga de 15% contra e-mails repetidos

Um preço oscilando em cima de um limite entraria e sairia da mesma situação várias vezes, com um e-mail a cada entrada. Por isso, sair é mais difícil do que entrar, como em um ar-condicionado que liga em 26° e só desliga em 24°. Essa diferença é a folga (histerese), e ela vale 15% da distância entre as linhas.

No exemplo, o preço entra em "vender" acima de 30, mas só sai abaixo de 28,50:

```
Preço
30,10 |    1       3       5               7
30,00 |--------------------------------------------  acima daqui, entra em "vender"
29,90 |        2       4
      |                                              entre as linhas, nada muda
28,50 |--------------------------------------------  abaixo daqui, sai de "vender"
28,40 |                        6

Os números indicam a ordem das consultas.
```

| Consulta | Preço | Sem folga | Com folga |
|---|---|---|---|
| 1 | 30,10 | **E-mail** | **E-mail** |
| 2 | 29,90 | Saiu de "vender" | Continua em "vender" |
| 3 | 30,10 | **E-mail** repetido | - |
| 4 | 29,90 | Saiu de "vender" | Continua em "vender" |
| 5 | 30,10 | **E-mail** repetido | - |
| 6 | 28,40 | Continua fora | Saiu de "vender" |
| 7 | 30,10 | **E-mail** | **E-mail**, porque é uma nova subida |
| | **Total** | **4 e-mails** | **2 e-mails** |

**Por que folga, e por que 15%:** ela foi comparada com um tempo mínimo entre e-mails iguais, em uma simulação com 5 dias de preços por minuto de PETR4, VALE3 e MGLU3 e duas distâncias entre linhas para cada ativo. Os números incluem os avisos prévios:

| Regra | E-mails | Redução |
|---|---|---|
| Sem controle de repetição | 392 | - |
| Folga de 7,5% | 185 | 53% |
| **Folga de 15% (escolhida)** | **124** | **68%** |
| Folga de 30% | 81 | 79% |
| Tempo mínimo de 10 min | 252 | 36% |
| Tempo mínimo de 30 min | 177 | 55% |

O tempo mínimo foi descartado porque reduz menos e pode bloquear um alerta de venda ou compra mesmo quando o preço se afastou e voltou. A folga de 30% envia menos e-mails, mas pode ignorar recuos reais do preço.

**Limitações:** a simulação usa um preço por minuto, e não um a cada 20 segundos, então os números reais serão diferentes. Linhas muito próximas geram mais e-mails. Não há lembrete se o preço permanecer muito tempo na mesma situação.

#### Aviso prévio

**Motivo:** a cotação chega com cerca de 15 minutos de atraso. Quando o alerta de venda ou compra sai, o preço já pode ter passado da linha há algum tempo.

**Solução:** um e-mail a mais avisa que o preço está **perto** de uma das linhas, para que o usuário se prepare antes. O aviso não elimina o atraso, mas dá uma margem de reação.

A zona de aviso ocupa 15% da distância entre as linhas, do lado de dentro, e tem a sua própria folga. Com venda em 30 e compra em 20:

| Situação | Entra | Sai |
|---|---|---|
| Perto da venda | A partir de 28,50, subindo | Abaixo de 27 |
| Perto da compra | A partir de 21,50, descendo | Acima de 23 |

Um preço vindo do neutro e oscilando em torno de 28,50 gera um único aviso até se afastar de verdade:

| Consulta | Preço | Situação | E-mail |
|---|---|---|---|
| 1 | 28,50 | Entrou em "perto da venda" | **Sim** |
| 2 a 5 | 28,40, 28,60, 27,00 e 28,50 | Continua em "perto da venda" | - |
| 6 | 26,90 | Voltou ao neutro | - |
| 7 | 28,50 | Entrou em "perto da venda" | **Sim**, porque é uma nova aproximação |

Não há aviso prévio no recuo, de "vender" para "perto da venda" ou de "comprar" para "perto da compra", porque o alerta principal já foi enviado.

Também por causa do atraso, todo e-mail informa o horário da cotação. Se ela tiver mais de 30 minutos, o texto avisa que a bolsa parece estar fechada.


## Uso de IA  (Claude)

**O que a IA fez:**

- **Código:** escreveu a estrutura inicial de arquivos do primeiro Commit (a partir das minhas decisões), e me guiou/ajudou a implementar a consulta da cotação e o envio de e-mail de forma automática. Além de me ajudar no tratamento de erros e consulta de boas práticas.
- **Testes e texto:** executou a comparação entre as APIs, a simulação da folga e os testes do programa, e redigiu este README com base no meu texto de decisões e os outputs de WriteLine, returns (principalmente o do EmailSender.cs para ficar boninitinho akakak) e melhorou alguns comentários.