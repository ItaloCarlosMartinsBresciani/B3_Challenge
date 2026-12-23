using System.Text.Json;

namespace InoaChallenge;

// representar appsettings.json com os nomes das propriedades são iguais aos do arquivo
public class AppConfig{
    public string? AlertEmail { get; set; }
    public SmtpConfig? Smtp { get; set; }

    public static AppConfig Load(){
        // Procura ao lado do executável, e não na pasta de onde ele foi chamado
        string caminho = Path.Combine(AppContext.BaseDirectory, "appsettings.json");

        try{
            string texto = File.ReadAllText(caminho);
            AppConfig? configuracao = JsonSerializer.Deserialize<AppConfig>(texto);

            if (configuracao == null){
                throw new ConfigException("O appsettings.json está vazio.");
            }

            List<string> erros = Validator.ValidateConfig(configuracao);
            if (erros.Count > 0){
                throw new ConfigException("Corrija o appsettings.json:\n- " + string.Join("\n- ", erros));
            }

            return configuracao;
        }
        catch (FileNotFoundException){
            throw new ConfigException("Arquivo appsettings.json não encontrado. Copie o appsettings.example.json com esse nome, preencha e compile de novo.");
        }
        catch (JsonException ex){
            throw new ConfigException($"O appsettings.json tem um erro de escrita perto da linha {ex.LineNumber + 1}.");
        }
    }
}

public class SmtpConfig{
    public string? Host { get; set; }
    public int Port { get; set; }
    public string? Username { get; set; }
    public string? Password { get; set; }
    public string? From { get; set; }
}

// O appsettings.json não existe ou está preenchido errado
public class ConfigException : Exception{
    public ConfigException(string mensagem) : base(mensagem){
    }
}
