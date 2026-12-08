using Newtonsoft.Json;
using Protocol.Core.Messages;

namespace MitsubishiLaserMES.Core.Models.Eap
{
    /// <summary>
    /// 擴充共用協定的 RemoteCMD，讀取 EAP 於 PP_SELECT 額外帶下的層別與面別。
    /// 若日後 Protocol.Core 正式納入此欄位，即可移除本類別。
    /// </summary>
    public class RemoteCmdMessageEx : RemoteCMDMessage
    {
        [JsonProperty("Layer")]
        public string Layer { get; set; } = string.Empty;

        /// <summary>面別 (A 或 B)，來源為 MES 工單資料；未帶時由 RecipeID 名稱推算。</summary>
        [JsonProperty("Side")]
        public string Side { get; set; } = string.Empty;
    }
}
