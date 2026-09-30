namespace AgendaE.Aplicacao.Abstracoes;

public interface IHashSenha
{
    string Gerar(string senha);
    bool Verificar(string senha, string hash);
}
