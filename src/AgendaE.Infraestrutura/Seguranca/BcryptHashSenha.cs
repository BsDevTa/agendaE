using AgendaE.Aplicacao.Abstracoes;

namespace AgendaE.Infraestrutura.Seguranca;

public sealed class BcryptHashSenha : IHashSenha
{
    public string Gerar(string senha) => BCrypt.Net.BCrypt.HashPassword(senha);
    public bool Verificar(string senha, string hash)
    {
        try { return BCrypt.Net.BCrypt.Verify(senha, hash); }
        catch (BCrypt.Net.SaltParseException) { return false; }
    }
}
