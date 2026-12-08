using System.IO;
using System.Text.RegularExpressions;

namespace MitsubishiLaserMES.Core.Services.Coordination
{
    /// <summary>配方路徑的組合結果。</summary>
    public sealed class RecipePathResult
    {
        public bool Succeeded { get; internal set; }
        public string PartNo { get; internal set; } = string.Empty;
        public string Side { get; internal set; } = string.Empty;
        public string VersionSegment { get; internal set; } = string.Empty;
        public string FullPath { get; internal set; } = string.Empty;

        /// <summary>同資料夾下的條件檔完整路徑：{根目錄}\{料號}\{面}\{層}\{面} {層}.cnd。</summary>
        public string ConditionPath { get; internal set; } = string.Empty;

        /// <summary>面別是否取自 MES (PP_SELECT 的 Side)；false 表示由 RecipeID 名稱推算。</summary>
        public bool SideFromMes { get; internal set; }

        /// <summary>料號是否取自工單 (RecipeID 不符命名格式時)。</summary>
        public bool PartNoFromOrder { get; internal set; }

        /// <summary>組合路徑實際使用的層別 (Layer 為 {層}_{面} 時已去除面別)。</summary>
        public string Layer { get; internal set; } = string.Empty;

        /// <summary>面別是否由 Layer 拆出 (格式 {層}_{A|B})。</summary>
        public bool SideFromLayer { get; internal set; }

        /// <summary>失敗原因 (正體中文，供 LOG 使用)。</summary>
        public string ErrorDetail { get; internal set; } = string.Empty;

        /// <summary>失敗原因 (英文，供回覆 EAP 的 RtnMsg 使用)。</summary>
        public string ErrorMessage { get; internal set; } = string.Empty;
    }

    /// <summary>
    /// 依現場規則組合加工程式路徑：{根目錄}\{料號}\{A|B}\{層別}\{作業程式}。
    /// 作業程式命名為 {料號}-{A|B}[序號]-{版本} (例如 MHUN12AD03SEC-B1-05)，檔名原樣使用，副檔名由呼叫端依設定補上。
    /// 條件檔位於同資料夾，檔名為 "{面} {層}.cnd"。
    /// 面別優先使用 MES 帶下的面別 (Side 欄位，或 Layer 為 {層}_{A|B} 時拆出)；皆未帶時由 RecipeID 名稱推算 (舊規則)。
    /// </summary>
    public static class RecipePathBuilder
    {
        // 料號本身可能含有 '-'，故採貪婪比對，以最後一組 -A- / -B- 作為面別。
        // 實機命名的面別段可帶序號 (例如 MHUN12AD03SEC-B1-05 的 B1)，面別只取字母，序號不參與比對
        private static readonly Regex RecipePattern = new Regex(
            @"^(?<part>.+)-(?<side>[AB])(?<sideNo>[0-9]*)-(?<rest>.+)$", RegexOptions.CultureInvariant);

        /// <summary>條件檔副檔名；檔名為 "{面} {層}.cnd" (面別與層別以空格分隔)。</summary>
        public const string ConditionFileExtension = ".cnd";

        // Windows 檔名禁用字元，其中包含路徑分隔字元
        private static readonly char[] InvalidSegmentChars = { '\\', '/', ':', '*', '?', '"', '<', '>', '|' };

        /// <summary>機台 ProgramFile 節點的字串長度上限。</summary>
        public const int MaxPathLength = 128;

        // 磁碟機絕對路徑 (C:\...) 或 UNC (\\server\share\...)
        private static readonly Regex FullPathPattern = new Regex(
            @"^(?:[A-Za-z]:[\\/]|\\\\[^\\/]+[\\/][^\\/]+[\\/])", RegexOptions.CultureInvariant);

        /// <summary>
        /// 是否為完整絕對路徑。Path.IsPathRooted 會接受 "\x"、"C:x" 這類相對於目前磁碟或目錄的路徑，
        /// 且不檢查 ".."，因此不可用於判斷。
        /// </summary>
        public static bool IsFullPath(string path)
        {
            if (string.IsNullOrWhiteSpace(path) || !FullPathPattern.IsMatch(path)) return false;
            foreach (string segment in path.Split('\\', '/'))
            {
                if (segment.Trim() == "..") return false;
            }
            return true;
        }

        public static RecipePathResult Build(string baseDir, string recipeId, string layer, string side = null, string orderPartNo = null)
        {
            string recipe = recipeId?.Trim() ?? string.Empty;
            string layerName = layer?.Trim() ?? string.Empty;
            string mesSide = side?.Trim().ToUpperInvariant() ?? string.Empty;
            string orderPart = orderPartNo?.Trim() ?? string.Empty;
            var result = new RecipePathResult();

            if (recipe.Length == 0)
                return Fail(result, "RecipeID 為空", "RecipeID is empty");
            if (layerName.Length == 0)
                return Fail(result, "Layer 為空", "Layer is empty");
            if (string.IsNullOrWhiteSpace(baseDir))
                return Fail(result, "未設定根目錄 (Opc.RecipeDirectory)", "RecipeDirectory is not configured");

            if (mesSide.Length > 0 && mesSide != "A" && mesSide != "B")
            {
                return Fail(result, $"Side='{side}' 不是 A 或 B", $"Side must be A or B: '{side}'");
            }

            // MES 將層別與面別設定於同一參數，格式 {層}_{A|B} (例如 LV1_A)
            string layerSide = SplitLayerSide(ref layerName);
            if (layerSide.Length > 0)
            {
                if (layerName.Length == 0)
                {
                    return Fail(result, $"Layer='{layer?.Trim()}' 拆出面別後層別為空",
                        $"Layer is empty after removing side: '{layer?.Trim()}'");
                }

                if (mesSide.Length > 0 && mesSide != layerSide)
                {
                    return Fail(result,
                        $"Side='{mesSide}' 與 Layer='{layer?.Trim()}' 的面別 '{layerSide}' 不一致",
                        $"Side mismatch: Side={mesSide}, Layer side={layerSide}");
                }

                mesSide = layerSide;
                result.SideFromLayer = true;
            }
            result.Layer = layerName;

            Match match = RecipePattern.Match(recipe);
            if (mesSide.Length == 0)
            {
                // 舊規則：EAP 未帶 Side 時，由 RecipeID 名稱推算面別
                if (!match.Success)
                {
                    return Fail(result,
                        $"RecipeID='{recipe}' 不符合格式 {{料號}}-{{A|B}}[序號]-{{版本}} (面別僅接受大寫 A 或 B，可帶數字序號)",
                        $"RecipeID format invalid: '{recipe}', expected {{PartNo}}-{{A|B}}-{{Version}}");
                }

                result.PartNo = match.Groups["part"].Value;
                result.Side = match.Groups["side"].Value;
                result.VersionSegment = match.Groups["rest"].Value;
            }
            else if (match.Success)
            {
                // 兩個來源的面別不同時無法判斷何者正確，載入錯誤面別會造成報廢，故直接擋下
                if (match.Groups["side"].Value != mesSide)
                {
                    return Fail(result,
                        $"MES Side='{mesSide}' 與 RecipeID='{recipe}' 的面別 '{match.Groups["side"].Value}' 不一致",
                        $"Side mismatch: Side={mesSide}, RecipeID side={match.Groups["side"].Value}");
                }

                result.PartNo = match.Groups["part"].Value;
                result.Side = mesSide;
                result.VersionSegment = match.Groups["rest"].Value;
                result.SideFromMes = true;
            }
            else
            {
                // RecipeID 非 {料號}-{A|B}[序號]-{版本} 格式時，料號改取工單
                if (orderPart.Length == 0)
                {
                    return Fail(result,
                        $"RecipeID='{recipe}' 無法解析料號，且工單料號為空",
                        $"Cannot determine PartNo: RecipeID '{recipe}' has no part number and work order PartNo is empty");
                }

                result.PartNo = orderPart;
                result.Side = mesSide;
                result.SideFromMes = true;
                result.PartNoFromOrder = true;
            }

            // 每段只能是單一資料夾或檔案名稱，避免上位資料帶入 '..' 或分隔字元而跳出根目錄
            if (!IsValidSegment(recipe) || !IsValidSegment(result.PartNo))
            {
                return Fail(result, $"RecipeID='{recipe}' 含有路徑不允許的字元",
                    $"RecipeID contains invalid path characters: '{recipe}'");
            }

            if (!IsValidSegment(layerName))
            {
                return Fail(result, $"Layer='{layerName}' 含有路徑不允許的字元",
                    $"Layer contains invalid path characters: '{layerName}'");
            }

            string folder = Path.Combine(baseDir.Trim(), result.PartNo, result.Side, layerName);
            result.FullPath = Path.Combine(folder, recipe);
            if (result.FullPath.Length > MaxPathLength)
            {
                string tooLong = $"Program path too long: {result.FullPath.Length} > {MaxPathLength}";
                int length = result.FullPath.Length;
                result.FullPath = string.Empty;
                return Fail(result, $"組合路徑長度 {length} 超過上限 {MaxPathLength}", tooLong);
            }

            result.ConditionPath = Path.Combine(folder, result.Side + " " + layerName + ConditionFileExtension);
            if (result.ConditionPath.Length > MaxPathLength)
            {
                string tooLong = $"Condition path too long: {result.ConditionPath.Length} > {MaxPathLength}";
                int length = result.ConditionPath.Length;
                result.FullPath = string.Empty;
                result.ConditionPath = string.Empty;
                return Fail(result, $"條件檔路徑長度 {length} 超過上限 {MaxPathLength}", tooLong);
            }

            result.Succeeded = true;
            return result;
        }

        /// <summary>
        /// Layer 以 "_A" 或 "_B" 結尾 (不分大小寫) 時，去除該結尾並回傳大寫面別；否則回傳空字串且不變更 Layer。
        /// 僅看最後一個 '_'，層別本身可含 '_' (例如 L1_X_A → 層別 L1_X)。
        /// </summary>
        private static string SplitLayerSide(ref string layerName)
        {
            int sep = layerName.LastIndexOf('_');
            if (sep < 0 || sep != layerName.Length - 2) return string.Empty;

            char sideChar = char.ToUpperInvariant(layerName[layerName.Length - 1]);
            if (sideChar != 'A' && sideChar != 'B') return string.Empty;

            layerName = layerName.Substring(0, sep).Trim();
            return sideChar.ToString();
        }

        private static bool IsValidSegment(string segment)
        {
            // Windows 會忽略名稱結尾的 '.' 與空白；此檢查同時排除 '.' 與 '..'
            if (segment.Length == 0) return false;
            char last = segment[segment.Length - 1];
            if (last == '.' || last == ' ') return false;
            if (segment.IndexOfAny(InvalidSegmentChars) >= 0) return false;

            foreach (char c in segment)
            {
                if (char.IsControl(c)) return false;
            }
            return true;
        }

        private static RecipePathResult Fail(RecipePathResult result, string detail, string message)
        {
            result.ErrorDetail = detail;
            result.ErrorMessage = message;
            return result;
        }
    }
}
