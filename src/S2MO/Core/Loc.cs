namespace S2MO.Core;

/// <summary>Textos da interface em inglês e português do Brasil.</summary>
public static class Loc
{
    private static readonly Dictionary<string, (string En, string Pt)> Table = new();
    public static string Language { get; set; } = "pt-BR";

    public static string T(string id)
    {
        if (!Table.TryGetValue(id, out var v)) return id;
        return Language == "en" ? v.En : v.Pt;
    }

    public static string T(string id, params object[] args)
    {
        try { return string.Format(T(id), args); }
        catch (FormatException) { return T(id); }
    }

    private static void A(string id, string en, string pt) => Table[id] = (en, pt);

    static Loc()
    {
        // principal
        A("main.title", "Sims 2 Mod Organizer (S2MO) v{0}", "Sims 2 Mod Organizer (S2MO) v{0}");
        A("profile", "Profile", "Perfil");
        A("mods", "Mods", "Mods");
        A("files", "Files", "Arquivos");
        A("col.mod", "Mod", "Mod");
        A("col.priority", "Priority", "Prioridade");
        A("col.flags", "Flags", "Sinalizadores");
        A("col.file", "File", "Arquivo");
        A("col.flag", "Flag", "Sinal");
        A("log", "Log", "Registro");
        A("search.mods", "Search mod folders...", "Buscar pastas de mods...");
        A("search.files", "Search mods/files...", "Buscar mods/arquivos...");
        A("filter.all", "All mods", "Todos os mods");
        A("filter.checked", "Checked only", "Somente marcados");
        A("filter.unchecked", "Unchecked only", "Somente não marcados");
        A("tip.about", "About", "Sobre");
        A("tip.install", "Install", "Instalar");
        A("tip.settings", "Settings", "Configurações");
        A("tip.profiles", "Profiles", "Perfis");
        A("tip.folder", "Folder", "Pasta");
        A("tip.clear", "Clear Caches", "Limpar Caches");
        A("tip.refresh", "Refresh", "Atualizar");
        A("tip.build", "Build Merge", "Compilar Mesclagem");
        A("tip.update", "Check Updates", "Atualizações");
        A("tip.warning", "Rebuild required", "Recompilação necessária");
        A("play", "Play", "Jogar");
        // interface nova (S2MOLibrary)
        A("ui.library", "Library", "Biblioteca");
        A("ui.mymods", "My mods", "Meus mods");
        A("ui.tools", "Tools", "Ferramentas");
        A("ui.readyplay", "Ready to play?", "Pronto para jogar?");
        A("ui.readysub", "Merge up to date, no corrupted files.", "Mesclagem em dia, sem arquivos corrompidos.");
        A("ui.activemods", "Active mods", "Mods ativos");
        A("ui.packages", "Packages", "Pacotes");
        A("ui.conflicts", "Conflicts", "Conflitos");
        A("ui.merge", "Merge", "Mesclagem");
        A("ui.integrity", "Integrity", "Integridade");
        A("ui.files", "files OK", "arquivos OK");
        A("ui.mods.unit", "mods", "mods");
        A("ui.ofn", "of {0}", "de {0}");
        A("ui.enabledofn", "{0} of {1} active", "{0} de {1} ativos");
        A("ui.folderspk", "of {0} folders · {1} packages", "de {0} pastas · {1} pacotes");
        A("ui.redundant", "{0} redundant", "{0} redundantes");
        A("ui.pkcount", "{0} packages", "{0} pacotes");
        A("ui.build.pending", "rebuild", "recompilar");
        A("ui.build.ok", "up to date", "em dia");
        A("flag.plus", "Overwrites", "Sobrescreve");
        A("flag.minus", "Overwritten", "Sobrescrito");
        A("flag.both", "Both", "Ambos");
        A("flag.gray", "Redundant", "Redundante");
        A("flag.problem", "Problem", "Problema");
        A("set.theme.horizon", "Horizon (light)", "Horizon (claro)");
        A("set.theme.aurelis", "Aurelis (dark)", "Aurelis (escuro)");
        A("set.theme.glass", "Glassmorphism (dark glass)", "Glassmorphism (vidro escuro)");
        A("set.theme.liquid", "Liquid Glass / Aurora (light glass)", "Liquid Glass / Aurora (vidro claro)");
        // menus
        A("m.enable", "Enable Selected", "Ativar Selecionados");
        A("m.disable", "Disable Selected", "Desativar Selecionados");
        A("m.info", "Information", "Informações");
        A("m.thumb", "View Thumbnail", "Ver Thumbnail");
        A("m.explorer", "Open in File Manager", "Abrir no Gerenciador de Arquivos");
        A("m.rename", "Rename Mod", "Renomear Mod");
        A("m.simpe", "Open in SimPE", "Abrir no SimPE");
        A("m.delmod", "Delete Mod", "Excluir Mod");
        A("m.createmod", "Create Empty Mod", "Criar Mod Vazio");
        A("m.priup", "Raise priority", "Aumentar prioridade");
        A("m.pridown", "Lower priority", "Diminuir prioridade");
        A("m.newsub", "New Subfolder", "Nova Subpasta");
        A("m.moveto", "Move to...", "Mover para...");
        A("m.delfiles", "Delete File(s)", "Excluir Arquivo(s)");
        A("m.back", ".. (Back)", ".. (Voltar)");
        A("m.opengame", "Open Game Folder", "Abrir Pasta do Jogo");
        A("m.opendocs", "Open Documents Folder", "Abrir Pasta de Documentos");
        A("m.opensaved", "Open Downloads Folder", "Abrir Pasta Downloads");
        A("m.openworlds", "Open Neighborhoods Folder", "Abrir Pasta Neighborhoods");
        A("m.opens2mo", "Open S2MO Folder", "Abrir Pasta do S2MO");
        // dialogos genéricos
        A("ok", "OK", "OK");
        A("cancel", "Cancel", "Cancelar");
        A("close", "Close", "Fechar");
        A("yes", "Yes", "Sim");
        A("no", "No", "Não");
        A("add", "Add", "Adicionar");
        A("copy", "Copy", "Copiar");
        A("remove", "Remove", "Remover");
        A("rename", "Rename", "Renomear");
        A("browse", "...", "...");
        // sobre
        A("rt.watchchange", "Changes detected in the Mods folder, refreshing...", "Mudanças detectadas na pasta Mods, atualizando...");
        A("rt.watchfail", "Could not watch the Mods folder automatically; use Refresh.", "Não foi possível vigiar a pasta Mods automaticamente; use Atualizar.");
        A("about.title", "About", "Sobre");
        A("about.author", "Created, designed and compiled by", "Criado, Projetado e Compilado por");
        A("about.credits", "Credits", "Créditos");
        A("about.inspired", "Inspired by", "Inspirado em");
        A("about.icons", "Icons from", "Ícones de");
        A("about.linux", "Windows/Linux/macOS version for The Sims 2 (C# / Avalonia), derived from Sims 3 Mod Organizer by g0kur.",
                         "Versão Windows/Linux/macOS para The Sims 2 (C# / Avalonia), derivada do Sims 3 Mod Organizer de g0kur.");
        // atualizações
        A("upd.title", "Updates", "Atualizações");
        A("upd.checking", "Checking GitHub for updates...", "Verificando atualizações no GitHub...");
        A("upd.noreleases", "No releases have been published on GitHub yet.", "Nenhum lançamento foi publicado no GitHub ainda.");
        A("upd.uptodate", "You are already on the latest version ({0}).", "Você já está na versão mais recente ({0}).");
        A("upd.available", "New version available: {0}\nCurrent version: {1}\n\n{2}\n\nDownload and install the update automatically?",
                           "Nova versão disponível: {0}\nVersão atual: {1}\n\n{2}\n\nDeseja baixar e instalar a atualização automaticamente?");
        A("upd.noasset", "New version available: {0}\nNo compatible package was found for this platform.\n\nOpen the GitHub Releases page?",
                         "Nova versão disponível: {0}\nNenhum pacote compatível foi encontrado para este sistema.\n\nAbrir a página de lançamentos no GitHub?");
        A("upd.devbuild", "New version available: {0}\nCurrent version: {1}\n\nYou are running from a development build folder. Open the GitHub Releases page?",
                          "Nova versão disponível: {0}\nVersão atual: {1}\n\nVocê está rodando de uma pasta de compilação local. Abrir a página do GitHub?");
        A("upd.downloading", "Downloading update... {0}%", "Baixando atualização... {0}%");
        A("upd.applying", "Applying update and restarting...", "Aplicando atualização e reiniciando...");
        A("upd.error", "Could not check for updates: {0}", "Não foi possível verificar atualizações: {0}");
        // instalar
        A("inst.title", "Install Mod", "Instalar Mod");
        A("inst.name", "Mod Name", "Nome do Mod");
        A("inst.all", "Enable All", "Ativar Todos");
        A("inst.none", "Disable All", "Desativar Todos");
        A("inst.nofile", "No file to install.", "Nenhum arquivo para instalar.");
        A("inst.entername", "Enter the mod name.", "Digite o nome do mod.");
        A("inst.invalid", "Invalid file name '{0}'.", "Nome de arquivo inválido '{0}'.");
        A("inst.exists", "'{0}' already exists, merge into the folder and potentially overwrite files?",
                         "'{0}' já existe, mesclar na pasta e possivelmente substituir arquivos?");
        A("inst.existscap", "Mod already exists", "Mod já existe");
        A("inst.nofolder", "Could not create the folder", "Não foi possível criar a pasta");
        A("inst.nodocs", "No path entered for the Sims 2 documents folder in settings.",
                         "Nenhum caminho informado para a pasta de documentos do Sims 2 nas configurações.");
        A("inst.nomatch", "No checked '{0}' files to move.", "Nenhum arquivo '{0}' marcado para mover.");
        A("inst.moved", "{0} file(s) moved to '{1}'.", "{0} arquivo(s) movido(s) para '{1}'.");
        A("inst.pick", "Packages and archives", "Pacotes e arquivos compactados");
        A("inst.extracting", "Extracting {0}", "Extraindo {0}");
        A("inst.installed", "Mod '{0}' installed ({1} file(s)).", "Mod '{0}' instalado ({1} arquivo(s)).");
        A("inst.s3pfail", "Could not extract '{0}' - {1}", "Não foi possível extrair '{0}' - {1}");
        // perfis
        A("prof.title", "Profiles", "Perfis");
        A("prof.enter", "Enter profile name:", "Digite o nome do perfil:");
        A("prof.exists", "Profile already exists.", "O perfil já existe.");
        A("prof.invalid", "Invalid folder name.", "Nome de pasta inválido.");
        A("prof.switch", "Switch to another profile before removing this one.", "Troque para outro perfil antes de remover este perfil.");
        A("prof.delconfirm", "Permanently delete {0}?", "Excluir {0} permanentemente?");
        A("prof.delcap", "Delete profile", "Excluir perfil");
        A("prof.newname", "Enter the new profile name:", "Digite o novo nome do perfil:");
        A("prof.different", "Choose a different name than the current one.", "Escolha um nome diferente do atual.");
        // configurações
        A("set.title", "Settings", "Configurações");
        A("set.path", "Game Path", "Caminho do Jogo");
        A("set.exe", "Executable", "Executável");
        A("set.exe.tip", "The executable that will run when play button is hit.", "O executável que será iniciado ao clicar no botão jogar.");
        A("set.docs", "Documents", "Documentos");
        A("set.docs.tip", "The Sims 2 documents folder", "A pasta de documentos do Sims 2");
        A("set.simpe", "SimPE", "SimPE");
        A("set.simpe.tip", "The SimPE executable (runs through Wine), used to open packages.",
                          "O executável do SimPE (roda pelo Wine), usado para abrir pacotes.");
        A("set.launch", "Launch command", "Comando de execução");
        A("set.launch.tip", "Optional. Replaces the executable above. Examples: steam steam://rungameid/3314070  |  wine \"/path/Sims2EP9.exe\"  |  lutris lutris:rungameid/12",
                            "Opcional. Substitui o executável acima. Exemplos: steam steam://rungameid/3314070  |  wine \"/caminho/Sims2EP9.exe\"  |  lutris lutris:rungameid/12");
        A("set.simpe.tip.win", "The SimPE executable (SimPe.exe), used to open packages.", "O executável do SimPE (SimPe.exe), usado para abrir pacotes.");
        A("set.launch.tip.win", "Optional. Replaces the executable above. Example: steam://rungameid/3314070 (Steam)", "Opcional. Substitui o executável acima. Exemplo: steam://rungameid/3314070 (Steam)");
        A("set.wineprefix", "WINEPREFIX", "WINEPREFIX");
        A("set.wineprefix.tip", "Optional. Wine prefix used for the executable and SimPE.", "Opcional. Prefixo do Wine usado para o executável e o SimPE.");
        A("set.build", "Build", "Compilação");
        A("set.build.limit", "Size Limit (MB)", "Limite de Tamanho (MB)");
        A("set.build.limit.tip", "Maximum size of each merged package, in megabytes. Very high values can cause problems.",
                                 "Limite de tamanho de cada pacote mesclado individualmente, em megabytes. Definir um valor muito alto pode causar problemas.");
        A("set.default200", "(Default : 200)", "(Padrão: 200)");
        A("set.build.folder", "Build folder", "Pasta da compilação");
        A("set.lang", "Language", "Idioma");
        A("set.lang.tip", "Select the interface language", "Selecione o idioma da interface");
        A("set.appearance", "Appearance", "Aparência");
        A("set.accent", "Theme Color", "Cor do Tema");
        A("set.accent.tip", "The accent color used for buttons, selections, tabs and other interface elements.",
                            "A cor de destaque usada em botões, seleções, abas e outros elementos da interface.");
        A("set.accent.choose", "Choose Color...", "Escolher Cor...");
        A("set.accent.reset", "Reset to Default", "Restaurar Padrão");
        A("set.theme", "Appearance", "Aparência");
        A("set.theme.light", "Light (white)", "Claro (branco)");
        A("set.theme.dark", "Dark", "Escuro");
        A("set.iconset", "Icon set", "Conjunto de ícones");
        A("set.iconset.default", "Default", "Padrão");
        A("set.iconset.turquoise", "Turquoise", "Turquesa");
        A("set.restart", "Icon changes apply after restarting.", "A troca de ícones vale após reiniciar.");
        A("set.cache", "Clear Caches", "Limpar Caches");
        A("set.cache.hint", "Game caches (cleared with the 'broom' button):", "Caches do jogo (limpos pelo botão da vassoura):");
        A("set.s2mocache", "S2MO package cache (speeds up loading)", "Cache de pacotes do S2MO (acelera o carregamento)");
        A("set.hex", "Color (#RRGGBB)", "Cor (#RRGGBB)");
        // inicialização
        A("start.title", "Startup", "Inicialização");
        A("start.label", "Enter the path for the Sims 2 executable and Sims 2 document folder:",
                         "Informe o caminho do executável do Sims 2 e da pasta de documentos do Sims 2:");
        A("start.selexe", "Select the Sims 2 executable before continuing.", "Selecione o executável do Sims 2 antes de continuar.");
        A("start.seldocs", "Select the Sims 2 documents folder before continuing.", "Selecione a pasta de documentos do Sims 2 antes de continuar.");
        // mod window
        A("mod.conflicts", "Conflicts", "Conflitos");
        A("mod.content", "Content", "Conteúdo");
        A("mod.info", "Information", "Informações");
        A("mod.note", "Note", "Nota");
        A("mod.url", "URL", "URL");
        A("mod.package", "Package", "Pacote");
        A("mod.resource", "Resource", "Recurso");
        A("mod.tag", "Tag", "Tag");
        A("mod.type", "Type", "Tipo");
        A("mod.group", "Group", "Grupo");
        A("mod.instance", "Instance", "Instância");
        A("mod.name", "Name", "Nome");
        A("mod.reading", "Reading {0}", "Lendo {0}");
        A("mod.losing", "The list below shows the resources from other mods that will be replaced by this mod",
                        "A lista abaixo mostra os recursos de outros mods que serão substituídos por este mod");
        A("mod.winning", "The list below shows the resources from other mods that will replace this mod",
                         "A lista abaixo mostra os recursos de outros mods que substituirão este mod");
        A("mod.losingpkg", "The list below shows the resources in other packages of the same mod that will be replaced by this package",
                           "A lista abaixo mostra os recursos em outros pacotes do mesmo mod que serão substituídos por este pacote");
        A("mod.winningpkg", "The list below shows the resources in other packages of the same mod that will replace this package",
                            "A lista abaixo mostra os recursos em outros pacotes do mesmo mod que substituirão este pacote");
        A("mod.openpkg", "Open \"{0}\" in SimPE", "Abrir \"{0}\" no SimPE");
        A("mod.nopkgfile", "Could not locate this package's file.", "Não foi possível localizar o arquivo desse pacote.");
        A("mod.simpenotset", "The SimPE path hasn't been configured yet. Set it in Settings before using this option.",
                            "O caminho do SimPE ainda não foi configurado. Defina-o em Configurações antes de usar esta opção.");
        A("mod.simpefail", "Could not open SimPE: {0}", "Não foi possível abrir o SimPE: {0}");
        A("mod.ddsfail", "The DDS image couldn't be loaded.", "Não foi possível carregar a imagem DDS.");
        A("mod.nopackages", "This mod doesn't contain any .package files.", "Este mod não contém nenhum arquivo .package.");
        A("mod.nothumb", "No thumbnail found for this mod.", "Nenhuma thumbnail encontrada para este mod.");
        A("mod.searchpkg", "Search packages...", "Buscar pacotes...");
        A("mod.nomatch", "No packages match your search.", "Nenhum pacote corresponde à busca.");
        // segurança (inventário de arquivos)
        A("sec.tab", "Security", "Segurança");
        A("sec.ok", "OK", "OK");
        A("sec.new", "New", "Novo");
        A("sec.changed", "Changed", "Alterado");
        A("sec.missing", "Missing", "Ausente");
        A("sec.corrupt", "Corrupted", "Corrompido");
        A("sec.col.status", "Status", "Situação");
        A("sec.col.file", "File", "Arquivo");
        A("sec.col.mod", "Mod", "Mod");
        A("sec.col.size", "Size", "Tamanho");
        A("sec.col.date", "Modified", "Modificado");
        A("sec.col.detail", "Details", "Detalhes");
        A("sec.filter.all", "All files", "Todos os arquivos");
        A("sec.filter.problems", "Problems only", "Somente problemas");
        A("sec.verify", "Check now", "Verificar agora");
        A("sec.export", "Export report", "Exportar relatório");
        A("sec.accept", "Accept current state", "Aceitar estado atual");
        A("sec.baseline", "reference from {0}", "referência de {0}");
        A("sec.summary", "{0} file(s): {1} OK, {2} new, {3} changed, {4} missing, {5} corrupted",
                         "{0} arquivo(s): {1} OK, {2} novo(s), {3} alterado(s), {4} ausente(s), {5} corrompido(s)");
        A("sec.hint", "The inventory keeps only file names, sizes and dates (never their content). Missing, changed or corrupted files stay listed until you accept the current state.",
                      "O inventário guarda só nomes, tamanhos e datas dos arquivos (nunca o conteúdo). Arquivos ausentes, alterados ou corrompidos continuam listados até você aceitar o estado atual.");
        A("sec.exported", "Report saved to {0}", "Relatório salvo em {0}");
        A("sec.accepted", "Current state accepted as the new reference.", "Estado atual aceito como nova referência.");
        A("sec.confirm", "Accept the current state of the mod files as the new reference? Missing and changed files will stop being reported.",
                         "Aceitar o estado atual dos arquivos dos mods como nova referência? Arquivos ausentes e alterados deixarão de ser avisados.");
        A("sec.alert", "Security: {0} missing, {1} changed, {2} corrupted file(s). See the Security tab.",
                       "Segurança: {0} ausente(s), {1} alterado(s), {2} corrompido(s). Veja a aba Segurança.");
        A("rt.fastload", "Loaded {0} mod(s) and {1} package(s) from cache in {2} ms; checking disk...",
                         "Carregados {0} mod(s) e {1} pacote(s) do cache em {2} ms; verificando o disco...");
        // mensagens de runtime
        A("rt.loadfail", "Failed to load mods", "Falha ao carregar os mods");
        A("rt.nodocsmerge", "No path was entered for the Sims 2 documents folder in settings, canceling the merge process.",
                            "Nenhum caminho para a pasta de documentos do Sims 2 foi informado nas configurações, cancelando o processo de mesclagem.");
        A("rt.invalidfolder", "Invalid Folder Path", "Caminho de Pasta Inválido");
        A("rt.buildstart", "Build started", "Compilação iniciada");
        A("rt.waitconf", "Waiting for conflict calculation to complete.", "Aguardando o cálculo de conflitos ser concluído.");
        A("rt.waitmd5", "Wait for the MD5 hashes to finish computing, or refresh if it's not currently computing.",
                        "Aguarde o cálculo dos hashes MD5 ou atualize se não estiver calculando.");
        A("rt.merging", "Merging {0}", "Mesclando {0}");
        A("rt.buildfinish", "Build process finished in {0} ms for {1} packages.", "Processo de compilação concluído em {0} ms para {1} pacotes.");
        A("rt.nogameexe", "No path entered for the Sims 2 executable in settings", "Nenhum caminho informado para o executável do Sims 2 nas configurações");
        A("rt.nodocs", "No path entered for the Sims 2 documents folder in settings", "Nenhum caminho informado para a pasta de documentos do Sims 2 nas configurações");
        A("rt.nofolder", "The folder '{0}' does not exist", "A pasta '{0}' não existe");
        A("rt.notsims", "The folder '{0}' is not a Sims 2 folder", "A pasta '{0}' não é uma pasta do Sims 2");
        A("rt.delfile", "Deleting File ", "Excluindo Arquivo ");
        A("rt.delfolder", "Deleting Folder ", "Excluindo Pasta ");
        A("rt.startnorebuild", "Start the game without rebuilding?", "Iniciar o jogo sem recompilar?");
        A("rt.outdated", "Build Outdated", "Compilação Desatualizada");
        A("rt.startfail", "Could not start the game process", "Não foi possível iniciar o processo do jogo");
        A("rt.fastdone", "Fast conflict check between mods completed.", "Verificação rápida de conflitos entre mods concluída.");
        A("rt.insidedone", "Conflict check within mods completed.", "Verificação de conflitos nos mods concluída.");
        A("rt.detaildone", "Detailed conflict check between mods completed.", "Verificação detalhada de conflitos entre mods concluída.");
        A("rt.md5done", "MD5 calculation completed.", "Cálculo de MD5 concluído.");
        A("rt.hashfail", "Could not compute the hash for one or more packages", "Não foi possível calcular o hash de um ou mais pacotes");
        A("rt.renaming", "Renaming mod folder from '{0}' to '{1}'", "Renomeando pasta de mod de '{0}' para '{1}'");
        A("rt.delmodsconfirm", "Permanently delete the following mod(s)?{0}", "Excluir permanentemente o(s) seguinte(s) mod(s)?{0}");
        A("rt.delmodscap", "Delete Mod(s)", "Excluir Mod(s)");
        A("rt.delfilesconfirm", "Permanently delete the following file(s)?{0}", "Excluir permanentemente o(s) seguinte(s) arquivo(s)?{0}");
        A("rt.delfilescap", "Delete File(s)", "Excluir Arquivo(s)");
        A("rt.delfilefail", "Could not delete the file '{0}' - {1}", "Não foi possível excluir o arquivo '{0}' - {1}");
        A("rt.entersub", "Enter the subfolder name:", "Digite o nome da subpasta:");
        A("rt.invalidname", "Invalid folder name.", "Nome de pasta inválido.");
        A("rt.subexists", "A file or folder with that name already exists.", "Já existe um arquivo ou pasta com esse nome.");
        A("rt.subfail", "Could not create the subfolder - {0}", "Não foi possível criar a subpasta - {0}");
        A("rt.movefail", "Could not move '{0}' - {1}", "Não foi possível mover '{0}' - {1}");
        A("rt.noothermods", "There are no other mods to move to.", "Não há outros mods para mover.");
        A("rt.nohash", "No hash to write", "Sem hash para gravar");
        A("rt.noplayexe", "No path entered for the game executable in settings", "Nenhum caminho informado para o executável do jogo nas configurações");
        A("rt.nofiles", "No packages found in enabled mods.", "Nenhum pacote encontrado nos mods ativados.");
        A("rt.scan", "Scanning mods...", "Lendo mods...");
        A("rt.scandone", "{0} mod(s), {1} package(s) loaded in {2} ms ({3} from cache).",
                         "{0} mod(s), {1} pacote(s) carregado(s) em {2} ms ({3} do cache).");
        A("rt.cachecleared", "Cache cleared: {0}", "Cache limpo: {0}");
        A("rt.cachetitle", "Caches", "Caches");
        A("rt.moveto", "Move to", "Mover para");
        A("rt.pickmod", "Choose the destination mod:", "Escolha o mod de destino:");
        A("rt.s2mocachecleared", "S2MO package cache cleared.", "Cache de pacotes do S2MO limpo.");
        A("rt.builtin", "{0} file(s) merged into {1} package(s).", "{0} arquivo(s) mesclado(s) em {1} pacote(s).");
        A("rt.outdir", "Merged packages written to {0}", "Pacotes mesclados gravados em {0}");
        A("rt.gamestarted", "Game started.", "Jogo iniciado.");
        A("rt.simpe", "SimPE is a Windows program and will be started through Wine.", "O SimPE é um programa do Windows e será iniciado pelo Wine.");
        A("rt.pkgwarn", "{0} - {1}", "{0} - {1}");
        A("rt.openfail", "Could not open '{0}' - {1}", "Não foi possível abrir '{0}' - {1}");
    }
}
