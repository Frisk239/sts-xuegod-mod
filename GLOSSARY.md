# XueGod Mod

A Slay the Spire 2 custom character mod themed around **Chinese high school life**, classmate portraits, and comedic campus tropes, built around a balanced **Pressure / Overdraft** core mechanic comparable in completeness to vanilla characters and `WatcherMod`.

## Language

### Core Identity

**学神 (XueGod)**:
The single playable custom character of this mod, representing a Chinese high-school student archetype centered on borrowing future turn resources and managing or shifting the resulting burden.
_Avoid_: 鲸 (Whale), 韩式中分抹茶小蛋糕

### Core Mechanic & Archetypes

**压力 (Pressure)**:
XueGod's stackable core burden/resource status accumulated by overdrafting future turns; it drains energy on future turns (carrying over any unpaid remainder) unless endured for scaling benefits or shifted away.
_Avoid_: 能量欠债, 负面卷, 欠费

**压力上限 (Pressure Cap)**:
The maximum **压力 (Pressure)** XueGod can hold (default 6) before breaking down.
_Avoid_: 压力红线, 过载值

**破防 (Meltdown)**:
A turn-long breakdown triggered upon reaching **压力上限 (Pressure Cap)**: blocks further **透支 (Overdraft)** gains for the turn, applies 1 Vulnerable, and adds a **走神 (Daydream)** card to hand.
_Avoid_: 过载, 挂科

**走神 (Daydream)**:
A 1-cost Retain, Exhaust status card created by **破防 (Meltdown)** that lingers in hand and deals 3 HP loss at end of turn unless spent or removed.
_Avoid_: 发呆, 错题卡

**透支 (Overdraft)**:
Taking immediate turn value (extra energy, stronger output, or accelerated plays) at the cost of gaining **压力 (Pressure)** to repay later.
_Avoid_: 借费, 熬夜欠费

**甩锅 (Blame-Shift)**:
Clearing, reducing, or transferring one's own **压力 (Pressure)** into enemy debuffs (such as Weak/Vulnerable) or utility payoffs.
_Avoid_: 赖账, 清债

**通宵爆肝流 (All-Nighter Archetype)**:
An aggressive archetype that overdrafts heavily for lethal single-turn burst so the debt never comes due.

**抗压内卷流 (Under-Pressure Archetype)**:
A scaling archetype that intentionally maintains high **压力 (Pressure)** to power defensive or offensive bonuses.

**甩锅摆烂流 (Blame-Shift Archetype)**:
A tempo/control archetype that repeatedly generates and clears or redirects **压力 (Pressure)** to disrupt enemies and cycle safely.

**学神形态 (XueGod Form)**:
XueGod's signature rare power card that converts **压力 (Pressure)** from an energy drain into free fuel each turn, anchoring all three archetypes.

### Art & Customization

**占位卡面 (Placeholder Art)**:
The default non-personal card and character artwork bundled inside the mod's `.pck` and tracked in Git.
_Avoid_: 默认图, 测试图

**自定义覆写目录 (Custom Portrait Override)**:
An external, user-editable folder inside the installed mod directory where players drop classmate portraits or memes to override **占位卡面 (Placeholder Art)** without rebuilding the mod or committing personal photos to Git.
_Avoid_: 本地原图, 生图目录
