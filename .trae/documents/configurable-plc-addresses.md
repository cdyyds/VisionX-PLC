# 可配置 PLC 通讯地址

## Context

当前 PLC 地址硬编码在通道类中：KeyenceUpperLinkChannel 用 B 区（位）+ DM 区（字），OmronFinsChannel 用 D 区。用户要求：
1. 基恩士全部使用字软元件 DM 或 EM 区（可选），位信号打包到字中（如 DM100.0=触发）
2. 欧姆龙全部使用 D 区或 E 区（可选）
3. 地址可编辑，输入输出条目可增删改

两协议对称：各自有一个主区域和一个可选扩展区域。
- 基恩士：DM（数据存储器 65535 点 16 位）/ EM（扩展数据存储器）
- 欧姆龙：D 区（FINS 0x82）/ E 区（FINS 0x84）

## 修改文件（7 个）

### 1. Core/AppSettings.cs — 地址映射数据模型

新增 `PlcAddressEntry` 类：
```csharp
public sealed class PlcAddressEntry
{
    public string Signal = "";          // "Trigger","PhotoIndex","PartNumber","SerialNumber",
                                        // "ExtraInputs[0]","ExtraInputs[1]",
                                        // "Online","Heartbeat","CaptureDone","Ok","Ng","Empty",
                                        // "HostPartNumber","ExtraOutputs[0]","ExtraOutputs[1]"
    public string Direction = "Input"; // "Input" / "Output"
    public int Address;                 // 字地址（十进制）
    public int BitIndex = -1;           // -1=整字, 0~15=字内位
    public int WordCount = 1;           // >1 仅用于 SN 块
    public string Note = "";
}
```

在 `PlcConnectionConfig` 中新增：
- `string MemoryArea = "DM"` — 字区域名（基恩士 "DM"/"EM"，欧姆龙 "D"/"E"）
- `PlcAddressEntry[] AddressMap` — 地址映射表
- `Clone()` 深拷贝

新增 `PlcAddressMapDefaults` 静态类，提供 `CreateDefault(string area)` 方法，返回 15 条默认地址：

| Signal | Dir | Addr | Bit | Words |
|---|---|---|---|---|
| Trigger | Input | 100 | 0 | 1 |
| PhotoIndex | Input | 101 | -1 | 1 |
| PartNumber | Input | 102 | -1 | 1 |
| ExtraInputs[0] | Input | 103 | -1 | 1 |
| ExtraInputs[1] | Input | 104 | -1 | 1 |
| SerialNumber | Input | 105 | -1 | 8 |
| Online | Output | 120 | 0 | 1 |
| Heartbeat | Output | 120 | 1 | 1 |
| CaptureDone | Output | 120 | 2 | 1 |
| Ok | Output | 120 | 3 | 1 |
| Ng | Output | 120 | 4 | 1 |
| Empty | Output | 120 | 5 | 1 |
| HostPartNumber | Output | 121 | -1 | 1 |
| ExtraOutputs[0] | Output | 122 | -1 | 1 |
| ExtraOutputs[1] | Output | 123 | -1 | 1 |

两协议共用同一编号布局，仅 Area 前缀不同。

`AppSettings.Load()` 加 `NormalizeAddressMaps()` — 对旧 Settings.xml 缺少 AddressMap 的连接按协议补默认值。

### 2. Communication/Keyence/UpperLinkProtocol.cs — device 参数化

- 将 `private const string WordDevice = "DM"` 改为方法参数：
  - `BuildReadWords(string device, int start, int count)`
  - `BuildWriteWords(string device, int start, ushort[] values)`
  - `BuildReadWord(string device, int start)`
  - `BuildWriteWord(string device, int start, ushort value)`
- 位读写方法保留 B 前缀（向后兼容，新默认不再使用 B 区）

### 3. Communication/Omron/FinsProtocol.cs — 新增 E 区代码

```csharp
public const byte AreaCodeE = 0x84;
```

### 4. Communication/Keyence/KeyenceUpperLinkChannel.cs — 全字区

- 删除 `BitInputBase`/`BitOutputBase`/`WordInputBase` 等硬编码常量
- 构造时从 `_connection.AddressMap` 构建 `Dictionary<string, PlcAddressEntry>` 查找表
- `PollOnce`: 用 `BuildReadWords(_connection.MemoryArea, inputBase, inputCount)` 读连续输入区
- 位信号通过读整字+位掩码实现（与欧姆龙 D100.00 同理，不再使用 B 区命令）
- 输出: 先写数据字（料号 DM/EM121~123），再写位字（DM/EM120），保证 CaptureDone 置位时料号已写入

### 5. Communication/Omron/OmronFinsChannel.cs — 支持 D/E 区

- 删除硬编码地址常量
- 新增区域代码选择：
  ```csharp
  private byte AreaCode => _connection.MemoryArea == "E" 
      ? FinsProtocol.AreaCodeE : FinsProtocol.AreaCodeD;
  ```
- `BuildMemoryRead`/`BuildMemoryWrite` 中用 `AreaCode` 替换硬编码 `FinsProtocol.AreaCodeD`
- 从 `_connection.AddressMap` 查找地址

### 6. UI/AdvancedSettingsForm — 新增"PLC 地址"标签页

在 TabControl 中添加 `BuildAddressPage()`：
- 连接选择下拉框
- 字区域选择：基恩士 → DM/EM 下拉，欧姆龙 → D/E 下拉
- DataGridView（列：信号、方向、地址、位索引、字数、说明）—— 可编辑地址/位/字数/说明
- 添加/删除/重置默认按钮
- 保存时写回 `PlcConnectionConfig.AddressMap` 和 `MemoryArea`

### 7. UI/MainForm.cs — 地址映射表从配置加载

`FillAddressMapRows()` 改为遍历 `_settings.Connections[*].AddressMap`，每条目一行，显示 `MemoryArea + Address[.Bit]` 格式地址。DataGridView 保持只读显示（编辑在高级设置中完成）。

## 实现顺序

1. AppSettings 数据模型（PlcAddressEntry + MemoryArea + 默认工厂 + Normalize）
2. FinsProtocol 加 AreaCodeE
3. UpperLinkProtocol 加 device 参数
4. OmronFinsChannel 改用配置地址 + D/E 区
5. KeyenceUpperLinkChannel 改全字区 + DM/EM
6. MainForm.FillAddressMapRows 从配置加载
7. AdvancedSettingsForm 新增地址编辑页
8. 编译验证 + 运行测试

## 验证

- `dotnet build VisionX.sln` 编译通过
- 启动 VisionX，地址映射表显示 DM 区地址（基恩士）和 D 区地址（欧姆龙）
- 打开高级设置 → "PLC 地址"页，可切换 DM/EM（基恩士）或 D/E（欧姆龙），可编辑地址
- PlcSim 启动后主程序能正常通讯
