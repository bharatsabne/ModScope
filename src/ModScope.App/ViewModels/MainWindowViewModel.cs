using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using ModScope.App.Services;
using ModScope.Core.Models;
using ModScope.Diagnostics.Discovery;
using ModScope.Diagnostics.Monitoring;
using ModScope.Diagnostics.Sequences;
using ModScope.Diagnostics.Simulator;
using ModScope.Infrastructure.Audit;
using ModScope.Infrastructure.Configuration;
using ModScope.Infrastructure.Reporting;
using ModScope.ModbusMaster;

namespace ModScope.App.ViewModels;

public partial class MainWindowViewModel : ObservableObject
{
    private IModbusMaster? _master;
    private IModbusTransport? _transport;
    private ModbusPollingEngine? _pollingEngine;
    private ModbusSimulatorServer? _simulatorServer;
    private readonly ConfigurationService _configService = new();
    private readonly AuditLogService _auditService = new();
    private readonly IStorageDialogService _dialogService;

    // Map of user-defined tags keyed by "TableType:Address"
    private readonly Dictionary<string, (string TagName, string Description)> _userTags = new();

    [ObservableProperty]
    private string _windowTitle = "ModScope — Industrial Modbus Diagnostic Studio";

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ConnectionButtonText))]
    private bool _isConnected;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(PollingButtonText))]
    [NotifyPropertyChangedFor(nameof(PollingButtonBackground))]
    private bool _isPolling;

    public string PollingButtonText => IsPolling ? "Stop Polling" : "Start Polling";
    public string PollingButtonBackground => IsPolling ? "#DC2626" : "#0284C7";

    [ObservableProperty]
    private bool _isSimulatorRunning;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsWriteEnabled))]
    [NotifyPropertyChangedFor(nameof(WriteAuthorizationText))]
    [NotifyPropertyChangedFor(nameof(WriteAuthorizationBackground))]
    [NotifyPropertyChangedFor(nameof(WriteAuthorizationForeground))]
    private bool _readOnlyMode = true;

    public bool IsWriteEnabled => !ReadOnlyMode;
    public string WriteAuthorizationText => ReadOnlyMode
        ? "🔒 Read-Only Lock Active — Uncheck 'Read-Only Lock' to authorize Modbus writes"
        : "🔓 Write Mode Authorized — Live Modbus writes enabled";
    public string WriteAuthorizationBackground => ReadOnlyMode ? "#3B2811" : "#123524";
    public string WriteAuthorizationForeground => ReadOnlyMode ? "#FBBF24" : "#34D399";

    [ObservableProperty]
    private int _selectedTabIndex;

    [ObservableProperty]
    private ModbusRegisterItem? _selectedRegisterItem;

    partial void OnSelectedRegisterItemChanged(ModbusRegisterItem? value)
    {
        if (value != null)
        {
            PopulateWriteFieldsFromItem(value);
        }
    }

    [ObservableProperty]
    private string _connectionStatusText = "Disconnected";

    public string ConnectionButtonText => IsConnected ? "Disconnect" : "Connect";

    // Active Config file path
    [ObservableProperty]
    private string _currentSettingsFilePath = string.Empty;

    // Connection settings: "TCP", "RTU", or "ASCII"
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsTcpMode))]
    [NotifyPropertyChangedFor(nameof(IsSerialMode))]
    private string _connectionType = "TCP";

    public bool IsTcpMode => ConnectionType == "TCP";
    public bool IsSerialMode => ConnectionType == "RTU" || ConnectionType == "ASCII";

    [ObservableProperty]
    private string _tcpHost = "127.0.0.1";

    [ObservableProperty]
    private int _tcpPort = 5020;

    [ObservableProperty]
    private string _serialPort = "COM1";

    [ObservableProperty]
    private int _baudRate = 9600;

    // Address Formatting Mode: "PLC 5-Digit (40001)", "PLC 6-Digit (400001)", "0-Based Raw (0)"
    [ObservableProperty]
    private string _selectedAddressFormat = "PLC 5-Digit (40001)";

    // Scan / Polling settings
    [ObservableProperty]
    private byte _slaveId = 1;

    [ObservableProperty]
    private string _startAddressText = "40001"; // Supports PLC (40001) or raw (0)

    [ObservableProperty]
    private ushort _registerCount = 10;

    [ObservableProperty]
    private string _selectedTableType = "HoldingRegister";

    // Display Format: "UInt16", "Int16", "Float32", "Double64", "Int32", "UInt32", "Int64", "ASCII", "Hex", "Binary"
    [ObservableProperty]
    private string _selectedDisplayFormat = "UInt16";

    // Byte / Word Order: "Big-Endian (ABCD / MSB-LSB)", "Little-Endian (DCBA / LSB-MSB)", "Word-Swap (CDAB)", "Byte-Swap (BADC)"
    [ObservableProperty]
    private string _selectedEndianness = "Big-Endian (ABCD / MSB-LSB)";

    partial void OnSelectedDisplayFormatChanged(string value)
    {
        var fmt = GetDisplayFormat();
        foreach (var item in RegisterItems)
        {
            item.DisplayFormat = fmt;
        }
        if (SelectedTableType != "Coil" && SelectedTableType != "DiscreteInput")
        {
            WriteDataType = MapDisplayFormatToWriteType(value);
        }
    }

    partial void OnSelectedEndiannessChanged(string value)
    {
        var end = GetEndiannessOrder();
        foreach (var item in RegisterItems)
        {
            item.Endianness = end;
        }
        WriteEndianness = value;
    }

    partial void OnSelectedAddressFormatChanged(string value)
    {
        var af = GetAddressFormatMode();
        foreach (var item in RegisterItems)
        {
            item.AddressFormat = af;
        }
    }

    // Write parameters
    [ObservableProperty]
    private string _writeAddressText = "40001"; // Supports 40001, 00001, or raw

    [ObservableProperty]
    private string _writeValueText = "0";

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsMaskWriteMode))]
    [NotifyPropertyChangedFor(nameof(IsStandardValueWriteMode))]
    private string _writeFunctionCode = "Auto (By Type & Address)";

    public bool IsMaskWriteMode => WriteFunctionCode.StartsWith("FC22", StringComparison.OrdinalIgnoreCase);
    public bool IsStandardValueWriteMode => !IsMaskWriteMode;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsCoilWriteType))]
    private string _writeDataType = "UInt16";

    public bool IsCoilWriteType => WriteDataType.StartsWith("Coil", StringComparison.OrdinalIgnoreCase)
                                   || WriteDataType.StartsWith("Bool", StringComparison.OrdinalIgnoreCase)
                                   || WriteFunctionCode.StartsWith("FC05", StringComparison.OrdinalIgnoreCase)
                                   || WriteFunctionCode.StartsWith("FC15", StringComparison.OrdinalIgnoreCase);

    [ObservableProperty]
    private string _writeEndianness = "Big-Endian (ABCD / MSB-LSB)";

    [ObservableProperty]
    private string _writeAndMaskText = "0xFFFF";

    [ObservableProperty]
    private string _writeOrMaskText = "0x0000";

    [ObservableProperty]
    private bool _verifyWriteReadBack = true;

    [ObservableProperty]
    private string _writeNotesText = string.Empty;

    [ObservableProperty]
    private string _writeStatusMessage = "Ready. Select any row or enter target address & value to write.";

    // Diagnostics & Discovery
    [ObservableProperty]
    private string _discoveryStatus = "Ready to scan";

    [ObservableProperty]
    private int _discoveryProgress;

    // Workspace & Settings Status
    [ObservableProperty]
    private string _settingsStatusMessage = "Settings loaded.";

    // Telemetry
    [ObservableProperty]
    private long _totalFrames;

    [ObservableProperty]
    private double _successRate = 100.0;

    [ObservableProperty]
    private double _latencyMs;

    [ObservableProperty]
    private long _crcErrors;

    [ObservableProperty]
    private long _timeoutErrors;

    public ObservableCollection<ModbusRegisterItem> RegisterItems { get; } = new();
    public ObservableCollection<ModbusRawFrame> RawFrames { get; } = new();
    public ObservableCollection<DiscoveredDevice> DiscoveredDevices { get; } = new();
    public ObservableCollection<SequenceStep> SequenceSteps { get; } = new();
    public ObservableCollection<AuditLogEntry> AuditLogs { get; } = new();
    public ObservableCollection<string> AvailableSerialPorts { get; } = new();

    public MainWindowViewModel(IStorageDialogService? dialogService = null)
    {
        _dialogService = dialogService ?? new AvaloniaStorageDialogService();
        RefreshSerialPorts();
        LoadSettings();
    }

    [RelayCommand]
    public void RefreshSerialPorts()
    {
        AvailableSerialPorts.Clear();
        foreach (var p in ModbusSerialTransport.GetPortNames())
        {
            AvailableSerialPorts.Add(p);
        }
        if (AvailableSerialPorts.Count > 0 && !AvailableSerialPorts.Contains(SerialPort))
        {
            SerialPort = AvailableSerialPorts[0];
        }
    }

    [RelayCommand]
    public async Task ToggleConnectionAsync()
    {
        if (IsConnected)
        {
            await DisconnectMasterAsync();
        }
        else
        {
            await ConnectMasterAsync();
        }
    }

    private async Task ConnectMasterAsync()
    {
        try
        {
            ConnectionStatusText = "Connecting...";
            if (ConnectionType == "TCP")
            {
                _transport = new ModbusTcpTransport(TcpHost, TcpPort, timeoutMs: 2500);
                _master = new ModbusTcpMaster(_transport);
            }
            else if (ConnectionType == "ASCII")
            {
                // Modbus ASCII over Serial Port
                _transport = new ModbusSerialTransport(SerialPort, BaudRate, timeoutMs: 2500);
                _master = new ModbusAsciiMaster(_transport);
            }
            else
            {
                // Modbus RTU over Serial Port
                _transport = new ModbusSerialTransport(SerialPort, BaudRate, timeoutMs: 2500);
                _master = new ModbusRtuMaster(_transport);
            }

            _master.FrameCaptured += Master_FrameCaptured;
            await _master.ConnectAsync();

            _pollingEngine = new ModbusPollingEngine(_master);
            _pollingEngine.DataPolled += PollingEngine_DataPolled;
            _pollingEngine.MetricsUpdated += PollingEngine_MetricsUpdated;

            IsConnected = true;
            ConnectionStatusText = $"Connected ({ConnectionType}: {(ConnectionType == "TCP" ? $"{TcpHost}:{TcpPort}" : SerialPort)})";
        }
        catch (Exception ex)
        {
            ConnectionStatusText = $"Connection Failed: {ex.Message}";
            IsConnected = false;
        }
    }

    private async Task DisconnectMasterAsync()
    {
        try
        {
            if (_pollingEngine != null)
            {
                _pollingEngine.StopPolling();
                IsPolling = false;
            }

            if (_master != null)
            {
                _master.FrameCaptured -= Master_FrameCaptured;
                await _master.DisconnectAsync();
                _master.Dispose();
                _master = null;
            }

            _transport?.Dispose();
            _transport = null;

            IsConnected = false;
            ConnectionStatusText = "Disconnected";
        }
        catch (Exception ex)
        {
            ConnectionStatusText = $"Disconnect error: {ex.Message}";
        }
    }

    private AddressFormatMode GetAddressFormatMode()
    {
        return SelectedAddressFormat switch
        {
            "0-Based Raw (0)" => AddressFormatMode.RawZeroBased,
            "PLC 6-Digit (400001)" => AddressFormatMode.Plc6Digit,
            _ => AddressFormatMode.Plc5Digit
        };
    }

    private DataDisplayFormat GetDisplayFormat()
    {
        return SelectedDisplayFormat switch
        {
            "Int16" => DataDisplayFormat.Int16,
            "Float32" => DataDisplayFormat.Float32,
            "Double64" => DataDisplayFormat.Double64,
            "Int32" => DataDisplayFormat.Int32,
            "UInt32" => DataDisplayFormat.UInt32,
            "Int64" => DataDisplayFormat.Int64,
            "ASCII" => DataDisplayFormat.Ascii,
            "Bool" => DataDisplayFormat.Bool,
            "Hex" => DataDisplayFormat.Hexadecimal,
            "Binary" => DataDisplayFormat.Binary,
            _ => DataDisplayFormat.UInt16
        };
    }

    private EndiannessOrder GetEndiannessOrder()
    {
        if (SelectedEndianness.Contains("Little-Endian", StringComparison.OrdinalIgnoreCase))
            return EndiannessOrder.LittleEndian;
        if (SelectedEndianness.Contains("Word-Swap", StringComparison.OrdinalIgnoreCase))
            return EndiannessOrder.WordSwap;
        if (SelectedEndianness.Contains("Byte-Swap", StringComparison.OrdinalIgnoreCase))
            return EndiannessOrder.ByteSwap;
        return EndiannessOrder.BigEndian;
    }

    [RelayCommand]
    public void TogglePolling()
    {
        if (!IsConnected || _pollingEngine == null) return;

        if (IsPolling)
        {
            _pollingEngine.StopPolling();
            IsPolling = false;
        }
        else
        {
            var parsed = ModbusPlcAddressFormatter.ParseAddress(StartAddressText);
            ushort rawStart = parsed.RawAddress;

            var tableType = SelectedTableType switch
            {
                "Coil" => ModbusTableType.Coil,
                "DiscreteInput" => ModbusTableType.DiscreteInput,
                "InputRegister" => ModbusTableType.InputRegister,
                _ => ModbusTableType.HoldingRegister
            };

            // If user typed a PLC format like 30001 or 10001, honor the inferred table type if compatible
            if (parsed.InferredTable.HasValue)
            {
                tableType = parsed.InferredTable.Value;
                SelectedTableType = tableType.ToString();
            }

            var addrFormat = GetAddressFormatMode();

            // Store current custom tags into dictionary before polling
            CaptureCurrentTags();

            _pollingEngine.SetMonitoredRange(SlaveId, tableType, rawStart, RegisterCount, _userTags, addrFormat);
            _pollingEngine.StartPolling();
            IsPolling = true;
        }
    }

    [RelayCommand]
    public void SaveWorkspaceSettings()
    {
        string? targetPath = string.IsNullOrWhiteSpace(CurrentSettingsFilePath) ? null : CurrentSettingsFilePath;
        SaveSettingsToPath(targetPath);
    }

    [RelayCommand]
    public async Task SaveWorkspaceSettingsAsAsync()
    {
        string defaultName = string.IsNullOrWhiteSpace(CurrentSettingsFilePath)
            ? "modscope_settings.json"
            : System.IO.Path.GetFileName(CurrentSettingsFilePath);

        var pickedPath = await _dialogService.SaveSettingsFileDialogAsync(defaultName);
        if (!string.IsNullOrWhiteSpace(pickedPath))
        {
            CurrentSettingsFilePath = pickedPath;
            SaveSettingsToPath(pickedPath);
        }
    }

    [RelayCommand]
    public async Task LoadWorkspaceSettingsFromFileAsync()
    {
        var pickedPath = await _dialogService.OpenSettingsFileDialogAsync();
        if (!string.IsNullOrWhiteSpace(pickedPath))
        {
            CurrentSettingsFilePath = pickedPath;
            LoadSettings(pickedPath);
        }
    }

    private void SaveSettingsToPath(string? path)
    {
        CaptureCurrentTags();

        var settings = new AppSettings
        {
            ReadOnlyMode = ReadOnlyMode,
            AddressFormat = GetAddressFormatMode(),
            DefaultSlaveId = SlaveId,
            DefaultStartAddress = ModbusPlcAddressFormatter.ParseAddress(StartAddressText).RawAddress,
            DefaultRegisterCount = RegisterCount,
            DefaultTableType = SelectedTableType,
            DefaultDisplayFormat = GetDisplayFormat(),
            DefaultEndianness = GetEndiannessOrder(),
            Connection = new ConnectionConfig
            {
                ConnectionType = ConnectionType switch
                {
                    "ASCII" => Core.Models.ConnectionType.Ascii,
                    "RTU" => Core.Models.ConnectionType.Rtu,
                    _ => Core.Models.ConnectionType.Tcp
                },
                Host = TcpHost,
                Port = TcpPort,
                SerialPortName = SerialPort,
                BaudRate = BaudRate
            },
            CustomTags = _userTags.Select(kv =>
            {
                var parts = kv.Key.Split(':');
                Enum.TryParse<ModbusTableType>(parts[0], out var tt);
                ushort.TryParse(parts[1], out var addr);
                return new TagDefinition
                {
                    TableType = tt,
                    Address = addr,
                    TagName = kv.Value.TagName,
                    Description = kv.Value.Description
                };
            }).ToList()
        };

        _configService.SaveSettings(settings, path);
        string displayPath = path ?? _configService.ConfigFilePath;
        SettingsStatusMessage = $"Saved: {System.IO.Path.GetFileName(displayPath)} ({_userTags.Count} tags) at {DateTime.Now:HH:mm:ss}";
    }

    [RelayCommand]
    public void ToggleSimulator()
    {
        if (IsSimulatorRunning)
        {
            _simulatorServer?.Stop();
            _simulatorServer?.Dispose();
            _simulatorServer = null;
            IsSimulatorRunning = false;
        }
        else
        {
            _simulatorServer = new ModbusSimulatorServer();
            _simulatorServer.Start(5020);
            IsSimulatorRunning = true;
            TcpPort = 5020;
            TcpHost = "127.0.0.1";
        }
    }

    private static string MapDisplayFormatToWriteType(string displayFormat)
    {
        return displayFormat switch
        {
            "Int16" => "Int16",
            "Float32" => "Float32 (2 Regs)",
            "Double64" => "Double64 (4 Regs)",
            "Int32" => "Int32 (2 Regs)",
            "UInt32" => "UInt32 (2 Regs)",
            "Int64" => "Int64 (4 Regs)",
            "ASCII" => "ASCII String",
            "Bool" => "Bool (1=ON, 0=OFF)",
            "Hex" => "Hex",
            _ => "UInt16"
        };
    }

    private void PopulateWriteFieldsFromItem(ModbusRegisterItem item)
    {
        WriteAddressText = item.PlcAddress;
        WriteEndianness = SelectedEndianness;

        if (item.TableType == ModbusTableType.Coil)
        {
            WriteFunctionCode = "Auto (By Type & Address)";
            WriteDataType = "Coil (ON/OFF or CSV)";
            WriteValueText = item.BooleanValue ? "1" : "0";
        }
        else if (item.TableType == ModbusTableType.HoldingRegister)
        {
            WriteFunctionCode = "Auto (By Type & Address)";
            WriteDataType = MapDisplayFormatToWriteType(SelectedDisplayFormat);
            WriteValueText = SelectedDisplayFormat == "Hex" ? item.HexValue : item.FormattedValue;
        }
        else
        {
            WriteStatusMessage = $"Note: {item.PlcAddress} ({item.TableType}) is a read-only Modbus input table. Select a Holding Register (40001+) or Coil (00001+) to write.";
        }
    }

    [RelayCommand]
    public void PrepareRowWrite(ModbusRegisterItem? item)
    {
        if (item == null) return;
        SelectedRegisterItem = item;
        PopulateWriteFieldsFromItem(item);
        if (item.TableType == ModbusTableType.HoldingRegister || item.TableType == ModbusTableType.Coil)
        {
            WriteStatusMessage = ReadOnlyMode
                ? $"Loaded {item.PlcAddress} ({item.TagName}) into Quick Write. Uncheck 'Read-Only Lock' to authorize write."
                : $"Loaded {item.PlcAddress} ({item.TagName}) — edit value and click Write & Verify.";
        }
    }

    [RelayCommand]
    public void OpenRowInWriteTab(ModbusRegisterItem? item)
    {
        if (item != null)
        {
            PrepareRowWrite(item);
        }
        SelectedTabIndex = 1;
    }

    [RelayCommand]
    public async Task ForceCoilOnAsync()
    {
        if (!WriteDataType.StartsWith("Bool", StringComparison.OrdinalIgnoreCase) &&
            !WriteDataType.StartsWith("Coil", StringComparison.OrdinalIgnoreCase))
        {
            WriteDataType = "Coil (ON/OFF or CSV)";
        }
        WriteValueText = "1";
        await ExecuteWriteAsync();
    }

    [RelayCommand]
    public async Task ForceCoilOffAsync()
    {
        if (!WriteDataType.StartsWith("Bool", StringComparison.OrdinalIgnoreCase) &&
            !WriteDataType.StartsWith("Coil", StringComparison.OrdinalIgnoreCase))
        {
            WriteDataType = "Coil (ON/OFF or CSV)";
        }
        WriteValueText = "0";
        await ExecuteWriteAsync();
    }

    [RelayCommand]
    public async Task ExecuteWriteAsync()
    {
        if (!IsConnected || _master == null)
        {
            WriteStatusMessage = "Cannot write: not connected to a Modbus device or simulator.";
            return;
        }

        if (ReadOnlyMode)
        {
            WriteStatusMessage = "Write Blocked: Read-Only Lock is active. Uncheck 'Read-Only Lock' to authorize writes.";
            return;
        }

        ushort rawAddr = 0;
        try
        {
            WriteStatusMessage = "Executing Modbus write...";

            var parsed = ModbusPlcAddressFormatter.ParseAddress(WriteAddressText);
            rawAddr = parsed.RawAddress;

            // Block writes to strictly read-only Modbus tables when inferred from 1xxxx / 3xxxx notation in Auto mode
            if (WriteFunctionCode.StartsWith("Auto", StringComparison.OrdinalIgnoreCase) &&
                (parsed.InferredTable == ModbusTableType.InputRegister || parsed.InferredTable == ModbusTableType.DiscreteInput))
            {
                WriteStatusMessage = $"Write Rejected: {WriteAddressText} belongs to read-only {parsed.InferredTable}. Target Holding Registers (40001+) or Coils (00001+).";
                return;
            }

            var endianness = ParseEndiannessOrder(WriteEndianness);
            string customNote = string.IsNullOrWhiteSpace(WriteNotesText) ? string.Empty : $" | {WriteNotesText.Trim()}";

            // 1. FC22: Mask Write Register
            if (IsMaskWriteMode)
            {
                ushort andMask = ParseHexOrUInt16(WriteAndMaskText);
                ushort orMask = ParseHexOrUInt16(WriteOrMaskText);

                ushort? oldReg = await TryReadSingleHoldingRegisterAsync(SlaveId, rawAddr);
                await _master.MaskWriteRegisterAsync(SlaveId, rawAddr, andMask, orMask);

                bool verified = true;
                string verifyDetail = "Mask write sent";
                if (VerifyWriteReadBack)
                {
                    var readBack = await _master.ReadHoldingRegistersAsync(SlaveId, rawAddr, 1);
                    if (readBack.Length > 0)
                    {
                        RefreshLocalRegisterItemsAfterWrite(rawAddr, readBack);
                        if (oldReg.HasValue)
                        {
                            ushort expected = (ushort)((oldReg.Value & andMask) | (orMask & (~andMask)));
                            verified = readBack[0] == expected;
                            verifyDetail = verified
                                ? $"Read-back verified (0x{oldReg.Value:X4} -> 0x{readBack[0]:X4})"
                                : $"Read-back mismatch (expected 0x{expected:X4}, got 0x{readBack[0]:X4})";
                        }
                        else
                        {
                            verifyDetail = $"Read-back value: 0x{readBack[0]:X4} ({readBack[0]})";
                        }
                    }
                }

                _auditService.Log(new AuditLogEntry(
                    DateTime.UtcNow,
                    "MaskWriteRegister (FC22)",
                    SlaveId,
                    rawAddr,
                    oldReg.HasValue ? $"0x{oldReg.Value:X4}" : "Unknown",
                    $"AND=0x{andMask:X4}, OR=0x{orMask:X4}",
                    verified,
                    "Engineer",
                    $"{verifyDetail} (Addr {WriteAddressText}){customNote}"));

                WriteStatusMessage = $"Success [FC22]: Mask Write at {WriteAddressText} (Raw {rawAddr}) — {verifyDetail}";
                SyncAuditLogs();
                return;
            }

            // 2. Determine whether target is Coil(s) or Holding Register(s)
            bool isCoilOperation =
                WriteFunctionCode.StartsWith("FC05", StringComparison.OrdinalIgnoreCase) ||
                WriteFunctionCode.StartsWith("FC15", StringComparison.OrdinalIgnoreCase) ||
                (WriteFunctionCode.StartsWith("Auto", StringComparison.OrdinalIgnoreCase) &&
                 (parsed.InferredTable == ModbusTableType.Coil ||
                  WriteDataType.StartsWith("Coil", StringComparison.OrdinalIgnoreCase) ||
                  (parsed.InferredTable == null && SelectedTableType == "Coil" && WriteDataType == "UInt16" && IsBooleanToken(WriteValueText))));

            if (isCoilOperation)
            {
                bool[] coilValues = ParseCoilValues(WriteValueText);
                if (WriteFunctionCode.StartsWith("FC05", StringComparison.OrdinalIgnoreCase) && coilValues.Length > 1)
                {
                    WriteStatusMessage = "FC05 writes a single coil only. Use 'Auto' or 'FC15 - Write Multiple Coils' for comma-separated coils.";
                    return;
                }

                string oldCoilStr = await TryReadOldCoilsStringAsync(SlaveId, rawAddr, (ushort)coilValues.Length);
                bool useMultiCoil = WriteFunctionCode.StartsWith("FC15", StringComparison.OrdinalIgnoreCase) || coilValues.Length > 1;

                if (useMultiCoil)
                {
                    await _master.WriteMultipleCoilsAsync(SlaveId, rawAddr, coilValues);
                }
                else
                {
                    await _master.WriteSingleCoilAsync(SlaveId, rawAddr, coilValues[0]);
                }

                bool verified = true;
                string verifyText = "Write sent";
                if (VerifyWriteReadBack)
                {
                    var verifyCoils = await _master.ReadCoilsAsync(SlaveId, rawAddr, (ushort)coilValues.Length);
                    verified = verifyCoils.Length == coilValues.Length && verifyCoils.SequenceEqual(coilValues);
                    RefreshLocalCoilItemsAfterWrite(rawAddr, verifyCoils);
                    verifyText = verified ? "Read-back verified" : "Read-back mismatch";
                }

                string formattedCoils = string.Join(",", coilValues.Select(c => c ? "ON(1)" : "OFF(0)"));
                string opName = useMultiCoil ? $"WriteMultipleCoils (FC15 x{coilValues.Length})" : "WriteSingleCoil (FC05)";

                _auditService.Log(new AuditLogEntry(
                    DateTime.UtcNow,
                    opName,
                    SlaveId,
                    rawAddr,
                    oldCoilStr,
                    formattedCoils,
                    verified,
                    "Engineer",
                    $"{verifyText} (PLC {WriteAddressText}){customNote}"));

                WriteStatusMessage = verified
                    ? $"Success [{(useMultiCoil ? "FC15" : "FC05")}]: Wrote & Verified Coil(s) at {WriteAddressText} (Raw {rawAddr}) = {formattedCoils}"
                    : $"Warning [{(useMultiCoil ? "FC15" : "FC05")}]: Write sent to {WriteAddressText} but read-back did not match.";

                SyncAuditLogs();
                return;
            }

            // 3. Holding Register Write (FC06 Single Register / FC16 Multiple Registers for Float32, Double64, Int32, Int64, ASCII, CSV)
            ushort[] words = EncodeRegisterWriteWords(WriteValueText, WriteDataType, endianness);
            if (WriteFunctionCode.StartsWith("FC06", StringComparison.OrdinalIgnoreCase) && words.Length > 1)
            {
                WriteStatusMessage = $"FC06 supports 1 register (16-bit) only, while '{WriteDataType}' requires {words.Length} registers. Select 'Auto' or 'FC16 - Write Multiple Registers'.";
                return;
            }

            string oldRegStr = await TryReadOldRegistersStringAsync(SlaveId, rawAddr, (ushort)words.Length);
            bool useFc16 = WriteFunctionCode.StartsWith("FC16", StringComparison.OrdinalIgnoreCase) || words.Length > 1;

            if (useFc16)
            {
                await _master.WriteMultipleRegistersAsync(SlaveId, rawAddr, words);
            }
            else
            {
                await _master.WriteSingleRegisterAsync(SlaveId, rawAddr, words[0]);
            }

            bool regVerified = true;
            string regVerifyNote = "Write sent (verification skipped)";
            if (VerifyWriteReadBack)
            {
                var verifyRegs = await _master.ReadHoldingRegistersAsync(SlaveId, rawAddr, (ushort)words.Length);
                regVerified = verifyRegs.Length == words.Length && verifyRegs.SequenceEqual(words);
                RefreshLocalRegisterItemsAfterWrite(rawAddr, verifyRegs);
                regVerifyNote = regVerified
                    ? "Read-back verified"
                    : $"Read-back mismatch (got [{string.Join(", ", verifyRegs.Select(r => $"0x{r:X4}"))}])";
            }

            string hexWords = string.Join(" ", words.Select(w => $"0x{w:X4}"));
            string regOpName = useFc16 ? $"WriteMultipleRegisters (FC16 x{words.Length})" : "WriteSingleRegister (FC06)";

            _auditService.Log(new AuditLogEntry(
                DateTime.UtcNow,
                regOpName,
                SlaveId,
                rawAddr,
                oldRegStr,
                $"{WriteValueText} [{hexWords}]",
                regVerified,
                "Engineer",
                $"{regVerifyNote} | Type={WriteDataType}, Order={endianness} (Addr {WriteAddressText}){customNote}"));

            WriteStatusMessage = regVerified
                ? $"Success [{(useFc16 ? "FC16" : "FC06")}]: Wrote {WriteDataType} '{WriteValueText}' ({words.Length} reg{(words.Length > 1 ? "s" : "")}: {hexWords}) to {WriteAddressText} (Raw {rawAddr}) — {regVerifyNote}"
                : $"Warning [{(useFc16 ? "FC16" : "FC06")}]: Wrote to {WriteAddressText} but {regVerifyNote}";

            SyncAuditLogs();
        }
        catch (Exception ex)
        {
            WriteStatusMessage = $"Write Failed: {ex.Message}";
            _auditService.Log(new AuditLogEntry(
                DateTime.UtcNow,
                "WriteError",
                SlaveId,
                rawAddr,
                "-",
                WriteValueText,
                false,
                "Engineer",
                ex.Message));
            SyncAuditLogs();
        }
    }

    public static ushort[] EncodeRegisterWriteWords(string valueText, string dataType, EndiannessOrder endianness)
    {
        if (dataType.StartsWith("ASCII", StringComparison.OrdinalIgnoreCase))
        {
            string text = valueText ?? string.Empty;
            int regCount = Math.Max(1, (text.Length + 1) / 2);
            bool swapAsciiBytes = endianness == EndiannessOrder.ByteSwap || endianness == EndiannessOrder.LittleEndian;
            return ModbusDataConverter.FromAsciiString(text, regCount, swapAsciiBytes);
        }

        string trimmed = (valueText ?? string.Empty).Trim();
        if (string.IsNullOrEmpty(trimmed))
            throw new FormatException("Enter a value to write.");

        bool byteSwap = endianness == EndiannessOrder.ByteSwap;
        var inv = System.Globalization.CultureInfo.InvariantCulture;

        if (dataType.StartsWith("Float32", StringComparison.OrdinalIgnoreCase))
        {
            float f = float.Parse(trimmed, inv);
            return ModbusDataConverter.FromSingle(f, endianness);
        }

        if (dataType.StartsWith("Double64", StringComparison.OrdinalIgnoreCase))
        {
            double d = double.Parse(trimmed, inv);
            return ModbusDataConverter.FromDouble(d, endianness);
        }

        if (dataType.StartsWith("Int32", StringComparison.OrdinalIgnoreCase))
        {
            int i32 = int.Parse(trimmed, inv);
            return ModbusDataConverter.FromInt32(i32, endianness);
        }

        if (dataType.StartsWith("UInt32", StringComparison.OrdinalIgnoreCase))
        {
            uint u32 = trimmed.StartsWith("0x", StringComparison.OrdinalIgnoreCase)
                ? Convert.ToUInt32(trimmed[2..], 16)
                : uint.Parse(trimmed, inv);
            return ModbusDataConverter.FromUInt32(u32, endianness);
        }

        if (dataType.StartsWith("Int64", StringComparison.OrdinalIgnoreCase))
        {
            long i64 = long.Parse(trimmed, inv);
            return ModbusDataConverter.FromInt64(i64, endianness);
        }

        if (dataType.StartsWith("Bool", StringComparison.OrdinalIgnoreCase))
        {
            bool[] boolVals = ParseCoilValues(trimmed);
            return boolVals.Select(b => b ? (ushort)1 : (ushort)0).ToArray();
        }

        if (dataType.StartsWith("Int16", StringComparison.OrdinalIgnoreCase))
        {
            var tokens = SplitCsvTokens(trimmed);
            return tokens.Select(t => ModbusDataConverter.FromInt16(short.Parse(t, inv), byteSwap)).ToArray();
        }

        // UInt16, Hex, or Register Array (CSV)
        var rawTokens = SplitCsvTokens(trimmed);
        return rawTokens.Select(t => ModbusDataConverter.FromUInt16(ParseHexOrUInt16(t), byteSwap)).ToArray();
    }

    private static string[] SplitCsvTokens(string input)
    {
        var tokens = input.Split([',', ';'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        return tokens.Length > 0 ? tokens : [input.Trim()];
    }

    private static ushort ParseHexOrUInt16(string text)
    {
        string t = text.Trim();
        if (t.StartsWith("0x", StringComparison.OrdinalIgnoreCase))
            return Convert.ToUInt16(t[2..], 16);
        if (t.StartsWith("0b", StringComparison.OrdinalIgnoreCase))
            return Convert.ToUInt16(t[2..], 2);
        return ushort.Parse(t, System.Globalization.CultureInfo.InvariantCulture);
    }

    private static bool IsBooleanToken(string text)
    {
        string t = (text ?? string.Empty).Trim();
        return t.Equals("true", StringComparison.OrdinalIgnoreCase) ||
               t.Equals("false", StringComparison.OrdinalIgnoreCase) ||
               t.Equals("on", StringComparison.OrdinalIgnoreCase) ||
               t.Equals("off", StringComparison.OrdinalIgnoreCase);
    }

    private static bool[] ParseCoilValues(string text)
    {
        var tokens = SplitCsvTokens(text ?? string.Empty);
        bool[] result = new bool[tokens.Length];
        for (int i = 0; i < tokens.Length; i++)
        {
            string t = tokens[i].Trim();
            if (t == "1" || t.Equals("true", StringComparison.OrdinalIgnoreCase) || t.Equals("on", StringComparison.OrdinalIgnoreCase) || t.Equals("high", StringComparison.OrdinalIgnoreCase))
                result[i] = true;
            else if (t == "0" || t.Equals("false", StringComparison.OrdinalIgnoreCase) || t.Equals("off", StringComparison.OrdinalIgnoreCase) || t.Equals("low", StringComparison.OrdinalIgnoreCase))
                result[i] = false;
            else
                throw new FormatException($"Invalid coil value '{t}'. Use 1/0, ON/OFF, or TRUE/FALSE.");
        }
        return result;
    }

    private static EndiannessOrder ParseEndiannessOrder(string endiannessText)
    {
        if (endiannessText.Contains("Little-Endian", StringComparison.OrdinalIgnoreCase))
            return EndiannessOrder.LittleEndian;
        if (endiannessText.Contains("Word-Swap", StringComparison.OrdinalIgnoreCase))
            return EndiannessOrder.WordSwap;
        if (endiannessText.Contains("Byte-Swap", StringComparison.OrdinalIgnoreCase))
            return EndiannessOrder.ByteSwap;
        return EndiannessOrder.BigEndian;
    }

    private async Task<ushort?> TryReadSingleHoldingRegisterAsync(byte slaveId, ushort addr)
    {
        try
        {
            if (_master == null) return null;
            var res = await _master.ReadHoldingRegistersAsync(slaveId, addr, 1);
            return res.Length > 0 ? res[0] : null;
        }
        catch
        {
            return null;
        }
    }

    private async Task<string> TryReadOldRegistersStringAsync(byte slaveId, ushort startAddr, ushort count)
    {
        try
        {
            if (_master == null) return "Unknown";
            var res = await _master.ReadHoldingRegistersAsync(slaveId, startAddr, count);
            return res.Length > 0 ? string.Join(" ", res.Select(r => $"0x{r:X4}")) : "Unknown";
        }
        catch
        {
            return "Unknown";
        }
    }

    private async Task<string> TryReadOldCoilsStringAsync(byte slaveId, ushort startAddr, ushort count)
    {
        try
        {
            if (_master == null) return "Unknown";
            var res = await _master.ReadCoilsAsync(slaveId, startAddr, count);
            return res.Length > 0 ? string.Join(",", res.Select(c => c ? "ON(1)" : "OFF(0)")) : "Unknown";
        }
        catch
        {
            return "Unknown";
        }
    }

    private void RefreshLocalRegisterItemsAfterWrite(ushort startAddr, ushort[] verifiedWords)
    {
        if (RegisterItems.Count == 0) return;

        for (int w = 0; w < verifiedWords.Length; w++)
        {
            ushort addr = (ushort)(startAddr + w);
            var match = RegisterItems.FirstOrDefault(r => r.TableType == ModbusTableType.HoldingRegister && r.Address == addr);
            if (match != null)
            {
                match.RawValue = verifiedWords[w];
                match.LastUpdated = DateTime.UtcNow;
            }
        }

        // Re-link adjacent lookahead words across RegisterItems so 32-bit/64-bit decoded values update immediately
        for (int i = 0; i < RegisterItems.Count; i++)
        {
            if (RegisterItems[i].TableType != ModbusTableType.HoldingRegister) continue;
            ushort w1 = (i + 1 < RegisterItems.Count) ? RegisterItems[i + 1].RawValue : RegisterItems[i].NextWord1;
            ushort w2 = (i + 2 < RegisterItems.Count) ? RegisterItems[i + 2].RawValue : RegisterItems[i].NextWord2;
            ushort w3 = (i + 3 < RegisterItems.Count) ? RegisterItems[i + 3].RawValue : RegisterItems[i].NextWord3;
            RegisterItems[i].UpdateAdjacentRegisters(w1, w2, w3);
        }
    }

    private void RefreshLocalCoilItemsAfterWrite(ushort startAddr, bool[] verifiedCoils)
    {
        for (int c = 0; c < verifiedCoils.Length; c++)
        {
            ushort addr = (ushort)(startAddr + c);
            var match = RegisterItems.FirstOrDefault(r => r.TableType == ModbusTableType.Coil && r.Address == addr);
            if (match != null)
            {
                match.BooleanValue = verifiedCoils[c];
                match.RawValue = verifiedCoils[c] ? (ushort)1 : (ushort)0;
                match.FormattedValue = verifiedCoils[c] ? "ON" : "OFF";
                match.LastUpdated = DateTime.UtcNow;
            }
        }
    }

    [RelayCommand]
    public async Task StartDeviceDiscoveryAsync()
    {
        if (!IsConnected || _master == null)
        {
            DiscoveryStatus = "Connect to device/bus first to perform discovery.";
            return;
        }

        DiscoveredDevices.Clear();
        DiscoveryStatus = "Scanning slave IDs 1 to 16...";
        var scanner = new ModbusDeviceScanner(_master);
        var progress = new Progress<(byte currentId, int percent)>(p =>
        {
            DiscoveryProgress = p.percent;
            DiscoveryStatus = $"Scanning Slave ID {p.currentId} ({p.percent}%)...";
        });

        var results = await scanner.ScanSlaveIdsAsync(1, 16, progress);
        foreach (var dev in results)
        {
            DiscoveredDevices.Add(dev);
        }

        DiscoveryStatus = $"Discovery complete: {results.Count} device(s) found.";
    }

    [RelayCommand]
    public async Task RunCommissioningSequenceAsync()
    {
        if (!IsConnected || _master == null) return;

        var runner = new DiagnosticSequenceRunner(_master);
        var steps = runner.CreateStandardCommissioningSequence(SlaveId);
        SequenceSteps.Clear();
        foreach (var s in steps) SequenceSteps.Add(s);

        var progress = new Progress<SequenceStep>(step =>
        {
            int idx = SequenceSteps.IndexOf(step);
            if (idx >= 0)
            {
                SequenceSteps[idx] = step;
            }
        });

        await runner.RunSequenceAsync(steps, progress);
    }

    [RelayCommand]
    public void ClearRawFrames()
    {
        RawFrames.Clear();
    }

    private void Master_FrameCaptured(object? sender, ModbusRawFrame frame)
    {
        Avalonia.Threading.Dispatcher.UIThread.Post(() =>
        {
            RawFrames.Insert(0, frame);
            if (RawFrames.Count > 500)
            {
                RawFrames.RemoveAt(RawFrames.Count - 1);
            }
            TotalFrames++;
        });
    }

    private void PollingEngine_DataPolled(object? sender, IReadOnlyList<ModbusRegisterItem> items)
    {
        Avalonia.Threading.Dispatcher.UIThread.Post(() =>
        {
            var fmt = GetDisplayFormat();
            var end = GetEndiannessOrder();
            var af = GetAddressFormatMode();

            // If collection is empty or count changed, populate from scratch
            if (RegisterItems.Count != items.Count)
            {
                RegisterItems.Clear();
                foreach (var item in items)
                {
                    item.DisplayFormat = fmt;
                    item.Endianness = end;
                    item.AddressFormat = af;

                    // Restore user tag if previously customized
                    string key = $"{item.TableType}:{item.Address}";
                    if (_userTags.TryGetValue(key, out var tag))
                    {
                        item.TagName = tag.TagName;
                        item.Description = tag.Description;
                    }
                    item.UpdateFormattedValue();
                    RegisterItems.Add(item);
                }
            }
            else
            {
                // In-place value update to preserve user-edited text in cells
                for (int i = 0; i < items.Count; i++)
                {
                    RegisterItems[i].DisplayFormat = fmt;
                    RegisterItems[i].Endianness = end;
                    RegisterItems[i].AddressFormat = af;
                    RegisterItems[i].BooleanValue = items[i].BooleanValue;
                    RegisterItems[i].RawValue = items[i].RawValue;
                    RegisterItems[i].UpdateAdjacentRegisters(items[i].NextWord1, items[i].NextWord2, items[i].NextWord3);
                    RegisterItems[i].LastUpdated = items[i].LastUpdated;
                }
            }
        });
    }

    private void CaptureCurrentTags()
    {
        foreach (var item in RegisterItems)
        {
            if (!string.IsNullOrWhiteSpace(item.TagName) || !string.IsNullOrWhiteSpace(item.Description))
            {
                string key = $"{item.TableType}:{item.Address}";
                _userTags[key] = (item.TagName, item.Description);
            }
        }
    }

    private void PollingEngine_MetricsUpdated(object? sender, CommunicationHealthMetrics metrics)
    {
        Avalonia.Threading.Dispatcher.UIThread.Post(() =>
        {
            SuccessRate = metrics.PacketSuccessRate;
            LatencyMs = Math.Round(metrics.LastResponseTimeMs, 1);
            CrcErrors = metrics.CrcErrors;
            TimeoutErrors = metrics.TimeoutErrors;
        });
    }

    private void SyncAuditLogs()
    {
        AuditLogs.Clear();
        foreach (var a in _auditService.Entries)
        {
            AuditLogs.Add(a);
        }
    }

    private void LoadSettings(string? path = null)
    {
        var settings = _configService.LoadSettings(path);
        ReadOnlyMode = settings.ReadOnlyMode;

        ConnectionType = settings.Connection.ConnectionType switch
        {
            Core.Models.ConnectionType.Ascii => "ASCII",
            Core.Models.ConnectionType.Rtu => "RTU",
            _ => "TCP"
        };

        TcpHost = settings.Connection.Host;
        TcpPort = settings.Connection.Port;
        BaudRate = settings.Connection.BaudRate;
        SerialPort = settings.Connection.SerialPortName;

        SelectedAddressFormat = settings.AddressFormat switch
        {
            AddressFormatMode.RawZeroBased => "0-Based Raw (0)",
            AddressFormatMode.Plc6Digit => "PLC 6-Digit (400001)",
            _ => "PLC 5-Digit (40001)"
        };

        SelectedDisplayFormat = settings.DefaultDisplayFormat switch
        {
            DataDisplayFormat.Int16 => "Int16",
            DataDisplayFormat.Float32 => "Float32",
            DataDisplayFormat.Double64 => "Double64",
            DataDisplayFormat.Int32 => "Int32",
            DataDisplayFormat.UInt32 => "UInt32",
            DataDisplayFormat.Int64 => "Int64",
            DataDisplayFormat.Ascii => "ASCII",
            DataDisplayFormat.Bool => "Bool",
            DataDisplayFormat.Hexadecimal => "Hex",
            DataDisplayFormat.Binary => "Binary",
            _ => "UInt16"
        };

        SelectedEndianness = settings.DefaultEndianness switch
        {
            EndiannessOrder.LittleEndian => "Little-Endian (DCBA / LSB-MSB)",
            EndiannessOrder.WordSwap => "Word-Swap (CDAB)",
            EndiannessOrder.ByteSwap => "Byte-Swap (BADC)",
            _ => "Big-Endian (ABCD / MSB-LSB)"
        };

        SlaveId = settings.DefaultSlaveId;
        SelectedTableType = string.IsNullOrEmpty(settings.DefaultTableType) ? "HoldingRegister" : settings.DefaultTableType;
        RegisterCount = settings.DefaultRegisterCount > 0 ? settings.DefaultRegisterCount : (ushort)10;

        StartAddressText = ModbusPlcAddressFormatter.FormatAddress(
            settings.DefaultStartAddress,
            Enum.TryParse<ModbusTableType>(SelectedTableType, out var tt) ? tt : ModbusTableType.HoldingRegister,
            settings.AddressFormat);

        WriteAddressText = StartAddressText;

        // Load custom tags
        _userTags.Clear();
        if (settings.CustomTags != null)
        {
            foreach (var t in settings.CustomTags)
            {
                _userTags[$"{t.TableType}:{t.Address}"] = (t.TagName, t.Description);
            }
        }

        string sourceName = !string.IsNullOrWhiteSpace(path) 
            ? System.IO.Path.GetFileName(path) 
            : "Default";
        SettingsStatusMessage = $"Active Config: {sourceName} ({_userTags.Count} tags loaded)";
    }
}
