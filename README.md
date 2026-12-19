# 跃星棋 · KnightTrail

沿着国际象棋中马的走法，点亮所有星位。每个位置只能停一次，最后一跳必须落到旗帜上。

## 运行

在 [发布页](https://github.com/ganc0830/KnightTrail/releases/tag/v1.0.0) 下载 Windows x64 压缩包及 SHA256SUMS.txt，使用 `Get-FileHash .\KnightTrail-1.0.0-Windows-x64.zip` 核对 SHA-256。解压整个文件夹，双击 KnightTrail.exe。需要 Windows x64 和 [.NET 8 Desktop Runtime x64](https://dotnet.microsoft.com/download/dotnet/8.0)。签名的信任状态由本机环境决定。

## 第一局

1. 从蓝色骑士起跳。横走两格再竖走一格，或竖走两格再横走一格。中间可以跨过灰点或已走过的格子。
2. 蓝圈标出当前合法的落点。第一关可以先选左边的 A3。把鼠标放在星位上可查看坐标。
3. 数字表示路线顺序。走进死路时可多次撤销，换一条路线。点击“提示”会标出能走到终点的下一跳，搜索未完成时会单独提示。
4. 通关后记录用过的最少提示次数。重玩会清空本次路线和本次提示数，保留通关记录。每个关卡可单独续玩。

三章共 36 关，从 5 × 5 到 7 × 7，另有 6 × 6 的每日挑战。每日一局按北京时间生成，跨日后点击“每日一局”切换到新日期。36 关的通关计数不含每日挑战。

| 操作 | 按键 |
| --- | --- |
| 撤销 / 重做 | Ctrl+Z / Ctrl+Y |
| 提示 / 通关后继续 | H |
| 切换焦点和选择 | Tab / 空格 |

## 本地存档

游戏离线运行。默认目录为 `%LOCALAPPDATA%\KnightTrail\data`，主文件为 progress.json，上一份存档为 progress.json.bak。可用进程环境变量 KNIGHTTRAIL_DATA 指向独立目录。复制存档前先关闭游戏。

## 从源码构建

在 Windows x64 安装 .NET 8 SDK，从仓库根目录运行 PowerShell。无需发布者证书，自行构建的文件不含原签名。

```powershell
dotnet publish .\src\KnightTrail.csproj -c Release -r win-x64 --self-contained false -o .\publish
$report = Join-Path $env:TEMP ("KnightTrail-" + [guid]::NewGuid() + ".txt")
.\publish\KnightTrail.exe --self-test $report | Out-Null
Get-Content -LiteralPath $report -Encoding UTF8
if ($LASTEXITCODE -ne 0) { throw "Self-test failed" }
```

自检使用临时目录，覆盖 36 关、730 个日期的路线、落点合法性、提示与穷举比较、分支重做、记录保留及损坏存档恢复。提示搜索最多探索 40,000 个节点，耗尽预算时不判定无解。
