using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using MitsubishiLaserMES.Core.Common;
using MitsubishiLaserOpc.Models;

namespace MitsubishiLaserMES.Core.Services.Opc
{
    public interface IOpcService : IDisposable
    {
        bool IsConnected { get; }
        bool IsVirtual { get; }
        MitsubishiMachineStatusCode CurrentStatusCode { get; }
        MachineStatusLight CurrentStatusLight { get; }
        int ProcessedCount { get; }
        int ScheduledCount { get; }
        string ActiveLotId { get; }
        string ActiveProgramFile { get; }
        MitsubishiOpcMode CurrentOpcMode { get; }

        /// <summary>
        /// 最近一次配方交握成功後，讀回機台 Active.ProgramFile 與送出程式的比對結果：
        /// true = 相符、false = 3 秒內不符、null = 尚未交握 / 交握未成功 / 無法讀取。每次交握開始時重設為 null。
        /// </summary>
        bool? LastActiveProgramMatched { get; }

        event Action<bool> ConnectionStateChanged;
        event Action<MitsubishiOpcMode> OpcModeChanged;
        event Action<MachineStatusLight, MachineStatusLight> StatusLightChanged;
        event Action<int, int> ProcessedCountChanged; // oldVal, newVal
        event Action<string, string, bool> AlarmTriggered; // code, msg, isStart
        event Action<string> RecipeRequestedByMachine; // lotId
        event Action<string> LogMessage;

        /// <summary>取得最近讀值的複本 (以 OPC Tag 為鍵)，不會觸發讀取。</summary>
        IDictionary<string, OpcLiveValue> GetLiveValues();

        Task<bool> ConnectAsync(CancellationToken cancellationToken = default);
        Task DisconnectAsync();
        Task<bool> DeliverRecipeAsync(string recipeId, short sheetCount, CancellationToken cancellationToken = default);
        Task<bool> DeliverRecipeAsync(string programFile, string conditionFile, short sheetCount, string adminNo = null, CancellationToken cancellationToken = default);
        Task<bool> HandshakeRecipeToMachineAsync(string programFile, string conditionFile, short sheetCount, string adminNo = null, CancellationToken cancellationToken = default);
        Task<bool> RejectRecipeHandshakeAsync(short errorCode = -1, CancellationToken cancellationToken = default);
        Task<bool> StartScheduleAsync(CancellationToken cancellationToken = default);
        Task<bool> StopScheduleAsync(CancellationToken cancellationToken = default);
        Task<bool> ChangeOperatingModeAsync(short mode, CancellationToken cancellationToken = default);
    }
}
