using Opaline_PF.Models;

namespace Opaline_PF.Services;

/// <summary>
/// TEXTOS DAS PÁGINAS INSTITUCIONAIS (Privacidade, Trocas e Devoluções, Termos de Uso).
/// Para atualizar: edite apenas este arquivo. Cada página é uma lista de seções (título + parágrafos + itens).
///
/// ATENÇÃO: são RASCUNHOS-BASE, elaborados a partir da legislação aplicável (CDC – Lei 8.078/1990,
/// Decreto 7.962/2013 do comércio eletrônico, LGPD – Lei 13.709/2018, Marco Civil – Lei 12.965/2014).
/// NÃO são parecer jurídico e NÃO contêm políticas comerciais inventadas: tudo que depende de decisão
/// da loja está marcado como "[A DEFINIR PELA LOJA]". Revise com a responsável/advogado antes de publicar
/// e remova o aviso (propriedade ExibirAvisoRascunho) quando o texto estiver aprovado.
/// </summary>
public static class ConteudoInstitucional
{
    /// <summary>Mude para false quando os textos forem revisados e aprovados pela loja.</summary>
    public const bool ExibirAvisoRascunho = true;

    public const string Pendente = "[A DEFINIR PELA LOJA]";

    public static readonly PaginaInstitucional Privacidade = new()
    {
        Titulo = "Política de Privacidade",
        Resumo = "Como a Opaline trata os dados pessoais de quem navega e compra na loja.",
        UltimaRevisao = "Rascunho — sem data de aprovação",
        Secoes =
        {
            new("1. Quem somos (controlador)", new[]
            {
                "A Opaline é a controladora dos dados pessoais tratados nesta loja virtual, nos termos da Lei Geral de Proteção de Dados (LGPD – Lei 13.709/2018).",
                $"Razão social / CNPJ: {Pendente}. Endereço: {Pendente}. Encarregado(a) pelo tratamento de dados (DPO) e canal de contato: {Pendente}."
            }),
            new("2. Quais dados coletamos", new[] { "Coletamos apenas o necessário para operar a loja:" }, new[]
            {
                "Cadastro: nome, e-mail e senha (a senha é armazenada somente em forma criptografada/hash, nunca em texto).",
                "Entrega: endereços que você cadastra (CEP, logradouro, número, complemento, bairro, cidade e estado).",
                "Pedidos: itens comprados, valores, forma de pagamento escolhida, endereço e prazo de entrega, e datas/status do pedido.",
                "Dados técnicos de sessão: cookies essenciais de autenticação e da sacola de compras (veja a seção de cookies)."
            }),
            new("3. Para que usamos (finalidades e bases legais)", new[] { "Tratamos os dados para:" }, new[]
            {
                "Criar e manter sua conta e autenticar seu acesso (execução de contrato / procedimentos preliminares – art. 7º, V, LGPD).",
                "Processar, entregar e acompanhar pedidos, e atender solicitações de troca, devolução ou cancelamento (execução de contrato – art. 7º, V).",
                "Cumprir obrigações legais e regulatórias, como guarda de registros e obrigações fiscais (art. 7º, II).",
                "Exercer direitos em processos judiciais, administrativos ou arbitrais (art. 7º, VI).",
                "Segurança da conta e prevenção a fraudes (legítimo interesse – art. 7º, IX), quando aplicável."
            }),
            new("4. Compartilhamento", new[]
            {
                "Os dados podem ser compartilhados somente quando necessário com: transportadoras/serviços de entrega, meios de pagamento e provedores de infraestrutura (hospedagem, banco de dados).",
                $"Operadores e parceiros efetivamente utilizados pela loja: {Pendente}. Esta loja, na versão atual, ainda não processa pagamentos online nem integra transportadoras: a forma de pagamento escolhida apenas é registrada no pedido.",
                "Não vendemos dados pessoais."
            }),
            new("5. Cookies", new[]
            {
                "Usamos apenas cookies essenciais ao funcionamento: o cookie de autenticação (HttpOnly, criptografado), o cookie de proteção contra requisições forjadas (CSRF) e o cookie da sacola de compras. Eles não são usados para publicidade.",
                $"Caso a loja passe a usar cookies de análise ou marketing, esta seção deve ser atualizada e o consentimento solicitado. Ferramentas de análise/marketing em uso: {Pendente}."
            }),
            new("6. Por quanto tempo guardamos", new[]
            {
                $"Dados da conta: enquanto a conta estiver ativa. Dados de pedidos: pelo prazo necessário ao cumprimento de obrigações legais e fiscais e ao exercício regular de direitos. Prazos exatos: {Pendente}."
            }),
            new("7. Seus direitos (art. 18 da LGPD)", new[] { "Você pode solicitar, a qualquer momento e mediante requisição:" }, new[]
            {
                "confirmação de que tratamos seus dados e acesso a eles;",
                "correção de dados incompletos, inexatos ou desatualizados;",
                "anonimização, bloqueio ou eliminação de dados desnecessários ou tratados em desconformidade;",
                "portabilidade, nos termos da regulamentação;",
                "eliminação dos dados tratados com base em consentimento, quando aplicável;",
                "informação sobre compartilhamentos e sobre a possibilidade de não fornecer consentimento;",
                "revogação do consentimento e reclamação perante a Autoridade Nacional de Proteção de Dados (ANPD)."
            }),
            new("8. Segurança", new[]
            {
                "Adotamos medidas técnicas para proteger os dados, como senhas armazenadas com hash, autenticação por token de curta duração, cookies HttpOnly/Secure e comunicação por HTTPS. Nenhum sistema é totalmente imune a incidentes; havendo incidente que possa gerar risco relevante, a comunicação será feita conforme a LGPD."
            }),
            new("9. Alterações desta política", new[]
            {
                "Esta política pode ser atualizada. A data da última revisão consta no topo da página."
            })
        }
    };

    public static readonly PaginaInstitucional Trocas = new()
    {
        Titulo = "Trocas & Devoluções",
        Resumo = "Seus direitos de arrependimento, troca e devolução, e como falar com a Opaline.",
        UltimaRevisao = "Rascunho — sem data de aprovação",
        Secoes =
        {
            new("1. Direito de arrependimento (compras online)", new[]
            {
                "Conforme o art. 49 do Código de Defesa do Consumidor (Lei 8.078/1990) e o Decreto 7.962/2013, nas compras feitas fora do estabelecimento comercial (como pela internet) você pode desistir da compra no prazo de 7 (sete) dias, contados da assinatura do contrato ou do recebimento do produto, sem precisar justificar.",
                "Exercido o direito, os valores eventualmente pagos, inclusive o frete, devem ser devolvidos imediatamente e atualizados (art. 49, parágrafo único, CDC).",
                $"Procedimento operacional de devolução (canal, embalagem, coleta/postagem, prazo de estorno): {Pendente}."
            }),
            new("2. Produto com defeito (vício)", new[]
            {
                "Se o produto apresentar vício de qualidade ou quantidade, o CDC (arts. 18 e 26) assegura ao consumidor, não sendo o vício sanado em até 30 dias, a escolha entre a substituição do produto, a restituição do valor pago ou o abatimento proporcional do preço.",
                "O prazo para reclamar de vícios aparentes ou de fácil constatação é de 30 dias (produtos não duráveis, como cosméticos e perfumes) ou 90 dias (duráveis), contados do recebimento.",
                $"Condições para análise (fotos, lote, nota fiscal, estado do produto): {Pendente}."
            }),
            new("3. Troca por outros motivos (tamanho, cor, preferência)", new[]
            {
                $"A lei não obriga troca por mera preferência fora do prazo de arrependimento. Se a loja oferecer troca voluntária, as regras (prazo, condições, quem paga o frete): {Pendente}."
            }),
            new("4. Cancelamento de pedido pelo site", new[]
            {
                "Em “Minha conta > Meus pedidos” você pode cancelar o pedido enquanto ele estiver com status “Aguardando envio”. O estoque dos produtos é reposto automaticamente.",
                $"Após o envio, solicite a devolução pelo direito de arrependimento (item 1). Prazo e forma de estorno do pagamento: {Pendente}."
            }),
            new("5. Entrega", new[]
            {
                "As opções de entrega, valores e prazos exibidos no checkout vêm das regras de frete configuradas pela loja e são confirmados pelo sistema no momento do pedido.",
                $"Regras de frete vigentes (regiões atendidas, frete grátis, prazos reais) a serem confirmadas: {Pendente}."
            }),
            new("6. Fale com a gente", new[]
            {
                "Para trocas, devoluções ou dúvidas, chame a Opaline pelos canais abaixo. O Decreto 7.962/2013 exige atendimento facilitado ao consumidor; canais oficiais e prazos de resposta: " + Pendente + "."
            })
        }
    };

    public static readonly PaginaInstitucional Termos = new()
    {
        Titulo = "Termos de Uso",
        Resumo = "Regras para uso do site e para compras na loja virtual Opaline.",
        UltimaRevisao = "Rascunho — sem data de aprovação",
        Secoes =
        {
            new("1. Aceitação", new[]
            {
                "Ao criar uma conta, navegar ou comprar no site, você declara ter lido e concordado com estes Termos, com a Política de Privacidade e com a política de Trocas & Devoluções."
            }),
            new("2. Identificação do fornecedor", new[]
            {
                $"Conforme o Decreto 7.962/2013, o fornecedor deve ser identificado de forma clara. Razão social, CNPJ, endereço físico e eletrônico e canais de atendimento: {Pendente}."
            }),
            new("3. Cadastro e conta", new[] { "Para comprar é necessário criar uma conta. Você se compromete a:" }, new[]
            {
                "informar dados verdadeiros e mantê-los atualizados;",
                "manter sua senha em sigilo e avisar a loja em caso de uso indevido;",
                "usar o site apenas para fins lícitos e pessoais de consumo.",
            }),
            new("4. Produtos, preços e disponibilidade", new[]
            {
                "Descrições, imagens, preços e promoções são exibidos conforme o cadastro vigente e podem mudar sem aviso prévio. O preço aplicável é o confirmado no momento da finalização do pedido e fica registrado no pedido.",
                "A disponibilidade depende do estoque. Se um item esgotar durante a compra, o pedido não é concluído e você é avisado.",
                "Havendo erro evidente de cadastro, a loja deve comunicar e permitir ao consumidor decidir sobre a compra, observado o CDC."
            }),
            new("5. Pedido, pagamento e entrega", new[]
            {
                "O pedido é registrado com itens, valores, endereço e prazo de entrega informados no checkout. Nesta versão do site, o pagamento não é processado online: a forma escolhida é apenas registrada.",
                $"Instruções de pagamento, confirmação e prazos de separação/postagem: {Pendente}.",
                "O prazo de entrega informado é uma previsão baseada nas regras de frete da loja."
            }),
            new("6. Arrependimento, trocas e devoluções", new[]
            {
                "Valem as regras da página “Trocas & Devoluções”, em conformidade com o CDC."
            }),
            new("7. Propriedade intelectual", new[]
            {
                "Marca, logotipos, textos, imagens e demais conteúdos do site pertencem à Opaline ou a seus licenciantes e não podem ser copiados ou reutilizados sem autorização."
            }),
            new("8. Limitação de responsabilidade", new[]
            {
                "A loja empenha-se para manter o site disponível, mas pode haver interrupções para manutenção ou por fatores fora de seu controle. Nada nestes Termos exclui direitos do consumidor previstos em lei."
            }),
            new("9. Privacidade", new[]
            {
                "O tratamento de dados pessoais segue a Política de Privacidade."
            }),
            new("10. Alterações e foro", new[]
            {
                "Os Termos podem ser atualizados; a versão vigente é a publicada nesta página.",
                $"Legislação aplicável: leis brasileiras. Foro: o do domicílio do consumidor, conforme o CDC (art. 101, I). Informações adicionais: {Pendente}."
            })
        }
    };
}
