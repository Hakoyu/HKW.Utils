# HKW.Utils

HKW.Utils 是一个面向 **.NET 10** 的 C# 工具库，涵盖集合操作、文本处理、数值计算、泛型几何、文件比较、可观察对象和国际化。

[NuGet](https://www.nuget.org/packages/HKW.Utils) · [源代码](https://github.com/Hakoyu/HKW.Utils) · [MIT 许可证](https://github.com/Hakoyu/HKW.Utils/blob/master/LICENSE.txt)

## 工具速览

| 使用场景 | 工具与用法 |
| --- | --- |
| 双向查找 | [BidirectionalDictionary](https://github.com/Hakoyu/HKW.Utils/tree/master/HKW.Utils/Collections/BidirectionalDictionary) 维护一一对应的键值对，既能用 ID 查名称，也能用名称反查 ID。用 `TryAdd` 添加映射。 |
| 按顺序去重 | [OrderedHashSet](https://github.com/Hakoyu/HKW.Utils/blob/master/HKW.Utils/Collections/OrderedHashSet.cs) 保留首次添加的顺序，支持按索引取值，适合整理标签或导入列表。 |
| 撤销与重做 | [UndoableList](https://github.com/Hakoyu/HKW.Utils/tree/master/HKW.Utils/Collections/Undoable) 用 `Undo()` 移出列表尾项，再用 `Redo()` 恢复。它不记录任意编辑操作的历史。 |
| 过滤视图 | [过滤包装器](https://github.com/Hakoyu/HKW.Utils/tree/master/HKW.Utils/Collections/Filter) 在完整列表、集合或字典之外维护筛选结果，无需删除不匹配的项。 |
| 文本处理 | [Span 扩展](https://github.com/Hakoyu/HKW.Utils/blob/master/HKW.Utils/Extensions/ReadOnlySpan.cs) 可逐行读取文本，或用 `ToPascal` 把 `user_name` 转成 `UserName`。 |
| 数值计算 | [NumberUtils](https://github.com/Hakoyu/HKW.Utils/tree/master/HKW.Utils/Utils/NumberUtils) 提供解析、类型转换、算术和位运算。目标类型在运行时才确定时，也可以传入 `Type`。 |
| 枚举与特性 | [EnumInfo](https://github.com/Hakoyu/HKW.Utils/tree/master/HKW.Utils/Utils/EnumInfo) 读取枚举显示名称、说明和底层类型；[AttributeDictionary](https://github.com/Hakoyu/HKW.Utils/blob/master/HKW.Utils/Collections/AttributeDictionary.cs) 按具体类型查找成员上的特性。 |
| 几何判断 | [Drawing](https://github.com/Hakoyu/HKW.Utils/tree/master/HKW.Utils/Drawing) 提供泛型点、尺寸、范围和矩形。判断点是否在矩形内时，可以指定是否包含边界。 |
| 文件比较 | [FileUtils.Compare](https://github.com/Hakoyu/HKW.Utils/blob/master/HKW.Utils/Utils/FileUtils.cs) 分块比较两个文件的字节内容。文件不存在时返回 `false`，比较期间应避免修改文件。 |
| 状态与命令 | [可观察对象](https://github.com/Hakoyu/HKW.Utils/tree/master/HKW.Utils/Observable) 通知值或集合的变化，维护列表、字典和集合的选中项。`SimpleCommand<T>` 将带参数的操作封装为 `ICommand`。 |
| 集合同步 | [单向绑定](https://github.com/Hakoyu/HKW.Utils/blob/master/HKW.Utils/Extensions/IObservableCollection.cs) 把源集合的变化同步到目标列表、字典或集合，释放令牌即可停止同步。 |
| 多语言文本 | [I18n](https://github.com/Hakoyu/HKW.Utils/tree/master/HKW.Utils/Utils/I18n) 按资源键和文化存取译文，可用 `I18nCore` 统一切换多个资源的当前文化。 |

## 安装

在目标项目目录中安装 NuGet 包：

```powershell
dotnet add package HKW.Utils
```

包名是 `HKW.Utils`，**命名空间以 `HKW.HKWUtils` 开头**。下面每个 C# 示例都可以单独放进 .NET 10 控制台项目的 `Program.cs` 中运行。

## 常用示例

### 通过编号和名称双向查找

```csharp
using System;
using HKW.HKWUtils.Collections;

var roles = new BidirectionalDictionary<int, string>();
roles.TryAdd(1, "管理员");
Console.WriteLine(roles[1]); // 管理员
Console.WriteLine(roles["管理员"]); // 1
Console.WriteLine(roles.TryAdd(2, "管理员")); // False
```

### 保留标签顺序，撤销最后一次添加

```csharp
using System;
using HKW.HKWUtils.Collections;

var tags = new OrderedHashSet<string> { "C#", "工具", "C#" };
Console.WriteLine(string.Join(", ", tags)); // C#, 工具

var steps = new UndoableList<string> { "导入", "筛选" };
steps.Undo();
Console.WriteLine(steps.Count); // 1
steps.Redo();
Console.WriteLine(steps[1]); // 筛选
```

### 处理字段名与数值

```csharp
using System;
using System.Globalization;
using HKW.HKWUtils;
using HKW.HKWUtils.Extensions;

var name = "item_count".AsSpan().ToPascal('_', cultureInfo: CultureInfo.InvariantCulture);
var count = NumberUtils.ConvertTo<int>("42", CultureInfo.InvariantCulture);
Console.WriteLine($"{name}: {count}"); // ItemCount: 42
```

### 判断点是否落在矩形边界上

```csharp
using System;
using HKW.HKWUtils.Drawing;

var area = new Rectangle<int>(0, 0, 100, 50);
var point = new Point<int>(100, 25);
Console.WriteLine(area.Contains(point)); // False
Console.WriteLine(area.Contains(point, includeBoundary: true)); // True
```

### 维护过滤视图

`FilteredListWrapper` 的索引、`Count` 和写操作针对完整源列表。只想读取匹配项时，请使用 `FilteredList`。

```csharp
using System;
using System.Collections.Generic;
using HKW.HKWUtils.Collections;

var numbers = new List<int> { 1, 2, 3 };
var view = new FilteredListWrapper<int, List<int>, List<int>>(
    numbers, new List<int>(), number => number % 2 == 0
);
view.Add(4);
Console.WriteLine(view.Count); // 4
Console.WriteLine(string.Join(", ", view.FilteredList)); // 2, 4
```

源列表和过滤结果必须使用不同的可写存储。通过包装器修改源，不要直接写入过滤结果。关闭 `AutoFilter` 后，可调用 `Refresh()` 重新计算视图。

### 按当前文化读取文本

```csharp
using System;
using System.Globalization;
using HKW.HKWUtils;

var zh = CultureInfo.GetCultureInfo("zh-CN");
var en = CultureInfo.GetCultureInfo("en-US");
using var texts = new ObservableI18nResource<string, string>("Menu", zh, [zh, en]);
texts.SetData("save", "保存", zh);
texts.SetData("save", "Save", en);

Console.WriteLine(texts.GetData("save")); // 保存
texts.CurrentCulture = en;
Console.WriteLine(texts.GetData("save")); // Save
```

需要同时切换多个资源时，可使用 `I18nCore`。切换失败时检查 `I18nCultureChangeException` 中的提交状态，不要假定所有资源都已回滚。

### 同步字典并保留选择

```csharp
using System;
using HKW.HKWUtils.Extensions;
using HKW.HKWUtils.Observable;

var source = new ObservableDictionary<string, int> { ["待办"] = 2 };
var target = new ObservableSelectableDictionary<string, int>();
using var binding = source.BindingDictionaryX(target);
target.SelectedKey = "待办";
source["待办"] = 3;
Console.WriteLine(target.SelectedValue); // 3
source.Remove("待办");
Console.WriteLine(target.HasSelection); // False
```

`BindingList`、`BindingDictionary` 和 `BindingSet` 订阅 .NET 集合通知，带 `X` 的版本订阅本库强类型事件。创建时会覆盖目标，释放令牌后停止同步并保留目标内容。

<details>
<summary>绑定的写入、换键和异常约定</summary>

- 等源通知结束后再创建绑定，绑定期间只通过源修改集合内容。重复释放令牌安全，已捕获的通知仍可能完成。
- 对可读取计数的外部源，列表增删或不等长替换出现长度偏差时会按源重建。此检查无法发现所有等长偏差。
- 字典键须按目标比较器唯一。同键替换时，本库可观察字典同步新的值对象引用并保留选择。换键可能改变顺序和选择。`DateTimeOffset` 的偏移量改变视为换键，其他等价值类型键可能保留原表示。
- 键冲突会抛出异常。初始化或同步失败时会解除失败的绑定并传播异常，不保证回滚已写入的内容。修正数据后需重新绑定。

</details>
