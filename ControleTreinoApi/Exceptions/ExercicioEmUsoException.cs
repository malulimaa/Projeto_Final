namespace ControleTreinoApi.Exceptions;

public class ExercicioEmUsoException : Exception
{
    public ExercicioEmUsoException()
        : base("Este exercício está vinculado a um ou mais treinos ou possui histórico de execução. Não é possível excluí-lo enquanto estiver em uso.") { }
}