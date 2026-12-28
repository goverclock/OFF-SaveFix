# OFF 存档速度修复工具

**简体中文** · [English README](README.en.md) · [Download English EXE](https://github.com/goverclock/OFF-SaveFix/releases/latest/download/OFF-SaveFix-EN.exe)

原版 OFF 第三区坐单轨车到达 AREA 4 后，如果击球手一直走得很慢，读档也没用，可以用这个 Windows 小工具修复已有存档。

**[下载 OFF-SaveFix.exe](https://github.com/goverclock/OFF-SaveFix/releases/latest/download/OFF-SaveFix.exe)** · [中文使用说明](guide.txt) · [所有版本](https://github.com/goverclock/OFF-SaveFix/releases)

只需要下载上面的 EXE。无需安装，也不用下载 GitHub 自动生成的 Source code 压缩包。已用中文 RPG Maker 2003 版实测，不适用于 Steam 重制版。

## 第一次用，照这四步操作

1. **退出游戏，找到游戏文件夹。** 右键单击平时启动 OFF 的快捷方式，选择「打开文件所在的位置」。看到 `RPG_RT.exe` 和一排 Map 开头的文件就找对了。如果 Windows 隐藏了文件后缀，你看到的可能是 `RPG_RT`。
2. **推荐把修复工具放在游戏程序旁边。** 在下载文件夹中选中 `OFF-SaveFix.exe`，按 **Ctrl+C**，回到游戏文件夹按 **Ctrl+V**。双击刚粘贴的 `OFF-SaveFix.exe`，等待档案列表出现。
3. **选中显示「速度异常，可修复」的存档。** 核对窗口上方的游戏路径和档案编号。例如你平时读的是「档案 1」，就选 `档案 1　Save01.lsd　速度异常，可修复` 这一行。点绿色的 **「备份并修复所选档案」**。
4. **看到「已修复　速度 2 → 4」就完成了。** 关闭工具，双击 `RPG_RT.exe`，选择「继续游戏」，读回刚才修复的同一个档案。

放好后，文件夹看起来像这样。存档数量因人而异。

```text
OFF/
├── RPG_RT.exe         平时打开游戏用这个
├── OFF-SaveFix.exe    修复存档用这个
├── Save01.lsd         游戏里的档案 1
└── Save02.lsd         游戏里的档案 2
```

## 没找到存档，或按钮是灰色的？

- **列表是空的**　点击「选择游戏文件夹」，选中放着 `RPG_RT.exe` 的文件夹，也可以直接把文件夹拖进窗口。电脑里有多份 OFF 时，请先核对路径。如果还没在游戏里存过档，先存档再退出。
- **按钮是灰色的**　请选中显示异常的那一行。速度正常或无法确认的存档会跳过。
- **想一次处理多份**　把存档文件拖到窗口或 EXE 图标上，或使用「选择存档文件修复」。这些操作会立即备份并修复符合条件的文件。启动扫描和拖入文件夹只会检查。

## 如何还原备份

退出游戏，在游戏文件夹里打开「查看」→「文件扩展名」。找到以原档名开头、以 `.bak` 结尾的备份，按时间选对文件。复制它并粘贴到同一文件夹，把**副本**改为一个空槽位的文件名。例如确认档案 10 没人用后，改成 `Save10.lsd`，再进入游戏读取档案 10。保留原备份，避免覆盖现有存档。

## 检测范围和原理

工具在本机读取存档，自动查找范围为工具目录和桌面下最多四层目录，最多检查 2500 个目录。可手动指定其他位置。只在检测到匹配的 OFF 标识、剧情开关和异常速度时修复。其他翻译版或修改版可能无法识别。

本机复现时，从 Zacharie 右侧对话后，下一张地图保存的速度为 2，正面对话后为 4。工具按 LCF 结构定位玩家数据块 104 中的字段 37，先在同目录创建并核对备份，再替换存档并读回校验。仅改变速度的一个字节。不会修改地图或游戏程序，也不会阻止再次触发。

## 构建和测试

在带 .NET Framework 4.x 编译器的 Windows 上运行 `build.cmd`，生成中文版 `bin\OFF-SaveFix.exe` 和英文版 `bin\OFF-SaveFix-EN.exe`。如已安装 Python 3.9 或更高版本，运行 `python tests\test.py` 测试合成样本。仓库不含游戏资源或玩家存档。

批处理模式为 `OFF-SaveFix.exe --batch Save01.lsd Save02.lsd`，会直接执行修复。退出码取所有输入中的最高值，0 表示正常，1 表示已修复，2 表示有文件跳过或出错。

## 许可

[MITNC-1.0（MIT + No Claude）](LICENSE) · [许可原文来源](https://github.com/the-shop/mitnc/blob/main/versions/MITNC-1.0/LICENSE)

本工具为独立玩家项目，与 OFF 作者和汉化组无隶属关系。
