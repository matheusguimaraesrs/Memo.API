using System.Globalization;
using System.Text;

namespace Memo.Infra.Services.Maps;

/// <summary>Agrupamento dos bairros da capital em zonas, que o arquivo do IBGE não traz.</summary>
internal static class RioZones
{
    public const string CityCode = "3304557";

    private static readonly Dictionary<string, string[]> Neighborhoods = new()
    {
        ["Centro"] =
        [
            "Benfica", "Caju", "Catumbi", "Centro", "Cidade Nova", "Estácio", "Gamboa", "Lapa",
            "Mangueira", "Paquetá", "Rio Comprido", "Santa Teresa", "Santo Cristo", "Saúde",
            "São Cristóvão", "Vasco da Gama"
        ],
        ["Zona Norte"] =
        [
            "Abolição", "Acari", "Alto da Boa Vista", "Anchieta", "Andaraí", "Bancários", "Barros Filho",
            "Bento Ribeiro", "Bonsucesso", "Brás de Pina", "Cachambi", "Cacuia", "Campinho", "Cascadura",
            "Cavalcanti", "Cidade Universitária", "Cocotá", "Coelho Neto", "Colégio", "Complexo do Alemão",
            "Cordovil", "Costa Barros", "Del Castilho", "Encantado", "Engenheiro Leal", "Engenho Novo",
            "Engenho da Rainha", "Engenho de Dentro", "Freguesia (Ilha do Governador)", "Galeão", "Grajaú",
            "Guadalupe", "Higienópolis", "Honório Gurgel", "Inhaúma", "Irajá", "Jacarezinho", "Jacaré",
            "Jardim América", "Jardim Carioca", "Jardim Guanabara", "Lins de Vasconcelos", "Madureira",
            "Manguinhos", "Maracanã", "Marechal Hermes", "Maria da Graça", "Maré", "Moneró", "Méier",
            "Olaria", "Oswaldo Cruz", "Parada de Lucas", "Parque Anchieta", "Parque Colúmbia", "Pavuna",
            "Penha", "Penha Circular", "Piedade", "Pilares", "Pitangueiras", "Portuguesa",
            "Praia da Bandeira", "Praça da Bandeira", "Quintino Bocaiúva", "Ramos", "Riachuelo", "Ribeira",
            "Ricardo de Albuquerque", "Rocha", "Rocha Miranda", "Sampaio", "São Francisco Xavier", "Tauá",
            "Tijuca", "Todos os Santos", "Tomás Coelho", "Turiaçú", "Vaz Lobo", "Vicente de Carvalho",
            "Vigário Geral", "Vila Isabel", "Vila Kosmos", "Vila da Penha", "Vista Alegre", "Zumbi",
            "Água Santa"
        ],
        ["Zona Oeste"] =
        [
            "Anil", "Bangu", "Barra da Tijuca", "Barra de Guaratiba", "Camorim", "Campo Grande",
            "Campo dos Afonsos", "Cidade de Deus", "Cosmos", "Curicica", "Deodoro",
            "Freguesia (Jacarepaguá)", "Gardênia Azul", "Gericinó", "Grumari", "Guaratiba",
            "Ilha de Guaratiba", "Inhoaíba", "Itanhangá", "Jabour", "Jacarepaguá", "Jardim Sulacap", "Joá",
            "Magalhães Bastos", "Paciência", "Padre Miguel", "Pechincha", "Pedra de Guaratiba",
            "Praça Seca", "Realengo", "Recreio dos Bandeirantes", "Santa Cruz", "Santíssimo",
            "Senador Camará", "Senador Vasconcelos", "Sepetiba", "Tanque", "Taquara", "Vargem Grande",
            "Vargem Pequena", "Vila Kennedy", "Vila Militar", "Vila Valqueire"
        ],
        ["Zona Sul"] =
        [
            "Botafogo", "Catete", "Copacabana", "Cosme Velho", "Flamengo", "Glória", "Gávea", "Humaitá",
            "Ipanema", "Jardim Botânico", "Lagoa", "Laranjeiras", "Leblon", "Leme", "Rocinha",
            "São Conrado", "Urca", "Vidigal"
        ],
    };

    private static readonly Dictionary<string, string> ZoneByNeighborhood = Neighborhoods
        .SelectMany(zone => zone.Value.Select(neighborhood => (neighborhood, zone: zone.Key)))
        .ToDictionary(pair => Key(pair.neighborhood), pair => pair.zone);

    public static string? Of(string neighborhood) => ZoneByNeighborhood.GetValueOrDefault(Key(neighborhood));

    // Acentos variam entre as bases (Turiaçu e Turiaçú).
    private static string Key(string name) => new(name
        .Normalize(NormalizationForm.FormD)
        .Where(character => CharUnicodeInfo.GetUnicodeCategory(character) != UnicodeCategory.NonSpacingMark)
        .Select(char.ToLowerInvariant)
        .ToArray());
}
