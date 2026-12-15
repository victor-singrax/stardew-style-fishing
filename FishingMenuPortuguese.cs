using System.Collections.Generic;
using TeamCherry.Localization;

namespace StardewStyleFishing;

internal static class FishingMenuPortuguese
{
    internal static bool Active => Language.CurrentLanguage() == LanguageCode.PT;

    internal static string Text(string english) =>
        Active && Texts.TryGetValue(english, out var translated) ? translated : english;

    internal static (string Label, string Description) Entry(string section, string key, string label, string description)
    {
        if (!Active) return (label, section == "Paths" ? "Height:duration pairs. End at 50." : key switch
        {
            "AutoHook" => "Start the minigame on a bite. You still reel in the fish.",
            "ShowReelbugIcon" => "Show the species icon instead of the lure icon when available.",
            "PreferUncaughtReelbugs" => "Favor uncaught species in the current fishing pool.",
            "AllReelbugsInAnyWater" => "Give all species equal odds in any area with any lure.",
            "EnableMinigame" => "Replace normal reeling. Other options work independently.",
            "LinecasterCatalog" => "Highlight the Linecaster and press Pause or F6. Requires AssetHelper.",
            "BiteWaitMultiplier" => "Scale the wait for a bite. 0.5 halves it and 2 doubles it.",
            "DifficultyMultiplier" => "Divide gain and multiply loss by this value. Below 1 is easier.",
            "PracticeMode" => "Press F8 while paused to practice without earning catches.",
            "GracePeriod" => "Seconds allowed per miss before losing a perfect catch.",
            "Theme" => "Use area colors or keep the classic palette everywhere.",
            "LureMeterEffects" => "Animate the progress bar for Lava and Lifeblood lures.",
            _ => description
        });
        if ((section == "Ratings" || section == "Paths") && FishNameKeys.TryGetValue(key, out var nameKey) &&
            Language.Has(nameKey, "Bay"))
            label = Language.Get(nameKey, "Bay");
        if (section == "Ratings")
            return (label, "Notas mais altas reduzem o ganho e aumentam a perda de progresso.");
        if (section == "Paths")
            return (label, "Pares altura:duração. Termine em 50.");
        if (section == "Colors" || section == "Area Colors")
        {
            if (section == "Area Colors" && AreaNameKeys.TryGetValue(key, out var areaKey) &&
                Language.Has(areaKey, "Map Zones"))
                label = Language.Get(areaKey, "Map Zones");
            else if (Entries.TryGetValue(key, out var color))
                label = color.Label;
            return (label, "Cor RGB com seis dígitos hexadecimais, como FFF2D1.");
        }
        return Entries.TryGetValue(key, out var entry) ? entry : (label, description);
    }

    private static readonly Dictionary<string, string> Texts = new()
    {
        ["Edit these settings from the main menu."] = "Edite estas opções no menu principal.",
        ["Settings apply when you enter a save."] = "As mudanças valem ao carregar um save.",
        ["Quality of Life"] = "Qualidade de vida",
        ["Fishing"] = "Pesca",
        ["Species"] = "Espécies",
        ["Classic"] = "Clássico",
        ["Visuals"] = "Visual",
        ["Restore Defaults"] = "Restaurar padrões",
        ["Reset all fishing settings for every save?"] = "Restaurar a pesca em todos os saves?",
        ["Cancel"] = "Cancelar",
        ["Reset All Settings"] = "Restaurar todas as opções",
        ["Advanced"] = "Avançado",
        ["Perfect Catch"] = "Captura perfeita",
        ["Colors"] = "Cores",
        ["Area Colors"] = "Cores por área",
        ["Ratings"] = "Dificuldade por peixe",
        ["Treasure"] = "Tesouro",
        ["Feedback"] = "Vibração",
        ["OnTarget"] = "No alvo",
        ["Original"] = "Original",
        ["Pulses"] = "Pulsos",
        ["Silent"] = "Sem vibração",
        ["Color Preview"] = "Prévia de cores",
        ["Common, Lava and Lifeblood lures from left to right."] = "Da esquerda para a direita, iscas comum, de lava e de sangue vital.",
        ["Debug"] = "Depuração",
        ["Logging"] = "Registro",
        ["Next Page"] = "Próxima página",
        ["Perfect!"] = "Perfeito!",
        ["Dynamic"] = "Dinâmico",
        ["Fixed"] = "Fixo",
        ["Inertia"] = "Inércia",
        ["Area"] = "Por área",
    };

    private static readonly Dictionary<string, (string Label, string Description)> Entries = new()
    {
        ["TreasureChests"] = ("Baús de tesouro", "Cubra a marca do baú e capture o peixe para ganhar o tesouro."),
        ["ChestChance"] = ("Chance de baú", "Chance de aparecer um baú por peixe, em porcentagem."),
        ["ChestDelay"] = ("Espera pelo baú", "Segundos até o baú aparecer."),
        ["ChestSeconds"] = ("Tempo de coleta", "Segundos acumulados sobre a marca para garantir o baú."),
        ["RatingBonus"] = ("Bônus por dificuldade", "Bônus percentual na nota 100. Cresce proporcionalmente à nota."),
        ["PracticeChest"] = ("Baú no treino", "Sempre mostra um baú no treino. Não concede recompensas."),
        ["CommonWeight"] = ("Comum - peso", "Chance relativa desta recompensa. Zero desativa esta raridade."),
        ["CommonMin"] = ("Comum - mínimo", "Mínimo de rosários antes do bônus."),
        ["CommonMax"] = ("Comum - máximo", "Máximo de rosários antes do bônus."),
        ["UncommonWeight"] = ("Incomum - peso", "Chance relativa desta recompensa. Zero desativa esta raridade."),
        ["UncommonMin"] = ("Incomum - mínimo", "Mínimo de fragmentos de carapaça antes do bônus."),
        ["UncommonMax"] = ("Incomum - máximo", "Máximo de fragmentos de carapaça antes do bônus."),
        ["RareWeight"] = ("Raro - peso", "Chance relativa desta recompensa. Zero desativa esta raridade."),
        ["RareMin"] = ("Raro - mínimo", "Mínimo de rosários antes do bônus."),
        ["RareMax"] = ("Raro - máximo", "Máximo de rosários antes do bônus."),
        ["EpicWeight"] = ("Épico - peso", "Chance relativa desta recompensa. Zero desativa esta raridade."),
        ["EpicMin"] = ("Épico - mínimo", "Mínimo de rosários antes do bônus."),
        ["EpicMax"] = ("Épico - máximo", "Máximo de rosários antes do bônus."),
        ["PreferUncaughtReelbugs"] = ("Priorizar peixes novos", "Dá preferência a espécies que você ainda não pescou no conjunto atual."),
        ["AllReelbugsInAnyWater"] = ("Peixes em qualquer água", "Todas as espécies têm chances iguais em qualquer área e com qualquer isca."),
        ["EnableMinigame"] = ("Ativar minigame", "Troca o recolhimento padrão pelo minigame de pesca."),
        ["SkipJunkMinigame"] = ("Pular minigame para lixo", "Puxe o lixo sem iniciar o minigame."),
        ["RemoveJunk"] = ("Remover lixo", "Exclui o lixo do sorteio de pesca."),
        ["FishDirectToInventory"] = ("Peixe direto pro inventário", "Envia o peixe capturado ao inventário e pula o recolhimento."),
        ["AutoHook"] = ("Fisgada automática", "Abre o minigame ao fisgar um peixe. Você ainda precisa capturá-lo."),
        ["ShowReelbugIcon"] = ("Mostrar ícone do peixe", "Mostra o ícone da espécie. Se ele estiver indisponível, usa o marcador habitual."),
        ["Mode"] = ("Modo", "Espécies têm movimentos e dificuldades próprios. Clássico usa um padrão único."),
        ["LinecasterCatalog"] = ("Catálogo no Linhador", "Selecione o Linhador no inventário e pressione Pause ou F6. Requer AssetHelper."),
        ["ChangeLureAnywhere"] = ("Trocar isca em qualquer lugar", "Permite trocar iscas desbloqueadas no inventário fora do banco."),
        ["BiteWaitMultiplier"] = ("Espera pela fisgada", "Multiplica a espera inicial. 1 mantém o tempo, 0.5 reduz à metade e 2 dobra."),
        ["FishMovement"] = ("Movimento do peixe", "Em Espécies, Dinâmico varia destinos e pausas a cada pesca. Fixo repete a trajetória original."),
        ["BarPhysics"] = ("Física da barra", "Inércia dá aceleração e quique na base. Clássico muda de direção na hora."),
        ["RiseAcceleration"] = ("Aceleração de subida", "No modo Inércia, força da subida ao segurar o botão (% do trilho por segundo ao quadrado)."),
        ["Gravity"] = ("Gravidade", "Aceleração da queda ao soltar o botão no modo Inércia (% do trilho por segundo ao quadrado)."),
        ["MaxRiseSpeed"] = ("Subida máxima", "Limite de subida no modo Inércia, em porcentagem do trilho por segundo."),
        ["MaxFallSpeed"] = ("Queda máxima", "Limite de queda no modo Inércia, em porcentagem do trilho por segundo."),
        ["BounceStrength"] = ("Força do quique", "Fração da velocidade do impacto que a barra recupera ao quicar. Zero desativa o quique."),
        ["StartingProgress"] = ("Progresso inicial", "Porcentagem inicial da barra de captura."),
        ["DifficultyMultiplier"] = ("Multiplicador de dificuldade", "Divide o ganho e multiplica a perda. Use 0.75 pra facilitar ou 1.25 pra dificultar."),
        ["GainPerSecond"] = ("Ganho por segundo", "Pontos percentuais de progresso ganhos por segundo."),
        ["LossPerSecond"] = ("Perda por segundo", "Pontos percentuais perdidos por segundo. Zero desativa a perda."),
        ["CatchWindow"] = ("Altura da barra de captura", "Altura base da barra em porcentagem do trilho."),
        ["RiseSpeed"] = ("Velocidade de subida", "Com física clássica, porcentagem do trilho por segundo ao segurar o botão."),
        ["FallSpeed"] = ("Velocidade de descida", "Com física clássica, porcentagem do trilho por segundo ao soltar o botão."),
        ["StartingHeight"] = ("Altura inicial", "Posição inicial do centro da barra, medida a partir da base."),
        ["FishSpeed"] = ("Velocidade do peixe", "Multiplicador da velocidade do peixe nos dois modos."),
        ["GainVariation"] = ("Variação de ganho", "Ajuste no ganho por segundo na nota 0. Na nota 100, aplica metade no sentido oposto."),
        ["LossVariation"] = ("Variação de perda", "Ajuste na perda por segundo na nota 0. Na nota 100, aplica metade no sentido oposto."),
        ["MainAmplitude"] = ("Amplitude principal", "Amplitude da onda principal em porcentagem do trilho."),
        ["MainFrequency"] = ("Frequência principal", "Velocidade da onda principal em radianos por segundo."),
        ["RippleAmplitude"] = ("Amplitude secundária", "Amplitude da onda secundária em porcentagem do trilho."),
        ["RippleFrequency"] = ("Frequência secundária", "Velocidade da onda secundária em radianos por segundo."),
        ["Enabled"] = ("Ativar captura perfeita", "Celebra capturas perfeitas na pesca e no treino."),
        ["InitialGracePeriod"] = ("Tolerância inicial", "Ignora erros durante estes primeiros segundos."),
        ["GracePeriod"] = ("Tolerância por erro", "Tempo máximo fora da barra por erro. Voltar à barra zera o contador."),
        ["ShowText"] = ("Mostrar texto", "Exibe o aviso de captura perfeita acima da barra."),
        ["Particles"] = ("Partículas", "Exibe faíscas de seda na captura perfeita."),
        ["Sound"] = ("Som", "Toca um som de coleta do jogo na captura perfeita."),
        ["SoundVolume"] = ("Volume do som", "Volume do efeito de captura perfeita."),
        ["Theme"] = ("Tema", "Por área usa as cores da região. Clássico usa a mesma paleta em todo lugar."),
        ["Scale"] = ("Escala", "Tamanho geral da interface de pesca."),
        ["CenterX"] = ("Posição horizontal", "Posição do centro do trilho em porcentagem da largura da tela."),
        ["CenterY"] = ("Posição vertical", "Posição do centro do trilho em porcentagem da altura da tela."),
        ["IconScale"] = ("Tamanho do ícone", "Escala do ícone do peixe."),
        ["LureIcons"] = ("Ícones por isca", "Usa o ícone da isca equipada quando o ícone da espécie não estiver em uso."),
        ["LureMeterEffects"] = ("Efeitos da barra por isca", "Anima a barra de progresso com as iscas de lava e de sangue vital."),
        ["Glow"] = ("Brilho", "Intensidade do brilho na ponta da barra. Zero oculta o brilho."),
        ["CornerRadius"] = ("Arredondamento", "Raio dos cantos da barra de progresso em pixels de referência."),
        ["Opacity"] = ("Opacidade", "Opacidade geral da interface de pesca."),
        ["InactiveOpacity"] = ("Opacidade fora da barra", "Opacidade da barra quando o peixe está fora dela."),
        ["EntrySeconds"] = ("Duração da entrada", "Duração da animação de entrada. Zero desativa a animação."),
        ["ExitSeconds"] = ("Duração da saída", "Duração da animação do resultado. Zero desativa a animação."),
        ["HighlightSeconds"] = ("Duração do realce", "Duração da transição do realce. Zero torna a transição instantânea."),
        ["EntryScale"] = ("Escala de entrada", "Tamanho inicial em relação à escala final da interface."),
        ["EntryDrift"] = ("Deslocamento de entrada", "Deslocamento vertical inicial em pixels de referência."),
        ["WinDrift"] = ("Deslocamento na captura", "Deslocamento da interface ao capturar. Valores negativos movem pra cima."),
        ["EscapeDrift"] = ("Deslocamento na fuga", "Deslocamento da interface na fuga. Valores negativos movem pra cima."),
        ["WinLift"] = ("Subida do ícone na captura", "Distância que o ícone sobe após uma captura, em pixels de referência."),
        ["EscapeDrop"] = ("Queda do ícone na fuga", "Distância que o ícone desce após uma fuga, em pixels de referência."),
        ["WinPulse"] = ("Pulso de brilho na captura", "Aumento do brilho durante a animação de captura."),
        ["Frame"] = ("Moldura", ""),
        ["Marker"] = ("Ícone do peixe", ""),
        ["Window"] = ("Barra de captura", ""),
        ["Inactive"] = ("Barra inativa", ""),
        ["LavaMeter"] = ("Barra de lava", ""),
        ["LifebloodMeter"] = ("Barra de sangue vital", ""),
        ["Meter"] = ("Barra de progresso", ""),
        ["Glint"] = ("Brilho da barra", ""),
        ["Rumble"] = ("Vibração", "No alvo mantém a vibração só enquanto o peixe está dentro da barra."),
        ["PracticeMode"] = ("Modo de treino", "Pause e pressione F8 pra testar uma espécie e sua dificuldade."),
        ["TraceStates"] = ("Registrar estados da pesca", "Registra as etapas da pesca no log pra ajudar a investigar bugs."),
    };
    private static readonly Dictionary<string, string> AreaNameKeys = new()
    {
        ["Path Of Bone"] = "PATH_OF_BONE",
        ["Greymoor"] = "GREYMOOR",
        ["Shellwood Thicket"] = "SHELLWOOD_THICKET",
        ["City Of Song"] = "CITY_OF_SONG",
        ["The Slab"] = "THE_SLAB",
        ["Dustpens"] = "DUSTPENS",
        ["Moss Cave"] = "MOSS_CAVE",
        ["Docks"] = "DOCKS",
        ["Wilds"] = "WILDS",
        ["Weaver Shrine"] = "WEAVER_SHRINE",
        ["Understore"] = "UNDERSTORE",
        ["Peak"] = "PEAK",
        ["Hang"] = "HANG",
        ["Arborium"] = "ARBORIUM",
        ["Crawlspace"] = "CRAWLSPACE",
        ["Wisp"] = "WISP",
        ["Swamp"] = "SWAMP",
        ["Aqueduct"] = "AQUEDUCT",
        ["Kelp Forest"] = "KELP_FOREST",
    };

    // Resolve species names from the game's own localization sheet.
    private static readonly Dictionary<string, string> FishNameKeys = new()
    {
        ["Angel"] = "INV_NAME_RB_ANGEL",
        ["Blue Jelly"] = "INV_NAME_RB_BLUEJELLY",
        ["Blue Prawn"] = "INV_NAME_RB_BLUEPRAWN",
        ["Blue Tock"] = "INV_NAME_RB_BLUETOCK",
        ["Bone Basic"] = "INV_NAME_RB_BONEBASIC",
        ["Bone Urchin"] = "INV_NAME_RB_BONEURCHIN",
        ["Bone Worm"] = "INV_NAME_RB_BONEWORM",
        ["Bone Worm Tiny"] = "INV_NAME_RB_BONEWORM_TINY",
        ["Cauldron Bug"] = "INV_NAME_RB_CAULDRONBUG",
        ["Chunky"] = "INV_NAME_RB_CHUNKY",
        ["Cloverleaf"] = "INV_NAME_RB_CLOVERLEAF",
        ["Coral Nut"] = "INV_NAME_RB_CORALNUT",
        ["Cucumber"] = "INV_NAME_RB_CUCUMBER",
        ["Deep Fly"] = "INV_NAME_RB_DEEPFLY",
        ["Deep Jelly"] = "INV_NAME_RB_DEEPJELLY",
        ["Deep Worm"] = "INV_NAME_RB_DEEPWORM",
        ["Dragonfly"] = "INV_NAME_RB_DRAGONFLY",
        ["Flit"] = "INV_NAME_RB_FLIT",
        ["Goldsack"] = "INV_NAME_RB_GOLDSACK",
        ["Gourd"] = "INV_NAME_RB_GOURD",
        ["Grand Iceflake"] = "INV_NAME_RB_ICEFLAKEGRAND",
        ["Grand Jelly"] = "INV_NAME_RB_JELLYGRAND",
        ["Greyrag"] = "INV_NAME_RB_GREYRAG",
        ["Hermit Basic"] = "INV_NAME_RB_HERMITBASIC",
        ["Hermit Pod"] = "INV_NAME_RB_HERMITPOD",
        ["Hermit Point"] = "INV_NAME_RB_HERMITPOINT",
        ["Iceflake"] = "INV_NAME_RB_ICEFLAKE",
        ["Iceshard"] = "INV_NAME_RB_ICESHARD",
        ["Jelly"] = "INV_NAME_RB_JELLY",
        ["Kelp Jelly"] = "INV_NAME_RB_KELP_JELLY",
        ["Kite"] = "INV_NAME_RB_KITE",
        ["Long Kite"] = "INV_NAME_RB_LONGKITE",
        ["Mosquito Larva"] = "INV_NAME_RB_MOSQUITO",
        ["Mosquito Larva Spit"] = "INV_NAME_RB_MOSQUITO_SPIT",
        ["Moss"] = "INV_NAME_RB_MOSS",
        ["Muckbaby"] = "INV_NAME_RB_MUCKBABY",
        ["Mucklip"] = "INV_NAME_RB_MUCKLIP",
        ["Pondskater"] = "INV_NAME_RB_PONDSKATER",
        ["Prawn Baby"] = "INV_NAME_RB_PRAWNBABY",
        ["Red Crab"] = "INV_NAME_RB_RED_CRAB",
        ["Redleaf"] = "INV_NAME_RB_REDLEAF",
        ["Redwing"] = "INV_NAME_RB_REDWING",
        ["Rock"] = "INV_NAME_RB_ROCK",
        ["Rock Glow"] = "INV_NAME_RB_ROCKGLOW",
        ["Sail"] = "INV_NAME_RB_SAIL",
        ["Scuttler"] = "INV_NAME_RB_SCUTTLER",
        ["Sea Crab"] = "INV_NAME_RB_SEA_CRAB",
        ["Sea Slug"] = "INV_NAME_RB_SEASLUG",
        ["Seahorse"] = "INV_NAME_RB_SEAHORSE",
        ["Servitor"] = "INV_NAME_RB_SERVITOR",
        ["Shardswimmer"] = "INV_NAME_RB_SHARDSWIMMER",
        ["Spindle"] = "INV_NAME_RB_SPINDLE",
        ["Spindle Gold"] = "INV_NAME_RB_GOLDSPINDLE",
        ["Stick"] = "INV_NAME_RB_STICKINSECT",
        ["Swamp Worm"] = "INV_NAME_RB_SWAMPWORM",
        ["Tarslug"] = "INV_NAME_RB_TARSLUG",
        ["Urchin"] = "INV_NAME_RB_URCHIN",
        ["White Flit"] = "INV_NAME_RB_WHITEFLIT",
        ["Wispcroak"] = "INV_NAME_RB_WISPCROAK",
        ["Worm"] = "INV_NAME_RB_WORM",
    };
}
