namespace ControleTreinoApi.Exceptions;

// Regra de negócio violada na entrada (ex.: ordem repetida). A resposta é 400 apontando o campo.
public class ValidacaoException(string campo, string mensagem) : Exception(mensagem)
{
    public string Campo { get; } = campo;
}
