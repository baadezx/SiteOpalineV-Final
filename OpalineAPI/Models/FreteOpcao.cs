namespace OpalineAPI.Models;

/// <summary>Opção de entrega configurável pelo administrador. Pedidos guardam uma cópia (nome/valor/prazo), então editar aqui não altera pedidos antigos.</summary>
public class FreteOpcao
{
    public Guid Id { get; set; }
    public string Codigo { get; set; } = string.Empty;
    public string Nome { get; set; } = string.Empty;
    public decimal Valor { get; set; }
    public int PrazoDias { get; set; }
    public bool Ativo { get; set; } = true;
}
