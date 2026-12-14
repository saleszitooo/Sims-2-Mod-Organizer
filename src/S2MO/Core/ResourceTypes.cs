namespace S2MO.Core;

/// <summary>Nomes (tags) dos tipos de recurso do The Sims 2.</summary>
public static class ResourceTypes
{
    private static readonly Dictionary<uint, string> Map = new()
    {
        [0xE86B1EEF] = "DIR",   // lista de recursos comprimidos (CLST)
        [0xEBCF3E27] = "GZPS",  // conjunto de propriedades (CAS)
        [0x0C560F39] = "BINX",  // índice binário (CAS)
        [0xE519C933] = "CRES",  // nó de recurso
        [0xFC6EB1F7] = "SHPE",  // forma
        [0x7BA3838C] = "GMND",  // nó geométrico
        [0xAC4F8687] = "GMDC",  // contêiner de dados geométricos
        [0x49596978] = "TXMT",  // definição de material
        [0x1C4A276C] = "TXTR",  // textura
        [0xED534136] = "LIFO",  // imagem grande
        [0x4C697E5A] = "MMAT",  // material alternativo
        [0xAC506764] = "3IDR",  // referência 3D
        [0x8C3CE95A] = "JPG",   // miniatura JPEG
        [0x856DDBAC] = "IMG",   // miniatura PNG
    };

    /// <summary>Retorna a tag do tipo (ex.: "BHAV") ou texto vazio se desconhecida.</summary>
    public static string Tag(uint type)
    {
        if (Map.TryGetValue(type, out var t)) return t;
        // Muitos tipos do Sims 2 são 4 letras ASCII (BHAV, OBJD, STR#, SPR2...).
        var c = new[] { (char)(type >> 24), (char)((type >> 16) & 0xFF), (char)((type >> 8) & 0xFF), (char)(type & 0xFF) };
        foreach (var ch in c)
            if (!(char.IsLetterOrDigit(ch) && ch < 128) && ch != '#' && ch != '_' && ch != ' ') return "";
        if (!char.IsLetter(c[0])) return "";
        return new string(c);
    }

    /// <summary>Tipos que guardam miniaturas (imagens PNG/JPEG).</summary>
    public static bool IsThumbnail(uint type) => type == 0x8C3CE95A || type == 0x856DDBAC;
}
