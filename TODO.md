# WaveWarlord 当前断点（每次收工只改这 3 行）

1. **当前进度**：R3 **Step 3.1 已完成提交**：已建立四层 `.asmdef`（`WaveWarlord.Core` 开启 `noEngineReferences: true`），亲手完成零 GC 引用计数 `GameplayTagSet` 与带脏标记懒重算＋`OnPreAttributeChange`/`OnPostAttributeChange` 生命周期钩子的 `AttributeSet`，EditMode 单测 **18/18 全绿**（`GameplayTagSetTests` 8 条 + `AttributeSetTests` 10 条）。
2. **下次打开工程第一个动作**：进入 R3 **Step 3.2**——先补 6 行纯 C# `IEventSink` 接口与战斗结果事件结构，再从空白手写 `GameplayEffect`（即时/持续/周期）与同步有序 `DamagePipeline`（基础伤害 → 乘区 → 护盾 → 扣血锁血 → 防反伤死循环 → 致死钩子）。
3. **本阶段剩余项**：② **Step 3.2** `IEventSink` + `GameplayEffect` + `DamagePipeline`（含单测）→ ③ **Step 3.3** `GameplayAbility` 生命周期与 `InputBuffer` 预输入队列（含单测）→ ④ **Step 3.4** 重构 `CharacterMotor`（属性移速 + 闪避/击退冲量）＋武器命中窗口与顿帧/震屏/闪白木桩敌兵闭环并打 R3 构建。
