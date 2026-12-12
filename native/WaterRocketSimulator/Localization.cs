using System.Globalization;

namespace WaterRocketSimulator;

internal static class AppLanguage
{
    public static UiLanguage Current { get; set; } = UiLanguage.English;
}

internal static class Localization
{
    public const string AppTitle = "appTitle";
    public const string NewSimulation = "newSimulation";
    public const string Duplicate = "duplicate";
    public const string Delete = "delete";
    public const string Run = "run";
    public const string Parameters = "parameters";
    public const string BottleBank = "bottleBank";
    public const string BottleType = "bottleType";
    public const string BottleCount = "bottleCount";
    public const string BottleCountUnit = "bottleCountUnit";
    public const string BottleVolume = "bottleVolume";
    public const string TotalVolumeFormat = "totalVolumeFormat";
    public const string WaterFill = "waterFill";
    public const string WaterTemperature = "waterTemperature";
    public const string WaterDensity = "waterDensity";
    public const string Connectors = "connectors";
    public const string ConnectorNote = "connectorNote";
    public const string ConnectorDiameter = "connectorDiameter";
    public const string ConnectorLength = "connectorLength";
    public const string ConnectorQuantity = "connectorQuantity";
    public const string ConnectorRole = "connectorRole";
    public const string ConnectorLoss = "connectorLoss";
    public const string AddConnector = "addConnector";
    public const string ConnectorSummaryFormat = "connectorSummaryFormat";
    public const string ConnectorNameFormat = "connectorNameFormat";
    public const string Propulsion = "propulsion";
    public const string Gas = "gas";
    public const string PressureAbsolute = "pressureAbsolute";
    public const string OutletDiameter = "outletDiameter";
    public const string DischargeCoefficient = "dischargeCoefficient";
    public const string Advanced = "advanced";
    public const string Flight = "flight";
    public const string LaunchAngle = "launchAngle";
    public const string DragCoefficientCd = "dragCoefficientCd";
    public const string FrontalArea = "frontalArea";
    public const string Vehicle = "vehicle";
    public const string DryMass = "dryMass";
    public const string Results = "results";
    public const string Thrust = "thrust";
    public const string ChamberPressure = "chamberPressure";
    public const string WaterMass = "waterMass";
    public const string Acceleration = "acceleration";
    public const string Velocity = "velocity";
    public const string PressureLoss = "pressureLoss";
    public const string PeakThrust = "peakThrust";
    public const string Impulse = "impulse";
    public const string BurnTime = "burnTime";
    public const string SpecificImpulse = "specificImpulse";
    public const string DeltaV = "deltaV";
    public const string MaxSpeed = "maxSpeed";
    public const string Apogee = "apogee";
    public const string Range = "range";
    public const string FlightTime = "flightTime";
    public const string DragLoss = "dragLoss";
    public const string Metric = "metric";
    public const string TimeAxis = "timeAxis";
    public const string Samples = "samples";
    public const string Complete = "complete";
    public const string Running = "running";
    public const string ReadyToRun = "readyToRun";
    public const string Settings = "settings";
    public const string SettingsSubtitle = "settingsSubtitle";
    public const string Interface = "interface";
    public const string InterfaceSubtitle = "interfaceSubtitle";
    public const string Language = "language";
    public const string LanguageSubtitle = "languageSubtitle";
    public const string Appearance = "appearance";
    public const string AppearanceSubtitle = "appearanceSubtitle";
    public const string Theme = "theme";
    public const string ThemeSystem = "themeSystem";
    public const string ThemeLight = "themeLight";
    public const string ThemeDark = "themeDark";
    public const string SimulationDefaults = "simulationDefaults";
    public const string SimulationDefaultsSubtitle = "simulationDefaultsSubtitle";
    public const string OpenChart = "openChart";
    public const string RememberWindow = "rememberWindow";
    public const string Saved = "saved";
    public const string Export = "export";
    public const string ExportCurrent = "exportCurrent";
    public const string ExportAll = "exportAll";
    public const string Rename = "rename";
    public const string RenameSession = "renameSession";
    public const string SessionNameLabel = "sessionNameLabel";
    public const string Save = "save";
    public const string Cancel = "cancel";
    public const string DeleteSessionTitle = "deleteSessionTitle";
    public const string DeleteSessionMessageFormat = "deleteSessionMessageFormat";
    public const string LastSessionCannotClose = "lastSession";
    public const string NewSessionName = "newSessionName";
    public const string SessionSummaryFormat = "sessionSummaryFormat";
    public const string BottleSummaryFormat = "bottleSummaryFormat";
    public const string ExportComplete = "exportComplete";
    public const string ExportFailed = "exportFailed";
    public const string InvalidParameters = "invalidParameters";
    public const string InvalidValueFormat = "invalidValueFormat";
    public const string ModelNotice = "modelNotice";
    public const string SafetyNotice = "safetyNotice";
    public const string ModelVersionFormat = "modelVersionFormat";
    public const string ModelAssumptions = "modelAssumptions";
    public const string References = "references";
    public const string Close = "close";

    private static readonly IReadOnlyDictionary<UiLanguage, IReadOnlyDictionary<string, string>> Strings =
        new Dictionary<UiLanguage, IReadOnlyDictionary<string, string>>
        {
            [UiLanguage.English] = new Dictionary<string, string>
            {
                [AppTitle] = "Water Rocket Simulator",
                [NewSimulation] = "New",
                [Duplicate] = "Duplicate",
                [Delete] = "Delete",
                [Run] = "Run simulation",
                [Parameters] = "Parameters",
                [BottleBank] = "Bottle bank",
                [BottleType] = "Bottle type",
                [BottleCount] = "Bottle count",
                [BottleVolume] = "Volume per bottle",
                [TotalVolumeFormat] = "{0} × {1:0.00} L · {2:0.0} L total",
                [WaterFill] = "Water fill",
                [WaterTemperature] = "Water temperature",
                [WaterDensity] = "Water density",
                [Connectors] = "Threaded connectors",
                [ConnectorNote] = "Applied in series between the shared chamber and nozzle.",
                [ConnectorDiameter] = "ID mm",
                [ConnectorLength] = "L mm",
                [ConnectorQuantity] = "Qty",
                [ConnectorLoss] = "K",
                [AddConnector] = "Add connector",
                [ConnectorSummaryFormat] = "{0} connectors · {1:0.0} mL internal volume · {2:0.0} mm bottleneck",
                [ConnectorNameFormat] = "Connector {0}",
                [Propulsion] = "Nozzle and gas",
                [Gas] = "Gas",
                [PressureAbsolute] = "Absolute pressure",
                [OutletDiameter] = "Outlet diameter",
                [DischargeCoefficient] = "Discharge coefficient",
                [Advanced] = "Advanced",
                [Vehicle] = "Vehicle",
                [DryMass] = "Dry mass (including bottles)",
                [Results] = "Results",
                [Thrust] = "Thrust",
                [ChamberPressure] = "Chamber pressure",
                [WaterMass] = "Water mass",
                [Acceleration] = "Vehicle acceleration",
                [Velocity] = "Ideal velocity",
                [PressureLoss] = "Connector pressure loss",
                [PeakThrust] = "Peak thrust",
                [BurnTime] = "Burn time",
                [SpecificImpulse] = "Specific impulse",
                [DeltaV] = "Ideal Δv",
                [Metric] = "Metric",
                [TimeAxis] = "time (s)",
                [Samples] = "samples",
                [Complete] = "Simulation complete",
                [Running] = "Integrating physics…",
                [ReadyToRun] = "Ready",
                [Settings] = "Settings",
                [SettingsSubtitle] = "Application and simulation preferences",
                [Interface] = "Interface",
                [InterfaceSubtitle] = "Personalize the workspace and display language.",
                [Language] = "Display language",
                [LanguageSubtitle] = "Changes apply immediately across the application.",
                [Appearance] = "Appearance",
                [AppearanceSubtitle] = "Follow Windows or choose a fixed application theme.",
                [Theme] = "Theme",
                [ThemeSystem] = "Use system setting",
                [ThemeLight] = "Light",
                [ThemeDark] = "Dark",
                [SimulationDefaults] = "Simulation defaults",
                [SimulationDefaultsSubtitle] = "Preferences for newly opened simulation sessions.",
                [OpenChart] = "Open results chart after running",
                [RememberWindow] = "Remember window size and position",
                [Saved] = "Settings saved",
                [Export] = "Export",
                [ExportCurrent] = "Export current session (CSV)",
                [ExportAll] = "Export all sessions (JSON)",
                [Rename] = "Rename",
                [RenameSession] = "Rename simulation",
                [SessionNameLabel] = "Name",
                [Save] = "Save",
                [Cancel] = "Cancel",
                [DeleteSessionTitle] = "Delete simulation",
                [DeleteSessionMessageFormat] = "Delete “{0}”? This cannot be undone.",
                [LastSessionCannotClose] = "At least one simulation must remain open.",
                [NewSessionName] = "Simulation {0}",
                [SessionSummaryFormat] = "{0} · {1:0.0} L total · {2:0.#} bar abs · {3:0}% water",
                [BottleSummaryFormat] = "{0} × {1:0.00} L · {2:0.0} L nominal",
                [ExportComplete] = "The session data was exported.",
                [ExportFailed] = "The file could not be exported.",
                [InvalidParameters] = "Invalid parameters",
                [InvalidValueFormat] = "Check this input: {0}.",
                [ModelNotice] = "transient liquid and gas discharge · gravity, ISA drag, connector losses, and adiabatic blowdown",
                [SafetyNotice] = "Verify the bottle pressure rating, age, and condition before pressurizing. This model does not certify launcher safety.",
                [ModelVersionFormat] = "Physics model {0}",
                [ModelAssumptions] = "Model assumptions",
                [Close] = "Close"
            },
            [UiLanguage.ChineseSimplified] = new Dictionary<string, string>
            {
                [AppTitle] = "水火箭模拟器",
                [NewSimulation] = "新建",
                [Duplicate] = "复制",
                [Delete] = "删除",
                [Run] = "开始仿真",
                [Parameters] = "参数",
                [BottleBank] = "瓶组",
                [BottleType] = "瓶子类型",
                [BottleCount] = "瓶子数量",
                [BottleVolume] = "单瓶容积",
                [TotalVolumeFormat] = "{0} × {1:0.00} L · 总计 {2:0.0} L",
                [WaterFill] = "注水比例",
                [WaterTemperature] = "水温",
                [WaterDensity] = "水密度",
                [Connectors] = "空心螺纹连接管",
                [ConnectorNote] = "按串联流路计入共用气室与喷嘴之间的压降。",
                [ConnectorDiameter] = "内径 mm",
                [ConnectorLength] = "长度 mm",
                [ConnectorQuantity] = "数量",
                [ConnectorLoss] = "K",
                [AddConnector] = "添加连接管",
                [ConnectorSummaryFormat] = "{0} 个连接管 · 内部容积 {1:0.0} mL · 最小内径 {2:0.0} mm",
                [ConnectorNameFormat] = "连接管 {0}",
                [Propulsion] = "喷嘴与气体",
                [Gas] = "气体",
                [PressureAbsolute] = "绝对压力",
                [OutletDiameter] = "出口直径",
                [DischargeCoefficient] = "流量系数",
                [Advanced] = "高级",
                [Vehicle] = "飞行器",
                [DryMass] = "干重（含瓶体）",
                [Results] = "结果",
                [Thrust] = "推力",
                [ChamberPressure] = "气室压力",
                [WaterMass] = "水质量",
                [Acceleration] = "飞行器加速度",
                [Velocity] = "理想速度",
                [PressureLoss] = "连接管压降",
                [PeakThrust] = "峰值推力",
                [BurnTime] = "工作时间",
                [SpecificImpulse] = "比冲",
                [DeltaV] = "理想 Δv",
                [Metric] = "指标",
                [TimeAxis] = "时间 (s)",
                [Samples] = "个采样点",
                [Complete] = "仿真完成",
                [Running] = "正在积分计算…",
                [ReadyToRun] = "就绪",
                [Settings] = "设置",
                [SettingsSubtitle] = "应用和仿真首选项",
                [Interface] = "界面",
                [InterfaceSubtitle] = "自定义工作区与显示语言。",
                [Language] = "显示语言",
                [LanguageSubtitle] = "更改会立即应用到整个应用。",
                [Appearance] = "外观",
                [AppearanceSubtitle] = "跟随 Windows，或固定使用浅色/深色主题。",
                [Theme] = "主题",
                [ThemeSystem] = "使用系统设置",
                [ThemeLight] = "浅色",
                [ThemeDark] = "深色",
                [SimulationDefaults] = "仿真默认选项",
                [SimulationDefaultsSubtitle] = "新建仿真会话时采用的偏好。",
                [OpenChart] = "运行后打开结果图表",
                [RememberWindow] = "记住窗口大小和位置",
                [Saved] = "设置已保存",
                [Export] = "导出",
                [ExportCurrent] = "导出当前会话（CSV）",
                [ExportAll] = "导出全部会话（JSON）",
                [Rename] = "重命名",
                [RenameSession] = "重命名仿真",
                [SessionNameLabel] = "名称",
                [Save] = "保存",
                [Cancel] = "取消",
                [DeleteSessionTitle] = "删除仿真",
                [DeleteSessionMessageFormat] = "删除“{0}”？此操作无法撤销。",
                [LastSessionCannotClose] = "至少要保留一个仿真会话。",
                [NewSessionName] = "仿真 {0}",
                [SessionSummaryFormat] = "{0} · 总计 {1:0.0} L · {2:0.#} bar 绝压 · 水 {3:0}%",
                [BottleSummaryFormat] = "{0} × {1:0.00} L · 标称总计 {2:0.0} L",
                [ExportComplete] = "会话数据已导出。",
                [ExportFailed] = "文件导出失败。",
                [InvalidParameters] = "参数无效",
                [InvalidValueFormat] = "请检查此项：{0}。",
                [ModelNotice] = "液体与气体瞬态喷出 · 含重力、ISA 大气阻力、连接器损失与绝热膨胀",
                [SafetyNotice] = "加压前请确认瓶体耐压等级、使用年限和外观状态。本模型不对发射装置安全性作认证。",
                [ModelVersionFormat] = "物理模型 {0}",
                [ModelAssumptions] = "模型假设",
                [Close] = "关闭"
            },
            [UiLanguage.Japanese] = new Dictionary<string, string>
            {
                [AppTitle] = "水ロケットシミュレーター",
                [NewSimulation] = "新規",
                [Duplicate] = "複製",
                [Delete] = "削除",
                [Run] = "シミュレーション実行",
                [Parameters] = "パラメーター",
                [BottleBank] = "ボトル群",
                [BottleType] = "ボトルの種類",
                [BottleCount] = "ボトル数",
                [BottleVolume] = "1 本あたりの容積",
                [TotalVolumeFormat] = "{0} × {1:0.00} L · 合計 {2:0.0} L",
                [WaterFill] = "注水率",
                [WaterTemperature] = "水温",
                [WaterDensity] = "水の密度",
                [Connectors] = "中空ねじ継手",
                [ConnectorNote] = "共通路とノズルの間に直列の流路として適用します。",
                [ConnectorDiameter] = "内径 mm",
                [ConnectorLength] = "長さ mm",
                [ConnectorQuantity] = "数量",
                [ConnectorLoss] = "K",
                [AddConnector] = "継手を追加",
                [ConnectorSummaryFormat] = "継手 {0} 個 · 内容積 {1:0.0} mL · 最小内径 {2:0.0} mm",
                [ConnectorNameFormat] = "継手 {0}",
                [Propulsion] = "ノズルと気体",
                [Gas] = "気体",
                [PressureAbsolute] = "絶対圧力",
                [OutletDiameter] = "出口直径",
                [DischargeCoefficient] = "流量係数",
                [Advanced] = "詳細設定",
                [Vehicle] = "機体",
                [DryMass] = "乾燥質量（ボトル含む）",
                [Results] = "結果",
                [Thrust] = "推力",
                [ChamberPressure] = "チャンバー圧力",
                [WaterMass] = "水の質量",
                [Acceleration] = "機体加速度",
                [Velocity] = "理想速度",
                [PressureLoss] = "継手圧力損失",
                [PeakThrust] = "最大推力",
                [BurnTime] = "噴射時間",
                [SpecificImpulse] = "比推力",
                [DeltaV] = "理想 Δv",
                [Metric] = "指標",
                [TimeAxis] = "時間 (s)",
                [Samples] = "サンプル",
                [Complete] = "シミュレーション完了",
                [Running] = "物理計算中…",
                [ReadyToRun] = "準備完了",
                [Settings] = "設定",
                [SettingsSubtitle] = "アプリとシミュレーションの設定",
                [Interface] = "インターフェイス",
                [InterfaceSubtitle] = "ワークスペースと表示言語を設定します。",
                [Language] = "表示言語",
                [LanguageSubtitle] = "変更はアプリ全体にすぐ反映されます。",
                [Appearance] = "外観",
                [AppearanceSubtitle] = "Windows に従うか、ライト/ダークを固定します。",
                [Theme] = "テーマ",
                [ThemeSystem] = "システム設定を使用",
                [ThemeLight] = "ライト",
                [ThemeDark] = "ダーク",
                [SimulationDefaults] = "シミュレーション既定値",
                [SimulationDefaultsSubtitle] = "新しいセッションを開くときの設定です。",
                [OpenChart] = "実行後に結果グラフを開く",
                [RememberWindow] = "ウィンドウのサイズと位置を記憶",
                [Saved] = "設定を保存しました",
                [Export] = "エクスポート",
                [ExportCurrent] = "現在のセッションを CSV 出力",
                [ExportAll] = "すべてのセッションを JSON 出力",
                [Rename] = "名前を変更",
                [RenameSession] = "シミュレーション名を変更",
                [SessionNameLabel] = "名前",
                [Save] = "保存",
                [Cancel] = "キャンセル",
                [DeleteSessionTitle] = "シミュレーションを削除",
                [DeleteSessionMessageFormat] = "「{0}」を削除しますか？この操作は元に戻せません。",
                [LastSessionCannotClose] = "少なくとも 1 つのシミュレーションを開いてください。",
                [NewSessionName] = "シミュレーション {0}",
                [SessionSummaryFormat] = "{0} · 合計 {1:0.0} L · {2:0.#} bar 絶対圧 · 水 {3:0}%",
                [BottleSummaryFormat] = "{0} × {1:0.00} L · 呼び容積 {2:0.0} L",
                [ExportComplete] = "セッションデータを書き出しました。",
                [ExportFailed] = "ファイルを書き出せませんでした。",
                [InvalidParameters] = "無効なパラメーター",
                [InvalidValueFormat] = "この入力を確認してください: {0}。",
                [ModelNotice] = "液体/気体の過渡噴射 · 重力、ISA大気抗力、接続損失、断熱膨張を含む",
                [SafetyNotice] = "加圧前にボトルの耐圧仕様、経年劣化、損傷を確認してください。本モデルは発射装置の安全性を保証しません。",
                [ModelVersionFormat] = "物理モデル {0}",
                [ModelAssumptions] = "モデルの前提",
                [Close] = "閉じる"
            },
            [UiLanguage.French] = new Dictionary<string, string>
            {
                [AppTitle] = "Simulateur de fusée à eau",
                [NewSimulation] = "Nouveau",
                [Duplicate] = "Dupliquer",
                [Delete] = "Supprimer",
                [Run] = "Lancer la simulation",
                [Parameters] = "Paramètres",
                [BottleBank] = "Ensemble de bouteilles",
                [BottleType] = "Type de bouteille",
                [BottleCount] = "Nombre de bouteilles",
                [BottleVolume] = "Volume par bouteille",
                [TotalVolumeFormat] = "{0} × {1:0.00} L · {2:0.0} L au total",
                [WaterFill] = "Remplissage en eau",
                [WaterTemperature] = "Température de l'eau",
                [WaterDensity] = "Densité de l'eau",
                [Connectors] = "Raccords filetés creux",
                [ConnectorNote] = "Appliqués en série entre la chambre commune et la tuyère.",
                [ConnectorDiameter] = "DI mm",
                [ConnectorLength] = "L mm",
                [ConnectorQuantity] = "Qté",
                [ConnectorLoss] = "K",
                [AddConnector] = "Ajouter un raccord",
                [ConnectorSummaryFormat] = "{0} raccords · {1:0.0} mL de volume interne · diamètre minimal {2:0.0} mm",
                [ConnectorNameFormat] = "Raccord {0}",
                [Propulsion] = "Tuyère et gaz",
                [Gas] = "Gaz",
                [PressureAbsolute] = "Pression absolue",
                [OutletDiameter] = "Diamètre de sortie",
                [DischargeCoefficient] = "Coefficient de débit",
                [Advanced] = "Avancé",
                [Vehicle] = "Véhicule",
                [DryMass] = "Masse à sec (bouteilles incluses)",
                [Results] = "Résultats",
                [Thrust] = "Poussée",
                [ChamberPressure] = "Pression de chambre",
                [WaterMass] = "Masse d'eau",
                [Acceleration] = "Accélération du véhicule",
                [Velocity] = "Vitesse idéale",
                [PressureLoss] = "Perte de pression des raccords",
                [PeakThrust] = "Poussée maximale",
                [BurnTime] = "Durée de poussée",
                [SpecificImpulse] = "Impulsion spécifique",
                [DeltaV] = "Δv idéal",
                [Metric] = "Grandeur",
                [TimeAxis] = "temps (s)",
                [Samples] = "échantillons",
                [Complete] = "Simulation terminée",
                [Running] = "Calcul physique en cours…",
                [ReadyToRun] = "Prêt",
                [Settings] = "Paramètres",
                [SettingsSubtitle] = "Préférences de l'application et des simulations",
                [Interface] = "Interface",
                [InterfaceSubtitle] = "Personnalisez l'espace de travail et la langue.",
                [Language] = "Langue d'affichage",
                [LanguageSubtitle] = "Les modifications s'appliquent immédiatement.",
                [Appearance] = "Apparence",
                [AppearanceSubtitle] = "Suivez Windows ou choisissez un thème fixe.",
                [Theme] = "Thème",
                [ThemeSystem] = "Utiliser le réglage système",
                [ThemeLight] = "Clair",
                [ThemeDark] = "Sombre",
                [SimulationDefaults] = "Valeurs par défaut",
                [SimulationDefaultsSubtitle] = "Préférences des nouvelles sessions.",
                [OpenChart] = "Ouvrir le graphique après l'exécution",
                [RememberWindow] = "Mémoriser la taille et la position",
                [Saved] = "Paramètres enregistrés",
                [Export] = "Exporter",
                [ExportCurrent] = "Exporter la session actuelle (CSV)",
                [ExportAll] = "Exporter toutes les sessions (JSON)",
                [Rename] = "Renommer",
                [RenameSession] = "Renommer la simulation",
                [SessionNameLabel] = "Nom",
                [Save] = "Enregistrer",
                [Cancel] = "Annuler",
                [DeleteSessionTitle] = "Supprimer la simulation",
                [DeleteSessionMessageFormat] = "Supprimer « {0} » ? Cette action est irréversible.",
                [LastSessionCannotClose] = "Au moins une simulation doit rester ouverte.",
                [NewSessionName] = "Simulation {0}",
                [SessionSummaryFormat] = "{0} · {1:0.0} L au total · {2:0.#} bar abs · {3:0} % d'eau",
                [BottleSummaryFormat] = "{0} × {1:0.00} L · {2:0.0} L nominal",
                [ExportComplete] = "Les données de la session ont été exportées.",
                [ExportFailed] = "Le fichier n'a pas pu être exporté.",
                [InvalidParameters] = "Paramètres non valides",
                [InvalidValueFormat] = "Vérifiez cette entrée : {0}.",
                [ModelNotice] = "écoulement transitoire liquide/gaz · gravité, traînée ISA, pertes des raccords et détente adiabatique",
                [SafetyNotice] = "Vérifiez la pression nominale, l'âge et l'état de la bouteille avant toute mise sous pression. Ce modèle ne certifie pas la sécurité du lanceur.",
                [ModelVersionFormat] = "Modèle physique {0}",
                [ModelAssumptions] = "Hypothèses du modèle",
                [Close] = "Fermer"
            },
            [UiLanguage.German] = new Dictionary<string, string>
            {
                [AppTitle] = "Wasserrakete-Simulator",
                [NewSimulation] = "Neu",
                [Duplicate] = "Duplizieren",
                [Delete] = "Löschen",
                [Run] = "Simulation starten",
                [Parameters] = "Parameter",
                [BottleBank] = "Flaschenverbund",
                [BottleType] = "Flächentyp",
                [BottleCount] = "Anzahl der Flaschen",
                [BottleVolume] = "Volumen pro Flasche",
                [TotalVolumeFormat] = "{0} × {1:0.00} L · {2:0.0} L gesamt",
                [WaterFill] = "Wasserfüllung",
                [WaterTemperature] = "Wassertemperatur",
                [WaterDensity] = "Wasserdichte",
                [Connectors] = "Hohle Gewindeverbinder",
                [ConnectorNote] = "Werden als Reihensegmente zwischen Sammelkammer und Düse angesetzt.",
                [ConnectorDiameter] = "ID mm",
                [ConnectorLength] = "L mm",
                [ConnectorQuantity] = "Anz.",
                [ConnectorLoss] = "K",
                [AddConnector] = "Verbinder hinzufügen",
                [ConnectorSummaryFormat] = "{0} Verbinder · {1:0.0} mL Innenvolumen · {2:0.0} mm Engstelle",
                [ConnectorNameFormat] = "Verbinder {0}",
                [Propulsion] = "Düse und Gas",
                [Gas] = "Gas",
                [PressureAbsolute] = "Absolutdruck",
                [OutletDiameter] = "Auslassdurchmesser",
                [DischargeCoefficient] = "Ausflusskoeffizient",
                [Advanced] = "Erweitert",
                [Vehicle] = "Flugkörper",
                [DryMass] = "Trockenmasse (inkl. Flaschen)",
                [Results] = "Ergebnisse",
                [Thrust] = "Schub",
                [ChamberPressure] = "Kammerdruck",
                [WaterMass] = "Wassermasse",
                [Acceleration] = "Fahrzeugbeschleunigung",
                [Velocity] = "Ideale Geschwindigkeit",
                [PressureLoss] = "Druckverlust der Verbinder",
                [PeakThrust] = "Spitzenschub",
                [BurnTime] = "Brennzeit",
                [SpecificImpulse] = "Spezifischer Impuls",
                [DeltaV] = "Ideales Δv",
                [Metric] = "Messgröße",
                [TimeAxis] = "Zeit (s)",
                [Samples] = "Messpunkte",
                [Complete] = "Simulation abgeschlossen",
                [Running] = "Physik wird integriert…",
                [ReadyToRun] = "Bereit",
                [Settings] = "Einstellungen",
                [SettingsSubtitle] = "App- und Simulationseinstellungen",
                [Interface] = "Oberfläche",
                [InterfaceSubtitle] = "Arbeitsbereich und Anzeigesprache anpassen.",
                [Language] = "Anzeigesprache",
                [LanguageSubtitle] = "Änderungen gelten sofort in der gesamten App.",
                [Appearance] = "Darstellung",
                [AppearanceSubtitle] = "Windows folgen oder ein festes Design wählen.",
                [Theme] = "Design",
                [ThemeSystem] = "Systemeinstellung verwenden",
                [ThemeLight] = "Hell",
                [ThemeDark] = "Dunkel",
                [SimulationDefaults] = "Simulationsstandards",
                [SimulationDefaultsSubtitle] = "Einstellungen für neue Sitzungen.",
                [OpenChart] = "Ergebnisdiagramm nach dem Start öffnen",
                [RememberWindow] = "Fenstergröße und -position merken",
                [Saved] = "Einstellungen gespeichert",
                [Export] = "Exportieren",
                [ExportCurrent] = "Aktuelle Sitzung exportieren (CSV)",
                [ExportAll] = "Alle Sitzungen exportieren (JSON)",
                [Rename] = "Umbenennen",
                [RenameSession] = "Simulation umbenennen",
                [SessionNameLabel] = "Name",
                [Save] = "Speichern",
                [Cancel] = "Abbrechen",
                [DeleteSessionTitle] = "Simulation löschen",
                [DeleteSessionMessageFormat] = "„{0}“ löschen? Dies kann nicht rückgängig gemacht werden.",
                [LastSessionCannotClose] = "Mindestens eine Simulation muss geöffnet bleiben.",
                [NewSessionName] = "Simulation {0}",
                [SessionSummaryFormat] = "{0} · {1:0.0} L gesamt · {2:0.#} bar abs · {3:0} % Wasser",
                [BottleSummaryFormat] = "{0} × {1:0.00} L · {2:0.0} L nominal",
                [ExportComplete] = "Die Sitzungsdaten wurden exportiert.",
                [ExportFailed] = "Die Datei konnte nicht exportiert werden.",
                [InvalidParameters] = "Ungültige Parameter",
                [InvalidValueFormat] = "Prüfen Sie diese Eingabe: {0}.",
                [ModelNotice] = "instationäre Flüssig-/Gasauströmung · Schwerkraft, ISA-Luftwiderstand, Verbindungsverluste und adiabatische Expansion",
                [SafetyNotice] = "Prüfen Sie Nenndruck, Alter und Zustand der Flasche vor dem Druckaufbau. Dieses Modell zertifiziert keine Startvorrichtung.",
                [ModelVersionFormat] = "Physikmodell {0}",
                [ModelAssumptions] = "Modellannahmen",
                [Close] = "Schließen"
            },
            [UiLanguage.Spanish] = new Dictionary<string, string>
            {
                [AppTitle] = "Simulador de cohete de agua",
                [NewSimulation] = "Nueva",
                [Duplicate] = "Duplicar",
                [Delete] = "Eliminar",
                [Run] = "Ejecutar simulación",
                [Parameters] = "Parámetros",
                [BottleBank] = "Banco de botellas",
                [BottleType] = "Tipo de botella",
                [BottleCount] = "Número de botellas",
                [BottleVolume] = "Volumen por botella",
                [TotalVolumeFormat] = "{0} × {1:0.00} L · {2:0.0} L total",
                [WaterFill] = "Llenado de agua",
                [WaterTemperature] = "Temperatura del agua",
                [WaterDensity] = "Densidad del agua",
                [Connectors] = "Conectores roscados huecos",
                [ConnectorNote] = "Se aplican en serie entre la cámara común y la boquilla.",
                [ConnectorDiameter] = "DI mm",
                [ConnectorLength] = "L mm",
                [ConnectorQuantity] = "Cant.",
                [ConnectorLoss] = "K",
                [AddConnector] = "Añadir conector",
                [ConnectorSummaryFormat] = "{0} conectores · {1:0.0} mL de volumen interno · {2:0.0} mm de cuello mínimo",
                [ConnectorNameFormat] = "Conector {0}",
                [Propulsion] = "Boquilla y gas",
                [Gas] = "Gas",
                [PressureAbsolute] = "Presión absoluta",
                [OutletDiameter] = "Diámetro de salida",
                [DischargeCoefficient] = "Coeficiente de descarga",
                [Advanced] = "Avanzado",
                [Vehicle] = "Vehículo",
                [DryMass] = "Masa seca (incluidas botellas)",
                [Results] = "Resultados",
                [Thrust] = "Empuje",
                [ChamberPressure] = "Presión de cámara",
                [WaterMass] = "Masa de agua",
                [Acceleration] = "Aceleración del vehículo",
                [Velocity] = "Velocidad ideal",
                [PressureLoss] = "Pérdida de presión de conectores",
                [PeakThrust] = "Empuje máximo",
                [BurnTime] = "Tiempo de empuje",
                [SpecificImpulse] = "Impulso específico",
                [DeltaV] = "Δv ideal",
                [Metric] = "Variable",
                [TimeAxis] = "tiempo (s)",
                [Samples] = "muestras",
                [Complete] = "Simulación completada",
                [Running] = "Integrando física…",
                [ReadyToRun] = "Listo",
                [Settings] = "Configuración",
                [SettingsSubtitle] = "Preferencias de aplicación y simulación",
                [Interface] = "Interfaz",
                [InterfaceSubtitle] = "Personaliza el espacio de trabajo y el idioma.",
                [Language] = "Idioma de visualización",
                [LanguageSubtitle] = "Los cambios se aplican en toda la aplicación.",
                [Appearance] = "Apariencia",
                [AppearanceSubtitle] = "Sigue a Windows o elige un tema fijo.",
                [Theme] = "Tema",
                [ThemeSystem] = "Usar configuración del sistema",
                [ThemeLight] = "Claro",
                [ThemeDark] = "Oscuro",
                [SimulationDefaults] = "Valores predeterminados",
                [SimulationDefaultsSubtitle] = "Preferencias para nuevas sesiones.",
                [OpenChart] = "Abrir gráfico tras ejecutar",
                [RememberWindow] = "Recordar tamaño y posición",
                [Saved] = "Configuración guardada",
                [Export] = "Exportar",
                [ExportCurrent] = "Exportar sesión actual (CSV)",
                [ExportAll] = "Exportar todas las sesiones (JSON)",
                [Rename] = "Cambiar nombre",
                [RenameSession] = "Cambiar nombre de simulación",
                [SessionNameLabel] = "Nombre",
                [Save] = "Guardar",
                [Cancel] = "Cancelar",
                [DeleteSessionTitle] = "Eliminar simulación",
                [DeleteSessionMessageFormat] = "¿Eliminar «{0}»? Esta acción no se puede deshacer.",
                [LastSessionCannotClose] = "Debe quedar abierta al menos una simulación.",
                [NewSessionName] = "Simulación {0}",
                [SessionSummaryFormat] = "{0} · {1:0.0} L total · {2:0.#} bar abs · {3:0} % agua",
                [BottleSummaryFormat] = "{0} × {1:0.00} L · {2:0.0} L nominal",
                [ExportComplete] = "Los datos de la sesión se exportaron.",
                [ExportFailed] = "No se pudo exportar el archivo.",
                [InvalidParameters] = "Parámetros no válidos",
                [InvalidValueFormat] = "Comprueba esta entrada: {0}.",
                [ModelNotice] = "descarga transitoria de líquido y gas · gravedad, resistencia ISA, pérdidas de conectores y expansión adiabática",
                [SafetyNotice] = "Comprueba la presión nominal, la antigüedad y el estado de la botella antes de presurizar. Este modelo no certifica la seguridad del lanzador.",
                [ModelVersionFormat] = "Modelo físico {0}",
                [ModelAssumptions] = "Supuestos del modelo",
                [Close] = "Cerrar"
            },
            [UiLanguage.Russian] = new Dictionary<string, string>
            {
                [AppTitle] = "Симулятор водяной ракеты",
                [NewSimulation] = "Создать",
                [Duplicate] = "Дублировать",
                [Delete] = "Удалить",
                [Run] = "Запустить симуляцию",
                [Parameters] = "Параметры",
                [BottleBank] = "Батарея бутылок",
                [BottleType] = "Тип бутылки",
                [BottleCount] = "Количество бутылок",
                [BottleVolume] = "Объём одной бутылки",
                [TotalVolumeFormat] = "{0} × {1:0.00} л · всего {2:0.0} л",
                [WaterFill] = "Заполнение водой",
                [WaterTemperature] = "Температура воды",
                [WaterDensity] = "Плотность воды",
                [Connectors] = "Полые резьбовые соединители",
                [ConnectorNote] = "Учитываются последовательно между общей камерой и соплом.",
                [ConnectorDiameter] = "Вн. д. мм",
                [ConnectorLength] = "Длина мм",
                [ConnectorQuantity] = "Кол.",
                [ConnectorLoss] = "K",
                [AddConnector] = "Добавить соединитель",
                [ConnectorSummaryFormat] = "{0} соединителей · {1:0.0} мл внутреннего объёма · минимум {2:0.0} мм",
                [ConnectorNameFormat] = "Соединитель {0}",
                [Propulsion] = "Сопло и газ",
                [Gas] = "Газ",
                [PressureAbsolute] = "Абсолютное давление",
                [OutletDiameter] = "Диаметр выхода",
                [DischargeCoefficient] = "Коэффициент расхода",
                [Advanced] = "Дополнительно",
                [Vehicle] = "Аппарат",
                [DryMass] = "Сухая масса (с бутылками)",
                [Results] = "Результаты",
                [Thrust] = "Тяга",
                [ChamberPressure] = "Давление в камере",
                [WaterMass] = "Масса воды",
                [Acceleration] = "Ускорение аппарата",
                [Velocity] = "Идеальная скорость",
                [PressureLoss] = "Потеря давления в соединителях",
                [PeakThrust] = "Пиковая тяга",
                [BurnTime] = "Время работы",
                [SpecificImpulse] = "Удельный импульс",
                [DeltaV] = "Идеальное Δv",
                [Metric] = "Параметр",
                [TimeAxis] = "время (с)",
                [Samples] = "отсчётов",
                [Complete] = "Симуляция завершена",
                [Running] = "Интегрирование физики…",
                [ReadyToRun] = "Готово",
                [Settings] = "Параметры",
                [SettingsSubtitle] = "Настройки приложения и симуляции",
                [Interface] = "Интерфейс",
                [InterfaceSubtitle] = "Настройте рабочую область и язык.",
                [Language] = "Язык интерфейса",
                [LanguageSubtitle] = "Изменения сразу применяются во всём приложении.",
                [Appearance] = "Оформление",
                [AppearanceSubtitle] = "Следовать Windows или выбрать тему.",
                [Theme] = "Тема",
                [ThemeSystem] = "Как в системе",
                [ThemeLight] = "Светлая",
                [ThemeDark] = "Тёмная",
                [SimulationDefaults] = "Параметры по умолчанию",
                [SimulationDefaultsSubtitle] = "Настройки для новых сеансов.",
                [OpenChart] = "Открывать график после запуска",
                [RememberWindow] = "Запоминать размер и положение окна",
                [Saved] = "Параметры сохранены",
                [Export] = "Экспорт",
                [ExportCurrent] = "Экспорт текущего сеанса (CSV)",
                [ExportAll] = "Экспорт всех сеансов (JSON)",
                [Rename] = "Переименовать",
                [RenameSession] = "Переименовать симуляцию",
                [SessionNameLabel] = "Имя",
                [Save] = "Сохранить",
                [Cancel] = "Отмена",
                [DeleteSessionTitle] = "Удалить симуляцию",
                [DeleteSessionMessageFormat] = "Удалить «{0}»? Это действие нельзя отменить.",
                [LastSessionCannotClose] = "Должна остаться открытой хотя бы одна симуляция.",
                [NewSessionName] = "Симуляция {0}",
                [SessionSummaryFormat] = "{0} · всего {1:0.0} л · {2:0.#} бар абс. · вода {3:0}%",
                [BottleSummaryFormat] = "{0} × {1:0.00} л · {2:0.0} л номинально",
                [ExportComplete] = "Данные сеанса экспортированы.",
                [ExportFailed] = "Не удалось экспортировать файл.",
                [InvalidParameters] = "Недопустимые параметры",
                [InvalidValueFormat] = "Проверьте это поле: {0}.",
                [ModelNotice] = "переходный выброс жидкости и газа · гравитация, сопротивление по МСА, потери в соединителях и адиабатное расширение",
                [SafetyNotice] = "Перед подачей давления проверьте номинальное давление, возраст и состояние бутылки. Модель не подтверждает безопасность пусковой установки.",
                [ModelVersionFormat] = "Физическая модель {0}",
                [ModelAssumptions] = "Допущения модели",
                [Close] = "Закрыть"
            }
        };

    public static string Text(UiLanguage language, string key)
    {
        if (Strings.TryGetValue(language, out var languageStrings) &&
            languageStrings.TryGetValue(key, out var value))
        {
            return value;
        }

        if (Strings[UiLanguage.English].TryGetValue(key, out var fallback))
        {
            return fallback;
        }

        return SupplementalText(language, key) ?? key;
    }

    private static string? SupplementalText(UiLanguage language, string key)
    {
        return key switch
        {
            BottleCountUnit => Pick(language, "pcs", "个", "本", "pièces", "Stk.", "uds.", "шт."),
            ConnectorRole => Pick(language, "Connection", "连接", "接続", "Liaison", "Verbindung", "Conexión", "Связь"),
            Flight => Pick(language, "Flight", "飞行", "飛翔", "Vol", "Flug", "Vuelo", "Полёт"),
            LaunchAngle => Pick(language, "Launch angle", "发射角", "発射角", "Angle de tir", "Startwinkel", "Ángulo de lanzamiento", "Угол запуска"),
            DragCoefficientCd => Pick(language, "Drag coefficient Cd", "阻力系数 Cd", "抗力係数 Cd", "Coefficient Cd", "Widerstandsbeiwert Cd", "Coeficiente Cd", "Коэффициент Cd"),
            FrontalArea => Pick(language, "Frontal area", "迎风面积", "正面面積", "Surface frontale", "Stirnfläche", "Área frontal", "Площадь миделя"),
            Impulse => Pick(language, "Total impulse", "总冲量", "総力積", "Impulsion totale", "Gesamtimpuls", "Impulso total", "Суммарный импульс"),
            MaxSpeed => Pick(language, "Maximum speed", "最大速度", "最大速度", "Vitesse maximale", "Höchstgeschwindigkeit", "Velocidad máxima", "Максимальная скорость"),
            Apogee => Pick(language, "Apogee", "最高点", "最高高度", "Apogée", "Gipfelhöhe", "Apogeo", "Апогей"),
            Range => Pick(language, "Range", "射程", "飛距離", "Portée", "Reichweite", "Alcance", "Дальность"),
            FlightTime => Pick(language, "Flight time", "飞行时间", "飛行時間", "Temps de vol", "Flugzeit", "Tiempo de vuelo", "Время полёта"),
            DragLoss => Pick(language, "Drag loss", "阻力损失", "抗力損失", "Perte par traînée", "Widerstandsverlust", "Pérdida por arrastre", "Потери на сопротивление"),
            References => Pick(language, "References", "参考资料", "参考文献", "Références", "Quellen", "Referencias", "Источники"),
            "altitude" => Pick(language, "Altitude", "高度", "高度", "Altitude", "Höhe", "Altitud", "Высота"),
            "drag" => Pick(language, "Drag force", "阻力", "抗力", "Force de traînée", "Widerstandskraft", "Fuerza de arrastre", "Сила сопротивления"),
            "connectorTopology" => Pick(language, "connector topology", "连接器数量与拓扑", "接続トポロジー", "topologie des raccords", "Verbinder-Topologie", "topología de conectores", "топология соединителей"),
            "timeout" => Pick(language, "calculation time step", "计算步长", "計算タイムステップ", "pas de calcul", "Rechenschritt", "paso de cálculo", "шаг расчёта"),
            _ => null
        };
    }

    public static string MetricKey(ChartMetric metric)
    {
        return metric switch
        {
            ChartMetric.Thrust => Thrust,
            ChartMetric.Pressure => ChamberPressure,
            ChartMetric.WaterMass => WaterMass,
            ChartMetric.Acceleration => Acceleration,
            ChartMetric.Velocity => Velocity,
            ChartMetric.PressureLoss => PressureLoss,
            ChartMetric.Altitude => "altitude",
            ChartMetric.Drag => "drag",
            _ => Thrust
        };
    }

    public static string MetricUnit(ChartMetric metric)
    {
        return metric switch
        {
            ChartMetric.Thrust => "N",
            ChartMetric.Pressure => "bar",
            ChartMetric.WaterMass => "kg",
            ChartMetric.Acceleration => "m/s²",
            ChartMetric.Velocity => "m/s",
            ChartMetric.PressureLoss => "bar",
            ChartMetric.Altitude => "m",
            ChartMetric.Drag => "N",
            _ => string.Empty
        };
    }

    public static string TimeAxisLabel(UiLanguage language)
    {
        return Text(language, TimeAxis);
    }

    public static string GasName(UiLanguage language, string gas)
    {
        return gas switch
        {
            "Hydrogen" => Pick(language, "Hydrogen", "氢气", "水素", "Hydrogène", "Wasserstoff", "Hidrógeno", "Водород"),
            "Nitrogen" => Pick(language, "Nitrogen", "氮气", "窒素", "Azote", "Stickstoff", "Nitrógeno", "Азот"),
            _ => Pick(language, "Air", "空气", "空気", "Air", "Luft", "Aire", "Воздух")
        };
    }

    public static string BottlePresetName(UiLanguage language, BottlePreset preset)
    {
        return preset switch
        {
            BottlePreset.HalfLiter => Pick(language, "0.5 L PET", "0.5 L PET 瓶", "0.5 L PET", "PET 0,5 L", "0,5 L PET", "PET 0,5 L", "ПЭТ 0,5 л"),
            BottlePreset.OneLiter => Pick(language, "1.0 L PET", "1.0 L PET 瓶", "1.0 L PET", "PET 1,0 L", "1,0 L PET", "PET 1,0 L", "ПЭТ 1,0 л"),
            BottlePreset.OneAndQuarterLiter => Pick(language, "1.25 L PET", "1.25 L PET 瓶", "1.25 L PET", "PET 1,25 L", "1,25 L PET", "PET 1,25 L", "ПЭТ 1,25 л"),
            BottlePreset.OneAndHalfLiter => Pick(language, "1.5 L PET", "1.5 L PET 瓶", "1.5 L PET", "PET 1,5 L", "1,5 L PET", "PET 1,5 L", "ПЭТ 1,5 л"),
            BottlePreset.TwoLiter => Pick(language, "2.0 L PET", "2.0 L PET 瓶", "2.0 L PET", "PET 2,0 L", "2,0 L PET", "PET 2,0 L", "ПЭТ 2,0 л"),
            _ => Pick(language, "Custom volume", "自定义容积", "カスタム容積", "Volume personnalisé", "Benutzerdefiniertes Volumen", "Volumen personalizado", "Свой объём")
        };
    }

    public static string SessionName(UiLanguage language, SessionPreset preset, double pressureBar)
    {
        var format = preset switch
        {
            SessionPreset.Baseline => Pick(
                language,
                "Baseline - {0:0.#} bar",
                "基准方案 - {0:0.#} bar",
                "基準 - {0:0.#} bar",
                "Référence - {0:0.#} bar",
                "Referenz - {0:0.#} bar",
                "Referencia - {0:0.#} bar",
                "Базовый - {0:0.#} бар"),
            SessionPreset.Lightweight => Pick(
                language,
                "Lightweight - {0:0.#} bar",
                "轻量方案 - {0:0.#} bar",
                "軽量 - {0:0.#} bar",
                "Léger - {0:0.#} bar",
                "Leichtbau - {0:0.#} bar",
                "Ligero - {0:0.#} bar",
                "Облегчённый - {0:0.#} бар"),
            SessionPreset.Hydrogen => Pick(
                language,
                "Hydrogen profile",
                "氢气方案",
                "水素プロファイル",
                "Profil hydrogène",
                "Wasserstoffprofil",
                "Perfil de hidrógeno",
                "Водородный профиль"),
            _ => string.Empty
        };

        return format.Contains("{0", StringComparison.Ordinal)
            ? string.Format(CultureInfo.CurrentCulture, format, pressureBar)
            : format;
    }

    public static string CopySuffix(UiLanguage language)
    {
        return Pick(language, "copy", "副本", "コピー", "copie", "Kopie", "copia", "копия");
    }

    public static string ValidationFieldName(UiLanguage language, SimulationInputError error)
    {
        return error switch
        {
            SimulationInputError.Pressure => Text(language, PressureAbsolute),
            SimulationInputError.BottleCount => Text(language, BottleCount),
            SimulationInputError.BottleVolume => Text(language, BottleVolume),
            SimulationInputError.WaterFill => Text(language, WaterFill),
            SimulationInputError.Temperature => Text(language, WaterTemperature),
            SimulationInputError.DryMass => Text(language, DryMass),
            SimulationInputError.WaterDensity => Text(language, WaterDensity),
            SimulationInputError.OutletDiameter => Text(language, OutletDiameter),
            SimulationInputError.DischargeCoefficient => Text(language, DischargeCoefficient),
            SimulationInputError.Gas => Text(language, Gas),
            SimulationInputError.LaunchAngle => Text(language, LaunchAngle),
            SimulationInputError.DragCoefficient => Text(language, DragCoefficientCd),
            SimulationInputError.FrontalArea => Text(language, FrontalArea),
            SimulationInputError.ConnectorTopology => Text(language, "connectorTopology"),
            SimulationInputError.ConnectorDiameter => Text(language, ConnectorDiameter),
            SimulationInputError.ConnectorLength => Text(language, ConnectorLength),
            SimulationInputError.ConnectorLoss => Text(language, ConnectorLoss),
            SimulationInputError.NoGasVolume => Text(language, BottleVolume),
            SimulationInputError.Timeout => Text(language, "timeout"),
            _ => Pick(language, "calculation time step", "计算步长", "計算ステップ", "pas de calcul", "Rechenschritt", "paso de cálculo", "шаг расчёта")
        };
    }

    private static string Pick(
        UiLanguage language,
        string english,
        string chinese,
        string japanese,
        string french,
        string german,
        string spanish,
        string russian)
    {
        return language switch
        {
            UiLanguage.ChineseSimplified => chinese,
            UiLanguage.Japanese => japanese,
            UiLanguage.French => french,
            UiLanguage.German => german,
            UiLanguage.Spanish => spanish,
            UiLanguage.Russian => russian,
            _ => english
        };
    }
}
