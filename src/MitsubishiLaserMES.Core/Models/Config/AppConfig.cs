using System;
using MitsubishiLaserMES.Core.Logging;

namespace MitsubishiLaserMES.Core.Models.Config
{
    public class MqttSettings
    {
        public string Server { get; set; } = "127.0.0.1";
        public int Port { get; set; } = 1883;
        public string ClientId { get; set; } = "MitsubishiLaser_Middleware";
        public string Username { get; set; } = string.Empty;
        public string Password { get; set; } = string.Empty;

        // 站點參數
        public string Factory { get; set; } = "TN2";
        public string Floor { get; set; } = "Floor2";
        public string Area { get; set; } = "Yellow";
        public string EqID { get; set; } = "DR0026";

        // 逾時設定 (毫秒，預設 45 秒)
        public int TimeoutT1Ms { get; set; } = 45000;

        // 心跳間隔 (秒，預設 30 秒)
        public int AliveCheckIntervalSec { get; set; } = 30;

        // Topic 產生輔助
        public string ReportTopic => $"{Factory}/{Floor}/{Area}/{EqID}/Report";
        public string CommandTopic => $"{Factory}/{Floor}/{Area}/{EqID}/Command";
    }

    public class OpcSettings
    {
        public bool UseVirtualSimulator { get; set; } = true;
        public string EndpointUrl { get; set; } = "opc.tcp://127.0.0.1:4840";
        public bool UseSecurity { get; set; } = false;
        public ushort MinimumCertificateKeySize { get; set; } = 1024;
        public bool RejectSha1SignedCertificates { get; set; } = false;
        public bool AutoAcceptUntrustedCertificates { get; set; } = true;
        public string RecipeDirectory { get; set; } = @"c:\uPOL\Auto\";

        /// <summary>規則組合的作業程式路徑是否補上副檔名 (手動指定、絕對路徑不受影響)。</summary>
        public bool AppendProgramExtension { get; set; } = false;

        /// <summary>補上的副檔名，未寫開頭的 "." 時自動補上。</summary>
        public string ProgramFileExtension { get; set; } = ".prg";

        public int WatchdogIntervalSec { get; set; } = 1;
        public int PollingIntervalMs { get; set; } = 1000;

        /// <summary>唯讀模式：擋下所有對機台的寫入，供首次上機確認連線使用。</summary>
        public bool ReadOnlyMode { get; set; } = false;
    }

    public class AppConfig
    {
        public MqttSettings Mqtt { get; set; } = new MqttSettings();
        public OpcSettings Opc { get; set; } = new OpcSettings();
        public LogSettings LogSettings { get; set; } = new LogSettings();
        public string EquipmentProfilePath { get; set; } = "Dictionaries/DR0026.json";
        public EquipmentProfile Profile { get; set; } = new EquipmentProfile();
        public string Language { get; set; } = "zh-TW"; // zh-TW 或 en-US
        public MeasurementConfig Measurement { get; set; } = new MeasurementConfig();
    }

    /// <summary>
    /// 量測輸入設定。管理項目代碼與上傳格式尚待 EAP 確認，全部可由 appsettings.json 調整。
    /// </summary>
    public class MeasurementConfig
    {
        /// <summary>是否顯示主畫面「量測輸入」按鈕與出站提醒。</summary>
        public bool Enabled { get; set; } = true;

        /// <summary>每張工單需量測的片數。</summary>
        public int SheetCount { get; set; } = 1;

        /// <summary>每片每個項目的量測點數 (1~10)。</summary>
        public int PointsPerSheet { get; set; } = 5;

        /// <summary>參數名稱固定前綴 (不分工單)。EAP 管理項目若為「工單:項目」請改用 ParameterFormat 的 {WorkOrder}。</summary>
        public string ParameterPrefix { get; set; } = string.Empty;

        /// <summary>PerPoint：每一點各送一筆；Average：每片每個項目送一筆平均值。</summary>
        public string UploadMode { get; set; } = MeasurementUploadModes.PerPoint;

        /// <summary>參數名稱格式，可用 {Prefix}、{WorkOrder}、{Code}、{Sheet}、{Point}；例如 "{WorkOrder}:{Code}" 送出 2P26Z04UPTZ1:UP138。</summary>
        public string ParameterFormat { get; set; } = "{Prefix}{Code}";

        // Replace：避免 Newtonsoft 將設定檔的項目附加在預設清單後面造成重複
        [Newtonsoft.Json.JsonProperty(ObjectCreationHandling = Newtonsoft.Json.ObjectCreationHandling.Replace)]
        public System.Collections.Generic.List<MeasurementItemConfig> Items { get; set; } = new System.Collections.Generic.List<MeasurementItemConfig>
        {
            new MeasurementItemConfig { Code = "UP138", Name = "IC上孔徑", Unit = "um", Min = 110, Max = 120 },
            new MeasurementItemConfig { Code = "UPBO257", Name = "IC下孔徑", Unit = "um", Min = 90, Max = 115 }
        };
    }

    public static class MeasurementUploadModes
    {
        public const string PerPoint = "PerPoint";
        public const string Average = "Average";
    }

    /// <summary>單一量測項目 (管理項目) 設定。</summary>
    public class MeasurementItemConfig
    {
        public string Code { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public string Unit { get; set; } = string.Empty;
        public double Min { get; set; }
        public double Max { get; set; }
    }
}

