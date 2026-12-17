using ModScope.Diagnostics.Simulator;
using ModScope.ModbusMaster;
using Xunit;

namespace ModScope.Tests;

public class ModbusIntegrationTests : IDisposable
{
    private readonly ModbusSimulatorServer _simulator;
    private readonly int _testPort = 50299;

    public ModbusIntegrationTests()
    {
        _simulator = new ModbusSimulatorServer();
        _simulator.Start(_testPort);
    }

    [Fact]
    public async Task ModbusTcpMaster_ReadHoldingRegisters_ReturnsValues()
    {
        using var transport = new ModbusTcpTransport("127.0.0.1", _testPort, timeoutMs: 2000);
        using var master = new ModbusTcpMaster(transport);

        var regs = await master.ReadHoldingRegistersAsync(slaveId: 1, startAddress: 0, count: 4);

        Assert.NotNull(regs);
        Assert.Equal(4, regs.Length);
        Assert.Equal(100, regs[0]);
        Assert.Equal(0x1234, regs[1]);
    }

    [Fact]
    public async Task ModbusTcpMaster_WriteSingleRegister_UpdatesAndReadsBack()
    {
        using var transport = new ModbusTcpTransport("127.0.0.1", _testPort, timeoutMs: 2000);
        using var master = new ModbusTcpMaster(transport);

        ushort writeVal = 0xABCD;
        ushort targetAddr = 50;

        await master.WriteSingleRegisterAsync(slaveId: 1, registerAddress: targetAddr, value: writeVal);

        var readBack = await master.ReadHoldingRegistersAsync(slaveId: 1, startAddress: targetAddr, count: 1);

        Assert.Single(readBack);
        Assert.Equal(writeVal, readBack[0]);
    }

    [Fact]
    public async Task ModbusTcpMaster_WriteMultipleRegisters_FloatAndDouble_UpdatesAndReadsBack()
    {
        using var transport = new ModbusTcpTransport("127.0.0.1", _testPort, timeoutMs: 2000);
        using var master = new ModbusTcpMaster(transport);

        // Write Float32 (2 registers)
        float expectedFloat = 245.75f;
        ushort[] floatWords = ModbusDataConverter.FromSingle(expectedFloat, EndiannessOrder.WordSwap);
        await master.WriteMultipleRegistersAsync(1, 60, floatWords);

        var readFloatRegs = await master.ReadHoldingRegistersAsync(1, 60, 2);
        float actualFloat = ModbusDataConverter.ToSingle(readFloatRegs[0], readFloatRegs[1], EndiannessOrder.WordSwap);
        Assert.Equal(expectedFloat, actualFloat, precision: 3);

        // Write Double64 (4 registers)
        double expectedDouble = 987654.321098;
        ushort[] doubleWords = ModbusDataConverter.FromDouble(expectedDouble, EndiannessOrder.BigEndian);
        await master.WriteMultipleRegistersAsync(1, 70, doubleWords);

        var readDoubleRegs = await master.ReadHoldingRegistersAsync(1, 70, 4);
        double actualDouble = ModbusDataConverter.ToDouble(readDoubleRegs[0], readDoubleRegs[1], readDoubleRegs[2], readDoubleRegs[3], EndiannessOrder.BigEndian);
        Assert.Equal(expectedDouble, actualDouble, precision: 6);
    }

    [Fact]
    public async Task ModbusTcpMaster_WriteSingleAndMultipleCoils_UpdatesAndReadsBack()
    {
        using var transport = new ModbusTcpTransport("127.0.0.1", _testPort, timeoutMs: 2000);
        using var master = new ModbusTcpMaster(transport);

        await master.WriteSingleCoilAsync(1, 20, true);
        var singleRead = await master.ReadCoilsAsync(1, 20, 1);
        Assert.True(singleRead[0]);

        bool[] pattern = [true, false, true, true, false];
        await master.WriteMultipleCoilsAsync(1, 30, pattern);
        var multiRead = await master.ReadCoilsAsync(1, 30, 5);
        Assert.Equal(pattern, multiRead);
    }

    [Fact]
    public async Task ModbusTcpMaster_MaskWriteAndReadWriteMultiple_UpdatesAndReadsBack()
    {
        using var transport = new ModbusTcpTransport("127.0.0.1", _testPort, timeoutMs: 2000);
        using var master = new ModbusTcpMaster(transport);

        await master.WriteSingleRegisterAsync(1, 80, 0x0012);
        // FC22: Clear lower nibble, set 0x000F -> (0x0012 & 0xFFF0) | (0x000F & 0x000F) = 0x001F
        await master.MaskWriteRegisterAsync(1, 80, andMask: 0xFFF0, orMask: 0x000F);
        var masked = await master.ReadHoldingRegistersAsync(1, 80, 1);
        Assert.Equal(0x001F, masked[0]);

        // FC23: Atomic Write + Read
        ushort[] atomicRead = await master.ReadWriteMultipleRegistersAsync(
            slaveId: 1,
            readStart: 90,
            readCount: 3,
            writeStart: 90,
            writeValues: [111, 222, 333]);
        Assert.Equal(new ushort[] { 111, 222, 333 }, atomicRead);
    }

    [Fact]
    public async Task ModbusTcpMaster_ReadCoils_ReturnsValues()
    {
        using var transport = new ModbusTcpTransport("127.0.0.1", _testPort, timeoutMs: 2000);
        using var master = new ModbusTcpMaster(transport);

        var coils = await master.ReadCoilsAsync(slaveId: 1, startAddress: 0, count: 3);

        Assert.Equal(3, coils.Length);
        Assert.True(coils[0]);  // Reg 0 initialized true
        Assert.False(coils[1]); // Reg 1 initialized false
        Assert.True(coils[2]);  // Reg 2 initialized true
    }

    [Fact]
    public async Task ModbusTcpMaster_FrameCapturedEvent_FiresOnTxAndRx()
    {
        using var transport = new ModbusTcpTransport("127.0.0.1", _testPort, timeoutMs: 2000);
        using var master = new ModbusTcpMaster(transport);

        var frames = new List<ModbusRawFrame>();
        master.FrameCaptured += (sender, frame) => frames.Add(frame);

        await master.ReadHoldingRegistersAsync(slaveId: 1, startAddress: 0, count: 2);

        Assert.True(frames.Count >= 2);
        Assert.Contains(frames, f => f.Direction == ModbusFrameDirection.Tx);
        Assert.Contains(frames, f => f.Direction == ModbusFrameDirection.Rx);
    }

    public void Dispose()
    {
        _simulator.Dispose();
    }
}
